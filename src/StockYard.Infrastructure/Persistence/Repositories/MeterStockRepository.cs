using Microsoft.EntityFrameworkCore;
using StockYard.Application.Interfaces;
using StockYard.Domain.Entities;
using StockYard.Domain.Enums;

namespace StockYard.Infrastructure.Persistence.Repositories;

/// <summary>计量秤实时库存仓储实现（只增不改）。</summary>
public class MeterStockRepository : IMeterStockRepository
{
    private readonly StockYardDbContext _dbContext;

    public MeterStockRepository(StockYardDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<long> AddAsync(MeterStock reading, CancellationToken cancellationToken = default)
    {
        await _dbContext.MeterStocks.AddAsync(reading, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return reading.Id;
    }

    public async Task<int> AddRangeAsync(
        IReadOnlyList<MeterStock> readings, CancellationToken cancellationToken = default)
    {
        if (readings.Count == 0)
        {
            return 0;
        }

        await _dbContext.MeterStocks.AddRangeAsync(readings, cancellationToken);
        return await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public Task<bool> ExistsByFingerprintAsync(
        string pileNo, string scaleNo, DateTime readingAt, CancellationToken cancellationToken = default)
    {
        return _dbContext.MeterStocks
            .AsNoTracking()
            .AnyAsync(
                x => x.PileNo == pileNo && x.ScaleNo == scaleNo && x.ReadingAt == readingAt,
                cancellationToken);
    }

    public Task<List<MeterStock>> GetByPileAndDateAsync(
        string pileNo, DateTime statDate, bool effectiveOnly = false, CancellationToken cancellationToken = default)
    {
        var date = statDate.Date;
        var query = _dbContext.MeterStocks
            .AsNoTracking()
            .Where(x => x.PileNo == pileNo && x.StatDate == date);

        if (effectiveOnly)
        {
            query = query.Where(x => x.QualityFlag != MeterQualityFlag.Abnormal);
        }

        return query
            .OrderByDescending(x => x.ReadingAt)
            .ToListAsync(cancellationToken);
    }

    /// <summary>
    /// 取某堆在某统计日"统计时点之前最近一条有效读数"，用于双库对比对齐。
    /// </summary>
    /// <remarks>
    /// 落实 P3 时点对齐与 R12：只允许取不晚于截止时点的数据，且剔除异常批次，
    /// 避免"两侧数据时点差异导致偏差率失真"。
    /// </remarks>
    public Task<MeterStock?> GetEffectiveAtAsync(
        string pileNo, DateTime statDate, DateTime cutoffAt, CancellationToken cancellationToken = default)
    {
        var date = statDate.Date;
        return _dbContext.MeterStocks
            .AsNoTracking()
            .Where(x => x.PileNo == pileNo
                        && x.StatDate == date
                        && x.ReadingAt <= cutoffAt
                        && x.QualityFlag != MeterQualityFlag.Abnormal)
            .OrderByDescending(x => x.ReadingAt)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public Task<List<MeterStock>> GetByPeriodAsync(
        DateTime from, DateTime to, CancellationToken cancellationToken = default)
    {
        return _dbContext.MeterStocks
            .AsNoTracking()
            .Where(x => x.ReadingAt >= from && x.ReadingAt <= to)
            .OrderBy(x => x.ReadingAt)
            .ThenBy(x => x.Id)
            .ToListAsync(cancellationToken);
    }

    public async Task<(List<MeterStock> Items, long Total)> PagedAsync(
        string? pileNo, DateTime? from, DateTime? to, MeterQualityFlag? qualityFlag,
        int page, int pageSize, CancellationToken cancellationToken = default)
    {
        var query = _dbContext.MeterStocks.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(pileNo))
        {
            query = query.Where(x => x.PileNo == pileNo);
        }

        if (from.HasValue)
        {
            query = query.Where(x => x.StatDate >= from.Value.Date);
        }

        if (to.HasValue)
        {
            query = query.Where(x => x.StatDate <= to.Value.Date);
        }

        if (qualityFlag.HasValue)
        {
            query = query.Where(x => x.QualityFlag == qualityFlag.Value);
        }

        var total = await query.LongCountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(x => x.ReadingAt)
            .ThenByDescending(x => x.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, total);
    }
}
