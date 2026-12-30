using StockYard.Domain.Enums;
using StockYard.Domain.Rules;
using StockYard.Domain.ValueObjects;
using Xunit;

namespace StockYard.Domain.Tests;

/// <summary>
/// 标定版本号生成器测试。
/// </summary>
/// <remarks>
/// <para><strong>版本号唯一性范围</strong>：版本号形如 <c>V20261029-01</c>，
/// 其唯一性范围是<b>单个料堆内</b>，即同一料堆同一自然日内不重复。
/// 数据库唯一键为 <c>uk_ver(pile_no, version_no)</c>（复合键），与该语义一致：
/// 不同料堆在同一天出现相同序号是允许的，且不产生冲突。</para>
/// <para>因此所有查询接口都必须带 <c>pileNo</c> 上下文，不可仅凭版本号反查料堆。</para>
/// </remarks>
public class CalibrationVersionTests
{
    [Fact]
    public void Generate_同一料堆同日连续十次_版本号互不相同()
    {
        // 每次测试重置计数器，避免受其他用例影响。
        CalibrationVersion.Reset();
        var now = new DateTime(2026, 10, 29, 8, 0, 0, DateTimeKind.Utc);
        const string pileNo = "A-01";

        var versions = Enumerable.Range(0, 10)
            .Select(_ => CalibrationVersion.Generate(pileNo, now))
            .ToList();

        Assert.Equal(10, versions.Distinct().Count());
    }

    [Fact]
    public void Generate_同一料堆同日_序号从01开始递增()
    {
        CalibrationVersion.Reset();
        var now = new DateTime(2026, 10, 29, 8, 0, 0, DateTimeKind.Utc);
        const string pileNo = "B-02";

        var first = CalibrationVersion.Generate(pileNo, now);
        var second = CalibrationVersion.Generate(pileNo, now);

        Assert.EndsWith("-01", first);
        Assert.EndsWith("-02", second);
    }

    [Fact]
    public void Generate_不同料堆同日_各自独立计数互不影响()
    {
        CalibrationVersion.Reset();
        var now = new DateTime(2026, 10, 29, 8, 0, 0, DateTimeKind.Utc);

        // A-01 标定两次
        CalibrationVersion.Generate("A-01", now);
        var a2 = CalibrationVersion.Generate("A-01", now);

        // B-01 标定一次
        var b1 = CalibrationVersion.Generate("B-01", now);

        // 计数按料堆隔离：B-01 从 01 开始，不受 A-01 影响
        Assert.EndsWith("-02", a2);
        Assert.EndsWith("-01", b1);
    }

    [Fact]
    public void Generate_跨日_序号归零()
    {
        CalibrationVersion.Reset();
        var day1 = new DateTime(2026, 10, 29, 23, 0, 0, DateTimeKind.Utc);
        var day2 = new DateTime(2026, 10, 30, 1, 0, 0, DateTimeKind.Utc);
        const string pileNo = "C-03";

        var v1 = CalibrationVersion.Generate(pileNo, day1);
        var v1Again = CalibrationVersion.Generate(pileNo, day1);
        var v2 = CalibrationVersion.Generate(pileNo, day2);

        Assert.EndsWith("-01", v1);
        Assert.EndsWith("-02", v1Again);
        // 跨日归零
        Assert.EndsWith("-01", v2);
    }

    [Fact]
    public void Generate_并发调用_不产生重复版本号()
    {
        CalibrationVersion.Reset();
        var now = new DateTime(2026, 10, 29, 8, 0, 0, DateTimeKind.Utc);
        const string pileNo = "D-04";
        const int count = 200;

        var versions = new System.Collections.Concurrent.ConcurrentBag<string>();

        Parallel.For(0, count, _ =>
        {
            versions.Add(CalibrationVersion.Generate(pileNo, now));
        });

        Assert.Equal(count, versions.Distinct().Count());
    }

    [Fact]
    public void Generate_堆号为空_抛出异常()
    {
        CalibrationVersion.Reset();
        Assert.Throws<ArgumentException>(() => CalibrationVersion.Generate(string.Empty));
    }

