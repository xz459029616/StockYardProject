using Microsoft.EntityFrameworkCore;
using StockYard.Domain.Entities;

namespace StockYard.Infrastructure.Persistence;

/// <summary>
/// 料场数据库上下文。
/// </summary>
/// <remarks>
/// <para>表名与列名统一使用 snake_case 风格，与 MySQL 既有规范保持一致。</para>
/// <para>本项目<strong>不提供</strong> EF Core 自动迁移：台账表结构属于核心资产，
/// 任何变更都必须经 DBA 评审并手工维护迁移脚本，见 <c>Persistence/Migrations/README.md</c>。</para>
/// </remarks>
public class StockYardDbContext : DbContext
{
    /// <summary>创建数据库上下文。</summary>
    /// <param name="options">上下文选项。</param>
    public StockYardDbContext(DbContextOptions<StockYardDbContext> options) : base(options)
    {
    }

    /// <summary>料堆台账。</summary>
    public DbSet<Pile> Stockpiles => Set<Pile>();

    /// <summary>标定流水（只增不改）。</summary>
    public DbSet<CalibrationRecord> CalibrationRecords => Set<CalibrationRecord>();

    /// <summary>扫描仪定时标定任务队列（状态可更新）。</summary>
    public DbSet<ScannerCalibTask> ScannerCalibTasks => Set<ScannerCalibTask>();

    /// <summary>计量秤实时库存（第二张对比源表，只增不改）。</summary>
    public DbSet<MeterStock> MeterStocks => Set<MeterStock>();

    /// <summary>作业指令。</summary>
    public DbSet<WorkOrder> WorkOrders => Set<WorkOrder>();

    /// <summary>双库对比记录。</summary>
    public DbSet<InventoryCompare> InventoryCompares => Set<InventoryCompare>();

    /// <summary>防混料检查记录。</summary>
    public DbSet<MixCheck> MixChecks => Set<MixCheck>();

    /// <summary>交接班记录。</summary>
    public DbSet<ShiftHandover> ShiftHandovers => Set<ShiftHandover>();

    /// <summary>参数模板。</summary>
    public DbSet<ParamTemplate> ParamTemplates => Set<ParamTemplate>();
    public DbSet<SysUser> SysUsers => Set<SysUser>();

    /// <summary>标定异常波动检测记录（S1.4）。</summary>
    public DbSet<CalibrationAnomaly> CalibrationAnomalies => Set<CalibrationAnomaly>();

    /// <summary>参数调优台账（S3.3）。</summary>
    public DbSet<TuningRecord> TuningRecords => Set<TuningRecord>();

    /// <summary>扩堆减堆建议（S2.7）。</summary>
    public DbSet<PileAdvice> PileAdvices => Set<PileAdvice>();

    /// <summary>作业计划量（S2.4 作业进度看板 - 计划侧）。</summary>
    public DbSet<WorkPlan> WorkPlans => Set<WorkPlan>();

    /// <inheritdoc />
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfigurationsFromAssembly(typeof(StockYardDbContext).Assembly);
    }
}
