namespace StockYard.Shared;

/// <summary>
/// 料堆当前状态 DTO。
/// </summary>
public class PileDto
{
    /// <summary>料堆编号。</summary>
    public string PileNo { get; set; } = string.Empty;

    /// <summary>料堆类型。</summary>
    public string PileType { get; set; } = string.Empty;

    /// <summary>当前体积（方）。</summary>
    public decimal Volume { get; set; }

    /// <summary>当前吨位（吨）。</summary>
    public decimal Tonnage { get; set; }

    /// <summary>当前生效的标定版本号。</summary>
    public string CalibVer { get; set; } = string.Empty;

    /// <summary>点云文件路径。</summary>
    public string? CloudPath { get; set; }

    /// <summary>最后更新时间。</summary>
    public DateTime UpdatedAt { get; set; }
}
