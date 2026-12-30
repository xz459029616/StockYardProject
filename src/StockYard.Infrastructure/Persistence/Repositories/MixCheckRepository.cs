using Microsoft.EntityFrameworkCore;
using StockYard.Application.Interfaces;
using StockYard.Domain.Entities;

namespace StockYard.Infrastructure.Persistence.Repositories;

/// <summary>
/// 防混料检查仓储实现。
/// </summary>
public class MixCheckRepository : IMixCheckRepository
{
    private readonly StockYardDbContext _dbContext;

    /// <summary>创建防混料检查仓储。</summary>
    /// <param name="dbContext">数据库上下文。</param>
    public MixCheckRepository(StockYardDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    /// <inheritdoc />
    public async Task<long> AddAsync(MixCheck mixCheck, CancellationToken cancellationToken = default)
    {
        await _dbContext.MixChecks.AddAsync(mixCheck, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return mixCheck.Id;
    }

    /// <inheritdoc />
    public Task<MixCheck?> GetByIdAsync(long id, CancellationToken cancellationToken = default)
    {
        return _dbContext.MixChecks
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
    }

    /// <inheritdoc />
    public Task<MixCheck?> GetLatestByBatchNoAsync(string batchNo, CancellationToken cancellationToken = default)
    {
        return _dbContext.MixChecks
            .AsNoTracking()
            .Where(x => x.BatchNo == batchNo)
            .OrderByDescending(x => x.CreatedAt)
            .ThenByDescending(x => x.Id)
            .FirstOrDefaultAsync(cancellationToken);
    }

    /// <inheritdoc />
    public Task<List<MixCheck>> GetByPeriodAsync(
        DateTime from, DateTime to, CancellationToken cancellationToken = default)
    {
        return _dbContext.MixChecks
            .AsNoTracking()
            .Where(x => x.CreatedAt >= from && x.CreatedAt < to)
            .OrderBy(x => x.CreatedAt)
            .ThenBy(x => x.Id)
            .ToListAsync(cancellationToken);
    }
}
