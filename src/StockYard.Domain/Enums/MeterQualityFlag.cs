namespace StockYard.Domain.Enums;

/// <summary>
/// 计量秤实时数据质量标记（P5 / R11 异常批次治理）。
/// </summary>
/// <remarks>
/// <para>皮带计量"按批次可靠分段"是 P5 与 R11 的核心风险：中途断电、换批未记录会导致
/// 累积量错乱。无法自动判定的批次必须打标记，而不是沉默地把错误数据喂给双库对比。</para>
/// <para>双库对比取数时：仅 <see cref="Normal"/> 与 <see cref="Compensated"/> 参与 meter_qty，
/// <see cref="Abnormal"/> 一律剔除；<see cref="ManualEntry"/> 参与但留痕，便于事后追溯。</para>
/// </remarks>
public enum MeterQualityFlag
{
    /// <summary>正常采集，参与双库对比。</summary>
    Normal = 0,

    /// <summary>异常剔除（断电/换批未记录/累积量错乱），不参与双库对比。</summary>
    Abnormal = 1,

    /// <summary>断电补偿已确认（人工核实后），可参与双库对比。</summary>
    Compensated = 2,

    /// <summary>人工补录（网络中断期间本地暂存后补传），参与但留痕。</summary>
    ManualEntry = 3
}
