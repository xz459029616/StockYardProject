using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StockYard.Domain.Entities;

namespace StockYard.Infrastructure.Persistence.Configurations;

/// <summary>
/// 标定流水（calib_record）映射配置。
/// </summary>
/// <remarks>
/// 唯一键 uk_ver(pile_no, version_no) 是"只增不改"审计流水的最后防线：
/// 版本号一旦占用就不允许被第二条记录覆盖。
/// </remarks>
public class CalibrationRecordConfiguration : IEntityTypeConfiguration<CalibrationRecord>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<CalibrationRecord> builder)
    {
        builder.ToTable("calib_record");

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
        builder.Property(x => x.PileNo).HasColumnName("pile_no").HasMaxLength(64).IsRequired();
        builder.Property(x => x.VersionNo).HasColumnName("version_no").HasMaxLength(32).IsRequired();
        builder.Property(x => x.Volume).HasColumnName("volume").HasPrecision(18, 3);
        builder.Property(x => x.Tonnage).HasColumnName("tonnage").HasPrecision(18, 3);
        builder.Property(x => x.BoundaryJson).HasColumnName("boundary_json").HasColumnType("longtext");
        builder.Property(x => x.OperatorId).HasColumnName("operator_id").HasMaxLength(64);
        builder.Property(x => x.ScanNo).HasColumnName("scan_no").HasMaxLength(64);
        builder.Property(x => x.RecheckFlag).HasColumnName("recheck_flag");
        builder.Property(x => x.CreatedAt).HasColumnName("created_at").HasColumnType("datetime(3)");

        // 唯一键：同一料堆的同一版本号只能存在一条记录。
        builder.HasIndex(x => new { x.PileNo, x.VersionNo })
            .IsUnique()
            .HasDatabaseName("uk_ver");

        builder.HasIndex(x => new { x.PileNo, x.CreatedAt })
            .HasDatabaseName("idx_calib_record_pile_created");
    }
}
