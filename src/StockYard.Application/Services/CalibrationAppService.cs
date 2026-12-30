using Microsoft.Extensions.Logging;
using StockYard.Application.Common;
using StockYard.Application.Interfaces;
using StockYard.Domain.Entities;
using StockYard.Domain.Enums;
using StockYard.Domain.ValueObjects;
using StockYard.Shared;

namespace StockYard.Application.Services;

/// <summary>
/// 标定应用服务。
/// </summary>
/// <remarks>
/// <para>核心职责：</para>
/// <list type="number">
///   <item>在<strong>同一事务</strong>内写入 calib_record（只增）与更新 stockpile.calib_ver（台账快照）。</item>
///   <item>返回<strong>服务端生成</strong>的版本号，客户端不得自行指定版本号。</item>
/// </list>
/// <para><strong>只增不改的保证</strong>：本服务不暴露任何更新标定流水的路径，
/// <see cref="ICalibrationRepository"/> 接口本身也没有 Update/Delete 方法；
/// 数据库侧由唯一索引 uk_ver(pile_no, version_no) 兜底防重。</para>
/// </remarks>
public class CalibrationAppService
{
    private readonly ICalibrationRepository _calibrationRepository;
    private readonly IStockpileRepository _stockpileRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<CalibrationAppService> _logger;
    private readonly WorkOrderPairingService _pairingService;
    private readonly CalibrationAnomalyService _anomalyService;

    /// <summary>创建标定应用服务。</summary>
    /// <param name="calibrationRepository">标定流水仓储。</param>
    /// <param name="stockpileRepository">料堆台账仓储。</param>
    /// <param name="unitOfWork">工作单元。</param>
    /// <param name="pairingService">指令-反馈配对服务（需求 S3.2）。</param>
    /// <param name="anomalyService">异常波动检测服务（需求 S1.4）。</param>
    /// <param name="logger">日志器。</param>
    public CalibrationAppService(
        ICalibrationRepository calibrationRepository,
        IStockpileRepository stockpileRepository,
        IUnitOfWork unitOfWork,
        WorkOrderPairingService pairingService,
        CalibrationAnomalyService anomalyService,
        ILogger<CalibrationAppService> logger)
    {
        _calibrationRepository = calibrationRepository;
        _stockpileRepository = stockpileRepository;
        _unitOfWork = unitOfWork;
        _pairingService = pairingService;
        _anomalyService = anomalyService;
        _logger = logger;
    }

