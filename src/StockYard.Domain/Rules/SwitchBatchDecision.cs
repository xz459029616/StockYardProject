namespace StockYard.Domain.Rules;

/// <summary>
/// 批次切换裁决结果。
/// </summary>
/// <param name="Allowed">是否允许切换批次。</param>
/// <param name="ResidueQty">估算残料量（吨）。</param>
/// <param name="Reason">裁决理由（可直接展示给现场人员）。</param>
public readonly record struct SwitchBatchDecision(bool Allowed, decimal ResidueQty, string Reason)
{
    /// <summary>
    /// 是否需要执行清空作业。允许切换时为 false。
    /// </summary>
    public bool NeedClear => !Allowed;
}
