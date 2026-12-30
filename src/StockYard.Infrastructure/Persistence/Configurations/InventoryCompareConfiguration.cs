using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StockYard.Domain.Entities;

namespace StockYard.Infrastructure.Persistence.Configurations;

/// <summary>
/// 双库对比（inventory_compare）映射配置。
/// </summary>
public class InventoryCompareConfiguration : IEntityTypeConfiguration<InventoryCompare>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<InventoryCompare> builder)
    {
        builder.ToTable("inventory_compare");

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
        builder.Property(x => x.PileNo).HasColumnName("pile_no").HasMaxLength(64).IsRequired();
        builder.Property(x => x.StatDate).HasColumnName("stat_date").HasColumnType("date");
        builder.Property(x => x.ScanQty).HasColumnName("scan_qty").HasPrecision(18, 3);
        builder.Property(x => x.MeterQty).HasColumnName("meter_qty").HasPrecision(18, 3);
        builder.Property(x => x.DiffQty).HasColumnName("diff_qty").HasPrecision(18, 3);
        builder.Property(x => x.DiffRate).HasColumnName("diff_rate").HasPrecision(10, 4);
        builder.Property(x => x.Level).HasColumnName("level").HasConversion<int>();
        builder.Property(x => x.CauseType).HasColumnName("cause_type").HasConversion<int?>();
        builder.Property(x => x.CauseNote).HasColumnName("cause_note").HasMaxLength(512);
        builder.Property(x => x.TrendFlag).HasColumnName("trend_flag");
        builder.Property(x => x.HandledBy).HasColumnName("handled_by").HasMaxLength(64);
        builder.Property(x => x.HandledAt).HasColumnName("handled_at").HasColumnType("datetime(3)");

        builder.HasIndex(x => new { x.PileNo, x.StatDate }).HasDatabaseName("idx_compare_pile_date");
        builder.HasIndex(x => x.Level).HasDatabaseName("idx_compare_level");
    }
}
