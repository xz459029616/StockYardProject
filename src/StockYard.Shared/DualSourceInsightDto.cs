namespace StockYard.Shared;

/// <summary>
/// 标定（体积+密度）与皮带秤（实时增减料）双源核对结果。
/// </summary>
/// <remarks>
/// 两路数据语义不同，不能直接比大小：
/// <list type="number">
///   <item>标定是存量：每小时给出料堆体积、吨位，密度 = 吨位 / 体积。</item>
///   <item>皮带秤是增量：某一时刻入料/出料多少吨，需按时间积分。</item>
/// </list>
/// 本 DTO 用「基线标定吨位 + 区间增量累计」推算库存，再与下一轮标定吨位核对。
/// </remarks>
public class DualSourceInsightDto
{
    public DateTime GeneratedAt { get; set; }
    public DateTime From { get; set; }
    public DateTime To { get; set; }
    public List<DualSourcePileDto> Piles { get; set; } = new();
    public DualSourceHealthDto Health { get; set; } = new();
}

/// <summary>单堆双源核对明细。</summary>
public class DualSourcePileDto
{
    public string PileNo { get; set; } = string.Empty;
    public string? PileType { get; set; }

    /// <summary>堆号是否在料堆台账中存在。不存在时无法与标定对齐。</summary>
    public bool IsKnownPile { get; set; }

    /// <summary>基线标定（窗口开始前最近一次）。</summary>
    public DualSourceCalibrationDto? Baseline { get; set; }

    /// <summary>窗口内最新（或最近）一次标定。</summary>
    public DualSourceCalibrationDto? LatestCalibration { get; set; }

    /// <summary>区间皮带秤有效增量累计（t）。</summary>
    public decimal CumulativeDelta { get; set; }

    /// <summary>有效读数条数。</summary>
    public int ReadingCount { get; set; }

    /// <summary>被质量标记剔除的读数条数。</summary>
    public int AbnormalReadingCount { get; set; }

    /// <summary>推算库存 = 基线吨位 + 增量累计。</summary>
    public decimal? PredictedQty { get; set; }

    /// <summary>核对库存（下一轮标定吨位；无新标定时为台账当前吨位）。</summary>
    public decimal? ActualQty { get; set; }

    /// <summary>核对来源说明。</summary>
    public string ActualSource { get; set; } = string.Empty;

    public decimal? DiffQty { get; set; }

    /// <summary>偏差率（%），以推算库存为分母。</summary>
    public decimal? DiffRate { get; set; }

    /// <summary>OK / 未匹配台账 / 缺少基线标定 / 无有效皮带秤读数 / 含异常剔除 / 缺少核对标定。</summary>
    public string Status { get; set; } = string.Empty;

    public string Note { get; set; } = string.Empty;

    /// <summary>逐轮标定核对明细：每来一次标定，就和上一轮之间的皮带秤增量核一次。</summary>
    public List<DualSourceCheckDto> Checks { get; set; } = new();

    /// <summary>时间轴点：标定快照 + 皮带秤推算点，供前端画对比曲线。</summary>
    public List<DualSourcePointDto> Points { get; set; } = new();
}

/// <summary>
/// 相邻两轮标定之间的核对（一次标定 = 一条）。
/// </summary>
public class DualSourceCheckDto
{
    /// <summary>上一轮标定时刻（增量起点）。</summary>
    public DateTime BaselineAt { get; set; }

    /// <summary>上一轮标定吨位（推算起点）。</summary>
    public decimal BaselineTonnage { get; set; }

    /// <summary>本轮标定时刻（扫描时刻，本地时间）。</summary>
    public DateTime CalibrationAt { get; set; }

    /// <summary>本轮结果入库时刻（扫描时刻 + 延迟）。</summary>
    public DateTime ResultAt { get; set; }

    /// <summary>采样时刻是否来自定时任务批次号。</summary>
    public bool ScanAtTrusted { get; set; }

    public string VersionNo { get; set; } = string.Empty;

    /// <summary>本轮标定体积（m³）。</summary>
    public decimal Volume { get; set; }

    /// <summary>本轮堆积密度 t/m³。</summary>
    public decimal? Density { get; set; }

