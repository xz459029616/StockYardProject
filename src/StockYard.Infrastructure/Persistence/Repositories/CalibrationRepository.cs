using Microsoft.EntityFrameworkCore;
using StockYard.Application.Interfaces;
using StockYard.Domain.Entities;
using StockYard.Domain.ValueObjects;

namespace StockYard.Infrastructure.Persistence.Repositories;

/// <summary>
/// 标定流水仓储实现。
/// </summary>
/// <remarks>
/// 本仓储<strong>只提供新增与查询</strong>，没有任何 Update / Delete 方法，
/// 从实现层面落实"标定流水只增不改"。
/// </remarks>
public class CalibrationRepository : ICalibrationRepository
{
    private readonly StockYardDbContext _dbContext;

    /// <summary>创建标定流水仓储。</summary>
    /// <param name="dbContext">数据库上下文。</param>
    public CalibrationRepository(StockYardDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    /// <inheritdoc />
    public async Task<long> AddAsync(CalibrationRecord record, CancellationToken cancellationToken = default)
    {
        await _dbContext.CalibrationRecords.AddAsync(record, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return record.Id;
    }

    /// <inheritdoc />
    public Task<CalibrationRecord?> GetByIdAsync(long id, CancellationToken cancellationToken = default)
    {
        return _dbContext.CalibrationRecords
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
    }

    /// <inheritdoc />
    public Task<CalibrationRecord?> GetByVersionAsync(string pileNo, string versionNo, CancellationToken cancellationToken = default)
    {
        return _dbContext.CalibrationRecords
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.PileNo == pileNo && x.VersionNo == versionNo, cancellationToken);
    }

    /// <inheritdoc />
    /// <inheritdoc />
    public Task<bool> ExistsByScanNoAsync(
        string pileNo,
        string scanNo,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(scanNo))
        {
            return Task.FromResult(false);
        }

        return _dbContext.CalibrationRecords
            .AsNoTracking()
            .AnyAsync(x => x.PileNo == pileNo && x.ScanNo == scanNo, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<List<CalibrationRecord>> GetByPeriodAsync(
        DateTime fromUtc,
        DateTime toUtc,
        string? pileNo = null,
        CancellationToken cancellationToken = default)
    {
        // 日报按日汇总时把过滤下推到数据库，避免"取最新 N 条再在内存里筛"
        // 导致历史日期查不到数据。
        var query = _dbContext.CalibrationRecords.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(pileNo))
        {
            query = query.Where(x => x.PileNo == pileNo);
        }

        return await query
            .Where(x => x.CreatedAt >= fromUtc && x.CreatedAt < toUtc)
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<CalibrationRecord?> GetLatestBeforeAsync(
        string pileNo,
        DateTime before,
        CancellationToken cancellationToken = default)
    {
        // 指令-反馈配对（需求 S3.2.3）要算标定增量，
        // 增量 = 本次标定量 - 上一次标定量，所以必须能取到"上一次"。
        // 库内时间统一本地北京时间，直接用传入时刻查询。
        var utc = before;

        return await _dbContext.CalibrationRecords
            .AsNoTracking()
            .Where(x => x.PileNo == pileNo && x.CreatedAt < utc)
            .OrderByDescending(x => x.CreatedAt)
            .ThenByDescending(x => x.Id)
            .FirstOrDefaultAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<int> GetMaxSequenceOfDayAsync(string pileNo, DateTime date, CancellationToken cancellationToken = default)
    {
        // 版本号日期前缀按本地日期，与 CalibrationVersion 一致。
        var dayStart = date.Date;
        var dayEnd = dayStart.AddDays(1);

        // 版本号形如 V20261029-03，取出日期前缀后再解析序号，避免依赖数据库字符串函数。
        var prefix = $"V{dayStart:yyyyMMdd}-";

        var versions = await _dbContext.CalibrationRecords
            .AsNoTracking()
            .Where(x => x.PileNo == pileNo
                        && x.CreatedAt >= dayStart
                        && x.CreatedAt < dayEnd)
            .Select(x => x.VersionNo)
            .ToListAsync(cancellationToken);

        var max = 0;
        foreach (var version in versions)
        {
            if (version.StartsWith(prefix, StringComparison.Ordinal))
            {
                var seq = CalibrationVersion.ParseSequence(version);
                if (seq > max)
                {
                    max = seq;
                }
            }
        }

        return max;
    }

    /// <inheritdoc />
    public async Task<(List<CalibrationRecord> Items, long Total)> PagedAsync(
        string? pileNo,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.CalibrationRecords.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(pileNo))
        {
            query = query.Where(x => x.PileNo == pileNo);
        }

        var total = await query.LongCountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(x => x.CreatedAt)
            .ThenByDescending(x => x.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, total);
    }
}
