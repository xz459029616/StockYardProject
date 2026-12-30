using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StockYard.Domain.Entities;

namespace StockYard.Infrastructure.Persistence.Configurations;

/// <summary>
/// 交接班（shift_handover）映射配置。
/// </summary>
public class ShiftHandoverConfiguration : IEntityTypeConfiguration<ShiftHandover>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<ShiftHandover> builder)
    {
        builder.ToTable("shift_handover");

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
        builder.Property(x => x.ShiftFrom).HasColumnName("shift_from").HasMaxLength(32).IsRequired();
        builder.Property(x => x.ShiftTo).HasColumnName("shift_to").HasMaxLength(32).IsRequired();
        builder.Property(x => x.HandoverBy).HasColumnName("handover_by").HasMaxLength(64);
        builder.Property(x => x.ReceiverBy).HasColumnName("receiver_by").HasMaxLength(64);
        builder.Property(x => x.PendingItemsJson).HasColumnName("pending_items_json").HasColumnType("longtext");
        builder.Property(x => x.Notes).HasColumnName("notes").HasMaxLength(1024);
        builder.Property(x => x.ConfirmedAt).HasColumnName("confirmed_at").HasColumnType("datetime(3)");

        builder.HasIndex(x => new { x.ShiftFrom, x.ShiftTo }).HasDatabaseName("idx_handover_shift");
    }
}
