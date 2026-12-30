namespace StockYard.Domain.Rules;

/// <summary>
/// 余料分布统计规则（任务 S2.1 验收标准② / REQ-013）。
/// </summary>
/// <remarks>
/// <para>先只提示两周收集样本，再用真实余料分布校准 S2.2 强制拦截阈值。
/// 输出 P50 / P90 / 最大值 / 出现频次 / 传感器波动幅度，作为阈值依据。</para>
/// <para><strong>分位数口径</strong>：按升序排序后取 nearest-rank 位置
/// ceil(p × N) − 1，避免插值引入不在样本中的值，现场易解释、可复核。</para>
/// <para><strong>传感器波动幅度</strong>：相邻两次余料的绝对差均值（kg），
/// 反映称重与皮带累计的抖动水平——阈值若低于该值会让拦截天天误报。</para>
/// </remarks>
public static class ResidueDistributionRule
{
    /// <summary>余料分布统计结果。</summary>
    public sealed class Result
    {
        public int SampleCount { get; init; }
        public decimal P50 { get; init; }
        public decimal P90 { get; init; }
        public decimal Max { get; init; }
        public decimal Min { get; init; }
        public decimal Average { get; init; }
        public decimal Volatility { get; init; }

        /// <summary>超过指定阈值的样本数。</summary>
        public int OverThresholdCount { get; init; }

        /// <summary>超过指定阈值的样本占比 %。</summary>
        public decimal OverThresholdRate { get; init; }
    }

    /// <summary>
    /// 计算余料分布。
    /// </summary>
    /// <param name="residues">余料样本（kg），内部会过滤负值。</param>
    /// <param name="thresholdKg">当前强制拦截阈值（kg），用于统计超阈频次。</param>
    public static Result Evaluate(IReadOnlyList<decimal> residues, decimal thresholdKg)
    {
        var samples = residues.Where(x => x >= 0m).OrderBy(x => x).ToList();
        if (samples.Count == 0)
        {
            return new Result
            {
                SampleCount = 0,
                OverThresholdRate = 0m
            };
        }

        var n = samples.Count;
        decimal Percentile(decimal p)
        {
            var rank = (int)Math.Ceiling(p / 100m * n) - 1;
            if (rank < 0) rank = 0;
            if (rank >= n) rank = n - 1;
            return samples[rank];
        }

        var volatility = 0m;
        if (n > 1)
        {
            // 按时间顺序的相邻差；调用方传入的列表已是时间升序。
            var ordered = residues.Where(x => x >= 0m).ToList();
            var diffs = new List<decimal>(ordered.Count - 1);
            for (var i = 1; i < ordered.Count; i++)
            {
                diffs.Add(Math.Abs(ordered[i] - ordered[i - 1]));
            }
            volatility = diffs.Count > 0 ? Math.Round(diffs.Average(), 3) : 0m;
        }

        var over = residues.Count(x => x >= 0m && x > thresholdKg);

        return new Result
        {
            SampleCount = n,
            P50 = Percentile(50m),
            P90 = Percentile(90m),
            Max = samples[n - 1],
            Min = samples[0],
            Average = Math.Round(samples.Average(), 3),
            Volatility = volatility,
            OverThresholdCount = over,
            OverThresholdRate = Math.Round((decimal)over / n * 100m, 2)
        };
    }

    /// <summary>
    /// 依据真实分布建议强制拦截阈值。
    /// </summary>
    /// <remarks>
    /// 取 P90 与"波动幅度 × 3"的较大者，再向上取整到 10 kg，
    /// 既覆盖 90% 正常余料，又不会被传感器抖动误触发（S2.1 注意事项）。
    /// </remarks>
    public static decimal SuggestThreshold(Result distribution)
    {
        if (distribution.SampleCount == 0) return 0m;
        var raw = Math.Max(distribution.P90, distribution.Volatility * 3m);
        return Math.Ceiling(raw / 10m) * 10m;
    }
}
