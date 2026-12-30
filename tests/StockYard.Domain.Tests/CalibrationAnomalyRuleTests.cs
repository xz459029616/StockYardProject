using StockYard.Domain.Enums;
using StockYard.Domain.Rules;
using Xunit;

namespace StockYard.Domain.Tests;

/// <summary>
/// S1.4 标定异常波动判定规则测试（任务表验收标准）。
/// </summary>
public class CalibrationAnomalyRuleTests
{
    private static CalibrationAnomalyRule.Evaluation Eval(
        decimal current, decimal? previous,
        IReadOnlyList<decimal>? recent = null,
        decimal warn = 15m, decimal block = 30m,
        int window = 3, decimal cumulative = 10m)
        => CalibrationAnomalyRule.Evaluate(current, previous, recent ?? Array.Empty<decimal>(),
            warn, block, window, cumulative);

    [Fact]
    public void 变化百分之十_不提示()
    {
        var result = Eval(1100m, 1000m);
        Assert.Equal(AnomalyLevel.Normal, result.Level);
        Assert.Equal(10m, result.ChangeRate);
        Assert.False(result.TrendFlag);
    }

    [Fact]
    public void 负向变化百分之十六_提示()
    {
        var result = Eval(840m, 1000m);
        Assert.Equal(AnomalyLevel.Warning, result.Level);
        Assert.Equal(-16m, result.ChangeRate);
    }

    [Fact]
    public void 正向变化百分之三十_拦截()
    {
        var result = Eval(1300m, 1000m);
        Assert.Equal(AnomalyLevel.Block, result.Level);
    }

    [Fact]
    public void 体积为零_直接拦截()
    {
        var result = Eval(0m, 1000m);
        Assert.Equal(AnomalyLevel.Block, result.Level);
        Assert.Null(result.ChangeRate);
        Assert.Contains("≤ 0", result.Reason);
    }

    [Fact]
    public void 首次标定无上一版本_记为正常基线()
    {
        var result = Eval(1000m, null);
        Assert.Equal(AnomalyLevel.Normal, result.Level);
        Assert.Null(result.ChangeRate);
        Assert.Contains("基线", result.Reason);
    }

    [Fact]
    public void 连续三次同向累计超阈值_标记趋势()
    {
        // 最近两次各 +6%，本次 +6% → 累计 18% > 10%
        var result = Eval(1060m, 1000m, new[] { 6m, 6m });
        Assert.True(result.TrendFlag);
        Assert.Equal(AnomalyLevel.Normal, result.Level);
        Assert.Contains("同向", result.Reason);
    }

    [Fact]
    public void 趋势方向相反_不标记()
    {
        var result = Eval(1060m, 1000m, new[] { -6m, -6m });
        Assert.False(result.TrendFlag);
    }

    [Fact]
    public void 阈值非法_拒绝()
    {
        Assert.Throws<ArgumentException>(() => Eval(1100m, 1000m, null, warn: 40m, block: 20m));
    }
}
