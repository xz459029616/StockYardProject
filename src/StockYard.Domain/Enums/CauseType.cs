namespace StockYard.Domain.Enums;

/// <summary>
/// 双库对比偏差归因类型。
/// </summary>
public enum CauseType
{
    /// <summary>计量秤漂移。</summary>
    ScaleDrift = 0,

    /// <summary>扫描标定偏差。</summary>
    ScanCalibrationBias = 1,

    /// <summary>皮带称重误差。</summary>
    BeltWeighError = 2,

    /// <summary>人工录入错误。</summary>
    ManualEntryError = 3,

    /// <summary>实际混料。</summary>
    ActualMixing = 4,

    /// <summary>待定：尚未定位原因。</summary>
    Undetermined = 5
}
