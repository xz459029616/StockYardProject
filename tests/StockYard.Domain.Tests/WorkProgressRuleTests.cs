using StockYard.Domain.Enums;
using StockYard.Domain.Rules;
using Xunit;

namespace StockYard.Domain.Tests;

/// <summary>
/// S2.4 作业进度判定规则测试（计划 vs 实际三态）。
/// </summary>
public class WorkProgressRuleTests
{
    [Fact]
    public void 无计划_返回无计划()
    {
        Assert.Equal(ProgressState.NoPlan, WorkProgressRule.Evaluate(0m, 0m, false));
        Assert.Equal(ProgressState.NoPlan, WorkProgressRule.Evaluate(-1m, 10m, true));
    }

    [Fact]
    public void 实际量达到计划_返回达量()
    {
        Assert.Equal(ProgressState.Achieved, WorkProgressRule.Evaluate(1000m, 1000m, false));
        Assert.Equal(ProgressState.Achieved, WorkProgressRule.Evaluate(1000m, 1050m, false));
    }

    [Fact]
    public void 实际量为零且有进行中指令_返回进行中()
    {
        Assert.Equal(ProgressState.InProgress, WorkProgressRule.Evaluate(1000m, 0m, true));
    }

    [Fact]
    public void 实际量低于计划且有进行中指令_返回进行中()
    {
        Assert.Equal(ProgressState.InProgress, WorkProgressRule.Evaluate(1000m, 400m, true));
    }

    [Fact]
    public void 实际量低于计划且无进行中指令_返回未达量()
    {
        Assert.Equal(ProgressState.UnderTarget, WorkProgressRule.Evaluate(1000m, 880m, false));
    }

    [Fact]
    public void 实际量为零且无进行中指令_返回未开始()
    {
        Assert.Equal(ProgressState.NotStarted, WorkProgressRule.Evaluate(1000m, 0m, false));
    }

    [Theory]
    [InlineData(1000, 850, 85.0)]
    [InlineData(1000, 1000, 100.0)]
    [InlineData(1000, 1100, 110.0)]
    [InlineData(0, 500, 0.0)]
    public void 完成率计算正确(decimal plan, decimal actual, decimal expected)
    {
        Assert.Equal(expected, WorkProgressRule.CompletionRate(plan, actual));
    }

    [Fact]
    public void 状态文案与枚举一致()
    {
        Assert.Equal("达量", WorkProgressRule.Label(ProgressState.Achieved));
        Assert.Equal("未达量", WorkProgressRule.Label(ProgressState.UnderTarget));
        Assert.Equal("进行中", WorkProgressRule.Label(ProgressState.InProgress));
        Assert.Equal("未开始", WorkProgressRule.Label(ProgressState.NotStarted));
        Assert.Equal("无计划", WorkProgressRule.Label(ProgressState.NoPlan));
    }
}
