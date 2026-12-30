namespace StockYard.Application.Interfaces;

/// <summary>
/// 工作单元（事务边界）。
/// </summary>
/// <remarks>
/// 应用服务的跨表写入（如标定：写 calib_record + 更新 stockpile）必须在同一事务内完成，
/// 避免出现"流水写了但台账没更新"的中间态。
/// </remarks>
public interface IUnitOfWork
{
    /// <summary>
    /// 开启事务。
    /// </summary>
    /// <param name="cancellationToken">取消令牌。</param>
    Task BeginTransactionAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// 提交事务并保存变更。
    /// </summary>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>受影响的行数。</returns>
    Task<int> CommitAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// 回滚事务。
    /// </summary>
    /// <param name="cancellationToken">取消令牌。</param>
    Task RollbackAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// 保存变更（不显式管理事务时使用）。
    /// </summary>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>受影响的行数。</returns>
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
