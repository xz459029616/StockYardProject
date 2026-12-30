using Microsoft.Extensions.Logging;
using StockYard.Application.Common;
using StockYard.Application.Interfaces;
using StockYard.Domain.Entities;
using StockYard.Domain.Enums;
using StockYard.Domain.Rules;
using StockYard.Shared;

namespace StockYard.Application.Services;

/// <summary>
/// 设备健康度服务（M2）。
/// </summary>
/// <remarks>
/// <para><strong>数据来源</strong>：inventory_compare（双库偏差）+ calib_anomaly（标定异常）
/// + meter_stock（计量秤质量标记）+ stockpile（料堆台账），全部只读。</para>
/// <para><strong>边界</strong>：本服务只产出评分与线索，绝不修改任何台账，也不自动调整作业参数。
/// 评分低表示"建议优先核查"，最终判定由人工结合现场情况作出。</para>
/// </remarks>
public sealed class DeviceHealthService
{
    private readonly ICompareRepository _compares;
    private readonly ICalibrationAnomalyRepository _anomalies;
    private readonly IMeterStockRepository _meters;
    private readonly IStockpileRepository _stockpiles;
    private readonly ILogger<DeviceHealthService> _logger;

    public DeviceHealthService(
        ICompareRepository compares,
        ICalibrationAnomalyRepository anomalies,
        IMeterStockRepository meters,
        IStockpileRepository stockpiles,
        ILogger<DeviceHealthService> logger)
    {
        _compares = compares;
        _anomalies = anomalies;
        _meters = meters;
        _stockpiles = stockpiles;
        _logger = logger;
    }

    /// <summary>
    /// 计算窗口内各堆的设备健康度。
    /// </summary>
    /// <param name="windowDays">统计窗口天数（1~90）。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    public async Task<Result<DeviceHealthDto>> AnalyzeAsync(
        int windowDays = 30,
        CancellationToken cancellationToken = default)
    {
        windowDays = windowDays < 1 ? 1 : (windowDays > 90 ? 90 : windowDays);

        var now = DateTime.Now;
        var from = now.AddDays(-windowDays);
        var piles = await _stockpiles.ListAsync(cancellationToken);
        var compares = await _compares.GetByStatPeriodAsync(from, now.AddDays(1), cancellationToken);
        var anomalies = await _anomalies.PagedAsync(null, null, null, 1, 1000, cancellationToken);
        var meters = await _meters.GetByPeriodAsync(from, now, cancellationToken);

        var anomalyItems = anomalies.Items
            .Where(x => x.CreatedAt >= from)
            .ToList();
        var abnormalMeters = meters
            .Where(x => x.QualityFlag == MeterQualityFlag.Abnormal)
            .ToList();

        var items = new List<DeviceHealthItemDto>(piles.Count);
        DateTime? latestDataAt = null;

        foreach (var pile in piles)
        {
            var pileCompares = compares
                .Where(x => string.Equals(x.PileNo, pile.PileNo, StringComparison.OrdinalIgnoreCase))
                .ToList();
            var pileAnomalies = anomalyItems
                .Where(x => string.Equals(x.PileNo, pile.PileNo, StringComparison.OrdinalIgnoreCase))
                .ToList();
            var pileAbnormal = abnormalMeters
                .Where(x => string.Equals(x.PileNo, pile.PileNo, StringComparison.OrdinalIgnoreCase))
                .ToList();

            var severe = pileCompares.Count(x => x.Level == CompareLevel.Severe);
            var warning = pileCompares.Count(x => x.Level == CompareLevel.Warning);
            var consecutive = DeviceHealthRule.LongestConsecutiveBiasDays(pileCompares);
            var pendingAnomaly = pileAnomalies.Count(x => x.RecheckStatus == RecheckStatus.Pending);
            var effectiveAnomaly = pileAnomalies.Count(x => x.Level is AnomalyLevel.Warning or AnomalyLevel.Block);
            var abnormalCount = pileAbnormal.Count;

            var (score, level, deductions) = DeviceHealthRule.Evaluate(
                severe, warning, consecutive, pendingAnomaly, effectiveAnomaly, abnormalCount);

            var dataTimes = new List<DateTime>();
            dataTimes.AddRange(pileCompares.Select(x => x.StatDate));
            dataTimes.AddRange(pileAnomalies.Select(x => x.CreatedAt));
            dataTimes.AddRange(pileAbnormal.Select(x => x.ReadingAt));
            var pileLatest = dataTimes.Count > 0 ? dataTimes.Max() : (DateTime?)null;
            if (pileLatest.HasValue && (latestDataAt is null || pileLatest > latestDataAt))
            {
                latestDataAt = pileLatest;
            }

            items.Add(new DeviceHealthItemDto
            {
                PileNo = pile.PileNo,
                PileType = pile.PileType,
                Score = score,
                Level = level,
                CompareCount = pileCompares.Count,
                DeviatedCount = severe + warning,
                SevereCount = severe,
                ConsecutiveDays = consecutive,
                MaxAbsDiffRate = pileCompares.Count > 0
                    ? Math.Round(pileCompares.Max(x => Math.Abs(x.DiffRate)), 4)
                    : 0m,
                PendingAnomalyCount = pendingAnomaly,
                AnomalyCount = effectiveAnomaly,
                AbnormalMeterCount = abnormalCount,
                Deductions = deductions,
                DataAt = pileLatest
            });
        }

        var dto = new DeviceHealthDto
        {
            GeneratedAt = now,
            RuleVersion = DeviceHealthRule.RuleVersion,
            WindowDays = windowDays,
            Items = items
                .OrderBy(x => x.Score)
                .ThenBy(x => x.PileNo, StringComparer.Ordinal)
                .ToList()
        };

        _logger.LogInformation(
            "设备健康度计算完成：窗口 {Window} 天，料堆 {Piles} 个，最近数据时间 {DataAt}。",
            windowDays, dto.Items.Count, latestDataAt);

        return Result<DeviceHealthDto>.Ok(dto);
    }
}
