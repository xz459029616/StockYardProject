using StockYard.Domain.Enums;

namespace StockYard.Shared;

/// <summary>
/// 作业进度看板 - 单块任务计划 vs 实际（S2.4）。
/// </summary>
public class WorkProgressBlockDto
{
    public PlanTaskType TaskType { get; set; }
    public string TaskTypeName { get; set; } = string.Empty;

    /// <summary>计划量合计（吨）。</summary>
    public decimal PlanQty { get; set; }

    /// <summary>实际完成量合计（吨，来自已完成的作业指令）。</summary>
    public decimal ActualQty { get; set; }

    /// <summary>剩余量 = max(计划 - 实际, 0)。</summary>
    public decimal RemainingQty { get; set; }

    /// <summary>完成率 %。</summary>
    public decimal CompletionRate { get; set; }

    public ProgressState State { get; set; }
    public string StateLabel { get; set; } = string.Empty;

    /// <summary>执行中 / 待执行的指令条数。</summary>
    public int RunningOrderCount { get; set; }

    /// <summary>已完成的指令条数。</summary>
    public int CompletedOrderCount { get; set; }

    /// <summary>
    /// 数据来源标注（S2.4 验收标准② + REQ-015）：每块数据标注来源与更新时间。
    /// 多来源时用 "APS自动 / 翻车机纸面台账" 形式拼接。
    /// </summary>
    public string SourceLabel { get; set; } = string.Empty;

    /// <summary>是否全部为系统自动取数；false 表示含人工补录项。</summary>
    public bool IsAutomatic { get; set; }

    /// <summary>来源侧最新更新时间。</summary>
    public DateTime? SourceUpdatedAt { get; set; }

    /// <summary>计划条数。</summary>
    public int PlanRecordCount { get; set; }
}

/// <summary>
/// 作业进度看板汇总（S2.4 + CR-010 近 7 日趋势图）。
/// </summary>
public class WorkProgressDashboardDto
{
    public DateTime StatDate { get; set; }
    public List<WorkProgressBlockDto> Blocks { get; set; } = new();

    /// <summary>近 7 日计划 vs 实际趋势（按天）。</summary>
    public List<WorkProgressTrendDto> Trend { get; set; } = new();

    /// <summary>当前大机执行中的指令数量。</summary>
    public int RunningMachineOrderCount { get; set; }

    /// <summary>当前大机执行中的指令明细。</summary>
    public List<RunningMachineOrderDto> RunningMachineOrders { get; set; } = new();

    /// <summary>看板生成时刻。</summary>
    public DateTime GeneratedAt { get; set; }
}

/// <summary>近 7 日计划 vs 实际趋势点（CR-010）。</summary>
public class WorkProgressTrendDto
{
    public DateTime StatDate { get; set; }
    public decimal PlanQty { get; set; }
    public decimal ActualQty { get; set; }
    public decimal CompletionRate { get; set; }
}

/// <summary>大机执行状态明细（S2.4 执行侧）。</summary>
public class RunningMachineOrderDto
{
    public string OrderNo { get; set; } = string.Empty;
    public string MachineNo { get; set; } = string.Empty;
    public string? PileNo { get; set; }
    public int OrderType { get; set; }
    public string OrderTypeName { get; set; } = string.Empty;
    public decimal PlanQty { get; set; }
    public decimal ActualQty { get; set; }
    public int Status { get; set; }
    public string StatusLabel { get; set; } = string.Empty;
    public DateTime IssuedAt { get; set; }
    public string? IssuedBy { get; set; }
}

/// <summary>作业计划录入请求（人工补录必须录入人 + 来源）。</summary>
public class WorkPlanCreateDto
{
    public DateTime PlanDate { get; set; }
    public PlanTaskType TaskType { get; set; }
    public decimal PlanQty { get; set; }
    public string? PileNo { get; set; }
    public string? MachineNo { get; set; }
    public PlanSourceKind SourceKind { get; set; }
    public string SourceName { get; set; } = string.Empty;
    public DateTime? SourceUpdatedAt { get; set; }
    public string? EnteredBy { get; set; }
    public string? Remark { get; set; }
}

/// <summary>作业计划记录（供列表查看与追溯）。</summary>
public class WorkPlanDto
{
    public long Id { get; set; }
    public DateTime PlanDate { get; set; }
    public PlanTaskType TaskType { get; set; }
    public string? PileNo { get; set; }
    public string? MachineNo { get; set; }
    public decimal PlanQty { get; set; }
    public PlanSourceKind SourceKind { get; set; }
    public string SourceName { get; set; } = string.Empty;
    public DateTime SourceUpdatedAt { get; set; }
    public string? EnteredBy { get; set; }
    public string? Remark { get; set; }
    public DateTime CreatedAt { get; set; }
}
