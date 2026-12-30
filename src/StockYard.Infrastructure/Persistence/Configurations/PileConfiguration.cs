using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StockYard.Domain.Entities;

namespace StockYard.Infrastructure.Persistence.Configurations;

/// <summary>
/// 料堆台账（stockpile）映射配置。
/// </summary>
public class PileConfiguration : IEntityTypeConfiguration<Pile>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<Pile> builder)
    {
        builder.ToTable("stockpile");

        builder.HasKey(x => x.PileNo);
        builder.Property(x => x.PileNo).HasColumnName("pile_no").HasMaxLength(64).IsRequired();
        builder.Property(x => x.PileType).HasColumnName("pile_type").HasMaxLength(64).IsRequired();
        builder.Property(x => x.Volume).HasColumnName("volume").HasPrecision(18, 3);
        builder.Property(x => x.Tonnage).HasColumnName("tonnage").HasPrecision(18, 3);
        builder.Property(x => x.CalibVer).HasColumnName("calib_ver").HasMaxLength(32).IsRequired();
        builder.Property(x => x.CloudPath).HasColumnName("cloud_path").HasMaxLength(512);
        builder.Property(x => x.UpdatedAt).HasColumnName("updated_at").HasColumnType("datetime(3)");

        builder.HasIndex(x => x.PileType).HasDatabaseName("idx_stockpile_pile_type");
    }
}
