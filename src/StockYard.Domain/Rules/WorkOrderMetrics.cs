using StockYard.Domain.Enums;

namespace StockYard.Domain.Rules;

/// <summary>
/// 作业指令的三项评价指标计算。
/// </summary>
/// <remarks>
/// <para>对应需求 S3.2.5 / S3.2.6 / S3.2.7 与 REQ-024。</para>
///
/// <para><b>为什么指标要独立成规则类</b>：这三项是"判断是否变好"的唯一依据，
/// 必须有明确的、可单测的定义。放在服务里随手算，半年后没人说得清偏差率怎么定义的。</para>
///
/// <para><b>三项指标的口径</b>：</para>
/// <list type="bullet">
///   <item><description><b>偏差率</b> = |实际量 - 计划量| ÷ 计划量 × 100%。衡量"干得准不准"。</description></item>
///   <item><description><b>响应时间</b> = 完成时间 - 下发时间（分钟）。衡量"响应快不快"。</description></item>
///   <item><description><b>超调幅度</b> = (实际量 - 计划量) ÷ 计划量。正值超调、负值欠量。衡量"干过头没有"。</description></item>
/// </list>
///
/// <para>偏差率取绝对值（只看偏差多大），超调幅度保留符号（要区分方向）。
/// 这是有意的：偏差率用于考核，超调幅度用于诊断。</para>
/// </remarks>
public static class WorkOrderMetrics
{
    /// <summary>
    /// 计算偏差率（百分数）。
    /// </summary>
    /// <param name="planQty">计划量（吨）。</param>
    /// <param name="actualQty">实际量（吨）。</param>
    /// <returns>偏差率百分数；计划量为 0 时返回 null（无法计算）。</returns>
    public static decimal? DeviationRate(decimal planQty, decimal actualQty)
    {
        if (planQty <= 0m)
        {
            return null;
        }

        return Math.Abs(actualQty - planQty) / planQty * 100m;
    }

    /// <summary>
    /// 计算超调幅度（比例，保留符号）。
    /// </summary>
    /// <param name="planQty">计划量（吨）。</param>
    /// <param name="actualQty">实际量（吨）。</param>
    /// <returns>超调幅度；正值超调、负值欠量；计划量为 0 时返回 null。</returns>
    public static decimal? SupershootRatio(decimal planQty, decimal actualQty)
    {
        if (planQty <= 0m)
        {
            return null;
        }

        return (actualQty - planQty) / planQty;
    }

    /// <summary>
    /// 计算响应时间（分钟）。
    /// </summary>
    /// <param name="issuedAt">下发时间。</param>
    /// <param name="finishedAt">完成时间。</param>
    /// <returns>响应时间（分钟，向上取整）；未完成或时间异常时返回 null。</returns>
    public static int? ResponseMinutes(DateTime issuedAt, DateTime? finishedAt)
    {
        if (finishedAt is null)
        {
            return null;
        }

        var minutes = (finishedAt.Value - issuedAt).TotalMinutes;
        // 完成时间早于下发时间属于数据异常，返回 null 而不是负数
        if (minutes < 0d)
        {
            return null;
        }

        return (int)Math.Ceiling(minutes);
    }

    /// <summary>
    /// 依据偏差率与超调幅度推断默认的偏差原因。
    /// </summary>
    /// <param name="deviationRate">偏差率（百分数）。</param>
    /// <param name="supershootRatio">超调幅度（比例）。</param>
    /// <returns>推断出的偏差原因；无明显偏差时返回 <see cref="DeviationCauseType.Undetermined"/>。</returns>
    /// <remarks>
    /// <para>推断规则（保守策略，<b>宁可待定也不误判</b>）：</para>
    /// <list type="bullet">
    ///   <item><description>偏差率 ≤ 2%：属正常波动（称重误差、堆型不规则），判为待定。</description></item>
    ///   <item><description>偏差率 2% ~ 5%：偏差明显但成因不唯一，判为待定交人工归类。</description></item>
    ///   <item><description>偏差率 > 5% 且超调为正：干过头，判为参数错（控制精度问题）。</description></item>
    ///   <item><description>偏差率 > 5% 且超调为负：欠量，判为提前离场（执行环境问题）。</description></item>
    /// </list>
    /// <para><b>阈值为什么取 5%</b>：取 10% 的话，绝大多数偏差都会落进"待定"，
    /// 归因功能等于形同虚设；取 2% 又太激进，容易把正常波动当成异常去追责。
    /// 5% 是"明显异常但成因仍需现场证据"的折中点。</para>
    ///
    /// <para>刻意不自动判定"传感器抖动"与"形态异常"——这两类需要现场证据支撑，
    /// 凭数字猜会把执行环境问题误判成控制精度问题，反而误导调参。
    /// 这两类由人工在归因界面选定。</para>
    /// </remarks>
    public static DeviationCauseType InferCause(decimal? deviationRate, decimal? supershootRatio)
    {
        if (deviationRate is null || supershootRatio is null)
        {
            return DeviationCauseType.Undetermined;
        }

        // 2% 以内视为正常波动
        if (deviationRate.Value <= 2m)
        {
            return DeviationCauseType.Undetermined;
        }

        // 5% 以内成因不唯一，交人工归类
        if (deviationRate.Value <= 5m)
        {
            return DeviationCauseType.Undetermined;
        }

        // 明显超调 → 可能是给多了参数
        if (supershootRatio.Value > 0m)
        {
            return DeviationCauseType.ParameterError;
        }

        // 明显欠量 → 可能是没干完就走了
        return DeviationCauseType.EarlyDeparture;
    }
}
