using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StockYard.Domain.Entities;

namespace StockYard.Infrastructure.Persistence.Configurations;

/// <summary>标定异常波动检测记录映射。</summary>
public class CalibrationAnomalyConfiguration : IEntityTypeConfiguration<CalibrationAnomaly>
{
    public void Configure(EntityTypeBuilder<CalibrationAnomaly> builder)
    {
        builder.ToTable("calib_anomaly");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
        builder.Property(x => x.PileNo).HasColumnName("pile_no").HasMaxLength(64).IsRequired();
        builder.Property(x => x.VersionNo).HasColumnName("version_no").HasMaxLength(64).IsRequired();
        builder.Property(x => x.PrevVersionNo).HasColumnName("prev_version_no").HasMaxLength(64);
        builder.Property(x => x.CurrentVolume).HasColumnName("current_volume").HasPrecision(18, 3);
        builder.Property(x => x.PrevVolume).HasColumnName("prev_volume").HasPrecision(18, 3);
        builder.Property(x => x.ChangeRate).HasColumnName("change_rate").HasPrecision(10, 4);
        builder.Property(x => x.Level).HasColumnName("level");
        builder.Property(x => x.TrendFlag).HasColumnName("trend_flag");
        builder.Property(x => x.RecheckStatus).HasColumnName("recheck_status");
        builder.Property(x => x.RecheckBy).HasColumnName("recheck_by").HasMaxLength(64);
        builder.Property(x => x.RecheckAt).HasColumnName("recheck_at").HasColumnType("datetime(3)");
        builder.Property(x => x.RecheckNote).HasColumnName("recheck_note").HasMaxLength(512);
        builder.Property(x => x.Reason).HasColumnName("reason").HasMaxLength(512);
        builder.Property(x => x.CreatedAt).HasColumnName("created_at").HasColumnType("datetime(3)");

        builder.HasIndex(x => new { x.PileNo, x.VersionNo })
            .IsUnique().HasDatabaseName("uk_calib_anomaly");
        builder.HasIndex(x => new { x.Level, x.RecheckStatus }).HasDatabaseName("idx_anomaly_level");
        builder.HasIndex(x => x.CreatedAt).HasDatabaseName("idx_anomaly_created");
    }
}

/// <summary>参数调优台账映射。</summary>
public class TuningRecordConfiguration : IEntityTypeConfiguration<TuningRecord>
{
    public void Configure(EntityTypeBuilder<TuningRecord> builder)
    {
        builder.ToTable("tuning_record");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
        builder.Property(x => x.Scene).HasColumnName("scene").HasMaxLength(128).IsRequired();
        builder.Property(x => x.PileNo).HasColumnName("pile_no").HasMaxLength(64);
        builder.Property(x => x.OrderType).HasColumnName("order_type");
        builder.Property(x => x.OldParamsJson).HasColumnName("old_params_json").IsRequired();
        builder.Property(x => x.NewParamsJson).HasColumnName("new_params_json").IsRequired();
        builder.Property(x => x.Reason).HasColumnName("reason").HasMaxLength(512).IsRequired();
        builder.Property(x => x.AdjustedBy).HasColumnName("adjusted_by").HasMaxLength(64).IsRequired();
        builder.Property(x => x.ActualEffectJson).HasColumnName("actual_effect_json");
        builder.Property(x => x.Conclusion).HasColumnName("conclusion").HasMaxLength(512);
        builder.Property(x => x.RelatedOrderNo).HasColumnName("related_order_no").HasMaxLength(64);
        builder.Property(x => x.CreatedAt).HasColumnName("created_at").HasColumnType("datetime(3)");

        builder.HasIndex(x => new { x.Scene, x.CreatedAt }).HasDatabaseName("idx_tuning_scene");
        builder.HasIndex(x => x.PileNo).HasDatabaseName("idx_tuning_pile");
    }
}

/// <summary>扩堆减堆建议映射。</summary>
public class PileAdviceConfiguration : IEntityTypeConfiguration<PileAdvice>
{
    public void Configure(EntityTypeBuilder<PileAdvice> builder)
    {
        builder.ToTable("pile_advice");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
        builder.Property(x => x.PileNo).HasColumnName("pile_no").HasMaxLength(64).IsRequired();
        builder.Property(x => x.AdviceType).HasColumnName("advice_type");
        builder.Property(x => x.CurrentTonnage).HasColumnName("current_tonnage").HasPrecision(18, 3);
        builder.Property(x => x.SuggestedQty).HasColumnName("suggested_qty").HasPrecision(18, 3);
        builder.Property(x => x.AvailableDays).HasColumnName("available_days").HasPrecision(10, 2);
        builder.Property(x => x.Reason).HasColumnName("reason").HasMaxLength(512).IsRequired();
        builder.Property(x => x.BasisJson).HasColumnName("basis_json");
        builder.Property(x => x.Status).HasColumnName("status");
        builder.Property(x => x.DecidedBy).HasColumnName("decided_by").HasMaxLength(64);
        builder.Property(x => x.DecidedAt).HasColumnName("decided_at").HasColumnType("datetime(3)");
        builder.Property(x => x.CreatedAt).HasColumnName("created_at").HasColumnType("datetime(3)");

        builder.HasIndex(x => new { x.Status, x.CreatedAt }).HasDatabaseName("idx_advice_status");
        builder.HasIndex(x => x.PileNo).HasDatabaseName("idx_advice_pile");
    }
}

/// <summary>作业计划量映射（S2.4）。</summary>
public class WorkPlanConfiguration : IEntityTypeConfiguration<WorkPlan>
{
    public void Configure(EntityTypeBuilder<WorkPlan> builder)
    {
        builder.ToTable("work_plan");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasColumnName("id").ValueGeneratedOnAdd();
        builder.Property(x => x.PlanDate).HasColumnName("plan_date").HasColumnType("date");
        builder.Property(x => x.TaskType).HasColumnName("task_type");
        builder.Property(x => x.PileNo).HasColumnName("pile_no").HasMaxLength(64);
        builder.Property(x => x.MachineNo).HasColumnName("machine_no").HasMaxLength(64);
        builder.Property(x => x.PlanQty).HasColumnName("plan_qty").HasPrecision(18, 3);
        builder.Property(x => x.SourceKind).HasColumnName("source_kind");
        builder.Property(x => x.SourceName).HasColumnName("source_name").HasMaxLength(128).IsRequired();
        builder.Property(x => x.SourceUpdatedAt).HasColumnName("source_updated_at").HasColumnType("datetime(3)");
        builder.Property(x => x.EnteredBy).HasColumnName("entered_by").HasMaxLength(64);
        builder.Property(x => x.Remark).HasColumnName("remark").HasMaxLength(512);
        builder.Property(x => x.CreatedAt).HasColumnName("created_at").HasColumnType("datetime(3)");

        builder.HasIndex(x => new { x.PlanDate, x.TaskType }).HasDatabaseName("idx_work_plan_date_type");
        builder.HasIndex(x => x.MachineNo).HasDatabaseName("idx_work_plan_machine");
    }
}