    [Fact]
    public void ParseSequence_解析出的序号与生成值一致()
    {
        CalibrationVersion.Reset();
        var now = new DateTime(2026, 10, 29, 8, 0, 0, DateTimeKind.Utc);

        CalibrationVersion.Generate("E-05", now);
        var second = CalibrationVersion.Generate("E-05", now);

        Assert.Equal(2, CalibrationVersion.ParseSequence(second));
    }

    [Fact]
    public void EnsureAtLeast_把计数器顶到指定序号之后()
    {
        // 服务重启后内存计数器归零，需按数据库中已有最大序号顶上去，避免唯一键冲突。
        CalibrationVersion.Reset();
        var now = new DateTime(2026, 10, 29, 8, 0, 0, DateTimeKind.Utc);
        const string pileNo = "F-06";

        CalibrationVersion.EnsureAtLeast(pileNo, now, 7);
        var next = CalibrationVersion.Generate(pileNo, now);

        Assert.EndsWith("-08", next);
    }
}

/// <summary>
/// 批次切换裁决规则测试。
/// </summary>
/// <remarks>
/// 该规则直接决定防混料拦截是否生效，是"绝不能被绕过"的控制点，边界值必须精确。
/// </remarks>
public class BatchSwitchRuleTests
{
    [Fact]
    public void Evaluate_余料为零_允许切换()
    {
        var decision = BatchSwitchRule.Evaluate(hopper: 1000m, belt: 1000m, threshold: 150m);

        Assert.True(decision.Allowed);
        Assert.Equal(0m, decision.ResidueQty);
        Assert.False(decision.NeedClear);
    }

    [Fact]
    public void Evaluate_余料小于阈值_允许切换()
    {
        var decision = BatchSwitchRule.Evaluate(hopper: 1100m, belt: 1000m, threshold: 150m);

        Assert.True(decision.Allowed);
        Assert.Equal(100m, decision.ResidueQty);
    }

    [Fact]
    public void Evaluate_余料恰好等于阈值_允许切换()
    {
        // 业务约定："余料未超过阈值"即放行，故等于阈值仍属允许范围。
        var decision = BatchSwitchRule.Evaluate(hopper: 1150m, belt: 1000m, threshold: 150m);

        Assert.True(decision.Allowed);
        Assert.Equal(150m, decision.ResidueQty);
    }

    [Fact]
    public void Evaluate_余料超过阈值_拦截并要求清理()
    {
        var decision = BatchSwitchRule.Evaluate(hopper: 1300m, belt: 1000m, threshold: 150m);

        Assert.False(decision.Allowed);
        Assert.True(decision.NeedClear);
        Assert.Equal(300m, decision.ResidueQty);
        Assert.False(string.IsNullOrWhiteSpace(decision.Reason));
    }

    [Fact]
    public void Evaluate_皮带累计大于受料槽_负余料按零处理并放行()
    {
        // 负余料说明称重与计量数据不一致，实现按 0 归一处理，避免出现"负余料"这种无意义结果。
        var decision = BatchSwitchRule.Evaluate(hopper: 1000m, belt: 1200m, threshold: 150m);

        Assert.True(decision.Allowed);
        Assert.Equal(0m, decision.ResidueQty);
    }

    [Fact]
    public void Evaluate_阈值为负_抛出异常()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            BatchSwitchRule.Evaluate(hopper: 1000m, belt: 1000m, threshold: -1m));
    }
}

/// <summary>
/// 偏差分级规则测试。
/// </summary>
/// <remarks>
/// <strong>单位约定</strong>：偏差率使用<b>百分数数值</b>，例如 2.5 表示 2.5%，而非 0.025。
/// 这与 <see cref="DiffGrader.CalculateDiffRate"/> 的返回值口径一致。
/// </remarks>
public class DiffGraderTests
{
    [Theory]
    [InlineData(0.0, CompareLevel.Normal)]
    [InlineData(1.99, CompareLevel.Normal)]
    [InlineData(2.0, CompareLevel.Warning)]
    [InlineData(4.99, CompareLevel.Warning)]
    [InlineData(5.0, CompareLevel.Warning)]
    [InlineData(5.01, CompareLevel.Severe)]
    [InlineData(50.0, CompareLevel.Severe)]
    public void Grade_按偏差率返回正确分级(double rate, CompareLevel expected)
    {
        Assert.Equal(expected, DiffGrader.Grade((decimal)rate));
    }

