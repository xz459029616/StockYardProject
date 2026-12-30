using Microsoft.Extensions.Logging;
using StockYard.Application.Interfaces;
using StockYard.Domain.Entities;
using StockYard.Domain.Enums;
using StockYard.Domain.Rules;

namespace StockYard.Application.Services;

/// <summary>
/// 指令-反馈配对服务。
/// </summary>
/// <remarks>
/// <para>对应需求 S3.2「指令-反馈配对机制」与 REQ-023：指令下发后能自动反馈验证，形成 L2 闭环。</para>
///
/// <para><b>配对逻辑</b>：</para>
/// <list type="number">
///   <item><description>标定落库后，按堆号找出「下发时间早于本次标定、且仍未完成」的指令。</description></item>
///   <item><description>取该堆在本次标定<b>之前</b>的上一条标定，算出吨位增量。</description></item>
///   <item><description>增量绝对值即实际完成量（取料使吨位减少、装料使吨位增加，方向由指令类型决定）。</description></item>
///   <item><description>回填实际量，并计算三项指标：偏差率、响应时间、超调幅度。</description></item>
/// </list>
///
/// <para><b>为什么取绝对值</b>：作业类型决定增减值方向，而"完成量"本身永远是非负的吨数。
/// 方向信息由<b>超调幅度</b>（保留符号）承载，不该混进实际量。</para>
///
/// <para><b>为什么只配对一条</b>：同一堆连续多次标定可能对应多张指令，
/// 但按业务约定<b>一张指令对应一次执行</b>，因此取最早下发的那条未完成指令配对，
/// 避免一条指令被多次标定重复回填。</para>
/// </remarks>
public class WorkOrderPairingService
{
    private readonly IWorkOrderRepository _workOrderRepository;
    private readonly ICalibrationRepository _calibrationRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<WorkOrderPairingService> _logger;

    /// <summary>
    /// 配对实际量相对计划量的最大允许倍数。
    /// </summary>
    /// <remarks>
    /// <para>配对算出的实际量来自"两次标定之间的吨位差"，而标定间隔里可能执行了
    /// <b>多条</b>指令（料堆上一次标定在很久以前、或标定员不按时标定）。
    /// 这时增量会把历史变化全部算到一条指令头上——实测出现过"计划 50t、实际 4955t"
    /// 的荒谬数据，直接污染日报的产量与偏差指标。</para>
    ///
    /// <para>超过 2 倍即判定为"这个增量不属于这条指令"，跳过配对。
    /// 与手工回填路径的 20% 超收容差相比放宽不少，但仍能拦住跨作业的脏数据。</para>
    /// </remarks>
    private const decimal MaxPairingQtyRatio = 2m;

