namespace StockYard.Domain.Entities;

/// <summary>
/// 交接班记录。
/// </summary>
/// <remarks>
/// 记录当班遗留的待处理事项（JSON 数组），班次双方确认后写入 <see cref="ConfirmedAt"/>。
/// </remarks>
public class ShiftHandover
{
    /// <summary>自增主键。</summary>
    public long Id { get; private set; }

    /// <summary>交班班次。</summary>
    public string ShiftFrom { get; private set; }

    /// <summary>接班班次。</summary>
    public string ShiftTo { get; private set; }

    /// <summary>交班人。</summary>
    public string? HandoverBy { get; private set; }

    /// <summary>接班人（确认人）。</summary>
    public string? ReceiverBy { get; private set; }

    /// <summary>遗留待处理事项（JSON 数组字符串）。</summary>
    public string? PendingItemsJson { get; private set; }

    /// <summary>交接备注。</summary>
    public string? Notes { get; private set; }

    /// <summary>确认时间（UTC），未确认时为 null。</summary>
    public DateTime? ConfirmedAt { get; private set; }

    /// <summary>EF Core 专用无参构造。</summary>
    private ShiftHandover()
    {
        ShiftFrom = string.Empty;
        ShiftTo = string.Empty;
    }

    /// <summary>创建一条交接班记录。</summary>
    /// <param name="shiftFrom">交班班次。</param>
    /// <param name="shiftTo">接班班次。</param>
    /// <param name="handoverBy">交班人。</param>
    /// <param name="receiverBy">接班人。</param>
    /// <param name="pendingItemsJson">遗留事项 JSON。</param>
    /// <param name="notes">备注。</param>
    /// <param name="confirmedAt">确认时间。</param>
    public ShiftHandover(
        string shiftFrom,
        string shiftTo,
        string? handoverBy,
        string? receiverBy,
        string? pendingItemsJson,
        string? notes,
        DateTime? confirmedAt = null)
    {
        if (string.IsNullOrWhiteSpace(shiftFrom))
        {
            throw new ArgumentException("交班班次不能为空。", nameof(shiftFrom));
        }

        if (string.IsNullOrWhiteSpace(shiftTo))
        {
            throw new ArgumentException("接班班次不能为空。", nameof(shiftTo));
        }

        Id = 0L;
        ShiftFrom = shiftFrom;
        ShiftTo = shiftTo;
        HandoverBy = handoverBy;
        ReceiverBy = receiverBy;
        PendingItemsJson = pendingItemsJson;
        Notes = notes;
        ConfirmedAt = confirmedAt;
    }

    /// <summary>
    /// 接班人确认交接。
    /// </summary>
    /// <param name="receiverBy">确认人。</param>
    /// <param name="confirmedAt">确认时间。</param>
    public void Confirm(string receiverBy, DateTime confirmedAt)
    {
        if (string.IsNullOrWhiteSpace(receiverBy))
        {
            throw new ArgumentException("确认人不能为空。", nameof(receiverBy));
        }

        ReceiverBy = receiverBy;
        ConfirmedAt = confirmedAt;
    }
}
