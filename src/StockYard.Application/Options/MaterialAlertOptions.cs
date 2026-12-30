namespace StockYard.Application.Options;

/// <summary>
/// 物料预警相关可配置项。
/// </summary>
public class MaterialAlertOptions
{
    /// <summary>配置节名称。</summary>
    public const string SectionName = "MaterialAlert";

    /// <summary>红色预警阈值（可用天数 ≤ 该值时红色预警）。</summary>
    public decimal RedDays { get; set; } = 3m;

    /// <summary>黄色预警阈值（可用天数 ≤ 该值时黄色预警）。</summary>
    public decimal YellowDays { get; set; } = 7m;

    /// <summary>日均消耗量的回溯天数窗口。</summary>
    public int ConsumptionWindowDays { get; set; } = 7;

    /// <summary>
    /// 料多预警的吨位上限（t）。当前库存 ≥ 该值时给出黄色「料多」预警；
    /// 设为 0 表示关闭料多预警。
    /// </summary>
    /// <remarks>计划表 S1.6 第 6 条新增诉求：缺料、料多都要能提前预警且参数可设定。</remarks>
    public decimal OverstockTonnage { get; set; } = 0m;
}
