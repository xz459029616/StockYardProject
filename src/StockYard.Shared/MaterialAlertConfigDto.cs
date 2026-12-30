namespace StockYard.Shared;

/// <summary>
/// 物料预警参数（对外可查，对应计划表 S1.6「预警提供具体参数设定」）。
/// </summary>
/// <remarks>
/// 计划表 3-开发任务计划表 S1.6 第 6 条新增诉求：缺料、料多都要能提前预警，
/// 且参数要可设定。这里把生效参数直接返回给前端，避免"黑盒判定"。
/// </remarks>
public class MaterialAlertConfigDto
{
    /// <summary>红色预警阈值（可支撑天数 ≤ 该值）。</summary>
    public decimal RedDays { get; set; }

    /// <summary>黄色预警阈值（可支撑天数 ≤ 该值）。</summary>
    public decimal YellowDays { get; set; }

    /// <summary>日均消耗回溯窗口天数。</summary>
    public int ConsumptionWindowDays { get; set; }

    /// <summary>料多预警的吨位上限（t）；0 表示关闭料多预警。</summary>
    public decimal OverstockTonnage { get; set; }

    /// <summary>参数说明。</summary>
    public string Description { get; set; } = string.Empty;
}
