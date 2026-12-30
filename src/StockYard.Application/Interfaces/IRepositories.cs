using StockYard.Domain.Entities;
using StockYard.Domain.Enums;

namespace StockYard.Application.Interfaces;

/// <summary>
/// 标定流水仓储。
/// </summary>
/// <remarks>
/// <strong>本接口刻意不提供任何 Update / Delete 方法</strong>，从接口契约层面保证标定流水"只增不改"。
/// 唯一键 (PileNo, VersionNo) 由数据库索引 uk_ver 兜底。
/// </remarks>
public interface ICalibrationRepository
{
    /// <summary>新增一条标定流水（只增）。</summary>
    /// <param name="record">标定流水实体。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>新增记录的主键。</returns>
    Task<long> AddAsync(CalibrationRecord record, CancellationToken cancellationToken = default);

    /// <summary>按主键查询。</summary>
    /// <param name="id">主键。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>标定流水；不存在时返回 null。</returns>
    Task<CalibrationRecord?> GetByIdAsync(long id, CancellationToken cancellationToken = default);

    /// <summary>按料堆编号与版本号查询。</summary>
    /// <param name="pileNo">料堆编号。</param>
    /// <param name="versionNo">版本号。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>标定流水；不存在时返回 null。</returns>
    Task<CalibrationRecord?> GetByVersionAsync(string pileNo, string versionNo, CancellationToken cancellationToken = default);

    /// <summary>
    /// 判断某料堆是否已存在指定扫描单号的标定记录。
    /// </summary>
    /// <remarks>
    /// 定时抓取失败重试时用它做幂等检查：避免同一批第三方数据被重复写入 calib_record。
    /// </remarks>
    Task<bool> ExistsByScanNoAsync(string pileNo, string scanNo, CancellationToken cancellationToken = default);

    /// <summary>查询某时间区间内的标定记录（按时间倒序）。</summary>
    /// <param name="fromUtc">起始时间（UTC，含）。</param>
    /// <param name="toUtc">结束时间（UTC，不含）。</param>
    /// <param name="pileNo">料堆编号；为空表示不限。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>区间内的标定记录。</returns>
    /// <remarks>
    /// 日报按日汇总时用它把过滤下推到数据库——否则只能取"最新 N 条"再在内存里按天筛，
    /// 历史日期会查不到数据（库里超过 N 条记录后，更早的日期全为空）。
    /// </remarks>
    Task<List<CalibrationRecord>> GetByPeriodAsync(
        DateTime fromUtc,
        DateTime toUtc,
        string? pileNo = null,
        CancellationToken cancellationToken = default);

    /// <summary>查询某料堆在指定时刻之前的最新一条标定记录。</summary>
    /// <param name="pileNo">料堆编号。</param>
    /// <param name="before">时间上界（不含），用于取"上一次标定"。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>最新一条记录；无则返回 null。</returns>
    /// <remarks>
    /// 指令-反馈配对（需求 S3.2.3）需要算标定增量，
    /// 而增量 = 本次标定量 - 上一次标定量，所以必须能取到"上一次"。
    /// </remarks>
    Task<CalibrationRecord?> GetLatestBeforeAsync(
        string pileNo,
        DateTime before,
        CancellationToken cancellationToken = default);

    /// <summary>查询某料堆当日已有的最大版本序号。</summary>
    /// <param name="pileNo">料堆编号。</param>
    /// <param name="date">日期。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>最大序号；无记录时返回 0。</returns>
    Task<int> GetMaxSequenceOfDayAsync(string pileNo, DateTime date, CancellationToken cancellationToken = default);

