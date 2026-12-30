using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using StockYard.Domain.Entities;
using StockYard.Domain.Enums;
using StockYard.Infrastructure.Persistence;

namespace StockYard.Infrastructure.Persistence;

/// <summary>
/// 开发模式数据库初始化器。
/// </summary>
/// <remarks>
/// <para><strong>仅用于本地开发联调</strong>，由配置 <c>Database:AutoCreate=true</c> 触发。</para>
/// <para><strong>生产环境严禁启用</strong>——生产部署走 <c>database/deploy.sql</c> 手工执行迁移脚本。
/// 原因：标定流水表是"只增不改"的审计证据，自动建表/自动迁移可能覆盖或破坏该约束，
/// 而且生产库变更必须经过评审与备份。</para>
/// </remarks>
public sealed class DevelopmentDatabaseInitializer
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<DevelopmentDatabaseInitializer> _logger;

    /// <summary>构造初始化器。</summary>
    /// <param name="serviceProvider">服务提供者。</param>
    /// <param name="logger">日志记录器。</param>
    public DevelopmentDatabaseInitializer(IServiceProvider serviceProvider, ILogger<DevelopmentDatabaseInitializer> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    /// <summary>
    /// 建表并写入种子数据。
    /// </summary>
    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        using var scope = _serviceProvider.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<StockYardDbContext>();

        // 开发模式用 Migrate 而非 EnsureCreated。
        //
        // <para><b>为什么</b>：EnsureCreated 只在"库不存在"时建表，
        // 库一旦存在就<b>什么都不做</b>——加了新字段后开发库不会更新，
        // 表现为运行时报 "no such column"。每次改实体都得手动删库重建，太容易忘。</para>
        //
        // <para>Migrate 会按迁移历史补齐缺失的表与列：空库时应用全部迁移（等价于建表），
        // 已有库时只应用未执行的那些。开发库的迁移历史表与生产无关，
        // 不影响"生产手工执行 deploy.sql"的运维方式。</para>
        await dbContext.Database.MigrateAsync(cancellationToken);
        _logger.LogInformation("开发模式数据库已就绪（迁移已应用）。");

        await SeedUsersAsync(dbContext, cancellationToken);
        await SeedStockpilesAsync(dbContext, cancellationToken);
    }

    /// <summary>
    /// 写入四个岗位的种子账号。
    /// </summary>
    /// <param name="dbContext">数据库上下文。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    private async Task SeedUsersAsync(StockYardDbContext dbContext, CancellationToken cancellationToken)
    {
        if (await dbContext.SysUsers.AnyAsync(cancellationToken))
        {
            return;
        }

        // 开发环境统一初始密码。生产环境必须由管理员逐个分配并强制首次改密。
        const string initialPassword = "Stock@2026";

        var users = new[]
        {
            new SysUser("admin", "系统管理员", Hash(initialPassword), JobRole.Administrator),
            new SysUser("u1001", "调度员张三", Hash(initialPassword), JobRole.Scheduler),
            new SysUser("u1002", "库存员李四", Hash(initialPassword), JobRole.Inventory),
            new SysUser("u1003", "标定员王五", Hash(initialPassword), JobRole.Operator),
            new SysUser("u1004", "报表员赵六", Hash(initialPassword), JobRole.Reporter)
        };

        await dbContext.SysUsers.AddRangeAsync(users, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("已写入 {Count} 个开发账号，初始密码：{Password}", users.Length, initialPassword);
    }

    /// <summary>
    /// 写入几条料堆样例数据，便于联调时观察标定与对比流程。
    /// </summary>
    /// <param name="dbContext">数据库上下文。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    private async Task SeedStockpilesAsync(StockYardDbContext dbContext, CancellationToken cancellationToken)
    {
        if (await dbContext.Stockpiles.AnyAsync(cancellationToken))
        {
            return;
        }

        // 料堆通过 ApplyCalibration 应用标定结果（对应真实的标定流程），
        // 而不是直接塞入体积吨位——保证种子数据与真实入库路径一致。
        var piles = new[]
        {
            new Pile("A-01", "铁矿粉"),
            new Pile("A-02", "铁矿粉"),
            new Pile("B-01", "球团矿"),
            new Pile("B-02", "返矿")
        };

        piles[0].ApplyCalibration(12580.5m, 18760.25m, "V20261029-01", null, DateTime.UtcNow);
        piles[1].ApplyCalibration(8320.0m, 12400.0m, "V20261029-01", null, DateTime.UtcNow);
        piles[2].ApplyCalibration(6400.0m, 9120.0m, "V20261029-01", null, DateTime.UtcNow);
        piles[3].ApplyCalibration(2100.0m, 2980.0m, "V20261029-01", null, DateTime.UtcNow);

        await dbContext.Stockpiles.AddRangeAsync(piles, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("已写入 {Count} 条料堆样例数据。", piles.Length);
    }

    /// <summary>生成 BCrypt 哈希。</summary>
    /// <param name="password">明文密码。</param>
    /// <returns>哈希值。</returns>
    private static string Hash(string password) => BCrypt.Net.BCrypt.HashPassword(password, 11);
}
