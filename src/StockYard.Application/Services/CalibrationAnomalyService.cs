using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using StockYard.Application.Common;
using StockYard.Application.Interfaces;
using StockYard.Application.Options;
using StockYard.Domain.Entities;
using StockYard.Domain.Enums;
using StockYard.Domain.Rules;
using StockYard.Shared;

namespace StockYard.Application.Services;

/// <summary>
/// 标定异常波动拦截应用服务（任务 S1.4 / REQ-006）。
/// </summary>
/// <remarks>
/// <para>标定落库后立即检测新版本相对上一版本的体积波动，写入 <c>calib_anomaly</c> 流水；
/// 检测失败不影响标定本身——现场作业不能被数据问题阻断（任务表"上报失败不中断作业"）。</para>
/// <para>复核状态只更新检测记录，绝不回头修改 calib_record（标定流水只增不改）。</para>
/// </remarks>
public sealed class CalibrationAnomalyService
{
    private readonly ICalibrationAnomalyRepository _repository;
    private readonly ICalibrationRepository _calibrationRepository;
    private readonly CalibrationAnomalyOptions _options;
    private readonly ILogger<CalibrationAnomalyService> _logger;

    public CalibrationAnomalyService(
        ICalibrationAnomalyRepository repository,
        ICalibrationRepository calibrationRepository,
        IOptions<CalibrationAnomalyOptions> options,
        ILogger<CalibrationAnomalyService> logger)
    {
        _repository = repository;
        _calibrationRepository = calibrationRepository;
        _options = options.Value;
        _logger = logger;
    }

    /// <summary>
    /// 对刚落库的标定执行波动检测。重复检测同一版本会幂等跳过。
    /// </summary>
    /// <returns>检测结果；无上一版本时不落库，只作为基线。</returns>
    public async Task<CalibrationAnomalyDto?> DetectAsync(
        CalibrationRecord calibration, CancellationToken cancellationToken = default)
    {
        if (await _repository.ExistsByVersionAsync(calibration.PileNo, calibration.VersionNo, cancellationToken))
        {
            _logger.LogInformation("异常波动检测已存在，跳过：{PileNo}/{VersionNo}",
                calibration.PileNo, calibration.VersionNo);
            return null;
        }

        var previous = await _calibrationRepository.GetLatestBeforeAsync(
            calibration.PileNo, calibration.CreatedAt, cancellationToken);

        // 取最近 N-1 次的变化率，供趋势判定（CalibrationRecord 的 CreatedAt 为 UTC）。
        var windowStart = calibration.CreatedAt.AddDays(-30);
        var history = await _calibrationRepository.GetByPeriodAsync(
            windowStart, calibration.CreatedAt, calibration.PileNo, cancellationToken);
        var ordered = history.OrderByDescending(x => x.CreatedAt).ToList();
        var recentChanges = new List<decimal>();
        for (var i = 1; i < ordered.Count && recentChanges.Count < _options.TrendWindow - 1; i++)
        {
            var newer = ordered[i - 1];
            var older = ordered[i];
            if (older.Volume > 0m)
            {
                recentChanges.Add((newer.Volume - older.Volume) / older.Volume * 100m);
            }
        }

        var evaluation = CalibrationAnomalyRule.Evaluate(
            calibration.Volume,
            previous?.Volume,
            recentChanges,
            _options.WarningPercent,
            _options.BlockPercent,
            _options.TrendWindow,
            _options.TrendCumulativePercent);

        // 首次标定只作为基线，不落异常流水（没有"波动"可言）。
        if (previous is null)
        {
            _logger.LogInformation("标定 {PileNo}/{VersionNo} 为首次标定，作为基线，不生成异常检测记录。",
                calibration.PileNo, calibration.VersionNo);
            return null;
        }

        var record = new CalibrationAnomaly(
            calibration.PileNo,
            calibration.VersionNo,
            previous.VersionNo,
            calibration.Volume,
            previous.Volume,
            evaluation.ChangeRate,
            evaluation.Level,
            evaluation.TrendFlag,
            evaluation.Reason,
            DateTime.Now);

        await _repository.AddAsync(record, cancellationToken);
        _logger.LogInformation(
            "异常波动检测完成：{PileNo}/{VersionNo}，等级 {Level}，变化率 {Rate}%，趋势 {Trend}",
            calibration.PileNo, calibration.VersionNo, evaluation.Level,
            evaluation.ChangeRate, evaluation.TrendFlag);

        return ToDto(record);
    }

