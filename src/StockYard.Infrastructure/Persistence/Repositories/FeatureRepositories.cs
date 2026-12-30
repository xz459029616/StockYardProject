using Microsoft.EntityFrameworkCore;
using StockYard.Application.Interfaces;
using StockYard.Domain.Entities;
using StockYard.Domain.Enums;

namespace StockYard.Infrastructure.Persistence.Repositories;

/// <summary>标定异常波动检测记录仓储（只增不改，复核只更新本表状态）。</summary>
public class CalibrationAnomalyRepository : ICalibrationAnomalyRepository
{
    private readonly StockYardDbContext _dbContext;

    public CalibrationAnomalyRepository(StockYardDbContext dbContext) => _dbContext = dbContext;

    public async Task<long> AddAsync(CalibrationAnomaly record, CancellationToken cancellationToken = default)
    {
        await _dbContext.CalibrationAnomalies.AddAsync(record, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return record.Id;
    }

    public Task<CalibrationAnomaly?> GetByIdAsync(long id, CancellationToken cancellationToken = default)
        => _dbContext.CalibrationAnomalies.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

    public Task<CalibrationAnomaly?> GetByVersionAsync(
        string pileNo, string versionNo, CancellationToken cancellationToken = default)
        => _dbContext.CalibrationAnomalies.AsNoTracking()
            .FirstOrDefaultAsync(x => x.PileNo == pileNo && x.VersionNo == versionNo, cancellationToken);

    public Task<bool> ExistsByVersionAsync(
        string pileNo, string versionNo, CancellationToken cancellationToken = default)
        => _dbContext.CalibrationAnomalies.AsNoTracking()
            .AnyAsync(x => x.PileNo == pileNo && x.VersionNo == versionNo, cancellationToken);

    public Task<List<CalibrationAnomaly>> GetRecentByPileAsync(
        string pileNo, int take, CancellationToken cancellationToken = default)
        => _dbContext.CalibrationAnomalies.AsNoTracking()
            .Where(x => x.PileNo == pileNo)
            .OrderByDescending(x => x.CreatedAt)
            .ThenByDescending(x => x.Id)
            .Take(Math.Clamp(take, 1, 50))
            .ToListAsync(cancellationToken);

    public async Task<(List<CalibrationAnomaly> Items, long Total)> PagedAsync(
        string? pileNo, AnomalyLevel? level, RecheckStatus? status,
        int page, int pageSize, CancellationToken cancellationToken = default)
    {
        var query = _dbContext.CalibrationAnomalies.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(pileNo)) query = query.Where(x => x.PileNo == pileNo);
        if (level.HasValue) query = query.Where(x => x.Level == level.Value);
        if (status.HasValue) query = query.Where(x => x.RecheckStatus == status.Value);

        var total = await query.LongCountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(x => x.CreatedAt).ThenByDescending(x => x.Id)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .ToListAsync(cancellationToken);
        return (items, total);
    }

    public async Task UpdateAsync(CalibrationAnomaly record, CancellationToken cancellationToken = default)
    {
        _dbContext.CalibrationAnomalies.Update(record);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}

/// <summary>参数调优台账仓储。</summary>
public class TuningRecordRepository : ITuningRecordRepository
{
    private readonly StockYardDbContext _dbContext;

    public TuningRecordRepository(StockYardDbContext dbContext) => _dbContext = dbContext;

    public async Task<long> AddAsync(TuningRecord record, CancellationToken cancellationToken = default)
    {
        await _dbContext.TuningRecords.AddAsync(record, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return record.Id;
    }

    public Task<TuningRecord?> GetByIdAsync(long id, CancellationToken cancellationToken = default)
        => _dbContext.TuningRecords.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

    public async Task<(List<TuningRecord> Items, long Total)> PagedAsync(
        string? scene, string? pileNo, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        var query = _dbContext.TuningRecords.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(scene)) query = query.Where(x => x.Scene == scene);
        if (!string.IsNullOrWhiteSpace(pileNo)) query = query.Where(x => x.PileNo == pileNo);

        var total = await query.LongCountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(x => x.CreatedAt).ThenByDescending(x => x.Id)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .ToListAsync(cancellationToken);
        return (items, total);
    }

