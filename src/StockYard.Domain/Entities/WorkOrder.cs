using StockYard.Domain.Enums;
using StockYard.Domain.Rules;

namespace StockYard.Domain.Entities;

/// <summary>
/// 作业指令（堆料 / 取料 / 扩堆 / 减堆）。
/// </summary>
/// <remarks>
/// 指令下发后由现场设备回填 <see cref="ActualQty"/> 实际完成量，形成"计划量 - 实际量"配对，
/// 供产量统计与物料日均消耗计算使用。
/// </remarks>
public class WorkOrder
{
    /// <summary>自增主键。</summary>
    public long Id { get; private set; }

    /// <summary>指令单号（业务唯一）。</summary>
    public string OrderNo { get; private set; }

    /// <summary>执行设备/堆取料机编号。</summary>
    public string? MachineNo { get; private set; }

    /// <summary>作业料堆编号。</summary>
    public string? PileNo { get; private set; }

    /// <summary>指令类型。</summary>
    public OrderType OrderType { get; private set; }

    /// <summary>计划作业量（吨）。</summary>
    public decimal PlanQty { get; private set; }

    /// <summary>实际完成量（吨），由设备回填。</summary>
    public decimal ActualQty { get; private set; }

    /// <summary>指令状态。</summary>
    public WorkOrderStatus Status { get; private set; }

    /// <summary>下发人工号。</summary>
    public string? IssuedBy { get; private set; }

    /// <summary>下发时间（UTC）。</summary>
    public DateTime IssuedAt { get; private set; }

    /// <summary>完成时间（UTC），未完成时为 null。</summary>
    public DateTime? FinishedAt { get; private set; }

    /// <summary>
    /// 偏差率（百分数）。由实际量与计划量算出，未配对时为 null。
    /// </summary>
    /// <remarks>对应需求 S3.2.5。口径见 <see cref="WorkOrderMetrics.DeviationRate"/>。</remarks>
    public decimal? DeviationRate { get; private set; }

    /// <summary>
    /// 响应时间（分钟）：完成时间 - 下发时间。未完成时为 null。
    /// </summary>
    /// <remarks>对应需求 S3.2.6。</remarks>
    public int? ResponseMinutes { get; private set; }

    /// <summary>
    /// 超调幅度（比例，保留符号）。正值超调、负值欠量。未配对时为 null。
    /// </summary>
    /// <remarks>对应需求 S3.2.7。</remarks>
    public decimal? SupershootRatio { get; private set; }

    /// <summary>
    /// 偏差原因分类。未配对时为 null。
    /// </summary>
    /// <remarks>对应需求 S3.2.8 与 REQ-025。</remarks>
    public DeviationCauseType? DeviationCause { get; private set; }

    /// <summary>配对到的标定版本号，未配对时为 null。</summary>
    /// <remarks>
    /// 记录它是为了可追溯：实际量是从哪一次标定算出来的，必须能查。
    /// </remarks>
    public string? PairedCalibVer { get; private set; }

    /// <summary>配对到的标定时间，未配对时为 null。</summary>
    public DateTime? PairedCalibAt { get; private set; }


    /// <summary>EF Core 专用无参构造。</summary>
    private WorkOrder()
    {
        OrderNo = string.Empty;
    }

    /// <summary>创建一条作业指令。</summary>
    /// <param name="orderNo">指令单号。</param>
    /// <param name="machineNo">设备编号。</param>
    /// <param name="pileNo">料堆编号。</param>
    /// <param name="orderType">指令类型。</param>
    /// <param name="planQty">计划量。</param>
    /// <param name="issuedBy">下发人工号。</param>
    /// <param name="issuedAt">下发时间。</param>
    public WorkOrder(
        string orderNo,
        string? machineNo,
        string? pileNo,
        OrderType orderType,
        decimal planQty,
        string? issuedBy,
        DateTime issuedAt)
    {
        if (string.IsNullOrWhiteSpace(orderNo))
        {
            throw new ArgumentException("指令单号不能为空。", nameof(orderNo));
        }

        if (planQty < 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(planQty), "计划作业量不能为负数。");
        }

