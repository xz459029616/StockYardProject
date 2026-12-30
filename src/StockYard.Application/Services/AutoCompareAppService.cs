using Microsoft.Extensions.Logging;
using StockYard.Application.Common;
using StockYard.Application.Interfaces;
using StockYard.Domain.Entities;
using StockYard.Shared;

namespace StockYard.Application.Services;

/// <summary>
/// 双库对比"自动取数"服务（S1.5 + S1.31 + S1.3 的汇合点）。
/// </summary>
/// <remarks>
/// <para><strong>把两路数据真正接起来</strong>：此前每日对比是"只巡检不写库"，两侧数据靠人工补算
/// （POST /api/compare/run）。本服务接通后：</para>
/// <list type="number">
///   <item>第一路 scan_qty = stockpile.tonnage（3D 扫描仪标定的当前库存，来自 S1.3 → calib_record）。</item>
///   <item>第二路 meter_qty = meter_stock 在统计时点前最近一条有效净库存（计量秤，来自 S1.31）。</item>
///   <item>两路按 pile_no + stat_date 对齐（P3/R12），交给 <see cref="CompareAppService"/> 完成分级、趋势与落库。</item>
/// </list>
/// <para><strong>不造假数据</strong>：某堆当天无有效计量读数、或台账中不存在该堆时，跳过并在结果中列出，
/// 不调用对比接口、不生成虚构的对比记录。</para>
/// <para><strong>时点对齐</strong>：通过 <c>cutoffAt</c> 限制只取截止时点前的计量数据，两侧统一时点，
/// 避免"统计时点不对齐导致偏差率失真"（R12）。</para>
/// </remarks>
public class AutoCompareAppService
{
    private readonly IStockpileRepository _stockpileRepository;
    private readonly MeterStockAppService _meterStockService;
    private readonly CompareAppService _compareService;
    private readonly ICompareRepository _compareRepository;
    private readonly ILogger<AutoCompareAppService> _logger;

    public AutoCompareAppService(
        IStockpileRepository stockpileRepository,
        MeterStockAppService meterStockService,
        CompareAppService compareService,
        ICompareRepository compareRepository,
        ILogger<AutoCompareAppService> logger)
    {
        _stockpileRepository = stockpileRepository;
        _meterStockService = meterStockService;
        _compareService = compareService;
        _compareRepository = compareRepository;
        _logger = logger;
    }

    /// <summary>
    /// 对指定统计日执行自动双库对比。
    /// </summary>
    /// <param name="statDate">统计日期（本地日期）。</param>
    /// <param name="cutoffAt">计量数据截止时点（含）；为 null 时取统计日 23:59:59.999。</param>
    /// <param name="pileNo">仅对比指定堆；为 null 时对比台账全部堆。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    public async Task<Result<AutoCompareResultDto>> RunAsync(
        DateTime statDate,
        DateTime? cutoffAt = null,
        string? pileNo = null,
        CancellationToken cancellationToken = default)
    {
        var date = statDate.Date;
        var cutoff = cutoffAt ?? date.AddDays(1).AddMilliseconds(-1);

        var piles = string.IsNullOrWhiteSpace(pileNo)
            ? await _stockpileRepository.ListAsync(cancellationToken)
            : (await _stockpileRepository.GetByPileNoAsync(pileNo!, cancellationToken)) is { } one
                ? new List<Pile> { one }
                : new List<Pile>();

        var result = new AutoCompareResultDto
        {
            StatDate = date,
            CutoffAt = cutoff,
            TotalPiles = piles.Count
        };

        // 当日已对比过的堆：自动重跑时跳过，避免重复记录（幂等）。
        var existing = await _compareRepository.GetByStatPeriodAsync(date, date.AddDays(1), cancellationToken);
        var comparedPiles = existing.Select(x => x.PileNo).ToHashSet(StringComparer.OrdinalIgnoreCase);

        foreach (var pile in piles)
        {
            if (comparedPiles.Contains(pile.PileNo))
            {
                result.SkippedAlreadyCompared.Add(pile.PileNo);
                continue;
            }

            // 第二路：计量秤有效净库存（M1：多秤聚合 / 增量积分）。
            var meterAggregate = await _meterStockService.GetEffectiveNetQtyAsync(
                pile.PileNo, date, cutoff, cancellationToken);
            if (meterAggregate is null)
            {
                result.SkippedNoMeterData.Add(pile.PileNo);
                _logger.LogInformation(
                    "自动对比跳过：堆 {PileNo} 在 {StatDate:yyyy-MM-dd} 截止 {Cutoff:HH:mm} 前无有效计量读数。",
                    pile.PileNo, date, cutoff);
                continue;
            }

            // 第一路：3D 扫描库存（台账当前吨位）。台账吨位为 0 视为空堆/未标定，跳过。
            var scanQty = pile.Tonnage;
            if (scanQty <= 0m)
            {
                result.SkippedNoScanData.Add(pile.PileNo);
                continue;
            }

            var compareResult = await _compareService.CompareAsync(
                new CompareRequestDto
                {
                    PileNo = pile.PileNo,
                    StatDate = date,
                    ScanQty = scanQty,
                    MeterQty = meterAggregate.MeterQty
                },
                cancellationToken);

            if (compareResult.Success)
            {
                result.Compared.Add(new AutoCompareItemDto
                {
                    PileNo = pile.PileNo,
                    ScanQty = scanQty,
                    MeterQty = meterAggregate.MeterQty,
                    MeterReadingId = meterAggregate.ReadingIds.FirstOrDefault(),
                    MeterReadingAt = meterAggregate.ReadingAt,
                    MeterScaleCount = meterAggregate.ScaleCount,
                    MeterUsedDelta = meterAggregate.UsedDelta,
                    DiffRate = compareResult.Data?.DiffRate ?? 0m,
                    Level = compareResult.Data?.Level ?? Domain.Enums.CompareLevel.Normal,
                    CompareId = compareResult.Data?.Id ?? 0L
                });
            }
            else
            {
                result.Failed.Add($"{pile.PileNo}: code={compareResult.Code} {compareResult.Message}");
                _logger.LogWarning(
                    "自动对比失败：堆 {PileNo}，扫描 {Scan}，计量 {Meter}，原因 {Code} {Message}",
                    pile.PileNo, scanQty, meterAggregate.MeterQty, compareResult.Code, compareResult.Message);
            }
        }

        _logger.LogInformation(
            "自动双库对比完成：日期 {StatDate:yyyy-MM-dd}，总堆 {Total}，成功 {Compared}，"
            + "无计量数据 {NoMeter}，无扫描数据 {NoScan}，已对比跳过 {Already}，失败 {Failed}。",
            date, result.TotalPiles, result.Compared.Count, result.SkippedNoMeterData.Count,
            result.SkippedNoScanData.Count, result.SkippedAlreadyCompared.Count, result.Failed.Count);

        return Result<AutoCompareResultDto>.Ok(result);
    }
}
