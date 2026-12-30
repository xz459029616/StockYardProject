using Microsoft.EntityFrameworkCore;
using StockYard.Application.Interfaces;
using StockYard.Domain.Entities;

namespace StockYard.Infrastructure.Persistence.Repositories;

/// <summary>
/// 交接班仓储实现。
/// </summary>
public class ShiftHandoverRepository : IShiftHandoverRepository
{
    private readonly StockYardDbContext _dbContext;

    /// <summary>创建交接班仓储。</summary>
    /// <param name="dbContext">数据库上下文。</param>
    public ShiftHandoverRepository(StockYardDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    /// <inheritdoc />
    public async Task AddAsync(ShiftHandover handover, CancellationToken cancellationToken = default)
    {
        await _dbContext.ShiftHandovers.AddAsync(handover, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    /// <inheritdoc />
    public Task<ShiftHandover?> GetByIdAsync(long id, CancellationToken cancellationToken = default)
    {
        return _dbContext.ShiftHandovers
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<(List<ShiftHandover> Items, long Total)> PagedAsync(
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.ShiftHandovers.AsNoTracking();

        var total = await query.LongCountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(x => x.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, total);
    }
}
