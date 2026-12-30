namespace StockYard.Application.Options;

/// <summary>
/// 防混料相关可配置项。
/// </summary>
/// <remarks>
/// 阈值必须来自配置（外部注入），而不是写死在领域规则里，
/// 这样不同料场 / 不同物料可以各自调整，且修改后无需重新编译发布。
/// </remarks>
public class MixCheckOptions
{
    /// <summary>配置节名称。</summary>
    public const string SectionName = "MixCheck";

    /// <summary>
    /// 余料阈值，单位：千克（kg）。
    /// </summary>
    /// <remarks>
    /// <para><strong>单位必须与受料槽称重、皮带累计一致</strong>——三者都是千克。</para>
    /// <para>这里曾用"吨"作单位，而配置里填的是 150（千克），两者混用会导致
    /// 150kg 被当成 0.5 吨，结果余料 50kg 也会被误拦截。
    /// 属性名带 <c>Kg</c> 后缀就是为了让单位在代码里自解释。</para>
    /// <para>默认 150kg：受料槽的计量精度与清空成本决定了这个量级，
    /// 现场需按实际情况调整。</para>
    /// </remarks>
    public decimal ResidueThresholdKg { get; set; } = 150m;
}