    /// <summary>创建配对服务。</summary>
    /// <param name="workOrderRepository">作业指令仓储。</param>
    /// <param name="calibrationRepository">标定流水仓储。</param>
    /// <param name="unitOfWork">工作单元。</param>
    /// <param name="logger">日志器。</param>
    public WorkOrderPairingService(
        IWorkOrderRepository workOrderRepository,
        ICalibrationRepository calibrationRepository,
        IUnitOfWork unitOfWork,
        ILogger<WorkOrderPairingService> logger)
    {
        _workOrderRepository = workOrderRepository;
        _calibrationRepository = calibrationRepository;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    /// <summary>
    /// 配对结果。
    /// </summary>
    /// <param name="OrderNo">被配对的指令单号；未配对时为 null。</param>
    /// <param name="ActualQty">配对出的实际完成量（吨）；未配对时为 null。</param>
    /// <param name="DeviationRate">偏差率（百分数）。</param>
    /// <param name="ResponseMinutes">响应时间（分钟）。</param>
    /// <param name="SupershootRatio">超调幅度（比例）。</param>
    /// <param name="DeviationCause">偏差原因。</param>
    public sealed record PairingResult(
        string? OrderNo,
        decimal? ActualQty,
        decimal? DeviationRate,
        int? ResponseMinutes,
        decimal? SupershootRatio,
        DeviationCauseType? DeviationCause)
    {
        /// <summary>未配对的结果。</summary>
        public static PairingResult NotPaired => new(null, null, null, null, null, null);
    }

    /// <summary>
    /// 判断标定增量方向与作业指令类型是否一致。
    /// </summary>
    /// <param name="orderType">作业指令类型。</param>
    /// <param name="delta">标定增量（本次吨位 - 上次吨位），带符号。</param>
    /// <returns>方向一致返回 true。</returns>
    /// <remarks>
    /// <para><b>业务口径</b>：</para>
    /// <list type="bullet">
    ///   <item><description><see cref="OrderType.Reclaiming"/>（取料）与 <see cref="OrderType.Reducing"/>（减堆）：吨位应当减少，增量为负。</description></item>
    ///   <item><description><see cref="OrderType.Stocking"/>（堆料）与 <see cref="OrderType.Expanding"/>（扩堆）：吨位应当增加，增量为正。</description></item>
    /// </list>
    ///
    /// <para>方向不符时<b>不配对</b>，而不是取绝对值硬凑——
    /// 否则会把"实际加了料"记成"取了料"，现场按错误方向去排查。</para>
    /// </remarks>
    private static bool IsDirectionConsistent(OrderType orderType, decimal delta)
    {
        return orderType switch
        {
            OrderType.Reclaiming or OrderType.Reducing => delta < 0m,
            OrderType.Stocking or OrderType.Expanding => delta > 0m,
            _ => true
        };
    }

    /// <summary>
    /// 尝试用一条标定记录配对待执行的作业指令。
    /// </summary>
    /// <param name="calibration">刚落库的标定记录。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>配对结果；无候选指令或无法算出增量时返回 <see cref="PairingResult.NotPaired"/>。</returns>
    public async Task<PairingResult> TryPairAsync(
        CalibrationRecord calibration,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(calibration.PileNo))
        {
            return PairingResult.NotPaired;
        }

        // 1) 取该堆在本次标定之前的上一条标定——增量区间由此确定
        var previous = await _calibrationRepository.GetLatestBeforeAsync(
            calibration.PileNo,
            calibration.CreatedAt,
            cancellationToken);

        if (previous is null)
        {
            // 没有上一次标定就无法算增量，不配对（避免把绝对值误当增量）
            _logger.LogInformation(
                "料堆 {PileNo} 无历史标定，无法计算增量，本次标定不触发配对。",
                calibration.PileNo);
            return PairingResult.NotPaired;
        }

        // 2) 候选指令：该堆上所有「未完成 且 下发时间早于本次标定」的指令
        //
        // <para><b>注意业务时序</b>：指令先下、作业后标定，所以指令的下发时间
        // 必然早于"作业前基线标定"，也就落在增量区间之外。
        // 因此候选不能按增量区间来筛，要按"早于本次标定"来筛。</para>
        //
        // <para><b>取最近下发的那条</b>：同一堆上有多张未完成指令时，
        // 最近下发的才最可能对应本次作业。取最早的那条会让一张
        // 很久以前就卡住的指令抢走今天的配对，而今天的真指令永远配不上。</para>
        var candidates = await _workOrderRepository.GetOpenByPileAsync(
            calibration.PileNo,
            calibration.CreatedAt,
            cancellationToken);

        if (candidates.Count == 0)
        {
            return PairingResult.NotPaired;
        }

        var order = candidates.OrderByDescending(x => x.IssuedAt).First();

        // 3) 增量 = 本次标定量 - 上次标定量
        var delta = calibration.Tonnage - previous.Tonnage;

        // 增量为 0 说明这两次标定之间料堆没有任何变化——
        // 操作员很可能还没干活，标定员只是做了一次例行复核。
        // 此时配对会把一条<b>从未执行</b>的指令标记成"已完成、实际量 0"，
        // 偏差率算出 100%，还被归因为"提前离场"，污染日报的产量与偏差指标。
        if (delta == 0m)
        {
            _logger.LogInformation(
                "料堆 {PileNo} 标定增量 = 0（{From} → {To}），不触发配对。",
                calibration.PileNo,
                previous.VersionNo,
                calibration.VersionNo);
            return PairingResult.NotPaired;
        }

        // 4) 方向校验：增量方向必须与指令类型一致
        //
        // <para>取料/减堆指令应当使吨位减少，装料/扩堆指令应当使吨位增加。
        // 方向不符说明这次标定变化不是这条指令造成的（可能是别的作业、
        // 或扫错了堆），此时配对就是把不相关的量算到这条指令头上。</para>
        if (!IsDirectionConsistent(order.OrderType, delta))
        {
            _logger.LogWarning(
                "料堆 {PileNo} 标定增量方向与指令类型不符（指令 {OrderNo}，类型 {OrderType}，增量 {Delta}），跳过配对。",
                calibration.PileNo,
                order.OrderNo,
                order.OrderType,
                delta);
            return PairingResult.NotPaired;
        }

        // 5) 实际完成量取增量的绝对值：
        // 方向已在上一步校验过，这里的绝对值只是去掉符号，量本身恒为正。
        var actualQty = Math.Abs(delta);

        // 6) 上限校验：增量跨了多条指令时不配对
        //
        // 增量 = 两次标定之间的吨位差。这段区间里可能执行了多条指令
        // （料堆上一次标定在很久以前、或标定员不按时标定），
        // 此时增量会把历史变化全部算到这一条指令头上。
        // 实测出现过"计划 50t、实际 4955t"——不拦住就会直接污染日报。
        if (order.PlanQty > 0m && actualQty > order.PlanQty * MaxPairingQtyRatio)
        {
            _logger.LogWarning(
                "料堆 {PileNo} 标定增量 {Delta}t 远超指令 {OrderNo} 的计划量 {Plan}t，"
                + "判定为跨作业增量，跳过配对。",
                calibration.PileNo,
                actualQty,
                order.OrderNo,
                order.PlanQty);
            return PairingResult.NotPaired;
        }

        // 7) 回填并计算三项指标
        order.ApplyPairing(
            actualQty,
            calibration.CreatedAt,
            calibration.VersionNo,
            calibration.CreatedAt);

        // 并发冲突的翻译放在仓储层（Infrastructure）——
        // DbUpdateConcurrencyException 是 EF 的类型，应用层不应依赖 EF。
        await _workOrderRepository.UpdateAsync(order, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "指令-反馈配对成功：{OrderNo}（堆 {PileNo}）实际量 {ActualQty}t，偏差率 {Rate}%，"
            + "响应 {Response}分钟，超调 {Supershoot}，配对版本 {CalibVer}",
            order.OrderNo,
            calibration.PileNo,
            actualQty,
            order.DeviationRate,
            order.ResponseMinutes,
            order.SupershootRatio,
            calibration.VersionNo);

        return new PairingResult(
            order.OrderNo,
            actualQty,
            order.DeviationRate,
            order.ResponseMinutes,
            order.SupershootRatio,
            order.DeviationCause);
    }
}
