namespace StockYard.Domain.Enums;

/// <summary>
/// 防混料处置动作。
/// </summary>
public enum MixAction
{
    /// <summary>清空：切换批次前需要执行清空作业。</summary>
    Clear = 0,

    /// <summary>豁免：由有权限的人工确认后跳过清空。</summary>
    Waive = 1,

    /// <summary>
    /// 已切换：批次切换已实际执行。
    /// </summary>
    /// <remarks>
    /// 与 <see cref="Clear"/>、<see cref="Waive"/> 的区别是：前两者是"被拦截"时的处置记录，
    /// 本值是"切换真正发生了"的证据——用于追溯批次切换历史。
    /// </remarks>
    Switch = 2
}
