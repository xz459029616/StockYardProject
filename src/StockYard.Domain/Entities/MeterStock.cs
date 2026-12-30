using StockYard.Domain.Enums;

namespace StockYard.Domain.Entities;

/// <summary>
/// 计量秤实时库存读数（第二张对比源表，只增不改）。
/// </summary>
/// <remarks>
/// <para>本实体是双库对比的"计量库存"一路数据源（inventory_compare.meter_qty），
/// 对应任务 S1.31：计量秤实时入库（仓料余量 - 当前实时减少的料）。</para>
/// <para><strong>只增不改</strong>：与 calib_record 一致，实时采集流水一旦落库不提供 Update 路径；
/// 断电补偿/异常剔除通过新增带不同 <see cref="QualityFlag"/> 的记录表达，而不是改写原记录。</para>
/// <para><strong>净库存口径</strong>：<see cref="NetQty"/> = <see cref="StockBalance"/> - <see cref="RealtimeReduce"/>，
/// 由构造函数计算，禁止调用方自行传入，保证口径唯一。</para>
/// </remarks>
public class MeterStock
{
    /// <summary>自增主键。</summary>
    public long Id { get; private set; }

    /// <summary>堆号，与 calib_record / stockpile 对齐，是双库对比的对齐维度。</summary>
    public string PileNo { get; private set; }

    /// <summary>计量秤设备编号（P5：多秤区分）。</summary>
    public string ScaleNo { get; private set; }

    /// <summary>统计日期，与 inventory_compare.stat_date 对齐（P3 统计时点）。</summary>
    public DateTime StatDate { get; private set; }

    /// <summary>采集时刻（交接班时点）。</summary>
    public DateTime ReadingAt { get; private set; }

    /// <summary>仓料余量（t，计量秤原始读数）。</summary>
    public decimal StockBalance { get; private set; }

    /// <summary>当前实时减少量（t）：正数为取料减少，负数为堆料增加。</summary>
    public decimal RealtimeReduce { get; private set; }

    /// <summary>净库存（t）= 仓料余量 - 实时减少量，即双库对比的 meter_qty。</summary>
    public decimal NetQty { get; private set; }

    /// <summary>
    /// 本区间净增减量（t）：正数为入料，负数为出料。
    /// </summary>
    /// <remarks>
    /// 皮带秤定时上传既可能是「仓料余量 - 实时减少量」的存量快照，也可能是
    /// 「某一时刻多了/少了多少料」的区间增量。存量走 <see cref="NetQty"/>，
    /// 增量走本字段；为空时由调用方按相邻 NetQty 差分推算，兼容历史数据。
    /// </remarks>
    public decimal? DeltaQty { get; private set; }

    /// <summary>关联作业批次号（皮带分段/防混料溯源，R11）。</summary>
    public string? BatchNo { get; private set; }

    /// <summary>数据来源：Interface/Opc/Manual/Compensated（P5 协议标识）。</summary>
    public string Source { get; private set; }

    /// <summary>数据质量标记。</summary>
    public MeterQualityFlag QualityFlag { get; private set; }

    /// <summary>入库时间（UTC）。</summary>
    public DateTime CreatedAt { get; private set; }

    /// <summary>EF Core 专用无参构造。</summary>
    private MeterStock()
    {
        PileNo = string.Empty;
        ScaleNo = string.Empty;
        Source = string.Empty;
    }

    /// <summary>创建一条计量秤实时库存读数。</summary>
    public MeterStock(
        string pileNo,
        string scaleNo,
        DateTime statDate,
        DateTime readingAt,
        decimal stockBalance,
        decimal realtimeReduce,
        string? batchNo,
        string source,
        MeterQualityFlag qualityFlag,
        DateTime createdAt,
        decimal? deltaQty = null)
    {
        if (string.IsNullOrWhiteSpace(pileNo))
        {
            throw new ArgumentException("堆号不能为空。", nameof(pileNo));
        }

        if (string.IsNullOrWhiteSpace(scaleNo))
        {
            throw new ArgumentException("计量秤编号不能为空。", nameof(scaleNo));
        }

        if (stockBalance < 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(stockBalance), "仓料余量不能为负数。");
        }

        // M1：实时减少量允许为负，负数表示堆料增加；净库存仍按 仓料余量 - 实时减少量 计算。
        var netQty = stockBalance - realtimeReduce;
        if (netQty < 0m)
        {
            throw new ArgumentOutOfRangeException(
                nameof(realtimeReduce), "实时减少量大于仓料余量，净库存为负，数据异常。");
        }

        PileNo = pileNo;
        ScaleNo = scaleNo;
        StatDate = statDate.Date;
        ReadingAt = readingAt;
        StockBalance = stockBalance;
        RealtimeReduce = realtimeReduce;
        NetQty = netQty;
        DeltaQty = deltaQty;
        BatchNo = string.IsNullOrWhiteSpace(batchNo) ? null : batchNo;
        Source = string.IsNullOrWhiteSpace(source) ? "Interface" : source;
        QualityFlag = qualityFlag;
        CreatedAt = createdAt;
    }

    /// <summary>该读数是否有效（可参与双库对比）。异常剔除的记录不参与。</summary>
    public bool IsEffectiveForCompare => QualityFlag != MeterQualityFlag.Abnormal;
}
