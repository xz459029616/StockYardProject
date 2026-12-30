using Microsoft.EntityFrameworkCore;
using StockYard.Application.Interfaces;
using StockYard.Domain.Entities;

namespace StockYard.Infrastructure.Persistence.Repositories;

/// <summary>
/// 系统用户仓储实现。
/// </summary>
public sealed class SysUserRepository : ISysUserRepository
{
    private readonly StockYardDbContext _dbContext;

    /// <summary>构造用户仓储。</summary>
    /// <param name="dbContext">数据库上下文。</param>
    public SysUserRepository(StockYardDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    /// <inheritdoc />
    public Task<SysUser?> GetByUserNameAsync(string userName, CancellationToken cancellationToken = default)
    {
        // 不使用 AsNoTracking：登录需要更新失败计数与锁定时间。
        return _dbContext.SysUsers
            .FirstOrDefaultAsync(x => x.UserName == userName, cancellationToken);
    }

    /// <inheritdoc />
    public Task<SysUser?> GetByIdAsync(long id, CancellationToken cancellationToken = default)
    {
        return _dbContext.SysUsers
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<long> AddAsync(SysUser user, CancellationToken cancellationToken = default)
    {
        await _dbContext.SysUsers.AddAsync(user, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return user.Id;
    }

    /// <inheritdoc />
    public async Task UpdateAsync(SysUser user, CancellationToken cancellationToken = default)
    {
        var tracked = await _dbContext.SysUsers.FirstOrDefaultAsync(x => x.Id == user.Id, cancellationToken);
        if (tracked is null)
        {
            _dbContext.SysUsers.Update(user);
        }
        else
        {
            // 实体属性为只读，只能通过 EF 的属性覆盖方式写入，
            // 避免为了更新登录时间而开放整个实体的 setter。
            var entry = _dbContext.Entry(tracked);
            entry.Property(u => u.PasswordHash).CurrentValue = user.PasswordHash;
            entry.Property(u => u.FailedLoginCount).CurrentValue = user.FailedLoginCount;
            entry.Property(u => u.LockedUntil).CurrentValue = user.LockedUntil;
            entry.Property(u => u.LastLoginAt).CurrentValue = user.LastLoginAt;
            entry.Property(u => u.IsEnabled).CurrentValue = user.IsEnabled;
            entry.Property(u => u.RealName).CurrentValue = user.RealName;
            entry.Property(u => u.Role).CurrentValue = user.Role;
            entry.Property(u => u.Shift).CurrentValue = user.Shift;
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    /// <inheritdoc />
    public Task<List<SysUser>> ListAsync(CancellationToken cancellationToken = default)
    {
        return _dbContext.SysUsers
            .AsNoTracking()
            .OrderBy(x => x.Id)
            .ToListAsync(cancellationToken);
    }
}
