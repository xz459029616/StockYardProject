namespace StockYard.Shared;

/// <summary>
/// 单日库存与作业趋势点。
/// </summary>
/// <remarks>
/// 计划表 S2.5 / REQ-017：日报与看板的「近 7 日趋势」必须是真实时间序列，
/// 不能用当日快照重复画线。每个点按当日各堆最新标定值汇总。
/// </remarks>
public class DailyTrendPointDto
{
    /// <summary>本地自然日。</summary>
    public DateTime Date { get; set; }

    /// <summary>当日各堆最新标定的吨位合计（t）。</summary>
    public decimal TotalTonnage { get; set; }

    /// <summary>当日各堆最新标定的体积合计（m³）。</summary>
    public decimal TotalVolume { get; set; }

    /// <summary>当日有标定的料堆数。</summary>
    public int PileCount { get; set; }

    /// <summary>当日标定流水条数。</summary>
    public int CalibrationCount { get; set; }

    /// <summary>当日下发作业单条数。</summary>
    public int WorkOrderCount { get; set; }
}

/// <summary>
/// 近 N 日库存趋势。
/// </summary>
public class DailyTrendDto
{
    /// <summary>窗口天数。</summary>
    public int Days { get; set; }

    /// <summary>生成时间（UTC）。</summary>
    public DateTime GeneratedAt { get; set; }

    /// <summary>按日期升序的连续序列（无数据的日期补 0，保证时间轴连续）。</summary>
    public List<DailyTrendPointDto> Points { get; set; } = new();
}
