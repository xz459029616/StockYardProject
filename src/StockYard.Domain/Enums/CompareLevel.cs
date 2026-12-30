namespace StockYard.Domain.Enums;

/// <summary>
/// 双库对比偏差等级。
/// </summary>
public enum CompareLevel
{
    /// <summary>正常：偏差率小于 2%。</summary>
    Normal = 0,

    /// <summary>警告：偏差率处于 2%（含）至 5%（含）之间。</summary>
    Warning = 1,

    /// <summary>严重：偏差率大于 5%。</summary>
    Severe = 2
}
