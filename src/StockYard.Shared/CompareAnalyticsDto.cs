namespace StockYard.Shared;

/// <summary>
/// 按归因类型汇总的统计项。
/// </summary>
/// <remarks>对应计划表 S1.5「按归因类型做趋势统计」与 Sheet5「不要让待定长期挂账」。</remarks>
public class CompareCauseStatDto
{
    /// <summary>归因类型数值；-1 表示尚未归因。</summary>
    public int CauseType { get; set; }

    /// <summary>归因类型中文名。</summary>
    public string CauseText { get; set; } = string.Empty;

    /// <summary>记录条数。</summary>
    public int Count { get; set; }

    /// <summary>平均绝对偏差率（%）。</summary>
    public decimal AvgAbsDiffRate { get; set; }

    /// <summary>最大绝对偏差率（%）。</summary>
    public decimal MaxAbsDiffRate { get; set; }

    /// <summary>占比（0~1）。</summary>
    public decimal Share { get; set; }
}

/// <summary>
/// 待归因 / 挂账项。
/// </summary>
public class ComparePendingDto
{
    /// <summary>对比记录主键，可直接用于归因提交。</summary>
    public long Id { get; set; }

    /// <summary>料堆编号。</summary>
    public string PileNo { get; set; } = string.Empty;

    /// <summary>统计日期。</summary>
    public DateTime StatDate { get; set; }

    /// <summary>偏差率（%）。</summary>
    public decimal DiffRate { get; set; }

    /// <summary>偏差级别（0 正常 / 1 警告 / 2 严重）。</summary>
    public int Level { get; set; }

    /// <summary>已挂账天数。</summary>
    public int PendingDays { get; set; }

    /// <summary>挂账原因说明。</summary>
    public string Reason { get; set; } = string.Empty;
}

/// <summary>
/// 疑似设备问题（连续同向偏移）。
/// </summary>
/// <remarks>计划表 S1.5 验收标准④：连续 3 天同向偏移能自动标记疑似设备问题。</remarks>
public class CompareSuspicionDto
{
    /// <summary>料堆编号。</summary>
    public string PileNo { get; set; } = string.Empty;

    /// <summary>连续同向天数。</summary>
    public int ConsecutiveDays { get; set; }

    /// <summary>偏移方向："偏高" / "偏低"。</summary>
    public string Direction { get; set; } = string.Empty;

    /// <summary>窗口内最大绝对偏差率（%）。</summary>
    public decimal MaxAbsDiffRate { get; set; }

    /// <summary>处置提示。</summary>
    public string Hint { get; set; } = string.Empty;
}

/// <summary>
/// 每日偏差走势点。
/// </summary>
public class CompareDailyPointDto
{
    /// <summary>统计日期。</summary>
    public DateTime Date { get; set; }

    /// <summary>当日对比条数。</summary>
    public int Count { get; set; }

    /// <summary>当日平均绝对偏差率（%）。</summary>
    public decimal AvgAbsDiffRate { get; set; }

    /// <summary>当日严重项条数。</summary>
    public int SevereCount { get; set; }
}

/// <summary>
/// 双库对比分析总览。
/// </summary>
public class CompareAnalyticsDto
{
    /// <summary>统计窗口天数。</summary>
    public int WindowDays { get; set; }

    /// <summary>生成时间（UTC）。</summary>
    public DateTime GeneratedAt { get; set; }

    /// <summary>窗口内对比记录总数。</summary>
    public int TotalCompared { get; set; }

    /// <summary>窗口内偏差项总数（非正常级）。</summary>
    public int TotalDeviated { get; set; }

    /// <summary>尚未完成归因的偏差项数。</summary>
    public int UnassignedCount { get; set; }

    /// <summary>按归因类型统计。</summary>
    public List<CompareCauseStatDto> CauseStats { get; set; } = new();

    /// <summary>待归因 / 待定挂账清单（挂账久的在前）。</summary>
    public List<ComparePendingDto> PendingCauses { get; set; } = new();

    /// <summary>疑似设备问题清单。</summary>
    public List<CompareSuspicionDto> SuspectedDeviceIssues { get; set; } = new();

    /// <summary>今日尚无对比记录的料堆编号。</summary>
    public List<string> MissingTodayPileNos { get; set; } = new();

    /// <summary>每日偏差走势。</summary>
    public List<CompareDailyPointDto> DailyPoints { get; set; } = new();
}
