using Microsoft.EntityFrameworkCore;
using StockYard.Application.Interfaces;
using StockYard.Domain.Entities;
using StockYard.Domain.Enums;
using StockYard.Shared;

namespace StockYard.Infrastructure.Persistence.Repositories;

/// <summary>
/// 作业指令仓储实现。
/// </summary>
public class WorkOrderRepository : IWorkOrderRepository
{
    private readonly StockYardDbContext _dbContext;

    /// <summary>创建作业指令仓储。</summary>
    /// <param name="dbContext">数据库上下文。</param>
    public WorkOrderRepository(StockYardDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    /// <inheritdoc />
    public async Task AddAsync(WorkOrder workOrder, CancellationToken cancellationToken = default)
    {
        await _dbContext.WorkOrders.AddAsync(workOrder, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    /// <inheritdoc />
    public Task<WorkOrder?> GetByIdAsync(long id, CancellationToken cancellationToken = default)
    {
        return _dbContext.WorkOrders
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
    }

    /// <inheritdoc />
    public Task<WorkOrder?> GetByOrderNoAsync(string orderNo, CancellationToken cancellationToken = default)
    {
        return _dbContext.WorkOrders
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.OrderNo == orderNo, cancellationToken);
    }

    /// <inheritdoc />
    public async Task UpdateAsync(WorkOrder workOrder, CancellationToken cancellationToken = default)
    {
        var tracked = await _dbContext.WorkOrders.FirstOrDefaultAsync(x => x.Id == workOrder.Id, cancellationToken);
        if (tracked == null)
        {
            _dbContext.WorkOrders.Update(workOrder);
        }
        else if (HasConcurrentChange(tracked, workOrder))
        {
            // 字段级乐观并发检查。
            //
            // <para>两个标定请求同时作用于同一堆时，各自的上下文都会看到指令是"待执行"，
            // 两边都能配对成功，后提交者会静默覆盖前者——真实产量凭空丢失
            // （实测出现过计划 50t、实际 4955t 的丢失）。</para>
            //
            // <para>比对的是"本次读到的值"与"数据库当前的值"：
            // 两个并发配对都会修改 ActualQty 与 PairedCalibVer，因此能检测到。</para>
            //
            // <para><b>为什么不用数据库 rowversion</b>：SQLite 不支持 <c>IsRowVersion()</c>，
            // 迁移会被静默跳过；强行启用则 RowVersion 恒为空数组，每次更新都误报冲突。
            // 字段级检查跨 Provider 行为一致，且不需要改表结构。</para>
            throw new BusinessException(
                ApiErrorCodes.ConcurrencyConflict,
                "该指令已被其它操作更新，请刷新后重试。",
                retryable: true);
        }
        else if (tracked.Status != workOrder.Status
                 || tracked.ActualQty != workOrder.ActualQty
                 || tracked.PairedCalibVer != workOrder.PairedCalibVer)
        {
            // 状态变更必须走领域方法，不能直接赋值——只读属性正是为了强制走业务校验。
            if (workOrder.Status == WorkOrderStatus.Completed)
            {
                // 配对完成的指令要保留全部配对信息（偏差率/响应时间/超调幅度/
                // 偏差原因/配对版本），只调 Complete() 会把它们全丢掉。
                if (!string.IsNullOrWhiteSpace(workOrder.PairedCalibVer))
                {
                    tracked.ApplyPairing(
                        workOrder.ActualQty,
                        workOrder.FinishedAt ?? DateTime.Now,
                        workOrder.PairedCalibVer,
                        workOrder.PairedCalibAt ?? workOrder.FinishedAt ?? DateTime.Now,
                        workOrder.DeviationCause);
                }
                else
                {
                    tracked.Complete(workOrder.ActualQty, workOrder.FinishedAt ?? DateTime.Now);
                }
            }
            else if (workOrder.Status == WorkOrderStatus.InProgress)
            {
                tracked.MarkInProgress(workOrder.IssuedAt);
            }
            else if (workOrder.Status == WorkOrderStatus.Cancelled)
            {
                tracked.Cancel();
            }
            else
            {
                // 没有状态迁移的普通更新：整体覆盖字段，
                // 避免"只改 Status 不改其它字段"造成的数据不一致。
                _dbContext.Entry(tracked).CurrentValues.SetValues(workOrder);
            }
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    /// <summary>
    /// 判断数据库中的指令是否已被其它请求修改过。
    /// </summary>
    /// <param name="tracked">数据库当前值（跟踪实体）。</param>
    /// <param name="workOrder">本次读到的值。</param>
    /// <returns>有并发修改返回 true。</returns>
    /// <remarks>
    /// 只比对会被配对/回填修改的字段：状态、实际量、配对版本。
    /// 这三者任一不同，都说明期间有别的请求改过这条指令。
    /// </remarks>
    private static bool HasConcurrentChange(WorkOrder tracked, WorkOrder workOrder)
    {
        return tracked.Status != workOrder.Status
            || tracked.ActualQty != workOrder.ActualQty
            || !string.Equals(tracked.PairedCalibVer, workOrder.PairedCalibVer, StringComparison.Ordinal);
    }

    /// <inheritdoc />
    /// <inheritdoc />
    public async Task<List<WorkOrder>> GetByIssuedPeriodAsync(
        DateTime fromUtc,
        DateTime toUtc,
        CancellationToken cancellationToken = default)
    {
        // 日报按日汇总用：把时间过滤下推到数据库，
        // 否则只能取"最新 N 条"再在内存里筛，历史日期会查不到。
        return await _dbContext.WorkOrders
            .AsNoTracking()
            .Where(x => x.IssuedAt >= fromUtc && x.IssuedAt < toUtc)
            .OrderByDescending(x => x.IssuedAt)
            .ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<List<WorkOrder>> GetOpenByPileAsync(
        string pileNo,
        DateTime before,
        CancellationToken cancellationToken = default)
    {
        // 指令-反馈配对（需求 S3.2.3）：标定发生后要找"这堆上还没配对的指令"。
        // 取"下发时间早于本次标定"的——业务时序是指令先下、作业后标定。
        // 库内时间统一本地北京时间，直接用传入时刻查询。
        var utc = before;

        return await _dbContext.WorkOrders
            .Where(x => x.PileNo == pileNo
                        && x.IssuedAt <= utc
                        && (x.Status == WorkOrderStatus.Pending || x.Status == WorkOrderStatus.InProgress))
            .OrderBy(x => x.IssuedAt)
            .ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<(List<WorkOrder> Items, long Total)> PagedAsync(
        string? machineNo,
        WorkOrderStatus? status,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.WorkOrders.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(machineNo))
        {
            query = query.Where(x => x.MachineNo == machineNo);
        }

        if (status.HasValue)
        {
            query = query.Where(x => x.Status == status.Value);
        }

        var total = await query.LongCountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(x => x.IssuedAt)
            .ThenByDescending(x => x.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, total);
    }
}
