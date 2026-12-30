using Microsoft.Extensions.Logging;
using StockYard.Application.Common;
using StockYard.Application.Interfaces;
using StockYard.Domain.Entities;
using StockYard.Domain.Enums;
using StockYard.Shared;

namespace StockYard.Application.Services;

/// <summary>
/// 计量秤实时库存应用服务（S1.31 + S1.5 第二路数据源）。
/// </summary>
/// <remarks>
/// <para><strong>职责</strong>：接收计量秤实时读数（含断电补偿/人工补录），幂等入库，
/// 并为双库对比提供"按堆号 + 统计时点对齐"的有效净库存。</para>
/// <para><strong>离线不阻断</strong>：批量上报逐条处理，单条失败（校验/重复）不影响其余条目，
/// 对应 S1.31"切忌数据堵塞，队列化处理"与协作约定"离线不阻断"。失败明细随响应返回，
/// 由调用方本地暂存后重传，不抛异常中断整批。</para>
/// </remarks>
public class MeterStockAppService
{
    private readonly IMeterStockRepository _repository;
    private readonly ILogger<MeterStockAppService> _logger;

    public MeterStockAppService(
        IMeterStockRepository repository,
        ILogger<MeterStockAppService> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    /// <summary>接收一条计量秤读数并入库（幂等）。</summary>
    public async Task<Result<MeterStockResultDto>> IngestAsync(
        MeterStockRequestDto request, CancellationToken cancellationToken = default)
    {
        var (reading, error) = BuildReading(request);
        if (reading is null)
        {
            return Result<MeterStockResultDto>.Fail(ApiErrorCodes.ValidationFailed, error!);
        }

        if (await _repository.ExistsByFingerprintAsync(
                reading.PileNo, reading.ScaleNo, reading.ReadingAt, cancellationToken))
        {
            // 幂等：重复上报视为成功，返回已存在标记而非错误（网络重试场景）。
            var existing = await FindExistingAsync(reading, cancellationToken);
            _logger.LogInformation(
                "计量秤读数重复上报已跳过：PileNo={PileNo}, ScaleNo={ScaleNo}, ReadingAt={ReadingAt:o}",
                reading.PileNo, reading.ScaleNo, reading.ReadingAt);
            return Result<MeterStockResultDto>.Ok(
                ToDto(existing ?? reading), "重复上报，已幂等跳过");
        }

        await _repository.AddAsync(reading, cancellationToken);
        _logger.LogInformation(
            "计量秤读数入库：PileNo={PileNo}, ScaleNo={ScaleNo}, StatDate={StatDate:yyyy-MM-dd}, NetQty={NetQty}, Quality={Quality}",
            reading.PileNo, reading.ScaleNo, reading.StatDate, reading.NetQty, reading.QualityFlag);

        return Result<MeterStockResultDto>.Ok(ToDto(reading));
    }

    /// <summary>批量上报（本地队列补传）。逐条处理，单条失败不影响整批。</summary>
    public async Task<Result<MeterStockBatchResultDto>> IngestBatchAsync(
        IReadOnlyList<MeterStockRequestDto> requests, CancellationToken cancellationToken = default)
    {
        var result = new MeterStockBatchResultDto { Submitted = requests.Count };

        var accepted = new List<MeterStock>();
        foreach (var request in requests)
        {
            var (reading, error) = BuildReading(request);
            if (reading is null)
            {
                result.Rejected++;
                if (result.Errors.Count < 20)
                {
                    result.Errors.Add($"{request.PileNo}/{request.ScaleNo}: {error}");
                }
                continue;
            }

            if (await _repository.ExistsByFingerprintAsync(
                    reading.PileNo, reading.ScaleNo, reading.ReadingAt, cancellationToken))
            {
                result.Duplicated++;
                continue;
            }

            accepted.Add(reading);
        }

        if (accepted.Count > 0)
        {
            await _repository.AddRangeAsync(accepted, cancellationToken);
            result.Accepted = accepted.Count;
        }

        _logger.LogInformation(
            "计量秤批量上报完成：提交 {Submitted}，成功 {Accepted}，重复 {Duplicated}，失败 {Rejected}",
            result.Submitted, result.Accepted, result.Duplicated, result.Rejected);

        return Result<MeterStockBatchResultDto>.Ok(result);
    }

    /// <summary>分页查询。</summary>
    public async Task<Result<PagedResult<MeterStockResultDto>>> GetPagedAsync(
        string? pileNo, DateTime? from, DateTime? to, MeterQualityFlag? qualityFlag,
        int page, int pageSize, CancellationToken cancellationToken = default)
    {
        page = page < 1 ? 1 : page;
        pageSize = pageSize < 1 || pageSize > 200 ? 20 : pageSize;

        var (items, total) = await _repository.PagedAsync(
            pileNo, from, to, qualityFlag, page, pageSize, cancellationToken);
        var list = items.Select(ToDto).ToList();

        return Result<PagedResult<MeterStockResultDto>>.Ok(
            PagedResult<MeterStockResultDto>.Create(list, total, page, pageSize));
    }

    /// <summary>
    /// 取某堆某统计日在截止时点之前的有效计量库存，供双库对比取数（P3/R12 + M1）。
    /// </summary>
    /// <remarks>
    /// <para>同一堆同一采集时刻可能有多台秤同时上报：按秤分组后各秤结果求和（M1）。</para>
    /// <para>存量快照口径（net_qty 随时间变化，第三方当前做法）：取截止时点前该秤最新一条净库存，不再累加 delta。</para>
    /// <para>纯增量口径（net_qty 恒定、仅 delta_qty 变化）：以首条净库存为基线累加后续 delta，兼容旧设备。</para>
    /// <para>异常批次（quality_flag=1）不参与，无有效数据时返回 null（不造假数据）。</para>
    /// </remarks>
    public async Task<MeterAggregateResult?> GetEffectiveNetQtyAsync(
        string pileNo, DateTime statDate, DateTime cutoffAt, CancellationToken cancellationToken = default)
    {
        var all = await _repository.GetByPileAndDateAsync(
            pileNo, statDate, effectiveOnly: true, cancellationToken);
        var effective = all
            .Where(x => x.ReadingAt <= cutoffAt)
            .OrderBy(x => x.ReadingAt)
            .ThenBy(x => x.ScaleNo, StringComparer.OrdinalIgnoreCase)
            .ToList();
        if (effective.Count == 0)
        {
            return null;
        }

        var latestAt = effective.Max(x => x.ReadingAt);
        var latest = effective.Where(x => x.ReadingAt == latestAt).ToList();

        // 现场数据语义判定（关键）：
        // 皮带秤可能有两种上报口径——
        //   A) 存量快照：每条 net_qty = 该时刻真实净库存，随时间变化（第三方当前做法，每 5 分钟/1 小时一条快照）；
        //   B) 纯增量：net_qty 恒定不变，只有 delta_qty 表达本区间增减（旧设备/兼容口径）。
        // 之前只要"任一条带 delta"就走积分，会把 A 类存量快照重复累加：
        // 例如 B-09 快照 14311→13257→13847，被算成 14311+126=14437，比真实存量 13847 多 590 吨。
        // 修正：按秤分组判断——net_qty 有变化即为存量快照，直接取该秤最新值；
        // 只有 net_qty 全程恒定且存在 delta 时，才按增量积分（首条净库存 + 后续 delta 累加）。
        // 最后各秤结果求和（M1 多秤并行）。
        var grouped = effective.GroupBy(
            x => x.ScaleNo, StringComparer.OrdinalIgnoreCase);
        decimal meterQty = 0m;
        var usedDelta = false;
        foreach (var group in grouped)
        {
            var inGroup = group.OrderBy(x => x.ReadingAt).ToList();
            var netValues = inGroup.Select(x => x.NetQty).Distinct().ToList();
            var isStockSnapshot = netValues.Count > 1;

            if (isStockSnapshot)
            {
                // A 类：存量快照，取该秤最新一条净库存。
                meterQty += inGroup[^1].NetQty;
            }
            else
            {
                // B 类：net_qty 恒定。有 delta 则积分，无 delta 直接取该恒定值。
                var baseline = inGroup[0].NetQty;
                var hasDelta = inGroup.Any(x => x.DeltaQty.HasValue);
                if (hasDelta)
                {
                    usedDelta = true;
                    // 首条 delta 已体现在其 NetQty 中，只累加后续 delta。
                    foreach (var reading in inGroup.Skip(1))
                    {
                        baseline += reading.DeltaQty ?? 0m;
                    }
                }
                meterQty += baseline;
            }
        }

        var scaleNos = latest.Select(x => x.ScaleNo).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        return new MeterAggregateResult
        {
            MeterQty = meterQty,
            ReadingAt = latestAt,
            ReadingIds = latest.Select(x => x.Id).ToList(),
            ScaleNos = scaleNos,
            ScaleCount = scaleNos.Count,
            UsedDelta = usedDelta
        };
    }

    /// <summary>构造实体并做基础校验。返回 (实体, 错误)；实体为 null 表示校验失败。</summary>
    private static (MeterStock? Reading, string? Error) BuildReading(MeterStockRequestDto request)
    {
        if (string.IsNullOrWhiteSpace(request.PileNo))
        {
            return (null, "堆号不能为空");
        }

        if (string.IsNullOrWhiteSpace(request.ScaleNo))
        {
            return (null, "计量秤编号不能为空");
        }

        if (request.StockBalance < 0m)
        {
            return (null, "仓料余量不能为负数");
        }

        // M1：实时减少量允许为负，负数表示堆料增加；仍禁止净库存为负。
        if (request.RealtimeReduce > request.StockBalance)
        {
            return (null, "实时减少量大于仓料余量，净库存为负，数据异常");
        }

        var readingAt = request.ReadingAt ?? DateTime.Now;
        var statDate = request.StatDate ?? readingAt.Date;

        try
        {
            var reading = new MeterStock(
                request.PileNo,
                request.ScaleNo,
                statDate,
                readingAt,
                request.StockBalance,
                request.RealtimeReduce,
                request.BatchNo,
                request.Source ?? "Interface",
                request.QualityFlag,
                DateTime.Now,
                request.DeltaQty);
            return (reading, null);
        }
        catch (Exception ex)
        {
            return (null, ex.Message);
        }
    }

    private async Task<MeterStock?> FindExistingAsync(
        MeterStock reading, CancellationToken cancellationToken)
    {
        var list = await _repository.GetByPileAndDateAsync(
            reading.PileNo, reading.StatDate, effectiveOnly: false, cancellationToken);
        return list.FirstOrDefault(x =>
            x.ScaleNo == reading.ScaleNo && x.ReadingAt == reading.ReadingAt);
    }

    private static MeterStockResultDto ToDto(MeterStock x) => new()
    {
        Id = x.Id,
        PileNo = x.PileNo,
        ScaleNo = x.ScaleNo,
        StatDate = x.StatDate,
        ReadingAt = x.ReadingAt,
        StockBalance = x.StockBalance,
        RealtimeReduce = x.RealtimeReduce,
        NetQty = x.NetQty,
        DeltaQty = x.DeltaQty,
        BatchNo = x.BatchNo,
        Source = x.Source,
        QualityFlag = x.QualityFlag,
        IsEffectiveForCompare = x.IsEffectiveForCompare,
        CreatedAt = x.CreatedAt
    };
}
