using StockYard.Domain.Enums;

namespace StockYard.Domain.Entities;

/// <summary>
/// 双库对比结果（扫描库 vs 计量秤库）。
/// </summary>
/// <remarks>
/// 每日对每个料堆做一次双库盘点：扫描库给出体积/重量估算，计量秤库给出设备累计量，
/// 二者差异超过阈值时生成记录并由人工归因处理。
/// </remarks>
public class InventoryCompare
{
    /// <summary>自增主键。</summary>
    public long Id { get; private set; }

    /// <summary>料堆编号。</summary>
    public string PileNo { get; private set; }

    /// <summary>统计日期（盘点日）。</summary>
    public DateTime StatDate { get; private set; }

    /// <summary>扫描库数量（吨）。</summary>
    public decimal ScanQty { get; private set; }

    /// <summary>计量秤数量（吨）。</summary>
    public decimal MeterQty { get; private set; }

    /// <summary>差异量 = ScanQty - MeterQty（吨）。</summary>
    public decimal DiffQty { get; private set; }

    /// <summary>差异率（百分比，已乘 100）。</summary>
    public decimal DiffRate { get; private set; }

    /// <summary>偏差等级。</summary>
    public CompareLevel Level { get; private set; }

    /// <summary>偏差归因类型，未归因时为 null。</summary>
    public CauseType? CauseType { get; private set; }

    /// <summary>归因说明。</summary>
    public string? CauseNote { get; private set; }

    /// <summary>是否为连续偏差（趋势恶化标记）。</summary>
    public bool TrendFlag { get; private set; }

    /// <summary>处理人工号。</summary>
    public string? HandledBy { get; private set; }

    /// <summary>处理时间（UTC）。</summary>
    public DateTime? HandledAt { get; private set; }

    /// <summary>EF Core 专用无参构造。</summary>
    private InventoryCompare()
    {
        PileNo = string.Empty;
    }

    /// <summary>创建一条双库对比记录。</summary>
    /// <param name="pileNo">料堆编号。</param>
    /// <param name="statDate">统计日期。</param>
    /// <param name="scanQty">扫描库数量。</param>
    /// <param name="meterQty">计量秤数量。</param>
    /// <param name="diffQty">差异量。</param>
    /// <param name="diffRate">差异率（%）。</param>
    /// <param name="level">偏差等级。</param>
    /// <param name="trendFlag">是否连续偏差。</param>
    public InventoryCompare(
        string pileNo,
        DateTime statDate,
        decimal scanQty,
        decimal meterQty,
        decimal diffQty,
        decimal diffRate,
        CompareLevel level,
        bool trendFlag)
    {
        if (string.IsNullOrWhiteSpace(pileNo))
        {
            throw new ArgumentException("料堆编号不能为空。", nameof(pileNo));
        }

        Id = 0L;
        PileNo = pileNo;
        StatDate = statDate;
        ScanQty = scanQty;
        MeterQty = meterQty;
        DiffQty = diffQty;
        DiffRate = diffRate;
        Level = level;
        CauseType = null;
        CauseNote = null;
        TrendFlag = trendFlag;
        HandledBy = null;
        HandledAt = null;
    }

    /// <summary>
    /// 登记偏差归因（人工处理）。
    /// </summary>
    /// <param name="causeType">归因类型。</param>
    /// <param name="causeNote">归因说明。</param>
    /// <param name="handledBy">处理人工号。</param>
    /// <param name="handledAt">处理时间。</param>
    public void AssignCause(CauseType causeType, string? causeNote, string handledBy, DateTime handledAt)
    {
        if (string.IsNullOrWhiteSpace(handledBy))
        {
            throw new ArgumentException("处理人不能为空。", nameof(handledBy));
        }

        CauseType = causeType;
        CauseNote = causeNote;
        HandledBy = handledBy;
        HandledAt = handledAt;
    }
}
