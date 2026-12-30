using StockYard.Domain.Enums;

namespace StockYard.Domain.Entities;

/// <summary>
/// 扩堆减堆建议（任务 S2.7 / REQ-020、REQ-021）。
/// </summary>
/// <remarks>
/// <para><strong>只建议不下发</strong>：本实体是 APS 协同模块的建议台账，
/// 采纳与否必须由人工确认（<see cref="Decide"/>），绝不自动下发作业指令。</para>
/// <para>采纳率 = 已采纳 /（已采纳 + 已忽略），作为 S2.7 验收指标（&gt;70%）。</para>
/// </remarks>
public class PileAdvice
{
    public long Id { get; private set; }
    public string PileNo { get; private set; }
    public int AdviceType { get; private set; }
    public decimal CurrentTonnage { get; private set; }
    public decimal SuggestedQty { get; private set; }
    public decimal? AvailableDays { get; private set; }
    public string Reason { get; private set; }
    public string? BasisJson { get; private set; }
    public AdviceStatus Status { get; private set; }
    public string? DecidedBy { get; private set; }
    public DateTime? DecidedAt { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private PileAdvice()
    {
        PileNo = string.Empty;
        Reason = string.Empty;
    }

    public PileAdvice(
        string pileNo,
        int adviceType,
        decimal currentTonnage,
        decimal suggestedQty,
        decimal? availableDays,
        string reason,
        string? basisJson,
        DateTime createdAt)
    {
        if (string.IsNullOrWhiteSpace(pileNo))
        {
            throw new ArgumentException("堆号不能为空。", nameof(pileNo));
        }
        if (adviceType is not (0 or 1))
        {
            throw new ArgumentOutOfRangeException(nameof(adviceType), "建议类型只能是 0扩堆 或 1减堆。");
        }
        if (currentTonnage < 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(currentTonnage), "当前吨位不能为负数。");
        }
        if (suggestedQty <= 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(suggestedQty), "建议量必须大于 0。");
        }
        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new ArgumentException("建议依据不能为空。", nameof(reason));
        }

        PileNo = pileNo;
        AdviceType = adviceType;
        CurrentTonnage = currentTonnage;
        SuggestedQty = suggestedQty;
        AvailableDays = availableDays;
        Reason = reason;
        BasisJson = basisJson;
        CreatedAt = createdAt;
        Status = AdviceStatus.Pending;
    }

    /// <summary>人工确认采纳或忽略；重复决策拒绝，防止采纳率被反复改写。</summary>
    public void Decide(bool accepted, string decidedBy, DateTime at)
    {
        if (Status != AdviceStatus.Pending)
        {
            throw new InvalidOperationException("该建议已确认，不可重复决策。");
        }
        if (string.IsNullOrWhiteSpace(decidedBy))
        {
            throw new ArgumentException("决策人不能为空。", nameof(decidedBy));
        }

        Status = accepted ? AdviceStatus.Accepted : AdviceStatus.Ignored;
        DecidedBy = decidedBy;
        DecidedAt = at;
    }
}
