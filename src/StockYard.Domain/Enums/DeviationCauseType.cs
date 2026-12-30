namespace StockYard.Domain.Enums;

/// <summary>
/// 指令执行偏差的原因分类。
/// </summary>
/// <remarks>
/// <para><b>与 <see cref="CauseType"/> 的区别</b>：<see cref="CauseType"/> 是<b>双库对比</b>
/// 的归因（计量秤漂移 / 扫描标定偏差 / 皮带称重误差 / 人工录入错误 / 实际混料），
/// 回答"两个库存数据为什么对不上"；本枚举是<b>指令执行</b>的偏差归因
/// （参数错 / 传感器抖动 / 提前离场 / 形态异常），回答"这单活为什么干成这样"。</para>
///
/// <para>对应需求 S3.2.8 与 REQ-025：能区分<b>控制精度问题</b>（参数错）
/// 与<b>执行环境问题</b>（传感器抖动 / 提前离场 / 形态异常）。
/// 这两类问题的处置完全不同——参数错要调参，传感器抖动要修仪表。</para>
///
/// <para><b>不要把传感器抖动当成参数问题去调参</b>，否则越调越糟。</para>
/// </remarks>
public enum DeviationCauseType
{
    /// <summary>参数错：控制精度问题，需要调参修正。</summary>
    ParameterError = 0,

    /// <summary>传感器抖动：执行环境问题，需要修仪表而非调参。</summary>
    SensorJitter = 1,

    /// <summary>提前离场：执行环境问题，设备未按指令时长作业就离开。</summary>
    EarlyDeparture = 2,

    /// <summary>形态异常：执行环境问题，料堆形态与预期不符（塌方、含水率异常等）。</summary>
    ShapeAnomaly = 3,

    /// <summary>待定：尚未归类。</summary>
    Undetermined = 4
}

/// <summary>
/// 偏差原因的中文文案映射。
/// </summary>
public static class DeviationCauseLabels
{
    /// <summary>原因 → 中文文案。</summary>
    public static string Label(DeviationCauseType cause) => cause switch
    {
        DeviationCauseType.ParameterError => "参数错",
        DeviationCauseType.SensorJitter => "传感器抖动",
        DeviationCauseType.EarlyDeparture => "提前离场",
        DeviationCauseType.ShapeAnomaly => "形态异常",
        _ => "待定"
    };

    /// <summary>该原因是否属于控制精度问题（需要调参）。</summary>
    public static bool IsControlPrecisionIssue(DeviationCauseType cause)
        => cause == DeviationCauseType.ParameterError;

    /// <summary>该原因是否属于执行环境问题（不该调参）。</summary>
    public static bool IsEnvironmentIssue(DeviationCauseType cause)
        => cause is DeviationCauseType.SensorJitter
            or DeviationCauseType.EarlyDeparture
            or DeviationCauseType.ShapeAnomaly;
}
