namespace StockYard.Application.Options;

/// <summary>
/// 标定异常波动拦截阈值（任务 S1.4）。
/// </summary>
/// <remarks>
/// 任务表注意事项明确：阈值定太低会天天弹窗，拦截机制会被"习惯性确认"废掉。
/// 初始值按任务表验收标准：单次 ±15% 提示、±30% 拦截、连续 3 次同向累计 &gt;10%。
/// </remarks>
public class CalibrationAnomalyOptions
{
    public const string SectionName = "CalibrationAnomaly";

    /// <summary>提示阈值（百分比），默认 15%。</summary>
    public decimal WarningPercent { get; set; } = 15m;

    /// <summary>拦截阈值（百分比），默认 30%。</summary>
    public decimal BlockPercent { get; set; } = 30m;

    /// <summary>趋势判定窗口（次数），默认 3 次。</summary>
    public int TrendWindow { get; set; } = 3;

    /// <summary>连续同向累计变化超过该百分比时标记趋势，默认 10%。</summary>
    public decimal TrendCumulativePercent { get; set; } = 10m;
}
