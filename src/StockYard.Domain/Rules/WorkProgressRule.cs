using StockYard.Domain.Enums;

namespace StockYard.Domain.Rules;

/// <summary>
/// 作业进度判定规则（任务 S2.4 / REQ-015）。
/// </summary>
/// <remarks>
/// <para>纯函数，无框架依赖。判定口径按任务表"S2.4 验收标准③：计划 vs 实际自动对比"
/// 的达量 / 未达量 / 进行中三态实现。</para>
/// <para><strong>为什么不只看完成量</strong>：实际量为 0 时可能是"尚未开始"也可能是"正在干"，
/// 必须结合是否存在执行中的指令区分，否则调度员无法判断要不要催办。</para>
/// </remarks>
public static class WorkProgressRule
{
    /// <summary>
    /// 判定单块任务的进度状态。
    /// </summary>
    /// <param name="planQty">计划量（吨）；小于等于 0 表示无计划。</param>
    /// <param name="actualQty">已完成量（吨，取已完成指令的实际量之和）。</param>
    /// <param name="hasRunningOrder">是否存在待执行 / 执行中的指令。</param>
    /// <returns>进度状态。</returns>
    public static ProgressState Evaluate(decimal planQty, decimal actualQty, bool hasRunningOrder)
    {
        if (planQty <= 0m)
        {
            return ProgressState.NoPlan;
        }

        if (actualQty >= planQty)
        {
            return ProgressState.Achieved;
        }

        if (hasRunningOrder)
        {
            return ProgressState.InProgress;
        }

        return actualQty > 0m ? ProgressState.UnderTarget : ProgressState.NotStarted;
    }

    /// <summary>完成率 %，上限不裁剪（允许 &gt;100% 体现超额）。</summary>
    public static decimal CompletionRate(decimal planQty, decimal actualQty)
        => planQty <= 0m ? 0m : Math.Round(actualQty / planQty * 100m, 2);

    /// <summary>进度状态中文文案（前端展示口径统一在后端定义）。</summary>
    public static string Label(ProgressState state) => state switch
    {
        ProgressState.NoPlan => "无计划",
        ProgressState.NotStarted => "未开始",
        ProgressState.InProgress => "进行中",
        ProgressState.UnderTarget => "未达量",
        ProgressState.Achieved => "达量",
        _ => "未知"
    };
}
