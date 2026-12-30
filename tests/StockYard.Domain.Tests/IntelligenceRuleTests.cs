using StockYard.Domain.Entities;
using StockYard.Domain.Enums;
using StockYard.Domain.Rules;
using Xunit;

namespace StockYard.Domain.Tests;

/// <summary>
/// 智能洞察规则测试（M2 设备健康度 / M3 需求预测）。
/// </summary>
/// <remarks>
/// 这两组规则是"低误判"的核心：确定性的扣分/缺口算法必须可复算、可预测。
/// 测试锁定边界值，防止后续调参时无意改变判定口径。
/// </remarks>
public class IntelligenceRuleTests
{
    // ---------------- M2 设备健康度 ----------------

    [Fact]
    public void 无风险项_健康分为满分且等级健康()
    {
        var (score, level, deductions) = DeviceHealthRule.Evaluate(
            severeCount: 0, warningCount: 0, consecutiveDays: 0,
            pendingAnomalyCount: 0, anomalyCount: 0, abnormalMeterCount: 0);

        Assert.Equal(100, score);
        Assert.Equal("healthy", level);
        Assert.Empty(deductions);
    }

    [Fact]
    public void 严重偏差与连续同向_扣分累加并判为预警()
    {
        var (score, level, deductions) = DeviceHealthRule.Evaluate(
            severeCount: 2, warningCount: 1, consecutiveDays: 4,
            pendingAnomalyCount: 0, anomalyCount: 0, abnormalMeterCount: 0);

        // 严重 2×14=28，警告 1×6=6，连续同向 18，合计 52 → 48 分
        Assert.Equal(48, score);
        Assert.Equal("critical", level);
        Assert.Equal(3, deductions.Count);
    }

    [Fact]
    public void 分数不低于零_大量异常时扣分有下限()
    {
        var (score, level, _) = DeviceHealthRule.Evaluate(
            severeCount: 50, warningCount: 50, consecutiveDays: 10,
            pendingAnomalyCount: 50, anomalyCount: 50, abnormalMeterCount: 50);

        Assert.Equal(0, score);
        Assert.Equal("critical", level);
    }

    [Fact]
    public void 计量秤异常扣分有上限_不会因海量读数归零()
    {
        var (score, _, deductions) = DeviceHealthRule.Evaluate(
            severeCount: 0, warningCount: 0, consecutiveDays: 0,
            pendingAnomalyCount: 0, anomalyCount: 0, abnormalMeterCount: 100);

        // 100×4=400 但封顶 20 → 80 分
        Assert.Equal(80, score);
        Assert.Contains(deductions, d => d.Contains("上限 20"));
    }

    [Fact]
    public void 连续同向不足门槛_不加分()
    {
        var (score, _, deductions) = DeviceHealthRule.Evaluate(
            0, 0, consecutiveDays: 2, 0, 0, 0);

        Assert.Equal(100, score);
        Assert.Empty(deductions);
    }

    [Fact]
    public void 最长连续同向_只统计达到最小偏差率的同向序列()
    {
        var now = DateTime.UtcNow.Date;
        var records = new List<InventoryCompare>
        {
            // 连续 3 天扫描偏高（+5%）
            MakeCompare("P1", now.AddDays(-3), 105m, 100m, 5m, CompareLevel.Warning),
            MakeCompare("P1", now.AddDays(-2), 105m, 100m, 5m, CompareLevel.Warning),
            MakeCompare("P1", now.AddDays(-1), 105m, 100m, 5m, CompareLevel.Warning),
            // 低于 2% 视为正常波动，打断连续性
            MakeCompare("P1", now, 100.5m, 100m, 0.5m, CompareLevel.Normal)
        };

        Assert.Equal(3, DeviceHealthRule.LongestConsecutiveBiasDays(records));
    }

    [Fact]
    public void 同日多条对比_按最后一条判定()
    {
        var now = DateTime.UtcNow.Date;
        var records = new List<InventoryCompare>
        {
            MakeCompare("P1", now, 105m, 100m, 5m, CompareLevel.Warning),   // +5%
            MakeCompare("P1", now, 95m, 100m, -5m, CompareLevel.Warning)    // 后一条反向
        };

        var days = DeviceHealthRule.LongestConsecutiveBiasDays(records);
        // 只有 1 天，取最后一条即可，结果为 1
        Assert.Equal(1, days);
    }

    // ---------------- M3 需求预测 ----------------

    [Fact]
    public void 库存充足_无补料建议且等级正常()
    {
        var r = DemandForecastRule.Evaluate(
            currentTonnage: 1000m, dailyConsumption: 10m,
            plannedInbound: 0m, forecastHours: 16m, sampleDays: 7);

        // 预测消耗 = 10 × 16 / 24 = 6.667；期末 ≈ 993.3
        Assert.Equal(0m, r.SuggestedRefillQty);
        Assert.Equal("normal", r.Level);
        Assert.True(r.ProjectedTonnage > 0m);
    }

    [Fact]
    public void 库存不足_给出补料建议且判为缺料()
    {
        var r = DemandForecastRule.Evaluate(
            currentTonnage: 2m, dailyConsumption: 100m,
            plannedInbound: 0m, forecastHours: 16m, sampleDays: 7);

        // 预测消耗 = 100 × 16 / 24 = 66.667；期末 = -64.667
        Assert.True(r.ProjectedTonnage < 0m);
        Assert.True(r.SuggestedRefillQty > 0m);
        Assert.Equal("critical", r.Level);
        // 建议量 = ceil((缺口 + 需求×0.2)/10)×10
        Assert.Equal(80m, r.SuggestedRefillQty);
    }

    [Fact]
    public void 计划来料_最多抵消需求不产生富余()
    {
        var r = DemandForecastRule.Evaluate(
            currentTonnage: 100m, dailyConsumption: 10m,
            plannedInbound: 1000m, forecastHours: 16m, sampleDays: 7);

        // 预测消耗 6.667，计划来料按保守口径只抵消 6.667，不额外加 993
        Assert.Equal(6.667m, r.EffectiveInbound);
        Assert.Equal(100m, r.ProjectedTonnage);
    }

    [Fact]
    public void 无消耗样本_置信度最低且可支撑天数为空()
    {
        var r = DemandForecastRule.Evaluate(
            currentTonnage: 100m, dailyConsumption: 0m,
            plannedInbound: 0m, forecastHours: 16m, sampleDays: 0);

        Assert.Null(r.AvailableDays);
        Assert.Equal(0.3m, r.Confidence);
    }

    [Fact]
    public void 预测小时数非法_回退到默认每班8小时()
    {
        var r = DemandForecastRule.Evaluate(
            currentTonnage: 100m, dailyConsumption: 24m,
            plannedInbound: 0m, forecastHours: 0m, sampleDays: 7);

        // 24 × 8 / 24 = 8
        Assert.Equal(8m, r.ForecastConsumption);
    }

    [Fact]
    public void 可支撑天数不足阈值_判为关注或预警()
    {
        var critical = DemandForecastRule.Evaluate(20m, 10m, 0m, 16m, 7);
        Assert.Equal("critical", critical.Level); // 可支撑 2 天

        var warning = DemandForecastRule.Evaluate(50m, 10m, 0m, 16m, 7);
        Assert.Equal("warning", warning.Level);   // 可支撑 5 天
    }

    // ---------------- helper ----------------

    private static InventoryCompare MakeCompare(
        string pileNo, DateTime date, decimal scan, decimal meter,
        decimal diffRate, CompareLevel level)
        => new(pileNo, date, scan, meter, scan - meter, diffRate, level, false);
}
