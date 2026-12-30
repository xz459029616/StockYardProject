using Microsoft.EntityFrameworkCore.Storage;
using StockYard.Application.Interfaces;

namespace StockYard.Infrastructure.Persistence;

/// <summary>
/// 基于 EF Core 的工作单元实现。
/// </summary>
/// <remarks>
/// 显式暴露 Begin/Commit/Rollback，让应用服务可以精确控制事务边界；
/// 若未显式开启事务，CommitAsync 会退化为普通 SaveChanges。
/// </remarks>
public class EfUnitOfWork : IUnitOfWork
{
    private readonly StockYardDbContext _dbContext;
    private IDbContextTransaction? _transaction;

    /// <summary>创建工作单元。</summary>
    /// <param name="dbContext">数据库上下文。</param>
    public EfUnitOfWork(StockYardDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    /// <inheritdoc />
    public async Task BeginTransactionAsync(CancellationToken cancellationToken = default)
    {
        if (_transaction != null)
        {
            return;
        }

        _transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<int> CommitAsync(CancellationToken cancellationToken = default)
    {
        var affected = await _dbContext.SaveChangesAsync(cancellationToken);

        if (_transaction != null)
        {
            await _transaction.CommitAsync(cancellationToken);
            await _transaction.DisposeAsync();
            _transaction = null;
        }

        return affected;
    }

    /// <inheritdoc />
    public async Task RollbackAsync(CancellationToken cancellationToken = default)
    {
        if (_transaction == null)
        {
            return;
        }

        await _transaction.RollbackAsync(cancellationToken);
        await _transaction.DisposeAsync();
        _transaction = null;
    }

    /// <inheritdoc />
    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return _dbContext.SaveChangesAsync(cancellationToken);
    }
}
