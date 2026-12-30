using Microsoft.Extensions.Logging;
using StockYard.Application.Common;
using StockYard.Application.Interfaces;
using StockYard.Domain.Enums;
using StockYard.Domain.Rules;
using StockYard.Shared;

namespace StockYard.Application.Services;

/// <summary>
/// 智能建议中心（统一入口）。
/// </summary>
/// <remarks>
/// <para><strong>为什么需要一个中心</strong>：设备健康、物料预测、偏差归因原本散落在各页面，
/// 调度员要开四五个页面才能拼出"现在该干什么"。本服务把关键线索汇总成一条有序清单，
/// 按风险高低排序，每条都带依据与数据时间，做到"打开一页就知道优先处理什么"。</para>
/// <para><strong>确定性与推测分级</strong>：偏差、异常、质量标记是确定性事实（置信度 1）；
/// 需求预测是外推（置信度按样本量折算）。两者在界面上用置信度区分，
/// 不让推测冒充结论——这是"低误判"的设计核心。</para>
/// <para><strong>纯只读</strong>：不写任何库、不下发任何指令。所有处置由人工在各业务页完成。</para>
/// </remarks>
public sealed class SmartAdviceService
{
    private readonly DeviceHealthService _deviceHealth;
    private readonly MaterialForecastService _forecast;
    private readonly IMeterStockRepository _meters;
    private readonly ILogger<SmartAdviceService> _logger;

    /// <summary>建议中心聚合规则版本。</summary>
    public const string RuleVersion = "smart-advice-v1";

    /// <summary>代码版本，部署时与 VERSION.json 保持一致。</summary>
    private const string CodeVersion = "v1.2.0";

    public SmartAdviceService(
        DeviceHealthService deviceHealth,
        MaterialForecastService forecast,
        IMeterStockRepository meters,
        ILogger<SmartAdviceService> logger)
    {
        _deviceHealth = deviceHealth;
        _forecast = forecast;
        _meters = meters;
        _logger = logger;
    }

