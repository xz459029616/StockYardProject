using StockYard.Domain.Enums;

namespace StockYard.Domain.Rules;

/// <summary>
/// 标定体积异常波动判定规则（任务 S1.4）。
/// </summary>
/// <remarks>
/// <para>纯函数、无外部依赖，便于单元测试覆盖验收边界：</para>
/// <list type="bullet">
///   <item>±10% 不提示（任务表验收①）。</item>
///   <item>+30% 拦截（任务表验收②）。</item>
///   <item>体积 ≤0 直接拦截（任务表注意事项）。</item>
///   <item>连续 3 次同向累计 &gt;10% 标记趋势（任务表注意事项）。</item>
/// </list>
/// </remarks>
public static class CalibrationAnomalyRule
{
    public sealed record Evaluation(
        AnomalyLevel Level,
        bool TrendFlag,
        decimal? ChangeRate,
        string Reason);

    /// <summary>
    /// 评估一次标定相对上一版本的变化。
    /// </summary>
    /// <param name="currentVolume">本次体积。</param>
    /// <param name="previousVolume">上次体积；首次标定时为 null。</param>
    /// <param name="recentChanges">
    /// 该堆最近若干次的变化率（百分数，最新在前，不含本次）。用于趋势判定；可传空列表。
    /// </param>
    /// <param name="warningPercent">提示阈值（百分数），如 15。</param>
    /// <param name="blockPercent">拦截阈值（百分数），如 30。</param>
    /// <param name="trendWindow">趋势窗口（次数），如 3。</param>
    /// <param name="trendCumulativePercent">趋势累计阈值（百分数），如 10。</param>
    public static Evaluation Evaluate(
        decimal currentVolume,
        decimal? previousVolume,
        IReadOnlyList<decimal> recentChanges,
        decimal warningPercent,
        decimal blockPercent,
        int trendWindow,
        decimal trendCumulativePercent)
    {
        if (warningPercent < 0m || blockPercent < 0m || blockPercent < warningPercent)
        {
            throw new ArgumentException("阈值必须非负，且拦截阈值不低于提示阈值。");
        }

        // 体积 ≤0 是硬拦截，不参与百分比计算。
        if (currentVolume <= 0m)
        {
            return new Evaluation(AnomalyLevel.Block, false, null,
                $"本次体积 {currentVolume:0.###} m³ ≤ 0，数据无效，直接拦截并复核。");
        }

        // 首次标定没有对比基准，不判变化率，只记为正常。
        if (previousVolume is null || previousVolume.Value <= 0m)
        {
            return new Evaluation(AnomalyLevel.Normal, false, null,
                "无有效上一版本体积，本次作为基线记录，不判定波动。");
        }

        var rate = (currentVolume - previousVolume.Value) / previousVolume.Value * 100m;
        var absRate = Math.Abs(rate);

        var level = absRate >= blockPercent
            ? AnomalyLevel.Block
            : absRate > warningPercent
                ? AnomalyLevel.Warning
                : AnomalyLevel.Normal;

        var reason = level switch
        {
            AnomalyLevel.Block =>
                $"体积变化 {rate:0.##}%（{previousVolume.Value:0.###} → {currentVolume:0.###} m³）超过拦截线 ±{blockPercent:0.##}%。",
            AnomalyLevel.Warning =>
                $"体积变化 {rate:0.##}% 超过提示线 ±{warningPercent:0.##}%，请关注。",
            _ =>
                $"体积变化 {rate:0.##}% 在 ±{warningPercent:0.##}% 阈值内。"
        };

        // 趋势：本次 + 最近 N-1 次同向，累计绝对变化超过阈值。
        var trendFlag = false;
        if (recentChanges.Count >= Math.Max(2, trendWindow - 1) && rate != 0m)
        {
            var sameDirection = recentChanges
                .Take(Math.Max(1, trendWindow - 1))
                .Where(x => x != 0m && Math.Sign(x) == Math.Sign(rate))
                .ToList();
            if (sameDirection.Count >= Math.Max(1, trendWindow - 1))
            {
                var cumulative = sameDirection.Sum() + rate;
                if (Math.Abs(cumulative) > trendCumulativePercent)
                {
                    trendFlag = true;
                    reason += $" 连续 {trendWindow} 次同向累计 {cumulative:0.##}%，超过趋势线 {trendCumulativePercent:0.##}%。";
                }
            }
        }

        // 拦截级别时趋势标记也保留，便于现场看到"既超阈值又持续恶化"。
        return new Evaluation(level, trendFlag, rate, reason);
    }
}