    /// <summary>分页查询异常检测记录。</summary>
    public async Task<Result<PagedResult<CalibrationAnomalyDto>>> GetPagedAsync(
        string? pileNo, AnomalyLevel? level, RecheckStatus? status,
        int page, int pageSize, CancellationToken cancellationToken = default)
    {
        page = page < 1 ? 1 : page;
        pageSize = pageSize < 1 || pageSize > 200 ? 20 : pageSize;
        var (items, total) = await _repository.PagedAsync(pileNo, level, status, page, pageSize, cancellationToken);
        var list = items.Select(ToDto).ToList();
        return Result<PagedResult<CalibrationAnomalyDto>>.Ok(
            PagedResult<CalibrationAnomalyDto>.Create(list, total, page, pageSize));
    }

    /// <summary>汇总看板：待复核数、拦截数、趋势数，以及当前阈值快照。</summary>
    public async Task<Result<AnomalySummaryDto>> GetSummaryAsync(CancellationToken cancellationToken = default)
    {
        var all = new List<CalibrationAnomaly>();
        foreach (var level in new[] { AnomalyLevel.Normal, AnomalyLevel.Warning, AnomalyLevel.Block })
        {
            var (items, _) = await _repository.PagedAsync(null, level, null, 1, 500, cancellationToken);
            all.AddRange(items);
        }

        var dto = new AnomalySummaryDto
        {
            Total = all.Count,
            WarningCount = all.Count(x => x.Level == AnomalyLevel.Warning),
            BlockCount = all.Count(x => x.Level == AnomalyLevel.Block),
            PendingRecheckCount = all.Count(x => x.RecheckStatus == RecheckStatus.Pending),
            TrendCount = all.Count(x => x.TrendFlag),
            WarningPercent = _options.WarningPercent,
            BlockPercent = _options.BlockPercent,
            TrendWindow = _options.TrendWindow,
            TrendCumulativePercent = _options.TrendCumulativePercent
        };
        return Result<AnomalySummaryDto>.Ok(dto);
    }

    /// <summary>复核或豁免。复核后不允许重复处理（领域实体保证）。</summary>
    public async Task<Result<CalibrationAnomalyDto>> RecheckAsync(
        AnomalyRecheckRequestDto request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Reviewer))
        {
            return Result<CalibrationAnomalyDto>.Fail(ApiErrorCodes.MissingRequiredField, "复核人不能为空。");
        }
        if (request.Waive && string.IsNullOrWhiteSpace(request.Note))
        {
            return Result<CalibrationAnomalyDto>.Fail(ApiErrorCodes.ValidationFailed, "豁免必须填写原因。");
        }

        var record = await _repository.GetByIdAsync(request.Id, cancellationToken);
        if (record is null)
        {
            return Result<CalibrationAnomalyDto>.Fail(ApiErrorCodes.NotFound, "异常记录不存在。");
        }

        try
        {
            if (request.Waive)
            {
                record.MarkWaived(request.Reviewer, request.Note, DateTime.Now);
            }
            else
            {
                record.MarkRechecked(request.Reviewer, request.Note, DateTime.Now);
            }
            await _repository.UpdateAsync(record, cancellationToken);
            return Result<CalibrationAnomalyDto>.Ok(ToDto(record));
        }
        catch (InvalidOperationException ex)
        {
            return Result<CalibrationAnomalyDto>.Fail(ApiErrorCodes.InvalidStateTransition, ex.Message);
        }
    }

    private static CalibrationAnomalyDto ToDto(CalibrationAnomaly x) => new()
    {
        Id = x.Id,
        PileNo = x.PileNo,
        VersionNo = x.VersionNo,
        PrevVersionNo = x.PrevVersionNo,
        CurrentVolume = x.CurrentVolume,
        PrevVolume = x.PrevVolume,
        ChangeRate = x.ChangeRate,
        Level = x.Level,
        TrendFlag = x.TrendFlag,
        RecheckStatus = x.RecheckStatus,
        RecheckBy = x.RecheckBy,
        RecheckAt = x.RecheckAt,
        RecheckNote = x.RecheckNote,
        Reason = x.Reason,
        CreatedAt = x.CreatedAt
    };
}
