using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StockYard.Domain.Entities;

namespace StockYard.Infrastructure.Persistence.Configurations;

/// <summary>
/// 作业指令（work_order）映射配置。
/// </summary>
public class WorkOrderConfiguration : IEntityTypeConfiguration<WorkOrder>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<WorkOrder> builder)
    {
        builder.ToTable("work_order");

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
        builder.Property(x => x.OrderNo).HasColumnName("order_no").HasMaxLength(64).IsRequired();
        builder.Property(x => x.MachineNo).HasColumnName("machine_no").HasMaxLength(64);
        builder.Property(x => x.PileNo).HasColumnName("pile_no").HasMaxLength(64);
        builder.Property(x => x.OrderType).HasColumnName("order_type").HasConversion<int>();
        builder.Property(x => x.PlanQty).HasColumnName("plan_qty").HasPrecision(18, 3);
        builder.Property(x => x.ActualQty).HasColumnName("actual_qty").HasPrecision(18, 3);
        builder.Property(x => x.Status).HasColumnName("status").HasConversion<int>();
        builder.Property(x => x.IssuedBy).HasColumnName("issued_by").HasMaxLength(64);
        builder.Property(x => x.IssuedAt).HasColumnName("issued_at").HasColumnType("datetime(3)");
        builder.Property(x => x.FinishedAt).HasColumnName("finished_at").HasColumnType("datetime(3)");

        // ---------- 指令-反馈配对与三项指标（需求 S3.2） ----------

        // 偏差率（百分数）
        builder.Property(x => x.DeviationRate).HasColumnName("deviation_rate").HasPrecision(9, 3);
        // 响应时间（分钟）
        builder.Property(x => x.ResponseMinutes).HasColumnName("response_minutes");
        // 超调幅度（比例，保留符号）
        builder.Property(x => x.SupershootRatio).HasColumnName("supershoot_ratio").HasPrecision(9, 5);
        // 偏差原因分类
        builder.Property(x => x.DeviationCause).HasColumnName("deviation_cause").HasConversion<int>();
        // 配对到的标定版本号与时间（用于追溯实际量来源）
        builder.Property(x => x.PairedCalibVer).HasColumnName("paired_calib_ver").HasMaxLength(64);
        builder.Property(x => x.PairedCalibAt).HasColumnName("paired_calib_at").HasColumnType("datetime(3)");


        builder.HasIndex(x => x.OrderNo).IsUnique().HasDatabaseName("uk_work_order_no");
        builder.HasIndex(x => new { x.MachineNo, x.Status }).HasDatabaseName("idx_work_order_machine_status");
        builder.HasIndex(x => x.PileNo).HasDatabaseName("idx_work_order_pile");
        // 配对查询用：按堆号 + 状态 + 下发时间定位待配对指令
        builder.HasIndex(x => new { x.PileNo, x.Status, x.IssuedAt })
            .HasDatabaseName("idx_work_order_pairing");
    }
}