    /// <summary>两轮标定之间的皮带秤增量累计（t）。</summary>
    public decimal DeltaQty { get; set; }

    /// <summary>参与本段积分的有效读数条数。</summary>
    public int ReadingCount { get; set; }

    /// <summary>
    /// 本段按 5 分钟粒度、1 小时标定周期应有的读数条数（正常 12 条）。
    /// 实际条数明显少于它时说明皮带秤上报有缺口。
    /// </summary>
    public int ExpectedReadingCount { get; set; }

    /// <summary>有效读数条数是否明显不足（少于应有条数的一半）。</summary>
    public bool ReadingGap { get; set; }

    /// <summary>本段被剔除的异常读数条数。</summary>
    public int AbnormalReadingCount { get; set; }

    /// <summary>推算库存 = BaselineTonnage + DeltaQty。</summary>
    public decimal PredictedQty { get; set; }

    /// <summary>核对库存 = 本轮标定吨位。</summary>
    public decimal ActualQty { get; set; }

    /// <summary>偏差量 = ActualQty - PredictedQty。</summary>
    public decimal DiffQty { get; set; }

    /// <summary>偏差率（%）= DiffQty / PredictedQty × 100。</summary>
    public decimal? DiffRate { get; set; }

    public string Note { get; set; } = string.Empty;
}

/// <summary>标定快照（体积 / 吨位 / 密度）。</summary>
public class DualSourceCalibrationDto
{
    public long Id { get; set; }
    public string VersionNo { get; set; } = string.Empty;
    /// <summary>
    /// 标定采样时刻（扫描仪真正扫描料堆的时刻，本地时间）。
    /// 定时标定时从 scan_no 的 SCANyyyyMMddHHmmss 前缀解析；人工标定无批次号时等于入库时刻。
    /// 双源核对的分段边界一律用这个时刻，绝不用结果入库时刻。
    /// </summary>
    public DateTime AtLocal { get; set; }

    /// <summary>结果入库时刻（= 采样时刻 + 结果延迟，通常 10 分钟）。</summary>
    public DateTime ResultAtLocal { get; set; }

    /// <summary>采样时刻是否可信任（来自定时任务批次号）。false 表示只能按入库时刻近似。</summary>
    public bool ScanAtTrusted { get; set; }

    public decimal Volume { get; set; }
    public decimal Tonnage { get; set; }

    /// <summary>堆积密度 t/m³ = 吨位 / 体积。</summary>
    public decimal? Density { get; set; }
}

/// <summary>双源核对时间轴点。</summary>
public class DualSourcePointDto
{
    public DateTime At { get; set; }

    /// <summary>calibration / meter。</summary>
    public string Kind { get; set; } = string.Empty;

    public decimal? CalibrationQty { get; set; }
    public decimal? Density { get; set; }
    public decimal? PredictedQty { get; set; }
    public decimal? Delta { get; set; }
}

/// <summary>双源数据健康度（让前端能分辨「结果没问题」和「压根没数据」）。</summary>
public class DualSourceHealthDto
{
    public int MeterReadingCount { get; set; }
    public int AbnormalReadingCount { get; set; }
    public int CalibrationCountInWindow { get; set; }

    /// <summary>皮带秤上报周期（分钟），当前 5 分钟。</summary>
    public int BeltIntervalMinutes { get; set; } = 5;

    /// <summary>标定扫描周期（分钟），当前 60 分钟。</summary>
    public int CalibrationIntervalMinutes { get; set; } = 60;

    /// <summary>扫描出结果延迟（分钟），当前 10 分钟。</summary>
    public int CalibrationResultDelayMinutes { get; set; } = 10;

    /// <summary>当前时标模型说明，便于现场核对分段边界。</summary>
    public string TimingNote { get; set; } = string.Empty;

    public DateTime? LastCalibrationAtLocal { get; set; }
    public List<string> UnmatchedPileNos { get; set; } = new();
    public List<string> RecentCalibTaskErrors { get; set; } = new();

    /// <summary>给现场看的一句话结论。</summary>
    public string Message { get; set; } = string.Empty;
}