    [Fact]
    public void Grade_负偏差率_按绝对值分级()
    {
        Assert.Equal(CompareLevel.Severe, DiffGrader.Grade(-6m));
        Assert.Equal(CompareLevel.Normal, DiffGrader.Grade(-1m));
    }

    [Fact]
    public void CalculateDiffRate_扫描与计量一致_偏差率为零()
    {
        Assert.Equal(0m, DiffGrader.CalculateDiffRate(1000m, 1000m));
    }

    [Fact]
    public void CalculateDiffRate_扫描少于计量_偏差率为负百分数()
    {
        // 900 与 1000 相差 10%，返回值为 -10（百分数口径，不是 -0.1）。
        var rate = DiffGrader.CalculateDiffRate(900m, 1000m);

        Assert.Equal(-10m, rate!.Value, 4);
    }

    [Fact]
    public void CalculateDiffRate_计量为零_返回null表示无法计算()
    {
        // 除零保护：计量库为 0 时不能抛异常打断对比任务，
        // 也不能返回 0——那会把"扫描 1000t vs 计量 0t"这种巨大差异判成正常。
        // 返回 null 表示无法计算，由调用方按业务语义处理。
        var rate = DiffGrader.CalculateDiffRate(1000m, 0m);

        Assert.Null(rate);
    }

    [Fact]
    public void Grade_计量为零而扫描不为零_判为严重()
    {
        // 计量秤故障场景：扫描有量、计量读数为 0，属严重异常，绝不能判正常。
        var level = DiffGrader.Grade(1000m, 0m);

        Assert.Equal(CompareLevel.Severe, level);
    }

    [Fact]
    public void Grade_计量与扫描均为零_判为正常()
    {
        // 两者都是 0 = 空料堆，属正常情况。
        var level = DiffGrader.Grade(0m, 0m);

        Assert.Equal(CompareLevel.Normal, level);
    }
}

/// <summary>
/// 物料充足性预警计算测试。
/// </summary>
public class MaterialAlertCalculatorTests
{
    [Fact]
    public void Evaluate_库存充足_不预警()
    {
        var calculator = new MaterialAlertCalculator(redDays: 1m, yellowDays: 3m);

        var result = calculator.Evaluate(currentTonnage: 10000m, dailyConsumption: 1000m);

        Assert.Equal(10m, result.AvailableDays);
        Assert.Equal(AlertLevel.None, result.Level);
    }

    [Fact]
    public void Evaluate_可支撑三天_黄色预警()
    {
        var calculator = new MaterialAlertCalculator(redDays: 1m, yellowDays: 3m);

        var result = calculator.Evaluate(currentTonnage: 3000m, dailyConsumption: 1000m);

        Assert.Equal(3m, result.AvailableDays);
        Assert.Equal(AlertLevel.Yellow, result.Level);
    }

    [Fact]
    public void Evaluate_可支撑不足一天_红色预警()
    {
        var calculator = new MaterialAlertCalculator(redDays: 1m, yellowDays: 3m);

        var result = calculator.Evaluate(currentTonnage: 500m, dailyConsumption: 1000m);

        Assert.Equal(AlertLevel.Red, result.Level);
    }

    [Fact]
    public void Evaluate_日均消耗为零_不抛异常()
    {
        // 消耗量为零时不能除零，否则预警任务会整体失败。
        var calculator = new MaterialAlertCalculator(redDays: 1m, yellowDays: 3m);

        var result = calculator.Evaluate(currentTonnage: 10000m, dailyConsumption: 0m);

        Assert.Equal(AlertLevel.None, result.Level);
    }

    [Fact]
    public void Evaluate_库存为零_红色预警()
    {
        var calculator = new MaterialAlertCalculator(redDays: 1m, yellowDays: 3m);

        var result = calculator.Evaluate(currentTonnage: 0m, dailyConsumption: 1000m);

        Assert.Equal(AlertLevel.Red, result.Level);
    }

    [Fact]
    public void Evaluate_负库存_不抛异常()
    {
        var calculator = new MaterialAlertCalculator(redDays: 1m, yellowDays: 3m);

        var result = calculator.Evaluate(currentTonnage: -100m, dailyConsumption: 1000m);

        Assert.Equal(AlertLevel.Red, result.Level);
    }
}
