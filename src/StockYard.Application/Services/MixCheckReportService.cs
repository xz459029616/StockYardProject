using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using StockYard.Application.Common;
using StockYard.Application.Interfaces;
using StockYard.Application.Options;
using StockYard.Domain.Enums;
using StockYard.Domain.Rules;
using StockYard.Shared;

namespace StockYard.Application.Services;

/// <summary>
/// 防混料阈值校准报告服务（S2.1 余料分布报告 + S2.2 豁免次数统计）。
/// </summary>
/// <remarks>
/// <para>REQ-013：强制拦截阈值必须来自真实余料分布，先只提示 2 周收集样本；
/// 本报告把两周内的余料样本统计成 P50/P90/最大值/出现频次/传感器波动幅度，
/// 并给出建议阈值，供现场评审后更新 S2.2 的 MixCheck:ResidueThresholdKg。</para>
/// <para>本报告只做统计与建议，<strong>不改配置、不放行任何切换</strong>。</para>
/// </remarks>
public sealed class MixCheckReportService
{
    private readonly IMixCheckRepository _repository;
    private readonly MixCheckOptions _options;
    private readonly ILogger<MixCheckReportService> _logger;

    /// <summary>默认统计窗口：两周（S2.1 明确"先只提示 2 周"）。</summary>
    public const int DefaultWindowDays = 14;

    public MixCheckReportService(
        IMixCheckRepository repository,
        IOptions<MixCheckOptions> options,
        ILogger<MixCheckReportService> logger)
    {
        _repository = repository;
        _options = options.Value;
        _logger = logger;
    }

    /// <summary>生成防混料阈值校准报告。</summary>
    public async Task<Result<MixCheckReportDto>> GetReportAsync(
        int days = DefaultWindowDays, CancellationToken cancellationToken = default)
    {
        days = days < 1 ? DefaultWindowDays : Math.Min(days, 180);
        var to = DateTime.Now.AddDays(1);
        var from = to.AddDays(-days);
        var records = await _repository.GetByPeriodAsync(from, to, cancellationToken);

        var threshold = _options.ResidueThresholdKg;

        // ---------- S2.1 余料分布 ----------
        var residues = records
            .Where(x => x.Action is MixAction.Clear or MixAction.Switch or MixAction.Waive)
            .Select(x => x.ResidueQty)
            .ToList();
        var distribution = ResidueDistributionRule.Evaluate(residues, threshold);
        var suggested = ResidueDistributionRule.SuggestThreshold(distribution);

        var suggestion = distribution.SampleCount == 0
            ? "样本不足，暂不建议调整阈值；请确认防混料校验已在现场运行并产生余料记录。"
            : distribution.OverThresholdRate > 30m
                ? $"超阈样本占比 {distribution.OverThresholdRate}% 偏高，说明阈值 {threshold:0.###} kg 过严，操作员易形成习惯性豁免；建议参考 {suggested:0.###} kg 并现场评审。"
                : $"超阈样本占比 {distribution.OverThresholdRate}%，当前阈值 {threshold:0.###} kg 基本合理；建议阈值 {suggested:0.###} kg 供参考。";

        // ---------- S2.2 豁免次数统计 ----------
        var waives = records.Where(x => x.Action == MixAction.Waive).ToList();
        var byOperator = waives
            .GroupBy(x => x.WaivedBy ?? "未知", StringComparer.OrdinalIgnoreCase)
            .Select(g => new WaiveByOperatorDto { Operator = g.Key, Count = g.Count() })
            .OrderByDescending(x => x.Count)
            .ToList();

        var recent = waives
            .OrderByDescending(x => x.CreatedAt)
            .Take(20)
            .Select(x => new WaiveRecordDto
            {
                Id = x.Id,
                BatchNo = x.BatchNo,
                ResidueQty = x.ResidueQty,
                WaivedBy = x.WaivedBy ?? string.Empty,
                WaivedReason = x.WaivedReason ?? string.Empty,
                CreatedAt = x.CreatedAt
            })
            .ToList();

        _logger.LogInformation(
            "防混料阈值校准报告生成：窗口 {Days} 天，余料样本 {Samples}，豁免 {Waives} 次，建议阈值 {Suggested} kg",
            days, distribution.SampleCount, waives.Count, suggested);

        return Result<MixCheckReportDto>.Ok(new MixCheckReportDto
        {
            Distribution = new ResidueDistributionDto
            {
                SampleCount = distribution.SampleCount,
                P50 = distribution.P50,
                P90 = distribution.P90,
                Max = distribution.Max,
                Min = distribution.Min,
                Average = distribution.Average,
                Volatility = distribution.Volatility,
                CurrentThresholdKg = threshold,
                OverThresholdCount = distribution.OverThresholdCount,
                OverThresholdRate = distribution.OverThresholdRate,
                SuggestedThresholdKg = suggested,
                Suggestion = suggestion,
                From = from,
                To = to
            },
            Waives = new WaiveStatsDto
            {
                TotalWaives = waives.Count,
                DistinctBatches = waives.Select(x => x.BatchNo).Distinct(StringComparer.OrdinalIgnoreCase).Count(),
                DistinctOperators = byOperator.Count,
                ByOperator = byOperator,
                RecentRecords = recent,
                From = from,
                To = to
            },
            GeneratedAt = DateTime.Now
        });
    }
}
