using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StockYard.Domain.Entities;

namespace StockYard.Infrastructure.Persistence.Configurations;

/// <summary>扫描仪定时标定任务队列映射。</summary>
public class ScannerCalibTaskConfiguration : IEntityTypeConfiguration<ScannerCalibTask>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<ScannerCalibTask> builder)
    {
        builder.ToTable("scanner_calib_task");

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
        builder.Property(x => x.BatchNo).HasColumnName("batch_no").HasMaxLength(64).IsRequired();
        builder.Property(x => x.TriggerAt).HasColumnName("trigger_at").HasColumnType("datetime(3)");
        builder.Property(x => x.FetchAt).HasColumnName("fetch_at").HasColumnType("datetime(3)");
        builder.Property(x => x.TriggerStatus).HasColumnName("trigger_status");
        builder.Property(x => x.FetchStatus).HasColumnName("fetch_status");
        builder.Property(x => x.WriteStatus).HasColumnName("write_status");
        builder.Property(x => x.Attempts).HasColumnName("attempts");
        builder.Property(x => x.PayloadJson).HasColumnName("payload_json").HasColumnType("longtext");
        builder.Property(x => x.LastError).HasColumnName("last_error").HasMaxLength(1024);
        builder.Property(x => x.CreatedAt).HasColumnName("created_at").HasColumnType("datetime(3)");
        builder.Property(x => x.UpdatedAt).HasColumnName("updated_at").HasColumnType("datetime(3)");

        builder.HasIndex(x => x.BatchNo).IsUnique().HasDatabaseName("uk_scanner_task_batch");
        builder.HasIndex(x => new { x.FetchStatus, x.FetchAt }).HasDatabaseName("idx_scanner_task_fetch");
        builder.HasIndex(x => new { x.WriteStatus, x.UpdatedAt }).HasDatabaseName("idx_scanner_task_retry");
    }
}
