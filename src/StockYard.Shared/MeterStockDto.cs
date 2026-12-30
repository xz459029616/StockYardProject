using StockYard.Domain.Enums;

namespace StockYard.Shared;

/// <summary>
/// 计量秤实时读数上报请求（S1.31）。
/// </summary>
/// <remarks>
/// <para>净库存（NetQty）不由调用方传入，服务端按"仓料余量 - 实时减少量"计算，
/// 保证口径唯一（对齐任务表 S1.31）。</para>
/// <para><see cref="ReadingAt"/> 为空时服务端取当前时间；<see cref="StatDate"/> 为空时按采集时刻归属。</para>
/// </remarks>
public class MeterStockRequestDto
{
    /// <summary>堆号（必填）。</summary>
    public string PileNo { get; set; } = string.Empty;

    /// <summary>计量秤设备编号（必填）。</summary>
    public string ScaleNo { get; set; } = string.Empty;

    /// <summary>统计日期（可空，按采集时刻归属）。</summary>
    public DateTime? StatDate { get; set; }

    /// <summary>采集时刻（可空，取服务端当前时间）。</summary>
    public DateTime? ReadingAt { get; set; }

    /// <summary>仓料余量（t）。</summary>
    public decimal StockBalance { get; set; }

    /// <summary>当前实时减少量（t）：正数为取料减少，负数为堆料增加。</summary>
    public decimal RealtimeReduce { get; set; }

    /// <summary>
    /// 本区间净增减量（t）：正数为入料，负数为出料。
    /// 为空时按相邻 NetQty 差分推算；与存量字段可同时提供。
    /// </summary>
    public decimal? DeltaQty { get; set; }

    /// <summary>关联作业批次号（皮带分段/防混料溯源）。</summary>
    public string? BatchNo { get; set; }

    /// <summary>数据来源：Interface/Opc/Manual/Compensated。</summary>
    public string? Source { get; set; }

    /// <summary>数据质量标记；默认正常。</summary>
    public MeterQualityFlag QualityFlag { get; set; } = MeterQualityFlag.Normal;
}

/// <summary>计量秤实时读数响应。</summary>
public class MeterStockResultDto
{
    public long Id { get; set; }
    public string PileNo { get; set; } = string.Empty;
    public string ScaleNo { get; set; } = string.Empty;
    public DateTime StatDate { get; set; }
    public DateTime ReadingAt { get; set; }
    public decimal StockBalance { get; set; }
    public decimal RealtimeReduce { get; set; }
    public decimal NetQty { get; set; }
    public decimal? DeltaQty { get; set; }
    public string? BatchNo { get; set; }
    public string Source { get; set; } = string.Empty;
    public MeterQualityFlag QualityFlag { get; set; }
    public bool IsEffectiveForCompare { get; set; }
    public DateTime CreatedAt { get; set; }
}

/// <summary>批量上报结果（本地队列补传）。</summary>
public class MeterStockBatchResultDto
{
    /// <summary>提交条数。</summary>
    public int Submitted { get; set; }

    /// <summary>成功入库条数。</summary>
    public int Accepted { get; set; }

    /// <summary>重复跳过条数（幂等）。</summary>
    public int Duplicated { get; set; }

    /// <summary>校验失败条数。</summary>
    public int Rejected { get; set; }

    /// <summary>失败明细（最多保留前 20 条）。</summary>
    public List<string> Errors { get; set; } = new();
}

/// <summary>
/// 计量秤取数聚合结果（M1 多秤并行）。
/// </summary>
/// <remarks>
/// <para>同一堆同一采集时刻可能有多台秤同时上报，自动对比不再只取其中一条。</para>
/// <para>无显式 delta_qty 时按同一时刻多条净库存求和；有 delta_qty 时按区间增量积分推算库存。</para>
/// </remarks>
public class MeterAggregateResult
{
    /// <summary>参与双库对比的计量库存（t）。</summary>
    public decimal MeterQty { get; set; }

    /// <summary>取数对应的采集时刻。</summary>
    public DateTime ReadingAt { get; set; }

    /// <summary>参与聚合的读数主键，供追溯。</summary>
    public List<long> ReadingIds { get; set; } = new();

    /// <summary>参与聚合的秤编号。</summary>
    public List<string> ScaleNos { get; set; } = new();

    /// <summary>参与聚合的秤数量。</summary>
    public int ScaleCount { get; set; }

    /// <summary>是否使用了 delta_qty 增量积分口径。</summary>
    public bool UsedDelta { get; set; }
}
