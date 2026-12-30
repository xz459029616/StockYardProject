namespace StockYard.Domain.Enums;

/// <summary>
/// 物料库存预警级别。
/// </summary>
public enum AlertLevel
{
    /// <summary>正常：可用天数充足，无需预警。</summary>
    None = 0,

    /// <summary>黄色预警：可用天数偏短，需关注补料计划。</summary>
    Yellow = 1,

    /// <summary>红色预警：可用天数不足，需立即补料或调整生产计划。</summary>
    Red = 2
}