    /// <summary>分页查询标定历史。</summary>
    /// <param name="pileNo">料堆编号，为空则查询全部。</param>
    /// <param name="page">页码（从 1 开始）。</param>
    /// <param name="pageSize">每页条数。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>分页结果。</returns>
    Task<(List<CalibrationRecord> Items, long Total)> PagedAsync(
        string? pileNo,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// 料堆台账仓储。
/// </summary>
public interface IStockpileRepository
{
    /// <summary>按料堆编号查询。</summary>
    /// <param name="pileNo">料堆编号。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    Task<Pile?> GetByPileNoAsync(string pileNo, CancellationToken cancellationToken = default);

    /// <summary>查询全部料堆。</summary>
    /// <param name="cancellationToken">取消令牌。</param>
    Task<List<Pile>> ListAsync(CancellationToken cancellationToken = default);

    /// <summary>新增料堆。</summary>
    /// <param name="pile">料堆实体。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    Task AddAsync(Pile pile, CancellationToken cancellationToken = default);

    /// <summary>更新料堆台账（标定后覆盖当前快照）。</summary>
    /// <param name="pile">料堆实体。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    Task UpdateAsync(Pile pile, CancellationToken cancellationToken = default);
}

/// <summary>
/// 作业指令仓储。
/// </summary>
public interface IWorkOrderRepository
{
    /// <summary>新增作业指令。</summary>
    /// <param name="workOrder">作业指令实体。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    Task AddAsync(WorkOrder workOrder, CancellationToken cancellationToken = default);

    /// <summary>按主键查询。</summary>
    /// <param name="id">主键。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    Task<WorkOrder?> GetByIdAsync(long id, CancellationToken cancellationToken = default);

    /// <summary>查询某时间区间内下发的作业指令。</summary>
    /// <param name="fromUtc">起始时间（UTC，含）。</param>
    /// <param name="toUtc">结束时间（UTC，不含）。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>区间内的作业指令。</returns>
    /// <remarks>日报按日汇总用，避免"只取最新 N 条"导致历史日期查不到。</remarks>
    Task<List<WorkOrder>> GetByIssuedPeriodAsync(
        DateTime fromUtc,
        DateTime toUtc,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 查询某料堆下处于待执行/执行中、且下发时间早于指定时刻的指令。
    /// </summary>
    /// <param name="pileNo">料堆编号。</param>
    /// <param name="before">时间上界（不含），取"下发时间早于此刻"的指令。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>候选指令，按下发时间升序；无则返回空列表。</returns>
    /// <remarks>
    /// 指令-反馈配对（需求 S3.2.3）：标定发生后要找"这堆上还没配对的指令"。
    /// <para><b>时间上界而不是下界</b>：业务时序是"指令先下、作业后标定"，
    /// 指令的下发时间必然早于作业前的基线标定，因此不能用增量区间筛候选。</para>
    /// </remarks>
    Task<List<WorkOrder>> GetOpenByPileAsync(
        string pileNo,
        DateTime before,
        CancellationToken cancellationToken = default);

    /// <summary>按指令单号查询。</summary>
    /// <param name="orderNo">指令单号。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    Task<WorkOrder?> GetByOrderNoAsync(string orderNo, CancellationToken cancellationToken = default);

    /// <summary>更新作业指令（状态流转 / 实际量回填）。</summary>
    /// <param name="workOrder">作业指令实体。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    Task UpdateAsync(WorkOrder workOrder, CancellationToken cancellationToken = default);

    /// <summary>分页查询作业指令。</summary>
    /// <param name="machineNo">设备编号过滤。</param>
    /// <param name="status">状态过滤。</param>
    /// <param name="page">页码（从 1 开始）。</param>
    /// <param name="pageSize">每页条数。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    Task<(List<WorkOrder> Items, long Total)> PagedAsync(
        string? machineNo,
        Domain.Enums.WorkOrderStatus? status,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// 双库对比仓储。
/// </summary>
public interface ICompareRepository
{
    /// <summary>新增对比记录。</summary>
    /// <param name="compare">对比实体。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    Task AddAsync(InventoryCompare compare, CancellationToken cancellationToken = default);

    /// <summary>按主键查询。</summary>
    /// <param name="id">主键。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    Task<InventoryCompare?> GetByIdAsync(long id, CancellationToken cancellationToken = default);

    /// <summary>更新对比记录（登记归因）。</summary>
    /// <param name="compare">对比实体。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    Task UpdateAsync(InventoryCompare compare, CancellationToken cancellationToken = default);

    /// <summary>分页查询对比记录。</summary>
    /// <param name="pileNo">料堆编号过滤。</param>
    /// <param name="level">等级过滤。</param>
    /// <param name="page">页码（从 1 开始）。</param>
    /// <param name="pageSize">每页条数。</param>
    /// <param name="onlyDeviation">仅返回非正常级（警告 + 严重）的记录；默认 false 保持旧调用语义。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    Task<(List<InventoryCompare> Items, long Total)> PagedAsync(
        string? pileNo,
        Domain.Enums.CompareLevel? level,
        int page,
        int pageSize,
        bool onlyDeviation = false,
        CancellationToken cancellationToken = default);

    /// <summary>查询某统计日期区间内的对比记录。</summary>
    /// <param name="fromUtc">起始日期（UTC，含）。</param>
    /// <param name="toUtc">结束日期（UTC，不含）。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>区间内的对比记录。</returns>
    /// <remarks>日报按日汇总用。</remarks>
    Task<List<InventoryCompare>> GetByStatPeriodAsync(
        DateTime fromUtc,
        DateTime toUtc,
        CancellationToken cancellationToken = default);

    /// <summary>查询某料堆最近 N 条对比记录（按时间倒序），用于趋势判定。</summary>
    /// <param name="pileNo">料堆编号。</param>
    /// <param name="take">条数。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    Task<List<InventoryCompare>> GetRecentAsync(string pileNo, int take, CancellationToken cancellationToken = default);
}

/// <summary>
/// 防混料检查仓储。
/// </summary>
public interface IMixCheckRepository
{
    /// <summary>新增防混料记录。</summary>
    /// <param name="mixCheck">防混料实体。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>新增记录的主键。</returns>
    Task<long> AddAsync(MixCheck mixCheck, CancellationToken cancellationToken = default);

    /// <summary>按主键查询。</summary>
    /// <param name="id">主键。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    Task<MixCheck?> GetByIdAsync(long id, CancellationToken cancellationToken = default);

    /// <summary>按批次号查询最近一条记录。</summary>
    /// <param name="batchNo">批次号。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    Task<MixCheck?> GetLatestByBatchNoAsync(string batchNo, CancellationToken cancellationToken = default);

    /// <summary>查询指定时间区间的全部记录（余料分布与豁免统计用，按时间升序）。</summary>
    Task<List<MixCheck>> GetByPeriodAsync(
        DateTime from, DateTime to, CancellationToken cancellationToken = default);
}

/// <summary>
/// 交接班仓储。
/// </summary>
public interface IShiftHandoverRepository
{
    /// <summary>新增交接班记录。</summary>
    /// <param name="handover">交接班实体。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    Task AddAsync(ShiftHandover handover, CancellationToken cancellationToken = default);

    /// <summary>按主键查询。</summary>
    /// <param name="id">主键。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    Task<ShiftHandover?> GetByIdAsync(long id, CancellationToken cancellationToken = default);

    /// <summary>分页查询交接班记录。</summary>
    /// <param name="page">页码（从 1 开始）。</param>
    /// <param name="pageSize">每页条数。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    Task<(List<ShiftHandover> Items, long Total)> PagedAsync(
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// 参数模板仓储。
/// </summary>
public interface IParamTemplateRepository
{
    /// <summary>新增参数模板。</summary>
    /// <param name="template">模板实体。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    Task AddAsync(ParamTemplate template, CancellationToken cancellationToken = default);

    /// <summary>按主键查询。</summary>
    /// <param name="id">主键。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    Task<ParamTemplate?> GetByIdAsync(long id, CancellationToken cancellationToken = default);

    /// <summary>更新参数模板。</summary>
    /// <param name="template">模板实体。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    Task UpdateAsync(ParamTemplate template, CancellationToken cancellationToken = default);

    /// <summary>删除参数模板。</summary>
    /// <param name="id">主键。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>是否删除成功。</returns>
    Task<bool> DeleteAsync(long id, CancellationToken cancellationToken = default);

    /// <summary>分页查询参数模板。</summary>
    /// <param name="pileNo">料堆编号过滤。</param>
    /// <param name="page">页码（从 1 开始）。</param>
    /// <param name="pageSize">每页条数。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    Task<(List<ParamTemplate> Items, long Total)> PagedAsync(
        string? pileNo,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// 系统用户仓储。
/// </summary>
public interface ISysUserRepository
{
    /// <summary>按登录账号查询。</summary>
    /// <param name="userName">登录账号。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    Task<SysUser?> GetByUserNameAsync(string userName, CancellationToken cancellationToken = default);

    /// <summary>按主键查询。</summary>
    /// <param name="id">主键。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    Task<SysUser?> GetByIdAsync(long id, CancellationToken cancellationToken = default);

    /// <summary>新增用户。</summary>
    /// <param name="user">用户实体。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    Task<long> AddAsync(SysUser user, CancellationToken cancellationToken = default);

    /// <summary>保存变更（用于更新登录时间、失败次数等）。</summary>
    /// <param name="user">用户实体。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    Task UpdateAsync(SysUser user, CancellationToken cancellationToken = default);

    /// <summary>查询全部用户。</summary>
    /// <param name="cancellationToken">取消令牌。</param>
    Task<List<SysUser>> ListAsync(CancellationToken cancellationToken = default);
}

/// <summary>
/// 扫描仪定时标定任务仓储（本地队列）。
/// </summary>
/// <remarks>与 calib_record 不同，任务状态需要更新，因此这里允许 Update。</remarks>
public interface IScannerCalibTaskRepository
{
    /// <summary>新增一轮任务。</summary>
    Task<long> AddAsync(ScannerCalibTask task, CancellationToken cancellationToken = default);

    /// <summary>按批次号查询。</summary>
    Task<ScannerCalibTask?> GetByBatchNoAsync(string batchNo, CancellationToken cancellationToken = default);

    /// <summary>判断指定 UTC 小时内是否已创建过任务，防止服务重启后同一小时重复触发。</summary>
    Task<bool> ExistsTriggeredInHourAsync(DateTime hourStartUtc, DateTime hourEndUtc, CancellationToken cancellationToken = default);

    /// <summary>查询到点可抓取且尚未抓取的任务。</summary>
    Task<List<ScannerCalibTask>> GetPendingFetchAsync(DateTime nowUtc, CancellationToken cancellationToken = default);

    /// <summary>查询到达退避时间且未超过最大尝试次数的失败任务。</summary>
    Task<List<ScannerCalibTask>> GetRetryableAsync(
        DateTime nowUtc,
        int maxAttempts,
        int retryBaseMinutes,
        CancellationToken cancellationToken = default);

    /// <summary>更新任务状态。</summary>
    Task UpdateAsync(ScannerCalibTask task, CancellationToken cancellationToken = default);

    /// <summary>查询指定时刻之后最近若干条失败任务，供前端展示标定链路健康度。</summary>
    Task<List<ScannerCalibTask>> GetRecentFailuresAsync(
        DateTime sinceUtc, int take, CancellationToken cancellationToken = default);
}

/// <summary>
/// 计量秤实时库存仓储（第二张对比源表，只增不改）。
/// </summary>
/// <remarks>
/// 与 calib_record 一样刻意不提供 Update / Delete：实时采集流水一旦落库不可改写。
/// 断电补偿、异常剔除通过新增带不同 <see cref="MeterQualityFlag"/> 的记录表达。
/// </remarks>
public interface IMeterStockRepository
{
    /// <summary>新增一条读数。</summary>
    Task<long> AddAsync(MeterStock reading, CancellationToken cancellationToken = default);

    /// <summary>批量新增（本地队列补传场景）。</summary>
    Task<int> AddRangeAsync(IReadOnlyList<MeterStock> readings, CancellationToken cancellationToken = default);

    /// <summary>
    /// 幂等检查：同一堆 + 同一秤 + 同一采集时刻是否已入库。
    /// </summary>
    Task<bool> ExistsByFingerprintAsync(
        string pileNo, string scaleNo, DateTime readingAt, CancellationToken cancellationToken = default);

    /// <summary>查询某堆某统计日的读数；effectiveOnly=true 时剔除异常批次。</summary>
    Task<List<MeterStock>> GetByPileAndDateAsync(
        string pileNo,
        DateTime statDate,
        bool effectiveOnly = false,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 取某堆某统计日在截止时点之前最近一条有效读数，用于双库对比对齐（P3/R12）。
    /// </summary>
    Task<MeterStock?> GetEffectiveAtAsync(
        string pileNo,
        DateTime statDate,
        DateTime cutoffAt,
        CancellationToken cancellationToken = default);

    /// <summary>查询区间内全部读数（按采集时刻升序），供双源核对按堆分组。</summary>
    Task<List<MeterStock>> GetByPeriodAsync(
        DateTime from, DateTime to, CancellationToken cancellationToken = default);

    /// <summary>分页查询。</summary>
    Task<(List<MeterStock> Items, long Total)> PagedAsync(
        string? pileNo,
        DateTime? from,
        DateTime? to,
        MeterQualityFlag? qualityFlag,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// 标定异常波动检测记录仓储（S1.4，只增不改，复核只更新本表状态）。
/// </summary>
public interface ICalibrationAnomalyRepository
{
    Task<long> AddAsync(CalibrationAnomaly record, CancellationToken cancellationToken = default);

    Task<CalibrationAnomaly?> GetByVersionAsync(
        string pileNo, string versionNo, CancellationToken cancellationToken = default);

    Task<CalibrationAnomaly?> GetByIdAsync(long id, CancellationToken cancellationToken = default);

    Task<bool> ExistsByVersionAsync(
        string pileNo, string versionNo, CancellationToken cancellationToken = default);

    /// <summary>查询某堆最近 N 条检测记录，按时间倒序（趋势判定用）。</summary>
    Task<List<CalibrationAnomaly>> GetRecentByPileAsync(
        string pileNo, int take, CancellationToken cancellationToken = default);

    Task<(List<CalibrationAnomaly> Items, long Total)> PagedAsync(
        string? pileNo, AnomalyLevel? level, RecheckStatus? status,
        int page, int pageSize, CancellationToken cancellationToken = default);

    Task UpdateAsync(CalibrationAnomaly record, CancellationToken cancellationToken = default);
}

/// <summary>
/// 参数调优台账仓储（S3.3）。
/// </summary>
public interface ITuningRecordRepository
{
    Task<long> AddAsync(TuningRecord record, CancellationToken cancellationToken = default);

    Task<TuningRecord?> GetByIdAsync(long id, CancellationToken cancellationToken = default);

    Task<(List<TuningRecord> Items, long Total)> PagedAsync(
        string? scene, string? pileNo, int page, int pageSize, CancellationToken cancellationToken = default);

    Task<List<TuningRecord>> GetBySceneAsync(string scene, CancellationToken cancellationToken = default);

    Task UpdateAsync(TuningRecord record, CancellationToken cancellationToken = default);
}

/// <summary>
/// 扩堆减堆建议仓储（S2.7）。
/// </summary>
public interface IPileAdviceRepository
{
    Task<long> AddAsync(PileAdvice advice, CancellationToken cancellationToken = default);

    Task<PileAdvice?> GetByIdAsync(long id, CancellationToken cancellationToken = default);

    Task<(List<PileAdvice> Items, long Total)> PagedAsync(
        string? pileNo, AdviceStatus? status,
        int page, int pageSize, CancellationToken cancellationToken = default);

    /// <summary>统计各状态的条数（采纳率用）。</summary>
    Task<Dictionary<AdviceStatus, int>> CountByStatusAsync(CancellationToken cancellationToken = default);

    Task UpdateAsync(PileAdvice advice, CancellationToken cancellationToken = default);
}

/// <summary>
/// 作业计划仓储（S2.4 作业进度看板 - 计划侧）。
/// </summary>
public interface IWorkPlanRepository
{
    Task<long> AddAsync(WorkPlan plan, CancellationToken cancellationToken = default);

    /// <summary>查询指定日期区间的计划（含首尾）。</summary>
    Task<List<WorkPlan>> GetByPeriodAsync(
        DateTime from, DateTime to, CancellationToken cancellationToken = default);

    /// <summary>查询指定自然日的计划。</summary>
    Task<List<WorkPlan>> GetByDateAsync(DateTime date, CancellationToken cancellationToken = default);

    Task<(List<WorkPlan> Items, long Total)> PagedAsync(
        PlanTaskType? taskType, DateTime? from, DateTime? to,
        int page, int pageSize, CancellationToken cancellationToken = default);
}
