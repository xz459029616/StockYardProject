using Microsoft.EntityFrameworkCore;
using StockYard.Application.Interfaces;
using StockYard.Domain.Entities;

namespace StockYard.Infrastructure.Persistence.Repositories;

/// <summary>
/// 料堆台账仓储实现。
/// </summary>
public class StockpileRepository : IStockpileRepository
{
    private readonly StockYardDbContext _dbContext;

    /// <summary>创建料堆台账仓储。</summary>
    /// <param name="dbContext">数据库上下文。</param>
    public StockpileRepository(StockYardDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    /// <inheritdoc />
    public Task<Pile?> GetByPileNoAsync(string pileNo, CancellationToken cancellationToken = default)
    {
        return _dbContext.Stockpiles
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.PileNo == pileNo, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<List<Pile>> ListAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.Stockpiles
            .AsNoTracking()
            .OrderBy(x => x.PileNo)
            .ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task AddAsync(Pile pile, CancellationToken cancellationToken = default)
    {
        await _dbContext.Stockpiles.AddAsync(pile, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task UpdateAsync(Pile pile, CancellationToken cancellationToken = default)
    {
        // 实体为跟踪状态时直接更新；为兼容非跟踪场景，这里按主键重新挂载。
        var tracked = await _dbContext.Stockpiles.FirstOrDefaultAsync(x => x.PileNo == pile.PileNo, cancellationToken);
        if (tracked == null)
        {
            _dbContext.Stockpiles.Update(pile);
        }
        else
        {
            tracked.ApplyCalibration(pile.Volume, pile.Tonnage, pile.CalibVer, pile.CloudPath, pile.UpdatedAt);
            // 料种补录：ApplyCalibration 不覆盖 PileType，这里单独同步，
            // 否则"改料种"接口传来的新料种会被吞掉。其它调用方传的就是原料种，同步无副作用。
            _dbContext.Entry(tracked).Property(x => x.PileType).CurrentValue = pile.PileType;
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
