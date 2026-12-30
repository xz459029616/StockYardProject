using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StockYard.Domain.Entities;

namespace StockYard.Infrastructure.Persistence.Configurations;

/// <summary>
/// 参数模板（param_template）映射配置。
/// </summary>
public class ParamTemplateConfiguration : IEntityTypeConfiguration<ParamTemplate>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<ParamTemplate> builder)
    {
        builder.ToTable("param_template");

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
        builder.Property(x => x.TemplateName).HasColumnName("template_name").HasMaxLength(128).IsRequired();
        builder.Property(x => x.PileNo).HasColumnName("pile_no").HasMaxLength(64);
        builder.Property(x => x.OrderType).HasColumnName("order_type").HasConversion<int>();
        builder.Property(x => x.ParamsJson).HasColumnName("params_json").HasColumnType("longtext");
        builder.Property(x => x.CreatedBy).HasColumnName("created_by").HasMaxLength(64);
        builder.Property(x => x.CreatedAt).HasColumnName("created_at").HasColumnType("datetime(3)");

        builder.HasIndex(x => x.TemplateName).HasDatabaseName("idx_param_template_name");
        builder.HasIndex(x => x.PileNo).HasDatabaseName("idx_param_template_pile");
    }
}
