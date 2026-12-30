using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StockYard.Domain.Entities;

namespace StockYard.Infrastructure.Persistence.Configurations;

/// <summary>
/// 防混料检查（mix_check）映射配置。
/// </summary>
public class MixCheckConfiguration : IEntityTypeConfiguration<MixCheck>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<MixCheck> builder)
    {
        builder.ToTable("mix_check");

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
        builder.Property(x => x.BatchNo).HasColumnName("batch_no").HasMaxLength(64).IsRequired();
        builder.Property(x => x.HopperWeight).HasColumnName("hopper_weight").HasPrecision(18, 3);
        builder.Property(x => x.BeltQty).HasColumnName("belt_qty").HasPrecision(18, 3);
        builder.Property(x => x.ResidueQty).HasColumnName("residue_qty").HasPrecision(18, 3);
        builder.Property(x => x.Action).HasColumnName("action").HasConversion<int>();
        builder.Property(x => x.WaivedBy).HasColumnName("waived_by").HasMaxLength(64);
        builder.Property(x => x.WaivedReason).HasColumnName("waived_reason").HasMaxLength(512);
        builder.Property(x => x.ApprovedBy).HasColumnName("approved_by").HasMaxLength(64);
        builder.Property(x => x.CreatedAt).HasColumnName("created_at").HasColumnType("datetime(3)");

        builder.HasIndex(x => new { x.BatchNo, x.CreatedAt }).HasDatabaseName("idx_mix_check_batch_created");
    }
}
