namespace StockYard.Domain.Enums;

/// <summary>
/// 作业进度看板的任务来源类型（任务 S2.4）。
/// </summary>
/// <remarks>
/// 计划侧四类任务：翻车机来料计划、汽车矿任务、挖机任务量、大机作业计划。
/// 执行侧的大机完成情况来自 work_order，不在这里重复定义。
/// </remarks>
public enum PlanTaskType
{
    /// <summary>翻车机来料计划。</summary>
    CarDumper = 0,

    /// <summary>汽车矿任务。</summary>
    TruckOre = 1,

    /// <summary>挖机任务量。</summary>
    Excavator = 2,

    /// <summary>大机作业计划。</summary>
    Machine = 3
}

/// <summary>
/// 计划数据的来源性质（S2.4 注意事项：必须标明"是否自动"）。
/// </summary>
public enum PlanSourceKind
{
    /// <summary>系统自动取自 APS / 源头系统。</summary>
    Automatic = 0,

    /// <summary>纸面台账人工补录（必须标注更新时间与录入人）。</summary>
    Manual = 1
}

/// <summary>
/// 计划 vs 实际的执行进度判定（S2.4 验收标准③：计划vs实际自动对比）。
/// </summary>
public enum ProgressState
{
    /// <summary>无计划数据。</summary>
    NoPlan = 0,

    /// <summary>未开始：有计划、无实际、无进行中指令。</summary>
    NotStarted = 1,

    /// <summary>进行中：存在未完成指令且实际量未达计划。</summary>
    InProgress = 2,

    /// <summary>未达量：已完成但实际量低于计划量。</summary>
    UnderTarget = 3,

    /// <summary>达量：实际量达到或超过计划量。</summary>
    Achieved = 4
}
