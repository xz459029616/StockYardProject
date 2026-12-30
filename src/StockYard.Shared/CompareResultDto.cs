using StockYard.Domain.Enums;

namespace StockYard.Shared;

/// <summary>
/// 双库对比结果 DTO。
/// </summary>
public class CompareResultDto
{
    /// <summary>对比记录主键。</summary>
    public long Id { get; set; }

    /// <summary>料堆编号。</summary>
    public string PileNo { get; set; } = string.Empty;

    /// <summary>统计日期。</summary>
    public DateTime StatDate { get; set; }

    /// <summary>扫描库数量（吨）。</summary>
    public decimal ScanQty { get; set; }

    /// <summary>计量秤数量（吨）。</summary>
    public decimal MeterQty { get; set; }

    /// <summary>差异量（吨）。</summary>
    public decimal DiffQty { get; set; }

    /// <summary>差异率（%）。</summary>
    public decimal DiffRate { get; set; }

    /// <summary>偏差等级。</summary>
    public CompareLevel Level { get; set; }

    /// <summary>归因类型。</summary>
    public CauseType? CauseType { get; set; }

    /// <summary>归因说明。</summary>
    public string? CauseNote { get; set; }

    /// <summary>是否连续偏差。</summary>
    public bool TrendFlag { get; set; }

    /// <summary>处理人。</summary>
    public string? HandledBy { get; set; }

    /// <summary>处理时间。</summary>
    public DateTime? HandledAt { get; set; }
}

/// <summary>
/// 双库对比请求 DTO。
/// </summary>
public class CompareRequestDto
{
    /// <summary>料堆编号。</summary>
    public string PileNo { get; set; } = string.Empty;

    /// <summary>统计日期；为空时取当天。</summary>
    public DateTime? StatDate { get; set; }

    /// <summary>扫描库数量（吨）。</summary>
    public decimal ScanQty { get; set; }

    /// <summary>计量秤数量（吨）。</summary>
    public decimal MeterQty { get; set; }
}

/// <summary>
/// 偏差归因请求 DTO。
/// </summary>
public class AssignCauseRequestDto
{
    /// <summary>对比记录主键。</summary>
    public long Id { get; set; }

    /// <summary>归因类型。</summary>
    public CauseType CauseType { get; set; }

    /// <summary>归因说明。</summary>
    public string? CauseNote { get; set; }

    /// <summary>处理人；为空时取当前登录用户。</summary>
    public string? HandledBy { get; set; }
}