    public Task<List<TuningRecord>> GetBySceneAsync(string scene, CancellationToken cancellationToken = default)
        => _dbContext.TuningRecords.AsNoTracking()
            .Where(x => x.Scene == scene)
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync(cancellationToken);

    public async Task UpdateAsync(TuningRecord record, CancellationToken cancellationToken = default)
    {
        _dbContext.TuningRecords.Update(record);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}

/// <summary>扩堆减堆建议仓储。</summary>
public class PileAdviceRepository : IPileAdviceRepository
{
    private readonly StockYardDbContext _dbContext;

    public PileAdviceRepository(StockYardDbContext dbContext) => _dbContext = dbContext;

    public async Task<long> AddAsync(PileAdvice advice, CancellationToken cancellationToken = default)
    {
        await _dbContext.PileAdvices.AddAsync(advice, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return advice.Id;
    }

    public Task<PileAdvice?> GetByIdAsync(long id, CancellationToken cancellationToken = default)
        => _dbContext.PileAdvices.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

    public async Task<(List<PileAdvice> Items, long Total)> PagedAsync(
        string? pileNo, AdviceStatus? status,
        int page, int pageSize, CancellationToken cancellationToken = default)
    {
        var query = _dbContext.PileAdvices.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(pileNo)) query = query.Where(x => x.PileNo == pileNo);
        if (status.HasValue) query = query.Where(x => x.Status == status.Value);

        var total = await query.LongCountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(x => x.CreatedAt).ThenByDescending(x => x.Id)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .ToListAsync(cancellationToken);
        return (items, total);
    }

    public async Task<Dictionary<AdviceStatus, int>> CountByStatusAsync(CancellationToken cancellationToken = default)
    {
        var rows = await _dbContext.PileAdvices.AsNoTracking()
            .GroupBy(x => x.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToListAsync(cancellationToken);
        return rows.ToDictionary(x => x.Status, x => x.Count);
    }

    public async Task UpdateAsync(PileAdvice advice, CancellationToken cancellationToken = default)
    {
        _dbContext.PileAdvices.Update(advice);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}

/// <summary>作业计划仓储（S2.4）。</summary>
public class WorkPlanRepository : IWorkPlanRepository
{
    private readonly StockYardDbContext _dbContext;

    public WorkPlanRepository(StockYardDbContext dbContext) => _dbContext = dbContext;

    public async Task<long> AddAsync(WorkPlan plan, CancellationToken cancellationToken = default)
    {
        await _dbContext.WorkPlans.AddAsync(plan, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return plan.Id;
    }

    public Task<List<WorkPlan>> GetByPeriodAsync(
        DateTime from, DateTime to, CancellationToken cancellationToken = default)
        => _dbContext.WorkPlans.AsNoTracking()
            .Where(x => x.PlanDate >= from.Date && x.PlanDate <= to.Date)
            .OrderBy(x => x.PlanDate).ThenBy(x => x.TaskType)
            .ToListAsync(cancellationToken);

    public Task<List<WorkPlan>> GetByDateAsync(DateTime date, CancellationToken cancellationToken = default)
        => _dbContext.WorkPlans.AsNoTracking()
            .Where(x => x.PlanDate == date.Date)
            .OrderBy(x => x.TaskType)
            .ToListAsync(cancellationToken);

    public async Task<(List<WorkPlan> Items, long Total)> PagedAsync(
        PlanTaskType? taskType, DateTime? from, DateTime? to,
        int page, int pageSize, CancellationToken cancellationToken = default)
    {
        var query = _dbContext.WorkPlans.AsNoTracking().AsQueryable();
        if (taskType.HasValue) query = query.Where(x => x.TaskType == taskType.Value);
        if (from.HasValue) query = query.Where(x => x.PlanDate >= from.Value.Date);
        if (to.HasValue) query = query.Where(x => x.PlanDate <= to.Value.Date);

        var total = await query.LongCountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(x => x.PlanDate).ThenBy(x => x.TaskType).ThenByDescending(x => x.Id)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .ToListAsync(cancellationToken);
        return (items, total);
    }
}
