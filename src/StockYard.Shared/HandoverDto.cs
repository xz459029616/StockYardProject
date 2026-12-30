namespace StockYard.Shared;

/// <summary>
/// 交接班 DTO。
/// </summary>
public class ShiftHandoverDto
{
    /// <summary>主键。</summary>
    public long Id { get; set; }

    /// <summary>交班班次。</summary>
    public string ShiftFrom { get; set; } = string.Empty;

    /// <summary>接班班次。</summary>
    public string ShiftTo { get; set; } = string.Empty;

    /// <summary>交班人。</summary>
    public string? HandoverBy { get; set; }

    /// <summary>接班人。</summary>
    public string? ReceiverBy { get; set; }

    /// <summary>遗留待处理事项 JSON。</summary>
    public string? PendingItemsJson { get; set; }

    /// <summary>备注。</summary>
    public string? Notes { get; set; }

    /// <summary>确认时间。</summary>
    public DateTime? ConfirmedAt { get; set; }
}

/// <summary>
/// 交接班请求 DTO。
/// </summary>
public class ShiftHandoverRequestDto
{
    /// <summary>交班班次。</summary>
    public string ShiftFrom { get; set; } = string.Empty;

    /// <summary>接班班次。</summary>
    public string ShiftTo { get; set; } = string.Empty;

    /// <summary>交班人。</summary>
    public string? HandoverBy { get; set; }

    /// <summary>接班人。</summary>
    public string? ReceiverBy { get; set; }

    /// <summary>遗留待处理事项 JSON。</summary>
    public string? PendingItemsJson { get; set; }

    /// <summary>备注。</summary>
    public string? Notes { get; set; }

    /// <summary>确认时间。</summary>
    public DateTime? ConfirmedAt { get; set; }
}