    /// <summary>
    /// 执行一次标定落库。
    /// </summary>
    /// <param name="request">标定请求。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>标定响应，含服务端生成的版本号。</returns>
    public async Task<Result<CalibrationResponseDto>> CreateAsync(
        CalibrationRequestDto request,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.PileNo))
        {
            return Result<CalibrationResponseDto>.Fail(ApiErrorCodes.MissingRequiredField, "料堆编号不能为空。");
        }

        if (request.Volume < 0m || request.Tonnage < 0m)
        {
            return Result<CalibrationResponseDto>.Fail(ApiErrorCodes.ValidationFailed, "体积与吨位不能为负数。");
        }

        var now = DateTime.Now;

        // 服务端生成版本号：先用数据库当日最大序号校准内存计数器，避免重启后序号归零导致唯一键冲突。
        var maxSeq = await _calibrationRepository.GetMaxSequenceOfDayAsync(request.PileNo, now, cancellationToken);
        CalibrationVersion.EnsureAtLeast(request.PileNo, now, maxSeq);
        var versionNo = CalibrationVersion.Generate(request.PileNo, now);

        await _unitOfWork.BeginTransactionAsync(cancellationToken);
        try
        {
            // 1) 写入标定流水（只增，没有任何 UPDATE calib_record 的路径）。
            var record = new CalibrationRecord(
                request.PileNo,
                versionNo,
                request.Volume,
                request.Tonnage,
                request.BoundaryJson,
                request.OperatorId,
                request.ScanNo,
                request.RecheckFlag,
                now);

            var recordId = await _calibrationRepository.AddAsync(record, cancellationToken);

            // 2) 更新料堆台账快照。
            var pile = await _stockpileRepository.GetByPileNoAsync(request.PileNo, cancellationToken);
            if (pile == null)
            {
                pile = new Pile(request.PileNo, request.PileType ?? "UNKNOWN");
                pile.ApplyCalibration(request.Volume, request.Tonnage, versionNo, request.CloudPath, now);
                await _stockpileRepository.AddAsync(pile, cancellationToken);
            }
            else
            {
                pile.ApplyCalibration(request.Volume, request.Tonnage, versionNo, request.CloudPath, now);
                await _stockpileRepository.UpdateAsync(pile, cancellationToken);
            }

            await _unitOfWork.CommitAsync(cancellationToken);

            _logger.LogInformation(
                "标定落库成功：PileNo={PileNo}, VersionNo={VersionNo}, Volume={Volume}, Tonnage={Tonnage}",
                request.PileNo, versionNo, request.Volume, request.Tonnage);

            // 3) 指令-反馈配对（需求 S3.2）：标定落库后自动匹配该堆待执行的指令，
            //    用标定增量算出实际完成量并回填，同时算出偏差率/响应时间/超调幅度三项指标。
            //    配对失败不影响标定本身——台账数据已经落库，配对只是闭环增强。
            // v1.3.2：配对失败不得影响标定落库。台账已经提交，配对只是闭环增强；
            // 此前这里缺少异常隔离，work_order 缺列等问题会让"已成功的标定"返回 50001，
            // 现场误判为上报失败并重复提交，产生重复流水风险。
            var pairing = WorkOrderPairingService.PairingResult.NotPaired;
            try
            {
                pairing = await _pairingService.TryPairAsync(record, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex,
                    "指令-反馈配对失败（不影响标定落库）：PileNo={PileNo}, VersionNo={VersionNo}",
                    request.PileNo, versionNo);
            }

            // 4) S1.4 异常波动检测：同样不影响标定落库本身。
            //    检测服务内部失败时只记日志，绝不回滚已经成功的标定流水——
            //    现场作业优先，复核是事后动作。
            AnomalyLevel? anomalyLevel = null;
            try
            {
                var anomaly = await _anomalyService.DetectAsync(record, cancellationToken);
                anomalyLevel = anomaly?.Level;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "异常波动检测失败（不影响标定落库）：PileNo={PileNo}, VersionNo={VersionNo}",
                    request.PileNo, versionNo);
            }

            return Result<CalibrationResponseDto>.Ok(new CalibrationResponseDto
            {
                RecordId = recordId,
                VersionNo = versionNo,
                StockpileUpdated = true,
                CreatedAt = now,
                PairedOrderNo = pairing.OrderNo,
                PairedActualQty = pairing.ActualQty,
                DeviationRate = pairing.DeviationRate,
                ResponseMinutes = pairing.ResponseMinutes,
                SupershootRatio = pairing.SupershootRatio,
                DeviationCause = pairing.DeviationCause,
                AnomalyLevel = anomalyLevel
            });
        }
        catch (Exception ex)
        {
            await _unitOfWork.RollbackAsync(cancellationToken);
            _logger.LogError(ex, "标定落库失败：PileNo={PileNo}", request.PileNo);
            throw;
        }
    }

    /// <summary>
    /// 批量标定上报：一次提交多条，逐条入库，单条失败不影响整批。
    /// </summary>
    /// <param name="requests">标定请求列表，每条可用 ScanNo（扫描单号/批次号）标识来源。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <remarks>
    /// <para><strong>为什么复用 CreateAsync 而不是批量 INSERT</strong>：单条上报路径里包含
    /// 服务端版本号分配、料堆台账快照更新、指令-反馈配对、异常波动检测四个环节。
    /// 批量路径若直接批量 INSERT，会跳过这些环节，导致批量上报的标定数据
    /// "落了流水但台账没更新、没配对、没检测"，与单条上报口径不一致。
    /// 因此逐条走同一套逻辑——牺牲一点性能换取口径统一与可追溯。</para>
    /// <para><strong>幂等</strong>：提供了 ScanNo 的记录，若同堆同扫描单号已入库则跳过（Duplicated），
    /// 避免第三方重传同一批数据时产生重复流水。同一批内重复的 ScanNo 也做去重。</para>
    /// <para><strong>失败不中断</strong>：校验失败或入库异常的记录计入 Rejected 并写入 Errors，
    /// 后续记录照常处理；整体仍返回成功，调用方必须检查计数。</para>
    /// </remarks>
    public async Task<Result<CalibrationBatchResultDto>> CreateBatchAsync(
        IReadOnlyList<CalibrationRequestDto> requests,
        CancellationToken cancellationToken = default)
    {
        if (requests is null || requests.Count == 0)
        {
            return Result<CalibrationBatchResultDto>.Fail(
                ApiErrorCodes.MissingRequiredField, "批量上报列表不能为空。");
        }

        // 上限保护：避免一次提交过大拖垮数据库事务与内存。
        const int MaxBatchSize = 500;
        if (requests.Count > MaxBatchSize)
        {
            return Result<CalibrationBatchResultDto>.Fail(
                ApiErrorCodes.ValidationFailed, $"单次批量上报最多 {MaxBatchSize} 条，当前 {requests.Count} 条。");
        }

        var result = new CalibrationBatchResultDto { Submitted = requests.Count };
        // 同一批内的扫描单号去重：key = pileNo|scanNo。
        var batchSeen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        for (var i = 0; i < requests.Count; i++)
        {
            var request = requests[i];
            var index = i + 1;

            // 整条记录的查重、入库都纳入单条异常边界：
            // 任何一条失败（包括查重时数据库异常）都只影响自己，后续记录照常处理。
            try
            {
                // 1) 同批内重复扫描单号直接跳过
                var hasScanNo = !string.IsNullOrWhiteSpace(request.ScanNo);
                var dedupKey = hasScanNo
                    ? string.Concat(request.PileNo, "|", request.ScanNo)
                    : string.Empty;
                if (hasScanNo && !batchSeen.Add(dedupKey))
                {
                    result.Duplicated++;
                    AddError(result, index, request, "本批次内扫描单号重复，已跳过");
                    continue;
                }

                // 2) 库中已存在同堆同扫描单号 → 幂等跳过（第三方重传场景）
                if (hasScanNo &&
                    await _calibrationRepository.ExistsByScanNoAsync(
                        request.PileNo, request.ScanNo!, cancellationToken))
                {
                    result.Duplicated++;
                    AddError(result, index, request, "该扫描单号已入库，按幂等规则跳过");
                    continue;
                }

                // 3) 逐条走单条上报完整逻辑（版本号/台账/配对/异常检测）
                var created = await CreateAsync(request, cancellationToken);
                if (!created.Success || created.Data is null)
                {
                    result.Rejected++;
                    AddError(result, index, request, created.Message);
                    continue;
                }

                result.Accepted++;
                result.Items.Add(new CalibrationBatchItemDto
                {
                    Index = index,
                    PileNo = request.PileNo,
                    ScanNo = request.ScanNo,
                    VersionNo = created.Data.VersionNo,
                    RecordId = created.Data.RecordId,
                    CreatedAt = created.Data.CreatedAt,
                    PairedOrderNo = created.Data.PairedOrderNo,
                    AnomalyLevel = created.Data.AnomalyLevel
                });
            }
            catch (Exception ex)
            {
                // 单条异常不影响整批；CreateAsync 内部已回滚该条事务。
                result.Rejected++;
                AddError(result, index, request, ex.Message);
                _logger.LogWarning(ex,
                    "批量标定单条入库失败（已跳过）：Index={Index}, PileNo={PileNo}, ScanNo={ScanNo}",
                    index, request.PileNo, request.ScanNo);
            }
        }

        _logger.LogInformation(
            "标定批量上报完成：提交 {Submitted}，成功 {Accepted}，重复 {Duplicated}，失败 {Rejected}",
            result.Submitted, result.Accepted, result.Duplicated, result.Rejected);

        return Result<CalibrationBatchResultDto>.Ok(result);
    }

    /// <summary>追加失败明细（最多保留前 20 条）。</summary>
    private static void AddError(
        CalibrationBatchResultDto result,
        int index,
        CalibrationRequestDto request,
        string message)
    {
        if (result.Errors.Count >= 20)
        {
            return;
        }
        result.Errors.Add($"[{index}] {request.PileNo}/{request.ScanNo}: {message}");
    }

    /// <summary>
    /// 分页查询标定历史。
    /// </summary>
    /// <param name="pileNo">料堆编号，为空查询全部。</param>
    /// <param name="page">页码（从 1 开始）。</param>
    /// <param name="pageSize">每页条数。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    public async Task<Result<PagedResult<CalibrationHistoryDto>>> GetHistoryAsync(
        string? pileNo,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        page = page < 1 ? 1 : page;
        pageSize = pageSize < 1 || pageSize > 200 ? 20 : pageSize;

        var (items, total) = await _calibrationRepository.PagedAsync(pileNo, page, pageSize, cancellationToken);

        var list = items
            .Select(x => new CalibrationHistoryDto
            {
                Id = x.Id,
                PileNo = x.PileNo,
                VersionNo = x.VersionNo,
                Volume = x.Volume,
                Tonnage = x.Tonnage,
                OperatorId = x.OperatorId,
                ScanNo = x.ScanNo,
                RecheckFlag = x.RecheckFlag,
                CreatedAt = x.CreatedAt
            })
            .ToList();

        return Result<PagedResult<CalibrationHistoryDto>>.Ok(PagedResult<CalibrationHistoryDto>.Create(list, total, page, pageSize));
    }
}
