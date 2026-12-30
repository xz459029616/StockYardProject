using StockYard.Domain.Enums;

namespace StockYard.Shared;

/// <summary>
/// 作业指令 DTO。
/// </summary>
public class WorkOrderDto
{
    /// <summary>指令主键。</summary>
    public long Id { get; set; }

    /// <summary>指令单号。</summary>
    public string OrderNo { get; set; } = string.Empty;

    /// <summary>设备编号。</summary>
    public string? MachineNo { get; set; }

    /// <summary>料堆编号。</summary>
    public string? PileNo { get; set; }

    /// <summary>指令类型。</summary>
    public OrderType OrderType { get; set; }

    /// <summary>计划作业量（吨）。</summary>
    public decimal PlanQty { get; set; }

    /// <summary>实际完成量（吨）。</summary>
    public decimal ActualQty { get; set; }

    /// <summary>指令状态。</summary>
    public WorkOrderStatus Status { get; set; }

    /// <summary>下发人。</summary>
    public string? IssuedBy { get; set; }

    /// <summary>下发时间。</summary>
    public DateTime IssuedAt { get; set; }

    /// <summary>完成时间。</summary>
    public DateTime? FinishedAt { get; set; }

    // ---------- 三项评价指标（需求 S3.2.5 / S3.2.6 / S3.2.7） ----------

    /// <summary>
    /// 偏差率（百分数）：|实际量 - 计划量| ÷ 计划量 × 100。未配对时为 null。
    /// </summary>
    /// <remarks>衡量"干得准不准"。</remarks>
    public decimal? DeviationRate { get; set; }

    /// <summary>
    /// 响应时间（分钟）：完成时间 - 下发时间。未配对时为 null。
    /// </summary>
    /// <remarks>衡量"响应快不快"。</remarks>
    public int? ResponseMinutes { get; set; }

    /// <summary>
    /// 超调幅度（比例，保留符号）：(实际量 - 计划量) ÷ 计划量。未配对时为 null。
    /// </summary>
    /// <remarks>正值超调、负值欠量。衡量"干过头没有"。</remarks>
    public decimal? SupershootRatio { get; set; }

    /// <summary>
    /// 偏差原因分类。未配对时为 null。
    /// </summary>
    /// <remarks>
    /// 对应需求 S3.2.8 与 REQ-025：区分控制精度问题（参数错）
    /// 与执行环境问题（传感器抖动 / 提前离场 / 形态异常）。
    /// </remarks>
    public DeviationCauseType? DeviationCause { get; set; }

    /// <summary>偏差原因中文文案（便于前端直接展示）。</summary>
    public string? DeviationCauseLabel { get; set; }

    /// <summary>配对到的标定版本号；未配对时为 null。</summary>
    /// <remarks>用于追溯实际量是从哪次标定算出来的。</remarks>
    public string? PairedCalibVer { get; set; }
}

/// <summary>
/// 作业指令下发请求 DTO。
/// </summary>
public class CreateWorkOrderRequestDto
{
    /// <summary>指令单号；为空时由服务端生成。</summary>
    public string? OrderNo { get; set; }

    /// <summary>设备编号。</summary>
    public string? MachineNo { get; set; }

    /// <summary>料堆编号。</summary>
    public string? PileNo { get; set; }

    /// <summary>指令类型。</summary>
    public OrderType OrderType { get; set; }

    /// <summary>计划作业量（吨）。</summary>
    public decimal PlanQty { get; set; }

    /// <summary>下发人；为空时取当前登录用户。</summary>
    public string? IssuedBy { get; set; }
}

/// <summary>
/// 实际量回填请求 DTO。
/// </summary>
public class CompleteWorkOrderRequestDto
{
    /// <summary>指令主键。</summary>
    public long Id { get; set; }

    /// <summary>实际完成量（吨）。</summary>
    public decimal ActualQty { get; set; }

    /// <summary>完成时间；为空时取服务端当前时间。</summary>
    public DateTime? FinishedAt { get; set; }
}
