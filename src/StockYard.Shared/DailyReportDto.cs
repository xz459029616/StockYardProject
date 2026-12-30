namespace StockYard.Shared;

/// <summary>
/// 生产日报行。
/// </summary>
/// <remarks>
/// <para>对应需求 A12-01：每行必须携带 <see cref="CalibVer"/>，
/// 可点开追溯到标定版本与关联指令。没有版本号的行等于无法追溯，
/// 出了偏差谁也说不清当时量的是哪一版。</para>
/// </remarks>
public class DailyReportRowDto
{
    /// <summary>料堆编号。</summary>
    public string PileNo { get; set; } = string.Empty;

    /// <summary>物料类型。</summary>
    public string PileType { get; set; } = string.Empty;

    /// <summary>当日体积（m³），取该堆当日最新标定值。</summary>
    public decimal Volume { get; set; }

    /// <summary>当日吨位（t），取该堆当日最新标定值。</summary>
    public decimal Tonnage { get; set; }

    /// <summary>
    /// 标定版本号（必带，用于追溯）。
    /// </summary>
    public string CalibVer { get; set; } = string.Empty;

    /// <summary>该版本对应的标定时间。</summary>
    public DateTime? CalibAt { get; set; }

    /// <summary>当日作业单数。</summary>
    public int WorkOrderCount { get; set; }

    /// <summary>当日计划作业量合计（t）。</summary>
    public decimal PlanQty { get; set; }

    /// <summary>当日实际作业量合计（t），来自标定增量配对。</summary>
    public decimal ActualQty { get; set; }

    /// <summary>
    /// 关联指令号（逗号分隔）。
    /// </summary>
    /// <remarks>行级回填关联指令号，让日报能直接跳到作业详情。</remarks>
    public string? RelatedOrderNos { get; set; }

    /// <summary>偏差率（百分数）；无对比数据时为 null。</summary>
    public decimal? DiffRate { get; set; }

    /// <summary>偏差级别数值（0 正常 / 1 警告 / 2 严重）。</summary>
    public int DiffLevel { get; set; }

    /// <summary>是否偏差项（严重项置顶用）。</summary>
    public bool IsDeviation { get; set; }

    /// <summary>可能原因提示（严重项给可能原因）。</summary>
    public string? PossibleCause { get; set; }
}

/// <summary>
/// 生产日报偏差项。
/// </summary>
/// <remarks>
/// 需求 A12-02：偏差项标红并给可能原因。
/// </remarks>
public class DailyReportDeviationDto
{
    /// <summary>料堆编号。</summary>
    public string PileNo { get; set; } = string.Empty;

    /// <summary>统计日期。</summary>
    public DateTime StatDate { get; set; }

    /// <summary>扫描库数量（t）。</summary>
    public decimal ScanQty { get; set; }

    /// <summary>计量库数量（t）。</summary>
    public decimal MeterQty { get; set; }

    /// <summary>差异量（t）。</summary>
    public decimal DiffQty { get; set; }

    /// <summary>偏差率（百分数）。</summary>
    public decimal DiffRate { get; set; }

    /// <summary>偏差级别数值。</summary>
    public int Level { get; set; }

    /// <summary>偏差级别中文。</summary>
    public string LevelText { get; set; } = string.Empty;

    /// <summary>已登记的归因类型。</summary>
    public string? CauseType { get; set; }

    /// <summary>已登记的归因说明。</summary>
    public string? CauseNote { get; set; }

    /// <summary>处理人。</summary>
    public string? HandledBy { get; set; }

    /// <summary>
    /// 可能原因提示（未归因时给出）。
    /// </summary>
    /// <remarks>
    /// 按偏差方向给提示：超调多半是参数给多了，欠量多半是没干完或计量偏低。
    /// 只作提示，不作为结论——真因要现场确认。
    /// </remarks>
    public string? PossibleCause { get; set; }
}

/// <summary>
/// 生产日报。
/// </summary>
/// <remarks>
/// 对应需求 A12：汇总台账日数据 + 作业执行数据 + 偏差清单。
/// </remarks>
public class DailyReportDto
{
    /// <summary>报表日期（当天 00:00:00）。</summary>
    public DateTime StatDate { get; set; }

    /// <summary>生成时间。</summary>
    public DateTime GeneratedAt { get; set; }

    /// <summary>
    /// 数据截止时间。
    /// </summary>
    /// <remarks>
    /// 需求 A12-02 要求"按日期取数，跨源对齐时间口径"。
    /// 三个数据源（台账/作业/对比）各有时区与取数时点差异，
    /// 显式给出截止时间，前端才能说清"这份日报截至几点"。
    /// </remarks>
    public DateTime DataCutoffAt { get; set; }

    /// <summary>日报行集合。</summary>
    public List<DailyReportRowDto> Rows { get; set; } = new();

    /// <summary>偏差清单（严重项在前）。</summary>
    public List<DailyReportDeviationDto> Deviations { get; set; } = new();

    /// <summary>当日作业单总数。</summary>
    public int TotalWorkOrders { get; set; }

    /// <summary>当日完成作业单数（已配对）。</summary>
    public int CompletedWorkOrders { get; set; }

    /// <summary>当日计划作业量合计（t）。</summary>
    public decimal TotalPlanQty { get; set; }

    /// <summary>当日实际作业量合计（t）。</summary>
    public decimal TotalActualQty { get; set; }

    /// <summary>
    /// 整体偏差率（百分数）；无计划量时为 null。
    /// </summary>
    public decimal? OverallDeviationRate { get; set; }

    /// <summary>
    /// 指令配对成功率（0~1）。
    /// </summary>
    /// <remarks>
    /// 需求 W10「闭环指标周报」要用它衡量闭环质量：
    /// 当日完成的作业单里，有多少条真正通过标定增量配上了。
    /// </remarks>
    public decimal PairingSuccessRate { get; set; }

    /// <summary>是否生成成功（失败时保留上次成功日报并标注）。</summary>
    public bool Success { get; set; } = true;

    /// <summary>失败时的说明。</summary>
    public string? Message { get; set; }
}