    /// <summary>
    /// 生成统一建议中心。
    /// </summary>
    /// <param name="deviceWindowDays">设备健康统计窗口天数。</param>
    /// <param name="shiftCount">需求预测班次数。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    public async Task<Result<SmartAdviceCenterDto>> GetAsync(
        int deviceWindowDays = 30,
        int shiftCount = 2,
        CancellationToken cancellationToken = default)
    {
        var healthResult = await _deviceHealth.AnalyzeAsync(deviceWindowDays, cancellationToken);
        var forecastResult = await _forecast.ForecastAsync(shiftCount, cancellationToken);

        var advices = new List<SmartAdviceDto>();

        // ---------- M2：设备健康 ----------
        if (healthResult.Success && healthResult.Data is not null)
        {
            foreach (var item in healthResult.Data.Items)
            {
                if (item.Level == "healthy")
                {
                    continue;
                }

                var isCritical = item.Level == "critical";
                var detail = $"健康分 {item.Score}/100，窗口 {item.CompareCount} 次对比中偏差 {item.DeviatedCount} 次"
                             + (item.ConsecutiveDays >= DeviceHealthRule.PersistentBiasDays
                                 ? $"，最长连续同向 {item.ConsecutiveDays} 天"
                                 : string.Empty)
                             + (item.PendingAnomalyCount > 0
                                 ? $"，标定异常待复核 {item.PendingAnomalyCount} 条"
                                 : string.Empty)
                             + (item.AbnormalMeterCount > 0
                                 ? $"，计量秤异常数据 {item.AbnormalMeterCount} 条"
                                 : string.Empty)
                             + "。";

                var evidence = new List<string>(item.Deductions)
                {
                    $"最大绝对偏差率 {item.MaxAbsDiffRate:0.####}%",
                    $"评分规则 {DeviceHealthRule.RuleVersion}"
                };
                if (item.DataAt.HasValue)
                {
                    evidence.Add($"最新数据时间 {item.DataAt.Value:yyyy-MM-dd HH:mm}");
                }

                advices.Add(new SmartAdviceDto
                {
                    Id = $"M2-{item.PileNo}-device",
                    Category = "device",
                    CategoryText = "设备健康",
                    Level = isCritical ? AdviceLevel.Critical : AdviceLevel.Warning,
                    Priority = isCritical ? 20 : 40,
                    Title = $"{item.PileNo} 设备健康分偏低（{item.Score}）",
                    Detail = detail,
                    Suggestion = item.AbnormalMeterCount > 0
                        ? "优先核查计量秤批次与断电补偿记录，确认数据质量后再看偏差；不要直接调整作业参数。"
                        : (item.ConsecutiveDays >= DeviceHealthRule.PersistentBiasDays
                            ? "连续同向偏移多为设备漂移，建议先安排计量秤与扫描仪校验，暂不调整作业参数。"
                            : "到标定工作台核对最近标定记录，确认无异常后再决定是否需要复核。"),
                    Evidence = evidence,
                    DataAt = item.DataAt,
                    Confidence = 1m,
                    RuleVersion = DeviceHealthRule.RuleVersion,
                    PileNo = item.PileNo,
                    Route = "/anomaly"
                });
            }
        }

        // ---------- M3：物料需求预测 ----------
        if (forecastResult.Success && forecastResult.Data is not null)
        {
            foreach (var item in forecastResult.Data.Items)
            {
                if (item.Level == "normal")
                {
                    continue;
                }

                var isCritical = item.Level == "critical";
                var detail = $"当前 {item.CurrentTonnage:0.###} t，日均消耗 {item.DailyConsumption:0.###} t/d，"
                             + $"预测未来 {forecastResult.Data.ShiftCount} 班消耗 {item.ForecastConsumption:0.###} t，"
                             + $"期末预计 {item.ProjectedTonnage:0.###} t"
                             + (item.AvailableDays.HasValue
                                 ? $"，可支撑 {item.AvailableDays:0.#} 天。"
                                 : "，缺少消耗样本。");

                var evidence = new List<string>(item.Evidence)
                {
                    $"预测规则 {DemandForecastRule.RuleVersion}"
                };
                if (item.DataAt.HasValue)
                {
                    evidence.Add($"最新数据时间 {item.DataAt.Value:yyyy-MM-dd HH:mm}");
                }

                advices.Add(new SmartAdviceDto
                {
                    Id = $"M3-{item.PileNo}-refill",
                    Category = "material",
                    CategoryText = "补料建议",
                    Level = isCritical ? AdviceLevel.Critical : AdviceLevel.Warning,
                    Priority = isCritical ? 10 : 30,
                    Title = isCritical
                        ? $"{item.PileNo} 本班存在缺料风险"
                        : $"{item.PileNo} 库存接近预警线",
                    Detail = detail,
                    Suggestion = item.SuggestedRefillQty > 0m
                        ? $"建议在下一班前补料约 {item.SuggestedRefillQty:0.###} t；请先核对作业计划是否变更，再确认补料量。"
                        : "暂无补料量建议，但请留意消耗速度；确认计划来料是否能按时到位。",
                    Evidence = evidence,
                    DataAt = item.DataAt,
                    // 预测类建议置信度按样本量折算，不与确定性规则混为一谈
                    Confidence = item.Confidence,
                    RuleVersion = DemandForecastRule.RuleVersion,
                    PileNo = item.PileNo,
                    Route = "/dashboard"
                });
            }
        }

        // ---------- 计量秤异常数据质量（确定性事实） ----------
        var now = DateTime.Now;
        var recentAbnormal = (await _meters.GetByPeriodAsync(now.AddDays(-1), now, cancellationToken))
            .Where(x => x.QualityFlag == MeterQualityFlag.Abnormal)
            .GroupBy(x => x.PileNo, StringComparer.OrdinalIgnoreCase)
            .Select(g => new { PileNo = g.Key, Count = g.Count(), At = g.Max(x => x.ReadingAt) })
            .ToList();

        foreach (var group in recentAbnormal)
        {
            advices.Add(new SmartAdviceDto
            {
                Id = $"M2-{group.PileNo}-quality",
                Category = "device",
                CategoryText = "数据质量",
                Level = AdviceLevel.Warning,
                Priority = 15,
                Title = $"{group.PileNo} 计量秤存在异常数据",
                Detail = $"近 24 小时有 {group.Count} 条计量秤读数被标记为异常（断电/换批未记录/累积量错乱），已剔除出双库对比。",
                Suggestion = "先核实异常批次原因并完成断电补偿确认；数据质量恢复前不要据此调整库存或作业参数。",
                Evidence = new List<string>
                {
                    $"异常读数 {group.Count} 条",
                    $"最新读数时间 {group.At:yyyy-MM-dd HH:mm}",
                    "判定依据：meter_stock.quality_flag = 1（MeterQualityFlag.Abnormal）"
                },
                DataAt = group.At,
                Confidence = 1m,
                RuleVersion = DeviceHealthRule.RuleVersion,
                PileNo = group.PileNo,
                Route = "/compare"
            });
        }

        // ---------- 统一排序：级别 → 优先级 → 堆号 ----------
        var levelWeight = new Dictionary<AdviceLevel, int>
        {
            [AdviceLevel.Critical] = 0,
            [AdviceLevel.Warning] = 1,
            [AdviceLevel.Info] = 2
        };
        var ordered = advices
            .OrderBy(x => levelWeight[x.Level])
            .ThenBy(x => x.Priority)
            .ThenBy(x => x.PileNo, StringComparer.Ordinal)
            .ToList();

        var dto = new SmartAdviceCenterDto
        {
            GeneratedAt = now,
            RuleVersion = RuleVersion,
            CodeVersion = CodeVersion,
            TotalCount = ordered.Count,
            CriticalCount = ordered.Count(x => x.Level == AdviceLevel.Critical),
            WarningCount = ordered.Count(x => x.Level == AdviceLevel.Warning),
            Items = ordered,
            Sources = new List<AdviceSourceStatDto>
            {
                new() { Category = "material", CategoryText = "补料建议", Count = ordered.Count(x => x.Category == "material") },
                new() { Category = "device", CategoryText = "设备健康与数据质量", Count = ordered.Count(x => x.Category == "device") }
            }
        };

        _logger.LogInformation(
            "智能建议中心生成：共 {Total} 条，预警 {Critical} 条，关注 {Warning} 条。",
            dto.TotalCount, dto.CriticalCount, dto.WarningCount);

        return Result<SmartAdviceCenterDto>.Ok(dto);
    }
}
