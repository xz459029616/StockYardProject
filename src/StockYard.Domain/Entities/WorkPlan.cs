using StockYard.Domain.Enums;

namespace StockYard.Domain.Entities;

/// <summary>
/// 作业计划量（任务 S2.4 作业进度看板的计划侧）。
/// </summary>
/// <remarks>
/// <para><strong>职责边界</strong>：本实体只承载"计划侧"数据——翻车机来料计划、汽车矿任务、
/// 挖机任务量、大机作业计划。实际完成量一律来自 <see cref="WorkOrder"/>，
/// 由服务端在查询时自动配对，绝不把实际量写回计划表，避免看板变成"人工录入看板"。</para>
/// <para><strong>数据可信度</strong>：每条计划必须带来源（APS 自动 / 纸面台账人工）与来源更新时间；
/// 人工补录项必须记录入人，让使用者与主管一眼看出可信度差异（Sheet5 / REQ-015）。</para>
/// </remarks>
public class WorkPlan
{
    public long Id { get; private set; }
    public DateTime PlanDate { get; private set; }
    public PlanTaskType TaskType { get; private set; }
    public string? PileNo { get; private set; }
    public string? MachineNo { get; private set; }

    /// <summary>计划作业量（吨）。</summary>
    public decimal PlanQty { get; private set; }

    /// <summary>数据来源性质：自动 / 人工。</summary>
    public PlanSourceKind SourceKind { get; private set; }

    /// <summary>来源系统或台账名称（如 APS、翻车机纸面台账）。</summary>
    public string SourceName { get; private set; }

    /// <summary>来源侧数据更新时间，而非本系统入库时间。</summary>
    public DateTime SourceUpdatedAt { get; private set; }

    /// <summary>人工补录时的录入人；自动来源为 null。</summary>
    public string? EnteredBy { get; private set; }

    /// <summary>备注（如计划口径、变更说明）。</summary>
    public string? Remark { get; private set; }

    public DateTime CreatedAt { get; private set; }

    private WorkPlan()
    {
        SourceName = string.Empty;
    }

    public WorkPlan(
        DateTime planDate,
        PlanTaskType taskType,
        decimal planQty,
        PlanSourceKind sourceKind,
        string sourceName,
        DateTime sourceUpdatedAt,
        string? pileNo,
        string? machineNo,
        string? enteredBy,
        string? remark,
        DateTime createdAt)
    {
        if (planQty <= 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(planQty), "计划作业量必须大于 0。");
        }
        if (string.IsNullOrWhiteSpace(sourceName))
        {
            throw new ArgumentException("来源名称不能为空。", nameof(sourceName));
        }
        if (sourceKind == PlanSourceKind.Manual && string.IsNullOrWhiteSpace(enteredBy))
        {
            throw new ArgumentException("人工补录必须填写录入人。", nameof(enteredBy));
        }

        PlanDate = planDate.Date;
        TaskType = taskType;
        PlanQty = planQty;
        SourceKind = sourceKind;
        SourceName = sourceName.Trim();
        SourceUpdatedAt = sourceUpdatedAt;
        PileNo = string.IsNullOrWhiteSpace(pileNo) ? null : pileNo.Trim();
        MachineNo = string.IsNullOrWhiteSpace(machineNo) ? null : machineNo.Trim();
        EnteredBy = string.IsNullOrWhiteSpace(enteredBy) ? null : enteredBy.Trim();
        Remark = string.IsNullOrWhiteSpace(remark) ? null : remark.Trim();
        CreatedAt = createdAt;
    }
}
