using Microsoft.EntityFrameworkCore;
using StockYard.Application.Interfaces;
using StockYard.Domain.Entities;

namespace StockYard.Infrastructure.Persistence.Repositories;

/// <summary>
/// 参数模板仓储实现。
/// </summary>
public class ParamTemplateRepository : IParamTemplateRepository
{
    private readonly StockYardDbContext _dbContext;

    /// <summary>创建参数模板仓储。</summary>
    /// <param name="dbContext">数据库上下文。</param>
    public ParamTemplateRepository(StockYardDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    /// <inheritdoc />
    public async Task AddAsync(ParamTemplate template, CancellationToken cancellationToken = default)
    {
        await _dbContext.ParamTemplates.AddAsync(template, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    /// <inheritdoc />
    public Task<ParamTemplate?> GetByIdAsync(long id, CancellationToken cancellationToken = default)
    {
        return _dbContext.ParamTemplates
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
    }

    /// <inheritdoc />
    public async Task UpdateAsync(ParamTemplate template, CancellationToken cancellationToken = default)
    {
        var tracked = await _dbContext.ParamTemplates.FirstOrDefaultAsync(x => x.Id == template.Id, cancellationToken);
        if (tracked == null)
        {
            _dbContext.ParamTemplates.Update(template);
        }
        else
        {
            tracked.Update(template.TemplateName, template.PileNo, template.OrderType, template.ParamsJson);
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<bool> DeleteAsync(long id, CancellationToken cancellationToken = default)
    {
        var template = await _dbContext.ParamTemplates.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (template == null)
        {
            return false;
        }

        _dbContext.ParamTemplates.Remove(template);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }

    /// <inheritdoc />
    public async Task<(List<ParamTemplate> Items, long Total)> PagedAsync(
        string? pileNo,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.ParamTemplates.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(pileNo))
        {
            query = query.Where(x => x.PileNo == pileNo);
        }

        var total = await query.LongCountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(x => x.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, total);
    }
}
