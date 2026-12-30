using StockYard.Domain.Enums;

namespace StockYard.Shared;

/// <summary>
/// 岗位工作台汇总（任务 S3.5 / REQ-028、REQ-029）。
/// </summary>
/// <remarks>
/// 四岗位登录后各看到自己的岗位视图，但底层读同一份台账（同源）。
/// 工作台只聚合已有台账数据，不新建数据源。
/// </remarks>
public class WorkbenchDto
{
    /// <summary>当前用户岗位。</summary>
    public JobRole Role { get; set; }

    /// <summary>岗位名称。</summary>
    public string RoleName { get; set; } = string.Empty;

    /// <summary>当前用户工号与姓名（身份贯通到台账记录）。</summary>
    public string UserName { get; set; } = string.Empty;
    public string RealName { get; set; } = string.Empty;
    public string? Shift { get; set; }

    /// <summary>本岗位可见的功能模块（前端据此渲染岗位视图）。</summary>
    public List<WorkbenchModuleDto> Modules { get; set; } = new();

    /// <summary>同源台账的关键指标（各岗位看到的是同一份数据的不同切面）。</summary>
    public WorkbenchMetricsDto Metrics { get; set; } = new();

    /// <summary>本岗位相关的最近操作记录（谁在何时做了什么）。</summary>
    public List<WorkbenchActivityDto> RecentActivities { get; set; } = new();

    public DateTime GeneratedAt { get; set; }
}

/// <summary>岗位可见模块。</summary>
public class WorkbenchModuleDto
{
    public string Key { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Route { get; set; } = string.Empty;
    public string Icon { get; set; } = string.Empty;
}

/// <summary>同源台账关键指标。</summary>
public class WorkbenchMetricsDto
{
    /// <summary>料堆数量。</summary>
    public int PileCount { get; set; }

    /// <summary>台账总吨位。</summary>
    public decimal TotalTonnage { get; set; }

    /// <summary>最新标定版本数。</summary>
    public int CalibrationCount { get; set; }

    /// <summary>执行中/待执行的作业指令数。</summary>
    public int RunningOrderCount { get; set; }

    /// <summary>警告+严重的偏差条数。</summary>
    public int DeviationCount { get; set; }

    /// <summary>待归因条数。</summary>
    public int PendingCauseCount { get; set; }

    /// <summary>待复核的异常波动条数。</summary>
    public int PendingAnomalyCount { get; set; }

    /// <summary>待确认的扩堆减堆建议数。</summary>
    public int PendingAdviceCount { get; set; }
}

/// <summary>操作记录（身份可追溯）。</summary>
public class WorkbenchActivityDto
{
    public string Kind { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Detail { get; set; } = string.Empty;
    public string Operator { get; set; } = string.Empty;
    public DateTime At { get; set; }
}
