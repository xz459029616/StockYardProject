namespace StockYard.Domain.Rules;

/// <summary>
/// 物料需求预测规则（M3）。
/// </summary>
/// <remarks>
/// <para><strong>保守外推</strong>：需求 = 日均消耗 × 预测小时数 ÷ 24。
/// 日均消耗取历史窗口均值，不放大趋势、不引入季节性——宁可少报也不可夸大，
/// 现场对"狼来了"的容忍度极低。</para>
/// <para><strong>计划来料只对冲、不放大</strong>：计划量可能是人工录入（SourceKind=Manual），
/// 直接把计划当确定性来料会掩盖缺料风险，因此计划量最多抵消需求，
/// 不产生"富余"结论。</para>
/// <para><strong>建议量带安全裕度</strong>：缺口 = 需求 - 当前库存 - 计划来料；
/// 建议补料 = 缺口 + 需求 × 安全系数，向上取整到 10 吨，便于现场执行。</para>
/// </remarks>
public static class DemandForecastRule
{
    /// <summary>规则版本。</summary>
    public const string RuleVersion = "demand-forecast-v1";

    /// <summary>默认每班小时数。</summary>
    public const decimal DefaultHoursPerShift = 8m;

    /// <summary>建议补料的安全裕度系数（按预测需求）。</summary>
    private const decimal SafetyFactor = 0.2m;

    /// <summary>建议量向上取整的粒度（吨）。</summary>
    private const decimal RoundToTons = 10m;

    /// <summary>判定缺料风险的可支撑天数阈值。</summary>
    private const decimal CriticalDays = 3m;

    private const decimal WarningDays = 7m;

    /// <summary>
    /// 计算某堆的预测结果。
    /// </summary>
    /// <param name="currentTonnage">当前库存（吨）。</param>
    /// <param name="dailyConsumption">日均消耗（吨/天），无消耗记录传 0。</param>
    /// <param name="plannedInbound">预测窗口内计划来料（吨）。</param>
    /// <param name="forecastHours">预测窗口小时数。</param>
    /// <param name="sampleDays">历史样本天数，用于置信度折算。</param>
    /// <returns>预测明细。</returns>
    public static ForecastResult Evaluate(
        decimal currentTonnage,
        decimal dailyConsumption,
        decimal plannedInbound,
        decimal forecastHours,
        int sampleDays)
    {
        if (forecastHours <= 0m)
        {
            forecastHours = DefaultHoursPerShift;
        }

        var forecastConsumption = Math.Round(dailyConsumption * forecastHours / 24m, 3);
        // 计划来料最多抵消需求，不产生富余结论（人工补录计划可信度低）。
        var effectiveInbound = Math.Min(Math.Max(0m, plannedInbound), forecastConsumption);
        var projected = Math.Round(currentTonnage + effectiveInbound - forecastConsumption, 3);
        var gap = Math.Max(0m, -projected);

        var suggested = gap <= 0m
            ? 0m
            : Math.Ceiling((gap + forecastConsumption * SafetyFactor) / RoundToTons) * RoundToTons;

        decimal? availableDays = null;
        if (dailyConsumption > 0m)
        {
            availableDays = Math.Round(currentTonnage / dailyConsumption, 2);
        }

        string level;
        if (gap > 0m || (availableDays.HasValue && availableDays.Value <= CriticalDays))
        {
            level = "critical";
        }
        else if (availableDays.HasValue && availableDays.Value <= WarningDays)
        {
            level = "warning";
        }
        else
        {
            level = "normal";
        }

        // 置信度：样本天数越充足越可信，无消耗记录时降到最低。
        decimal confidence;
        if (sampleDays <= 0 || dailyConsumption <= 0m)
        {
            confidence = 0.3m;
        }
        else
        {
            confidence = Math.Min(0.95m, 0.5m + sampleDays * 0.05m);
        }

        return new ForecastResult(
            forecastConsumption,
            effectiveInbound,
            projected,
            availableDays,
            suggested,
            level,
            confidence);
    }

    /// <summary>预测结果值对象。</summary>
    public sealed record ForecastResult(
        decimal ForecastConsumption,
        decimal EffectiveInbound,
        decimal ProjectedTonnage,
        decimal? AvailableDays,
        decimal SuggestedRefillQty,
        string Level,
        decimal Confidence);
}
