using StockYard.Domain.Enums;

namespace StockYard.Shared;

/// <summary>标定异常波动检测记录（S1.4）。</summary>
public class CalibrationAnomalyDto
{
    public long Id { get; set; }
    public string PileNo { get; set; } = string.Empty;
    public string VersionNo { get; set; } = string.Empty;
    public string? PrevVersionNo { get; set; }
    public decimal CurrentVolume { get; set; }
    public decimal? PrevVolume { get; set; }
    public decimal? ChangeRate { get; set; }
    public AnomalyLevel Level { get; set; }
    public bool TrendFlag { get; set; }
    public RecheckStatus RecheckStatus { get; set; }
    public string? RecheckBy { get; set; }
    public DateTime? RecheckAt { get; set; }
    public string? RecheckNote { get; set; }
    public string? Reason { get; set; }
    public DateTime CreatedAt { get; set; }
}

/// <summary>复核 / 豁免提交请求。</summary>
public class AnomalyRecheckRequestDto
{
    public long Id { get; set; }

    /// <summary>复核人（或批准人），必填——"谁在何时"可追溯。</summary>
    public string Reviewer { get; set; } = string.Empty;

    public string Note { get; set; } = string.Empty;

    /// <summary>true 表示豁免放行（须上级确认），false 表示普通复核。</summary>
    public bool Waive { get; set; }
}

/// <summary>异常波动检测汇总看板。</summary>
public class AnomalySummaryDto
{
    public int Total { get; set; }
    public int WarningCount { get; set; }
    public int BlockCount { get; set; }
    public int PendingRecheckCount { get; set; }
    public int TrendCount { get; set; }

    /// <summary>阈值配置快照，便于现场核对判定依据。</summary>
    public decimal WarningPercent { get; set; }
    public decimal BlockPercent { get; set; }
    public int TrendWindow { get; set; }
    public decimal TrendCumulativePercent { get; set; }
}

/// <summary>参数调优记录（S3.3）。</summary>
public class TuningRecordDto
{
    public long Id { get; set; }
    public string Scene { get; set; } = string.Empty;
    public string? PileNo { get; set; }
    public int? OrderType { get; set; }
    public string OldParamsJson { get; set; } = string.Empty;
    public string NewParamsJson { get; set; } = string.Empty;
    public string Reason { get; set; } = string.Empty;
    public string AdjustedBy { get; set; } = string.Empty;
    public string? ActualEffectJson { get; set; }
    public string? Conclusion { get; set; }
    public string? RelatedOrderNo { get; set; }
    public DateTime CreatedAt { get; set; }
}

/// <summary>新建调参记录请求。</summary>
public class TuningCreateRequestDto
{
    public string Scene { get; set; } = string.Empty;
    public string? PileNo { get; set; }
    public int? OrderType { get; set; }
    public string OldParamsJson { get; set; } = string.Empty;
    public string NewParamsJson { get; set; } = string.Empty;
    public string Reason { get; set; } = string.Empty;
    public string AdjustedBy { get; set; } = string.Empty;
    public string? RelatedOrderNo { get; set; }
}

/// <summary>调参效果复盘请求。</summary>
public class TuningEffectRequestDto
{
    public long Id { get; set; }
    public string EffectJson { get; set; } = string.Empty;
    public string Conclusion { get; set; } = string.Empty;
}

/// <summary>按场景的效果统计行。</summary>
public class TuningSceneStatDto
{
    public string Scene { get; set; } = string.Empty;
    public int Total { get; set; }
    public int Effective { get; set; }
    public int Ineffective { get; set; }
    public int Pending { get; set; }
    public decimal EffectiveRate { get; set; }
}

/// <summary>调参台账统计。</summary>
public class TuningStatsDto
{
    public int Total { get; set; }
    public List<TuningSceneStatDto> Scenes { get; set; } = new();
}

/// <summary>生成扩堆减堆建议的请求。</summary>
public class GenerateAdviceRequestDto
{
    /// <summary>各堆日均消耗量（t/天）。前期可模拟；现场接通排程后替换。</summary>
    public Dictionary<string, decimal>? DailyUseTons { get; set; }

    /// <summary>仅生成指定堆；为空生成全部台账堆。</summary>
    public string? PileNo { get; set; }

    /// <summary>生成人（留痕用）。</summary>
    public string? DecidedBy { get; set; }
}

/// <summary>参数调优结论文案（与领域结论保持一致）。</summary>
public static class TuningConclusions
{
    public const string Pending = "待观察";
    public const string Effective = "有效";
    public const string Ineffective = "无效";
}

/// <summary>扩堆减堆建议状态（S2.7）。</summary>
public class PileAdviceDto
{
    public long Id { get; set; }
    public string PileNo { get; set; } = string.Empty;
    public int AdviceType { get; set; }
    public decimal CurrentTonnage { get; set; }
    public decimal SuggestedQty { get; set; }
    public decimal? AvailableDays { get; set; }
    public string Reason { get; set; } = string.Empty;
    public string? BasisJson { get; set; }
    public AdviceStatus Status { get; set; }
    public string? DecidedBy { get; set; }
    public DateTime? DecidedAt { get; set; }
    public DateTime CreatedAt { get; set; }
}

/// <summary>建议决策请求（人工确认，绝不自动下发）。</summary>
public class AdviceDecisionRequestDto
{
    public long Id { get; set; }

    /// <summary>决策人，必填。</summary>
    public string DecidedBy { get; set; } = string.Empty;

    /// <summary>true 采纳，false 忽略。</summary>
    public bool Accepted { get; set; }
}

/// <summary>建议采纳率统计（S2.7 验收：&gt;70%）。</summary>
public class AdviceStatsDto
{
    public int Total { get; set; }
    public int Pending { get; set; }
    public int Accepted { get; set; }
    public int Ignored { get; set; }

    /// <summary>采纳率 % = 已采纳 /（已采纳 + 已忽略）。</summary>
    public decimal AdoptionRate { get; set; }
}
