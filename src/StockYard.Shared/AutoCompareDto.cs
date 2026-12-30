using StockYard.Domain.Enums;

namespace StockYard.Shared;

/// <summary>自动双库对比请求。</summary>
public class AutoCompareRequestDto
{
    /// <summary>统计日期；为空取当天。</summary>
    public DateTime? StatDate { get; set; }

    /// <summary>计量数据截止时点；为空取统计日 23:59:59.999（统一统计时点，P3/R12）。</summary>
    public DateTime? CutoffAt { get; set; }

    /// <summary>仅对比指定堆；为空对比台账全部堆。</summary>
    public string? PileNo { get; set; }
}

/// <summary>自动双库对比结果条目。</summary>
public class AutoCompareItemDto
{
    public string PileNo { get; set; } = string.Empty;
    public decimal ScanQty { get; set; }
    public decimal MeterQty { get; set; }
    public decimal DiffRate { get; set; }
    public CompareLevel Level { get; set; }

    /// <summary>使用的计量读数主键（可追溯到具体采集记录）。</summary>
    public long MeterReadingId { get; set; }

    /// <summary>使用的计量采集时刻。</summary>
    public DateTime MeterReadingAt { get; set; }

    /// <summary>参与聚合的秤数量（M1 多秤并行）。</summary>
    public int MeterScaleCount { get; set; }

    /// <summary>是否使用 delta_qty 增量积分口径（M1）。</summary>
    public bool MeterUsedDelta { get; set; }

    /// <summary>生成的对比记录主键；0 表示未落库。</summary>
    public long CompareId { get; set; }
}

/// <summary>自动双库对比汇总结果。</summary>
public class AutoCompareResultDto
{
    public DateTime StatDate { get; set; }
    public DateTime CutoffAt { get; set; }
    public int TotalPiles { get; set; }

    /// <summary>成功对比的记录。</summary>
    public List<AutoCompareItemDto> Compared { get; set; } = new();

    /// <summary>无有效计量数据的堆（跳过，不造假）。</summary>
    public List<string> SkippedNoMeterData { get; set; } = new();

    /// <summary>无扫描数据/未标定的堆（跳过）。</summary>
    public List<string> SkippedNoScanData { get; set; } = new();

    /// <summary>当日已对比过的堆（幂等跳过）。</summary>
    public List<string> SkippedAlreadyCompared { get; set; } = new();

    /// <summary>对比失败的明细。</summary>
    public List<string> Failed { get; set; } = new();
}
