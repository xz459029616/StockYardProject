namespace StockYard.Shared;

/// <summary>
/// 报表硬校验的待处理项。
/// </summary>
/// <remarks>
/// 计划表 S4.3：校验结果生成待处理项，且待处理项可追溯到具体报表行。
/// 因此每条都携带 PileNo / CalibVer / RelatedOrderNos。
/// </remarks>
public class ReportValidationIssueDto
{
    /// <summary>规则类别：conservation / bounds / anomaly。</summary>
    public string RuleType { get; set; } = string.Empty;

    /// <summary>规则名称。</summary>
    public string RuleText { get; set; } = string.Empty;

    /// <summary>级别：1 提示 / 2 警告 / 3 严重。</summary>
    public int Level { get; set; }

    /// <summary>料堆编号（报表行定位）。</summary>
    public string PileNo { get; set; } = string.Empty;

    /// <summary>该行对应的标定版本号。</summary>
    public string CalibVer { get; set; } = string.Empty;

    /// <summary>该行关联指令号。</summary>
    public string? RelatedOrderNos { get; set; }

    /// <summary>问题说明。</summary>
    public string Message { get; set; } = string.Empty;

    /// <summary>实际值。</summary>
    public decimal? ActualValue { get; set; }

    /// <summary>阈值。</summary>
    public decimal? Threshold { get; set; }
}

/// <summary>
/// 硬校验使用的参数（返回给前端展示，避免"参数不明"的黑盒判定）。
/// </summary>
public class ReportValidationConfigDto
{
    /// <summary>守恒校验容差（%）。</summary>
    public decimal ConservationTolerancePercent { get; set; }

    /// <summary>单堆吨位上限（t）。</summary>
    public decimal MaxTonnage { get; set; }

    /// <summary>单堆体积上限（m³）。</summary>
    public decimal MaxVolume { get; set; }

    /// <summary>偏差率绝对值上限（%）。</summary>
    public decimal MaxDiffRatePercent { get; set; }

    /// <summary>异常值：偏离历史均值超过该百分比（%）。</summary>
    public decimal AnomalyDeviationPercent { get; set; }

    /// <summary>异常值判定的历史窗口天数。</summary>
    public int HistoryWindowDays { get; set; }
}

/// <summary>
/// 日报硬规则校验结果。
/// </summary>
/// <remarks>
/// 计划表 Sheet5 明确：报表校验是确定性问题，用规则引擎而非大模型，准确率 100%。
/// 因此这里只做确定性判定，不做任何推断或概率判断。
/// </remarks>
public class ReportValidationDto
{
    /// <summary>被校验的报表日期。</summary>
    public DateTime StatDate { get; set; }

    /// <summary>生成时间（UTC）。</summary>
    public DateTime GeneratedAt { get; set; }

    /// <summary>是否通过（无警告级及以上问题）。</summary>
    public bool Passed { get; set; }

    /// <summary>规则总数。</summary>
    public int TotalRules { get; set; }

    /// <summary>通过的规则数。</summary>
    public int PassedRules { get; set; }

    /// <summary>命中问题的规则数。</summary>
    public int FailedRules { get; set; }

    /// <summary>待处理项总数。</summary>
    public int TotalIssues { get; set; }

    /// <summary>待处理项（严重项在前）。</summary>
    public List<ReportValidationIssueDto> Issues { get; set; } = new();

    /// <summary>本次校验使用的参数。</summary>
    public ReportValidationConfigDto Config { get; set; } = new();
}
