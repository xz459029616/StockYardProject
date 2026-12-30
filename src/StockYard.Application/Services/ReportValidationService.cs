using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using StockYard.Application.Common;
using StockYard.Application.Interfaces;
using StockYard.Application.Options;
using StockYard.Shared;

namespace StockYard.Application.Services;

/// <summary>
/// 日报硬规则校验（计划表 S4.3 / REQ-035）。
/// </summary>
/// <remarks>
/// <para>Sheet5 的负向清单写得很直白：报表校验是确定性问题，规则引擎准确率 100%，
/// 不要用大模型做最终判定。因此本服务只做三类确定性规则，不引入任何推断。</para>
/// <para><strong>不误判优先</strong>：未配对的作业（实际量为 0）只给「提示」，不计入失败；
/// 历史样本不足 3 天时不判异常值。宁可少报，也不能让一线失去对校验的信任。</para>
/// <para>每条待处理项都带 PileNo / CalibVer / RelatedOrderNos，可追溯到具体报表行。</para>
/// </remarks>
public class ReportValidationService
{
    private readonly ReportAppService _reportService;
    private readonly ICalibrationRepository _calibrationRepository;
    private readonly ReportValidationOptions _options;
    private readonly ILogger<ReportValidationService> _logger;

    /// <summary>创建日报校验服务。</summary>
    public ReportValidationService(
        ReportAppService reportService,
        ICalibrationRepository calibrationRepository,
        IOptions<ReportValidationOptions> options,
        ILogger<ReportValidationService> logger)
    {
        _reportService = reportService;
        _calibrationRepository = calibrationRepository;
        _options = options.Value;
        _logger = logger;
    }

