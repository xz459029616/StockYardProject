using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StockYard.Domain.Entities;

namespace StockYard.Infrastructure.Persistence.Configurations;

/// <summary>计量秤实时库存（meter_stock）映射配置。</summary>
public class MeterStockConfiguration : IEntityTypeConfiguration<MeterStock>
{
    public void Configure(EntityTypeBuilder<MeterStock> builder)
    {
        builder.ToTable("meter_stock");

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
        builder.Property(x => x.PileNo).HasColumnName("pile_no").HasMaxLength(64).IsRequired();
        builder.Property(x => x.ScaleNo).HasColumnName("scale_no").HasMaxLength(64).IsRequired();
        builder.Property(x => x.StatDate).HasColumnName("stat_date").HasColumnType("date");
        builder.Property(x => x.ReadingAt).HasColumnName("reading_at").HasColumnType("datetime(3)");
        builder.Property(x => x.StockBalance).HasColumnName("stock_balance").HasPrecision(18, 3);
        builder.Property(x => x.RealtimeReduce).HasColumnName("realtime_reduce").HasPrecision(18, 3);
        builder.Property(x => x.NetQty).HasColumnName("net_qty").HasPrecision(18, 3);
        builder.Property(x => x.DeltaQty).HasColumnName("delta_qty").HasPrecision(18, 3);
        builder.Property(x => x.BatchNo).HasColumnName("batch_no").HasMaxLength(64);
        builder.Property(x => x.Source).HasColumnName("source").HasMaxLength(32).IsRequired();
        builder.Property(x => x.QualityFlag).HasColumnName("quality_flag");
        builder.Property(x => x.CreatedAt).HasColumnName("created_at").HasColumnType("datetime(3)");

        // 幂等唯一键：同一堆 + 同一秤 + 同一采集时刻只允许一条。
        builder.HasIndex(x => new { x.PileNo, x.ScaleNo, x.ReadingAt })
            .IsUnique()
            .HasDatabaseName("uk_meter_reading");

        // 双库对比按堆号 + 统计日期对齐取数。
        builder.HasIndex(x => new { x.PileNo, x.StatDate })
            .HasDatabaseName("idx_meter_pile_date");

        // 按统计日期 + 质量标记过滤（异常批次剔除）。
        builder.HasIndex(x => new { x.StatDate, x.QualityFlag })
            .HasDatabaseName("idx_meter_stat_quality");
    }
}
