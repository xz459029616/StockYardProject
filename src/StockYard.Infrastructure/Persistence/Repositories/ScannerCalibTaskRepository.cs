using Microsoft.EntityFrameworkCore;
using StockYard.Application.Interfaces;
using StockYard.Domain.Entities;
using StockYard.Domain.Enums;

namespace StockYard.Infrastructure.Persistence.Repositories;

/// <summary>扫描仪定时标定任务仓储实现。</summary>
public class ScannerCalibTaskRepository : IScannerCalibTaskRepository
{
    private readonly StockYardDbContext _dbContext;

    /// <summary>创建仓储。</summary>
    public ScannerCalibTaskRepository(StockYardDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    /// <inheritdoc />
    public async Task<long> AddAsync(ScannerCalibTask task, CancellationToken cancellationToken = default)
    {
        await _dbContext.ScannerCalibTasks.AddAsync(task, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return task.Id;
    }

    /// <inheritdoc />
    public Task<ScannerCalibTask?> GetByBatchNoAsync(
        string batchNo,
        CancellationToken cancellationToken = default)
    {
        return _dbContext.ScannerCalibTasks
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.BatchNo == batchNo, cancellationToken);
    }

    /// <inheritdoc />
    public Task<bool> ExistsTriggeredInHourAsync(
        DateTime hourStartUtc,
        DateTime hourEndUtc,
        CancellationToken cancellationToken = default)
    {
        return _dbContext.ScannerCalibTasks
            .AsNoTracking()
            .AnyAsync(
                x => x.TriggerAt >= hourStartUtc && x.TriggerAt < hourEndUtc,
                cancellationToken);
    }

    /// <inheritdoc />
    public Task<List<ScannerCalibTask>> GetPendingFetchAsync(
        DateTime nowUtc,
        CancellationToken cancellationToken = default)
    {
        return _dbContext.ScannerCalibTasks
            .AsNoTracking()
            .Where(x => x.TriggerStatus == ScannerTriggerStatus.Sent
                        && x.FetchStatus == ScannerFetchStatus.Pending
                        && x.FetchAt <= nowUtc)
            .OrderBy(x => x.FetchAt)
            .ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<List<ScannerCalibTask>> GetRetryableAsync(
        DateTime nowUtc,
        int maxAttempts,
        int retryBaseMinutes,
        CancellationToken cancellationToken = default)
    {
        var candidates = await _dbContext.ScannerCalibTasks
            .AsNoTracking()
            .Where(x => x.Attempts < maxAttempts
                        && (x.TriggerStatus == ScannerTriggerStatus.Failed
                            || x.FetchStatus == ScannerFetchStatus.Failed
                            || x.WriteStatus == ScannerWriteStatus.Failed))
            .OrderBy(x => x.UpdatedAt)
            .ToListAsync(cancellationToken);

        // 退避时间按 2^(Attempts-1) 递增，实时算好再过滤；任务表数据量很小，内存过滤足够。
        var result = new List<ScannerCalibTask>();
        foreach (var task in candidates)
        {
            var exponent = Math.Min(Math.Max(task.Attempts - 1, 0), 5);
            var backoff = TimeSpan.FromMinutes(retryBaseMinutes * Math.Pow(2, exponent));
            if (task.UpdatedAt + backoff <= nowUtc)
            {
                result.Add(task);
            }
        }

        return result;
    }

    /// <inheritdoc />
    public Task<List<ScannerCalibTask>> GetRecentFailuresAsync(
        DateTime sinceUtc, int take, CancellationToken cancellationToken = default)
    {
        return _dbContext.ScannerCalibTasks
            .AsNoTracking()
            .Where(x => x.UpdatedAt >= sinceUtc
                        && (x.TriggerStatus == ScannerTriggerStatus.Failed
                            || x.FetchStatus == ScannerFetchStatus.Failed
                            || x.WriteStatus == ScannerWriteStatus.Failed))
            .OrderByDescending(x => x.UpdatedAt)
            .Take(Math.Clamp(take, 1, 20))
            .ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task UpdateAsync(ScannerCalibTask task, CancellationToken cancellationToken = default)
    {
        _dbContext.ScannerCalibTasks.Update(task);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
