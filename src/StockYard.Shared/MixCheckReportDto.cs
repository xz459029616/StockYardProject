namespace StockYard.Shared;

/// <summary>
/// 余料分布报告（S2.1 验收标准② / REQ-013，作为 S2.2 阈值依据）。
/// </summary>
public class ResidueDistributionDto
{
    public int SampleCount { get; set; }
    public decimal P50 { get; set; }
    public decimal P90 { get; set; }
    public decimal Max { get; set; }
    public decimal Min { get; set; }
    public decimal Average { get; set; }

    /// <summary>传感器波动幅度（相邻样本绝对差的均值，kg）。</summary>
    public decimal Volatility { get; set; }

    /// <summary>当前强制拦截阈值（kg）。</summary>
    public decimal CurrentThresholdKg { get; set; }

    /// <summary>超过当前阈值的样本数。</summary>
    public int OverThresholdCount { get; set; }

    /// <summary>超过当前阈值的样本占比 %。</summary>
    public decimal OverThresholdRate { get; set; }

    /// <summary>依据真实分布建议的阈值（kg）。</summary>
    public decimal SuggestedThresholdKg { get; set; }

    /// <summary>阈值校准建议文案。</summary>
    public string Suggestion { get; set; } = string.Empty;

    /// <summary>统计窗口起始。</summary>
    public DateTime From { get; set; }

    /// <summary>统计窗口结束。</summary>
    public DateTime To { get; set; }
}

/// <summary>豁免次数统计（S2.2 工作内容⑤）。</summary>
public class WaiveStatsDto
{
    public int TotalWaives { get; set; }
    public int DistinctBatches { get; set; }
    public int DistinctOperators { get; set; }

    /// <summary>各批准人豁免次数（"谁批的"可追溯）。</summary>
    public List<WaiveByOperatorDto> ByOperator { get; set; } = new();

    /// <summary>最近豁免记录（含原因）。</summary>
    public List<WaiveRecordDto> RecentRecords { get; set; } = new();

    public DateTime From { get; set; }
    public DateTime To { get; set; }
}

public class WaiveByOperatorDto
{
    public string Operator { get; set; } = string.Empty;
    public int Count { get; set; }
}

public class WaiveRecordDto
{
    public long Id { get; set; }
    public string BatchNo { get; set; } = string.Empty;
    public decimal ResidueQty { get; set; }
    public string WaivedBy { get; set; } = string.Empty;
    public string WaivedReason { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}

/// <summary>防混料阈值校准报告（余料分布 + 豁免统计）。</summary>
public class MixCheckReportDto
{
    public ResidueDistributionDto Distribution { get; set; } = new();
    public WaiveStatsDto Waives { get; set; } = new();
    public DateTime GeneratedAt { get; set; }
}
