using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StockYard.Domain.Entities;

namespace StockYard.Infrastructure.Persistence.Configurations;

/// <summary>
/// 系统用户（sys_user）映射配置。
/// </summary>
public class SysUserConfiguration : IEntityTypeConfiguration<SysUser>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<SysUser> builder)
    {
        builder.ToTable("sys_user");

        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
        builder.Property(x => x.UserName).HasColumnName("user_name").HasMaxLength(64).IsRequired();
        builder.Property(x => x.RealName).HasColumnName("real_name").HasMaxLength(64).IsRequired();
        builder.Property(x => x.PasswordHash).HasColumnName("password_hash").HasMaxLength(128).IsRequired();
        builder.Property(x => x.Role).HasColumnName("role").HasConversion<int>().IsRequired();
        builder.Property(x => x.Shift).HasColumnName("shift").HasMaxLength(32);
        builder.Property(x => x.IsEnabled).HasColumnName("is_enabled").HasDefaultValue(true).IsRequired();
        builder.Property(x => x.FailedLoginCount).HasColumnName("failed_login_count").HasDefaultValue(0).IsRequired();
        builder.Property(x => x.LockedUntil).HasColumnName("locked_until").HasColumnType("datetime(3)");
        builder.Property(x => x.LastLoginAt).HasColumnName("last_login_at").HasColumnType("datetime(3)");
        builder.Property(x => x.CreatedAt).HasColumnName("created_at").HasColumnType("datetime(3)").IsRequired();

        // 登录账号唯一：这是账号体系的基础约束。
        builder.HasIndex(x => x.UserName).IsUnique().HasDatabaseName("uk_user_name");
        builder.HasIndex(x => x.Role).HasDatabaseName("idx_user_role");
    }
}
