using StockYard.Domain.Enums;

namespace StockYard.Domain.Entities;

/// <summary>
/// 防混料检查记录。
/// </summary>
/// <remarks>
/// 切换批次前需要检查料仓残料：残料超过阈值则必须清空（<see cref="MixAction.Clear"/>），
/// 人工有权限时可填写原因豁免（<see cref="MixAction.Waive"/>）。
/// </remarks>
public class MixCheck
{
    /// <summary>自增主键。</summary>
    public long Id { get; private set; }

    /// <summary>物料批次号。</summary>
    public string BatchNo { get; private set; }

    /// <summary>切换前料仓称重值（吨）。</summary>
    public decimal HopperWeight { get; private set; }

    /// <summary>切换前皮带秤累计走量（吨）。</summary>
    public decimal BeltQty { get; private set; }

    /// <summary>估算残料量（吨）。</summary>
    public decimal ResidueQty { get; private set; }

    /// <summary>处置动作。</summary>
    public MixAction Action { get; private set; }

    /// <summary>豁免操作人，未豁免时为 null。</summary>
    public string? WaivedBy { get; private set; }

    /// <summary>豁免原因，未豁免时为 null。</summary>
    public string? WaivedReason { get; private set; }

    /// <summary>
    /// 独立审批人（V3）：豁免必须与操作人不同，防止自己批准自己。
    /// </summary>
    public string? ApprovedBy { get; private set; }

    /// <summary>创建时间（UTC）。</summary>
    public DateTime CreatedAt { get; private set; }

    /// <summary>EF Core 专用无参构造。</summary>
    private MixCheck()
    {
        BatchNo = string.Empty;
    }

    /// <summary>创建一条防混料检查记录（不含审批人，保留旧调用兼容）。</summary>
    public MixCheck(
        string batchNo,
        decimal hopperWeight,
        decimal beltQty,
        decimal residueQty,
        MixAction action,
        string? waivedBy,
        string? waivedReason,
        DateTime createdAt)
        : this(batchNo, hopperWeight, beltQty, residueQty, action,
               waivedBy, waivedReason, null, createdAt)
    {
    }

    /// <summary>创建一条防混料检查记录（含独立审批人）。</summary>
    /// <param name="batchNo">批次号。</param>
    /// <param name="hopperWeight">料仓称重值。</param>
    /// <param name="beltQty">皮带秤累计走量。</param>
    /// <param name="residueQty">估算残料量。</param>
    /// <param name="action">处置动作。</param>
    /// <param name="waivedBy">豁免操作人。</param>
    /// <param name="waivedReason">豁免原因。</param>
    /// <param name="approvedBy">独立审批人（须与操作人不同）。</param>
    /// <param name="createdAt">创建时间。</param>
    public MixCheck(
        string batchNo,
        decimal hopperWeight,
        decimal beltQty,
        decimal residueQty,
        MixAction action,
        string? waivedBy,
        string? waivedReason,
        string? approvedBy,
        DateTime createdAt)
    {
        if (string.IsNullOrWhiteSpace(batchNo))
        {
            throw new ArgumentException("批次号不能为空。", nameof(batchNo));
        }

        Id = 0L;
        BatchNo = batchNo;
        HopperWeight = hopperWeight;
        BeltQty = beltQty;
        ResidueQty = residueQty;
        Action = action;
        WaivedBy = waivedBy;
        WaivedReason = waivedReason;
        ApprovedBy = approvedBy;
        CreatedAt = createdAt;
    }
}
