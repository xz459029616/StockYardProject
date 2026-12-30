using Microsoft.EntityFrameworkCore;
using StockYard.Application.Interfaces;
using StockYard.Domain.Entities;
using StockYard.Domain.Enums;

namespace StockYard.Infrastructure.Persistence.Repositories;

/// <summary>
/// 双库对比仓储实现。
/// </summary>
public class CompareRepository : ICompareRepository
{
    private readonly StockYardDbContext _dbContext;

    /// <summary>创建双库对比仓储。</summary>
    /// <param name="dbContext">数据库上下文。</param>
    public CompareRepository(StockYardDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    /// <inheritdoc />
    public async Task AddAsync(InventoryCompare compare, CancellationToken cancellationToken = default)
    {
        await _dbContext.InventoryCompares.AddAsync(compare, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    /// <inheritdoc />
    public Task<InventoryCompare?> GetByIdAsync(long id, CancellationToken cancellationToken = default)
    {
        return _dbContext.InventoryCompares
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
    }

    /// <inheritdoc />
    public async Task UpdateAsync(InventoryCompare compare, CancellationToken cancellationToken = default)
    {
        var tracked = await _dbContext.InventoryCompares.FirstOrDefaultAsync(x => x.Id == compare.Id, cancellationToken);
        if (tracked == null)
        {
            _dbContext.InventoryCompares.Update(compare);
        }
        else if (tracked.CauseType != compare.CauseType
                 || tracked.CauseNote != compare.CauseNote
                 || tracked.HandledBy != compare.HandledBy
                 || tracked.HandledAt != compare.HandledAt)
        {
            tracked.AssignCause(
                compare.CauseType ?? CauseType.Undetermined,
                compare.CauseNote,
                compare.HandledBy ?? "system",
                compare.HandledAt ?? DateTime.Now);
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<(List<InventoryCompare> Items, long Total)> PagedAsync(
        string? pileNo,
        CompareLevel? level,
        int page,
        int pageSize,
        bool onlyDeviation = false,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.InventoryCompares.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(pileNo))
        {
            query = query.Where(x => x.PileNo == pileNo);
        }

        if (level.HasValue)
        {
            query = query.Where(x => x.Level == level.Value);
        }

        // 仅看有偏差：与 level 过滤叠加，服务端过滤才能保证 total 与分页准确。
        // 前端曾经有这个勾选项但完全没有传参，勾选后列表纹丝不动。
        if (onlyDeviation)
        {
            query = query.Where(x => x.Level != CompareLevel.Normal);
        }

        var total = await query.LongCountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(x => x.StatDate)
            .ThenByDescending(x => x.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, total);
    }

    /// <inheritdoc />
    /// <inheritdoc />
    public async Task<List<InventoryCompare>> GetByStatPeriodAsync(
        DateTime fromUtc,
        DateTime toUtc,
        CancellationToken cancellationToken = default)
    {
        // 日报按日汇总用：过滤下推到数据库。
        return await _dbContext.InventoryCompares
            .AsNoTracking()
            .Where(x => x.StatDate >= fromUtc && x.StatDate < toUtc)
            .OrderByDescending(x => x.StatDate)
            .ToListAsync(cancellationToken);
    }

    public async Task<List<InventoryCompare>> GetRecentAsync(string pileNo, int take, CancellationToken cancellationToken = default)
    {
        return await _dbContext.InventoryCompares
            .AsNoTracking()
            .Where(x => x.PileNo == pileNo)
            .OrderByDescending(x => x.StatDate)
            .ThenByDescending(x => x.Id)
            .Take(take)
            .ToListAsync(cancellationToken);
    }
}
