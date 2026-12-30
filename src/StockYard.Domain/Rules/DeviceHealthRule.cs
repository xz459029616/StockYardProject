using StockYard.Domain.Entities;

namespace StockYard.Domain.Rules;

/// <summary>
/// 设备健康度评分规则（M2）。
/// </summary>
/// <remarks>
/// <para><strong>纯函数</strong>：只吃统计输入、只出分数与扣分明细，不访问数据库。
/// 这样现场对评分有异议时，可以直接拿输入复算，不需要连库猜。</para>
/// <para><strong>扣分制而非加分制</strong>：满分 100，命中风险项才扣分。
/// 没有数据的堆保持满分但在 DTO 中标记"无数据"，不制造"健康"的假象。</para>
/// <para><strong>不产生结论，只产生线索</strong>：分数低表示"建议优先核查"，
/// 不代表设备一定故障——最终判定必须人工结合现场。</para>
/// </remarks>
public static class DeviceHealthRule
{
    /// <summary>规则版本，写入建议的可追溯信息。</summary>
    public const string RuleVersion = "device-health-v1";

    /// <summary>警告级偏差每次扣分。</summary>
    private const int WarningPenalty = 6;

    /// <summary>严重级偏差每次扣分。</summary>
    private const int SeverePenalty = 14;

    /// <summary>连续同向偏移达到 3 天的附加扣分。</summary>
    private const int PersistentBiasPenalty = 18;

    /// <summary>待复核标定异常每条扣分。</summary>
    private const int PendingAnomalyPenalty = 8;

    /// <summary>标定异常（提示及以上）每条扣分。</summary>
    private const int AnomalyPenalty = 5;

    /// <summary>计量秤异常质量标记每条扣分（上限 20）。</summary>
    private const int AbnormalMeterPenalty = 4;

    private const int AbnormalMeterPenaltyCap = 20;

    /// <summary>分数低于此值判为 critical。</summary>
    private const int CriticalThreshold = 60;

    /// <summary>分数低于此值判为 warning。</summary>
    private const int WarningThreshold = 80;

    /// <summary>连续同向偏移被视为趋势的天数门槛。</summary>
    public const int PersistentBiasDays = 3;

    /// <summary>
    /// 计算健康分与风险等级。
    /// </summary>
    /// <param name="severeCount">严重偏差次数。</param>
    /// <param name="warningCount">警告偏差次数。</param>
    /// <param name="consecutiveDays">最长连续同向天数。</param>
    /// <param name="pendingAnomalyCount">待复核标定异常数。</param>
    /// <param name="anomalyCount">标定异常数（提示及以上）。</param>
    /// <param name="abnormalMeterCount">计量秤异常质量标记数。</param>
    /// <returns>分数（0~100）、等级与扣分明细。</returns>
    public static (int Score, string Level, List<string> Deductions) Evaluate(
        int severeCount,
        int warningCount,
        int consecutiveDays,
        int pendingAnomalyCount,
        int anomalyCount,
        int abnormalMeterCount)
    {
        var deductions = new List<string>();
        var penalty = 0;

        if (severeCount > 0)
        {
            var p = severeCount * SeverePenalty;
            penalty += p;
            deductions.Add($"严重偏差 {severeCount} 次，-{p} 分");
        }

        if (warningCount > 0)
        {
            var p = warningCount * WarningPenalty;
            penalty += p;
            deductions.Add($"警告偏差 {warningCount} 次，-{p} 分");
        }

        if (consecutiveDays >= PersistentBiasDays)
        {
            penalty += PersistentBiasPenalty;
            deductions.Add($"连续同向偏移 {consecutiveDays} 天（≥{PersistentBiasDays}），-{PersistentBiasPenalty} 分");
        }

        if (pendingAnomalyCount > 0)
        {
            var p = pendingAnomalyCount * PendingAnomalyPenalty;
            penalty += p;
            deductions.Add($"标定异常待复核 {pendingAnomalyCount} 条，-{p} 分");
        }

        if (anomalyCount > 0)
        {
            var p = anomalyCount * AnomalyPenalty;
            penalty += p;
            deductions.Add($"标定异常 {anomalyCount} 条，-{p} 分");
        }

        if (abnormalMeterCount > 0)
        {
            var p = Math.Min(abnormalMeterCount * AbnormalMeterPenalty, AbnormalMeterPenaltyCap);
            penalty += p;
            deductions.Add($"计量秤异常数据 {abnormalMeterCount} 条，-{p} 分（上限 {AbnormalMeterPenaltyCap}）");
        }

        var score = Math.Max(0, 100 - penalty);
        var level = score >= WarningThreshold
            ? "healthy"
            : (score >= CriticalThreshold ? "warning" : "critical");

        return (score, level, deductions);
    }

    /// <summary>
    /// 连续同向偏移检测：按堆取每日最后一条对比记录，找最长连续同向序列。
    /// </summary>
    /// <remarks>
    /// 与 CompareAnalyticsService 的口径保持一致（≥2% 才算偏移），
    /// 但这里只返回天数，供评分使用——避免两个模块给出不同"连续天数"。
    /// </remarks>
    public static int LongestConsecutiveBiasDays(
        IReadOnlyList<InventoryCompare> records,
        decimal minDiffRate = 2m)
    {
        var byDay = records
            .GroupBy(x => x.StatDate.Date)
            .Select(g => g.OrderByDescending(x => x.Id).First())
            .OrderBy(x => x.StatDate.Date)
            .ToList();

        var best = 0;
        var current = 0;
        int? direction = null;

        foreach (var item in byDay)
        {
            if (item.DiffQty == 0m || Math.Abs(item.DiffRate) < minDiffRate)
            {
                current = 0;
                direction = null;
                continue;
            }

            var sign = Math.Sign(item.DiffQty);
            if (direction.HasValue && direction.Value == sign)
            {
                current++;
            }
            else
            {
                current = 1;
                direction = sign;
            }

            if (current > best)
            {
                best = current;
            }
        }

        return best;
    }
}
