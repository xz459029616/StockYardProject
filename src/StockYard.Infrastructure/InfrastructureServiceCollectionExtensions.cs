using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MySqlConnector;
using StockYard.Application.Interfaces;
using StockYard.Application.Options;
using StockYard.Infrastructure.Opc;
using StockYard.Infrastructure.ThirdParty;
using StockYard.Infrastructure.Persistence;
using StockYard.Infrastructure.Persistence.Repositories;

namespace StockYard.Infrastructure;

/// <summary>
/// 基础设施层依赖注入注册扩展。
/// </summary>
public static class InfrastructureServiceCollectionExtensions
{
    /// <summary>
    /// 注册 Infrastructure 层（数据库上下文、仓储、工作单元、OPC UA）。
    /// </summary>
    /// <param name="services">服务集合。</param>
    /// <param name="configuration">配置。</param>
    /// <returns>服务集合。</returns>
    public static IServiceCollection AddStockYardInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // 数据库提供程序由配置决定：
        //   Provider = MySql   → 生产环境（默认）
        //   Provider = Sqlite  → 本地开发联调，无需安装数据库
        // 之所以支持双 Provider：现场开发机上往往没有 MySQL 实例，
        // 而"能跑起来"是验证业务逻辑的前提。
        // 注意：SQLite 仅供开发联调，生产部署一律走 MySQL + deploy.sql。
        var provider = configuration["Database:Provider"] ?? "MySql";

        if (string.Equals(provider, "Sqlite", StringComparison.OrdinalIgnoreCase))
        {
            var sqliteConnection = configuration.GetConnectionString("SqliteConnection")
                ?? "Data Source=stockyard_dev.db";

            services.AddDbContext<StockYardDbContext>(options => options.UseSqlite(sqliteConnection));
        }
        else
        {
            // EF Core DbContext：连接串完全来自配置（appsettings.json / 环境变量 / 配置中心）。
            var connectionString = configuration.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException("缺少数据库连接串配置：ConnectionStrings:DefaultConnection。");

            // 显式指定 MySQL 版本，不使用 ServerVersion.AutoDetect：
            // AutoDetect 会在服务启动时主动连接数据库，数据库暂时不可用会导致整个应用起不来，
            // 这在现场环境（数据库重启、网络抖动）是不必要的风险。EF Core 是惰性连接，
            // 数据库恢复后首次请求自动重连即可。
            var serverVersion = new MySqlServerVersion(new Version(8, 0, 36));

            // 建连超时 5 秒：数据库地址不可达时快速失败，而不是长时间挂起。
            // 用 MySqlConnectionStringBuilder 显式设置，不依赖连接串里是否写了该参数。
            var mysqlBuilder = new MySqlConnectionStringBuilder(connectionString)
            {
                ConnectionTimeout = 5
            };

            services.AddDbContext<StockYardDbContext>(options =>
                options.UseMySql(
                    mysqlBuilder.ConnectionString,
                    serverVersion,
                    mysqlOptions =>
                    {
                        // 【v1.3.2 修复】不启用 EnableRetryOnFailure。
                        // Pomelo 的 MySqlRetryingExecutionStrategy 与应用层手动事务不兼容：
                        // IUnitOfWork.BeginTransactionAsync 开启事务后，里面的 SaveChangesAsync
                        // 会抛 "does not support user-initiated transactions"——
                        // 表现为标定上报 HTTP 200 但业务码 50001，数据一条也没落库。
                        // 现场 MySQL 部署在本机 127.0.0.1，瞬时网络故障概率低；
                        // 真失败时由异常中间件返回 X-Retryable=true，前端/第三方据此重试。
                        // 单条命令超时 15 秒
                        mysqlOptions.CommandTimeout(15);
                    }));
        }

        services.AddScoped<IUnitOfWork, EfUnitOfWork>();
        services.AddScoped<ICalibrationRepository, CalibrationRepository>();
        services.AddScoped<IStockpileRepository, StockpileRepository>();
        services.AddScoped<IWorkOrderRepository, WorkOrderRepository>();
        services.AddScoped<ICompareRepository, CompareRepository>();
        services.AddScoped<IMixCheckRepository, MixCheckRepository>();
        services.AddScoped<IShiftHandoverRepository, ShiftHandoverRepository>();
        services.AddScoped<IParamTemplateRepository, ParamTemplateRepository>();
        services.AddScoped<ISysUserRepository, SysUserRepository>();
        services.AddScoped<IScannerCalibTaskRepository, ScannerCalibTaskRepository>();
        services.AddScoped<IMeterStockRepository, MeterStockRepository>();
        services.AddScoped<ICalibrationAnomalyRepository, CalibrationAnomalyRepository>();
        services.AddScoped<ITuningRecordRepository, TuningRecordRepository>();
        services.AddScoped<IPileAdviceRepository, PileAdviceRepository>();
        services.AddScoped<IWorkPlanRepository, WorkPlanRepository>();

        // 功能补全：异常波动阈值配置（S1.4）
        services.Configure<CalibrationAnomalyOptions>(configuration.GetSection(CalibrationAnomalyOptions.SectionName));

        // 扫描仪标定链路（定时调度已移除，保留配置、客户端、Token、服务与仓储供按需调用/查询）
        services.Configure<ScannerCalibrationOptions>(configuration.GetSection(ScannerCalibrationOptions.SectionName));
        services.AddSingleton<IThirdPartyTokenProvider, ThirdPartyTokenProvider>();
        services.AddScoped<IThirdPartyCalibrationClient, ThirdPartyCalibrationClient>();
        services.AddScoped<StockYard.Application.Services.ScannerCalibrationService>();

        // 指令-反馈配对服务（需求 S3.2）
        services.AddScoped<StockYard.Application.Services.WorkOrderPairingService>();

        // 生产日报服务（需求 A12）
        services.AddScoped<StockYard.Application.Services.ReportAppService>();

        // OPC UA：配置绑定 + 客户端封装 + 后台服务。
        services.Configure<OpcUaOptions>(configuration.GetSection(OpcUaOptions.SectionName));
        services.AddSingleton<OpcUaClientWrapper>();
        services.AddHostedService<OpcUaHostedService>();

        // 智能作业（3D 可视化料场）：复用第三方 Token 提供器，PLC 网关与料堆数据提供者为单例。
        services.Configure<SmartOperationOptions>(configuration.GetSection(SmartOperationOptions.SectionName));
        services.AddSingleton<ISmartPlcGateway, StockYard.Infrastructure.SmartOperation.SmartPlcGateway>();
        services.AddSingleton<ISmartPileDataProvider, StockYard.Infrastructure.SmartOperation.SmartPileDataProvider>();
        services.AddSingleton<ISmartMachineConfigProvider,
            StockYard.Application.SmartOperation.SmartMachineConfigProvider>();
        services.AddSingleton<StockYard.Application.SmartOperation.SmartOperationService>();
        services.AddSingleton<StockYard.Infrastructure.SmartOperation.SmartModelSyncService>();
        services.AddSingleton<ISmartModelSyncService>(sp => sp.GetRequiredService<StockYard.Infrastructure.SmartOperation.SmartModelSyncService>());
        services.AddHostedService(sp => sp.GetRequiredService<StockYard.Infrastructure.SmartOperation.SmartModelSyncService>());

        return services;
    }
}