    /// <summary>
    /// 校验指定日期的日报。
    /// </summary>
    /// <param name="date">报表日期；为空取当天。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    public async Task<Result<ReportValidationDto>> ValidateAsync(
        DateTime? date = null,
        CancellationToken cancellationToken = default)
    {
        var reportResult = await _reportService.GenerateDailyAsync(date, cancellationToken);
        if (!reportResult.Success || reportResult.Data is null)
        {
            return Result<ReportValidationDto>.Fail(reportResult.Code, reportResult.Message);
        }

        var report = reportResult.Data;
        var dto = new ReportValidationDto
        {
            StatDate = report.StatDate,
            GeneratedAt = DateTime.Now,
            TotalRules = 3,
            Config = new ReportValidationConfigDto
            {
                ConservationTolerancePercent = _options.ConservationTolerancePercent,
                MaxTonnage = _options.MaxTonnage,
                MaxVolume = _options.MaxVolume,
                MaxDiffRatePercent = _options.MaxDiffRatePercent,
                AnomalyDeviationPercent = _options.AnomalyDeviationPercent,
                HistoryWindowDays = _options.HistoryWindowDays
            }
        };

        var hitRules = new HashSet<string>(StringComparer.Ordinal);
        var issues = new List<ReportValidationIssueDto>();

        // ---------- 规则 1：守恒校验（计划量 vs 实际量） ----------
        foreach (var row in report.Rows)
        {
            if (row.PlanQty <= 0m)
            {
                continue;
            }

            if (row.ActualQty <= 0m)
            {
                // 作业尚未通过标定配对，不判违规，只提示数据未闭环。
                issues.Add(Issue(row, "conservation", "守恒校验", 1,
                    "当日有作业计划但尚无实际量（未配对），本行未参与守恒判定。",
                    null, null));
                continue;
            }

            var deviationPercent = Math.Abs(row.PlanQty - row.ActualQty) / row.PlanQty * 100m;
            if (deviationPercent > _options.ConservationTolerancePercent)
            {
                hitRules.Add("conservation");
                issues.Add(Issue(row, "conservation", "守恒校验", 3,
                    $"计划量 {row.PlanQty:0.###} t 与实际量 {row.ActualQty:0.###} t 偏差 {deviationPercent:0.##}%，超过容差。",
                    Math.Round(deviationPercent, 4), _options.ConservationTolerancePercent));
            }
        }

        // ---------- 规则 2：上下限校验 ----------
        foreach (var row in report.Rows)
        {
            if (row.Tonnage <= 0m || row.Tonnage > _options.MaxTonnage)
            {
                hitRules.Add("bounds");
                issues.Add(Issue(row, "bounds", "上下限校验", 3,
                    $"吨位 {row.Tonnage:0.###} t 不在 (0, {_options.MaxTonnage:0.###}] 区间内。",
                    row.Tonnage, _options.MaxTonnage));
            }

            if (row.Volume <= 0m || row.Volume > _options.MaxVolume)
            {
                hitRules.Add("bounds");
                issues.Add(Issue(row, "bounds", "上下限校验", 3,
                    $"体积 {row.Volume:0.###} m³ 不在 (0, {_options.MaxVolume:0.###}] 区间内。",
                    row.Volume, _options.MaxVolume));
            }

            if (row.DiffRate.HasValue && Math.Abs(row.DiffRate.Value) > _options.MaxDiffRatePercent)
            {
                hitRules.Add("bounds");
                issues.Add(Issue(row, "bounds", "上下限校验", 3,
                    $"双库偏差率 {row.DiffRate.Value:0.##}% 超过上限。",
                    Math.Abs(row.DiffRate.Value), _options.MaxDiffRatePercent));
            }
        }

        // ---------- 规则 3：异常值校验（偏离历史均值） ----------
        var historyDays = _options.HistoryWindowDays < 1 ? 7 : _options.HistoryWindowDays;
        var dayStartUtc = report.StatDate.Date;
        var historyFromUtc = dayStartUtc.AddDays(-historyDays);
        var history = await _calibrationRepository.GetByPeriodAsync(
            historyFromUtc, dayStartUtc, null, cancellationToken);

        // 按「堆 + 日」取当日最新标定，再求均值，避免同一天多次标定把均值拉偏。
        var dailyTonnage = history
            .GroupBy(x => new { x.PileNo, Day = x.CreatedAt.Date })
            .Select(g => new
            {
                g.Key.PileNo,
                g.Key.Day,
                Tonnage = g.OrderByDescending(x => x.CreatedAt).ThenByDescending(x => x.Id).First().Tonnage
            })
            .ToList();

        foreach (var row in report.Rows)
        {
            var samples = dailyTonnage
                .Where(x => string.Equals(x.PileNo, row.PileNo, StringComparison.OrdinalIgnoreCase))
                .Select(x => x.Tonnage)
                .ToList();

            if (samples.Count < 3)
            {
                // 样本不足不做判定：确定性规则在噪声上给结论同样是不可接受的误判。
                continue;
            }

            var avg = samples.Average();
            if (avg <= 0m)
            {
                continue;
            }

            var deviationPercent = Math.Abs(row.Tonnage - avg) / avg * 100m;
            if (deviationPercent <= _options.AnomalyDeviationPercent)
            {
                continue;
            }

            hitRules.Add("anomaly");
            issues.Add(Issue(row, "anomaly", "异常值校验", 2,
                $"当日吨位 {row.Tonnage:0.###} t 偏离近 {historyDays} 天均值 {avg:0.###} t 达 {deviationPercent:0.##}%。",
                Math.Round(deviationPercent, 4), _options.AnomalyDeviationPercent));
        }

        // ---------- 汇总 ----------
        dto.Issues = issues
            .OrderByDescending(x => x.Level)
            .ThenBy(x => x.PileNo, StringComparer.Ordinal)
            .ToList();
        dto.TotalIssues = dto.Issues.Count;
        dto.FailedRules = hitRules.Count;
        dto.PassedRules = dto.TotalRules - dto.FailedRules;
        dto.Passed = !dto.Issues.Any(x => x.Level >= 2);

        _logger.LogInformation(
            "日报硬规则校验完成：日期 {Date:yyyy-MM-dd}，规则 {Total} 类通过 {Passed} 类，待处理 {Issues} 条。",
            report.StatDate, dto.TotalRules, dto.PassedRules, dto.TotalIssues);

        return Result<ReportValidationDto>.Ok(dto);
    }

    /// <summary>构造一条可追溯到报表行的待处理项。</summary>
    private static ReportValidationIssueDto Issue(
        DailyReportRowDto row,
        string ruleType,
        string ruleText,
        int level,
        string message,
        decimal? actual,
        decimal? threshold)
    {
        return new ReportValidationIssueDto
        {
            RuleType = ruleType,
            RuleText = ruleText,
            Level = level,
            PileNo = row.PileNo,
            CalibVer = row.CalibVer,
            RelatedOrderNos = row.RelatedOrderNos,
            Message = message,
            ActualValue = actual,
            Threshold = threshold
        };
    }
}
