namespace StockYard.Domain.Entities;

/// <summary>
/// 参数调优台账记录（任务 S3.3 / REQ-026）。
/// </summary>
/// <remarks>
/// <para>「料场大脑」最原始的知识沉淀：记录场景、原参数、新参数、调整依据、实际效果与结论，
/// 同类场景可检索复用，效果统计反过来支撑工艺模型优化（S3.4）。</para>
/// <para><strong>只存参数不下发指令</strong>：本实体不持有下发动作。</para>
/// </remarks>
public class TuningRecord
{
    public long Id { get; private set; }
    public string Scene { get; private set; }
    public string? PileNo { get; private set; }
    public int? OrderType { get; private set; }
    public string OldParamsJson { get; private set; }
    public string NewParamsJson { get; private set; }
    public string Reason { get; private set; }
    public string AdjustedBy { get; private set; }
    public string? ActualEffectJson { get; private set; }
    public string? Conclusion { get; private set; }
    public string? RelatedOrderNo { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private TuningRecord()
    {
        Scene = string.Empty;
        OldParamsJson = string.Empty;
        NewParamsJson = string.Empty;
        Reason = string.Empty;
        AdjustedBy = string.Empty;
    }

    public TuningRecord(
        string scene,
        string? pileNo,
        int? orderType,
        string oldParamsJson,
        string newParamsJson,
        string reason,
        string adjustedBy,
        string? actualEffectJson,
        string? conclusion,
        string? relatedOrderNo,
        DateTime createdAt)
    {
        if (string.IsNullOrWhiteSpace(scene))
        {
            throw new ArgumentException("工艺场景不能为空。", nameof(scene));
        }
        if (string.IsNullOrWhiteSpace(oldParamsJson) || string.IsNullOrWhiteSpace(newParamsJson))
        {
            throw new ArgumentException("调整前后参数不能为空。", nameof(oldParamsJson));
        }
        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new ArgumentException("调整依据不能为空。", nameof(reason));
        }
        if (string.IsNullOrWhiteSpace(adjustedBy))
        {
            throw new ArgumentException("调整人不能为空。", nameof(adjustedBy));
        }

        Scene = scene.Trim();
        PileNo = string.IsNullOrWhiteSpace(pileNo) ? null : pileNo;
        OrderType = orderType;
        OldParamsJson = oldParamsJson;
        NewParamsJson = newParamsJson;
        Reason = reason;
        AdjustedBy = adjustedBy;
        ActualEffectJson = string.IsNullOrWhiteSpace(actualEffectJson) ? null : actualEffectJson;
        Conclusion = string.IsNullOrWhiteSpace(conclusion) ? null : conclusion;
        RelatedOrderNo = string.IsNullOrWhiteSpace(relatedOrderNo) ? null : relatedOrderNo;
        CreatedAt = createdAt;
    }

    /// <summary>补充实际效果与结论（调参后复盘，允许更新本记录）。</summary>
    public void ApplyEffect(string effectJson, string conclusion)
    {
        if (string.IsNullOrWhiteSpace(effectJson))
        {
            throw new ArgumentException("实际效果不能为空。", nameof(effectJson));
        }

        ActualEffectJson = effectJson;
        Conclusion = string.IsNullOrWhiteSpace(conclusion) ? null : conclusion;
    }
}