        Id = 0L;
        OrderNo = orderNo;
        MachineNo = machineNo;
        PileNo = pileNo;
        OrderType = orderType;
        PlanQty = planQty;
        ActualQty = 0m;
        Status = WorkOrderStatus.Pending;
        IssuedBy = issuedBy;
        IssuedAt = issuedAt;
        FinishedAt = null;
        DeviationRate = null;
        ResponseMinutes = null;
        SupershootRatio = null;
        DeviationCause = null;
        PairedCalibVer = null;
        PairedCalibAt = null;
    }

    /// <summary>将指令置为执行中。</summary>
    /// <param name="startedAt">开工时间。</param>
    public void MarkInProgress(DateTime startedAt)
    {
        if (Status is WorkOrderStatus.Completed or WorkOrderStatus.Cancelled)
        {
            throw new InvalidOperationException($"指令 {OrderNo} 已处于终态（{Status}），不能再变更为执行中。");
        }

        Status = WorkOrderStatus.InProgress;
    }

    /// <summary>
    /// 回填实际完成量并完成指令。
    /// </summary>
    /// <param name="actualQty">实际完成量。</param>
    /// <param name="finishedAt">完成时间。</param>
    public void Complete(decimal actualQty, DateTime finishedAt)
    {
        if (Status is WorkOrderStatus.Cancelled)
        {
            throw new InvalidOperationException($"指令 {OrderNo} 已取消，不能回填实际量。");
        }

        if (actualQty < 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(actualQty), "实际完成量不能为负数。");
        }

        ActualQty = actualQty;
        Status = WorkOrderStatus.Completed;
        FinishedAt = finishedAt;

        // 手工回填同样要重算三项指标。
        // 之前只在 ApplyPairing 里算，导致"实际量被改成 999、偏差率仍按 85 算"的自相矛盾，
        // 而且 PairedCalibVer 仍声称这个量来自某次标定——溯源链被撒谎。
        DeviationRate = WorkOrderMetrics.DeviationRate(PlanQty, actualQty);
        SupershootRatio = WorkOrderMetrics.SupershootRatio(PlanQty, actualQty);
        ResponseMinutes = WorkOrderMetrics.ResponseMinutes(IssuedAt, finishedAt);

        // 手工回填的量没有标定来源，偏差原因按指标推断，
        // 且必须清掉配对版本——否则会声称这个手工值来自某次标定。
        if (DeviationCause is null)
        {
            DeviationCause = WorkOrderMetrics.InferCause(DeviationRate, SupershootRatio);
        }

        PairedCalibVer = null;
        PairedCalibAt = null;
    }

    /// <summary>
    /// 用标定增量配对完成指令，并计算三项评价指标。
    /// </summary>
    /// <param name="actualQty">由标定增量算出的实际完成量（吨）。</param>
    /// <param name="finishedAt">完成时间。</param>
    /// <param name="calibVer">配对到的标定版本号。</param>
    /// <param name="calibAt">配对到的标定时间。</param>
    /// <param name="deviationCause">偏差原因；为 null 时按指标自动推断。</param>
    /// <remarks>
    /// <para>对应需求 S3.2.4：执行完成后自动匹配该堆最新标定量，
    /// 计算实际完成量与偏差并回填到本指令。</para>
    ///
    /// <para><b>与 <see cref="Complete"/> 的区别</b>：<see cref="Complete"/> 是人工填报实际量
    /// （设备回填场景）；本方法是<b>标定增量自动配对</b>，实际量由台账变化算出。
    /// 两者都写同一组字段，区别只在实际量的来源。</para>
    /// </remarks>
    public void ApplyPairing(
        decimal actualQty,
        DateTime finishedAt,
        string calibVer,
        DateTime calibAt,
        DeviationCauseType? deviationCause = null)
    {
        if (Status is WorkOrderStatus.Cancelled)
        {
            throw new InvalidOperationException($"指令 {OrderNo} 已取消，不能配对回填实际量。");
        }

        if (Status == WorkOrderStatus.Completed)
        {
            throw new InvalidOperationException($"指令 {OrderNo} 已完成，不能重复配对。");
        }

        if (actualQty < 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(actualQty), "实际完成量不能为负数。");
        }

        if (string.IsNullOrWhiteSpace(calibVer))
        {
            throw new ArgumentException("配对必须带标定版本号，否则实际量无法追溯。", nameof(calibVer));
        }

        ActualQty = actualQty;
        Status = WorkOrderStatus.Completed;
        FinishedAt = finishedAt;
        PairedCalibVer = calibVer;
        PairedCalibAt = calibAt;

        DeviationRate = WorkOrderMetrics.DeviationRate(PlanQty, actualQty);
        SupershootRatio = WorkOrderMetrics.SupershootRatio(PlanQty, actualQty);
        ResponseMinutes = WorkOrderMetrics.ResponseMinutes(IssuedAt, finishedAt);
        DeviationCause = deviationCause
            ?? WorkOrderMetrics.InferCause(DeviationRate, SupershootRatio);
    }

    /// <summary>取消指令。</summary>
    public void Cancel()
    {
        if (Status == WorkOrderStatus.Completed)
        {
            throw new InvalidOperationException($"指令 {OrderNo} 已完成，不能取消。");
        }

        Status = WorkOrderStatus.Cancelled;
        FinishedAt = null;
    }
}
