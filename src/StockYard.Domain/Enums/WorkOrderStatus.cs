namespace StockYard.Domain.Enums;

/// <summary>
/// 作业指令执行状态。
/// </summary>
public enum WorkOrderStatus
{
    /// <summary>待执行：已下发，尚未开工。</summary>
    Pending = 0,

    /// <summary>执行中：设备已接收并正在执行。</summary>
    InProgress = 1,

    /// <summary>已完成：实际量已回填。</summary>
    Completed = 2,

    /// <summary>已取消：指令作废。</summary>
    Cancelled = 3
}
