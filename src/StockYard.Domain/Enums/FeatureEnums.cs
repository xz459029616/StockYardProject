namespace StockYard.Domain.Enums;

/// <summary>标定体积异常波动等级（任务 S1.4）。</summary>
public enum AnomalyLevel
{
    /// <summary>正常：变化率在 ±15% 内。</summary>
    Normal = 0,

    /// <summary>提示：变化率超过 ±15%，需要关注。</summary>
    Warning = 1,

    /// <summary>拦截：变化率超过 ±30%，或体积 ≤0，须复核后才能继续作业。</summary>
    Block = 2
}

/// <summary>异常记录复核状态。</summary>
public enum RecheckStatus
{
    /// <summary>待复核。</summary>
    Pending = 0,

    /// <summary>已复核。</summary>
    Reviewed = 1,

    /// <summary>已豁免（经上级确认放行）。</summary>
    Waived = 2
}

/// <summary>参数调优结论（任务 S3.3）。</summary>
public enum TuningConclusion
{
    /// <summary>待观察。</summary>
    Pending = 0,

    /// <summary>有效。</summary>
    Effective = 1,

    /// <summary>无效。</summary>
    Ineffective = 2
}

/// <summary>扩堆减堆建议状态（任务 S2.7）。</summary>
public enum AdviceStatus
{
    /// <summary>待确认（仅建议，不自动下发）。</summary>
    Pending = 0,

    /// <summary>已采纳。</summary>
    Accepted = 1,

    /// <summary>已忽略。</summary>
    Ignored = 2
}
