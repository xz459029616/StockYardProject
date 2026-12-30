using StockYard.Domain.Enums;

namespace StockYard.Shared;

/// <summary>
/// 物料预警 DTO。
/// </summary>
public class MaterialAlertDto
{
    /// <summary>料堆编号。</summary>
    public string PileNo { get; set; } = string.Empty;

    /// <summary>料堆类型。</summary>
    public string PileType { get; set; } = string.Empty;

    /// <summary>当前库存吨位（吨）。</summary>
    public decimal CurrentTonnage { get; set; }

    /// <summary>日均消耗量（吨/天）。</summary>
    public decimal DailyConsumption { get; set; }

    /// <summary>可用天数；无法计算时为 -1。</summary>
    /// <summary>
    /// 可支撑天数。null 表示"无消耗记录，天数无意义"（而非无穷大）。
    /// </summary>
    /// <remarks>
    /// 早期版本用 -1 表示无穷，这是个魔法值：前端无法区分"没有消耗记录"
    /// 与"真的算出了负数"，容易把无意义的值渲染成 "-1 天"。
    /// 改为 null 后语义明确，前端可直接判断"无消耗记录则不显示天数"。
    /// </remarks>
    public decimal? AvailableDays { get; set; }

    /// <summary>预警级别。</summary>
    public AlertLevel Level { get; set; }

    /// <summary>判定说明。</summary>
    public string Reason { get; set; } = string.Empty;

    /// <summary>
    /// 预警类型：normal 正常 / shortage 缺料 / overstock 料多。
    /// </summary>
    /// <remarks>计划表 S1.6 要求缺料与料多分别给预警，前端据此展示不同文案。</remarks>
    public string AlertType { get; set; } = "normal";

    /// <summary>计算时间。</summary>
    public DateTime CalculatedAt { get; set; }
}
