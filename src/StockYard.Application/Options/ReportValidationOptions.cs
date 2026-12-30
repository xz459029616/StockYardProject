namespace StockYard.Application.Options;

/// <summary>
/// 日报硬规则校验参数。
/// </summary>
/// <remarks>
/// 计划表 S4.3 / Sheet5：阈值必须可配置，且规则为确定性规则。
/// 全部默认值偏保守，避免上线即误报——确定性规则一旦误报，一线会失去信任。
/// </remarks>
public class ReportValidationOptions
{
    /// <summary>配置节名称。</summary>
    public const string SectionName = "ReportValidation";

    /// <summary>守恒校验容差（%）：|计划量-实际量| / 计划量 超过该值判定不守恒。</summary>
    public decimal ConservationTolerancePercent { get; set; } = 15m;

    /// <summary>单堆吨位上限（t）。</summary>
    public decimal MaxTonnage { get; set; } = 100000m;

    /// <summary>单堆体积上限（m³）。</summary>
    public decimal MaxVolume { get; set; } = 100000m;

    /// <summary>偏差率绝对值上限（%）。</summary>
    public decimal MaxDiffRatePercent { get; set; } = 20m;

    /// <summary>异常值：偏离历史均值超过该百分比（%）。</summary>
    public decimal AnomalyDeviationPercent { get; set; } = 40m;

    /// <summary>异常值判定的历史窗口天数。</summary>
    public int HistoryWindowDays { get; set; } = 7;
}
