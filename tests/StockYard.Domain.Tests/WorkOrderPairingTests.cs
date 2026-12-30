using StockYard.Domain.Entities;
using StockYard.Domain.Enums;
using StockYard.Domain.Rules;
using Xunit;

namespace StockYard.Domain.Tests;

/// <summary>
/// 指令-反馈配对与三项评价指标测试。
/// </summary>
/// <remarks>
/// 对应需求 S3.2.3 ~ S3.2.8 与需求跟踪矩阵 REQ-023 / REQ-024 / REQ-025。
/// </remarks>
public class WorkOrderPairingTests
{
    private static WorkOrder CreateOrder(
        decimal planQty = 100m,
        DateTime? issuedAt = null,
        WorkOrderStatus status = WorkOrderStatus.Pending)
    {
        var order = new WorkOrder(
            "WO-20261102-001",
            "EX-01",
            "A-01",
            OrderType.Reclaiming,
            planQty,
            "u1001",
            issuedAt ?? new DateTime(2026, 11, 2, 8, 0, 0, DateTimeKind.Utc));

        if (status == WorkOrderStatus.InProgress)
        {
            order.MarkInProgress(new DateTime(2026, 11, 2, 8, 5, 0, DateTimeKind.Utc));
        }

        return order;
    }

    // ==================== S3.2.5 偏差率 ====================

    [Theory]
    [InlineData(100.0, 100.0, 0.0)]      // 完全吻合
    [InlineData(100.0, 110.0, 10.0)]     // 超调 10%
    [InlineData(100.0, 90.0, 10.0)]      // 欠量 10%
    [InlineData(200.0, 150.0, 25.0)]     // 欠量 25%
    public void DeviationRate_按绝对偏差计算(double plan, double actual, double expected)
    {
        // InlineData 只接受常量，这里转 decimal 再算
        var rate = WorkOrderMetrics.DeviationRate((decimal)plan, (decimal)actual);
        Assert.NotNull(rate);
        Assert.Equal((decimal)expected, rate!.Value, 3);
    }

    [Fact]
    public void DeviationRate_计划量为零时无法计算()
    {
        Assert.Null(WorkOrderMetrics.DeviationRate(0m, 50m));
    }

    // ==================== S3.2.7 超调幅度 ====================

    [Fact]
    public void SupershootRatio_保留符号以区分方向()
    {
        // 超调为正
        Assert.Equal(0.1m, WorkOrderMetrics.SupershootRatio(100m, 110m)!.Value, 5);
        // 欠量为负
        Assert.Equal(-0.1m, WorkOrderMetrics.SupershootRatio(100m, 90m)!.Value, 5);
    }

    [Fact]
    public void SupershootRatio_计划量为零时无法计算()
    {
        Assert.Null(WorkOrderMetrics.SupershootRatio(0m, 10m));
    }

    // ==================== S3.2.6 响应时间 ====================

    [Fact]
    public void ResponseMinutes_按完成与下发的时间差计算()
    {
        var issued = new DateTime(2026, 11, 2, 8, 0, 0, DateTimeKind.Utc);
        var finished = new DateTime(2026, 11, 2, 8, 45, 30, DateTimeKind.Utc);

        // 45.5 分钟向上取整为 46
        Assert.Equal(46, WorkOrderMetrics.ResponseMinutes(issued, finished));
    }

    [Fact]
    public void ResponseMinutes_未完成时为null()
    {
        Assert.Null(WorkOrderMetrics.ResponseMinutes(DateTime.UtcNow, null));
    }

    [Fact]
    public void ResponseMinutes_完成时间早于下发时间视为异常返回null()
    {
        var issued = new DateTime(2026, 11, 2, 8, 0, 0, DateTimeKind.Utc);
        var finished = new DateTime(2026, 11, 2, 7, 0, 0, DateTimeKind.Utc);

        Assert.Null(WorkOrderMetrics.ResponseMinutes(issued, finished));
    }

    // ==================== S3.2.8 偏差原因推断 ====================

    [Fact]
    public void InferCause_小偏差判为待定()
    {
        Assert.Equal(
            DeviationCauseType.Undetermined,
            WorkOrderMetrics.InferCause(1.5m, 0.015m));
    }

    [Fact]
    public void InferCause_明显超调判为参数错()
    {
        // 超调 20% → 控制精度问题
        Assert.Equal(
            DeviationCauseType.ParameterError,
            WorkOrderMetrics.InferCause(20m, 0.2m));
    }

    [Fact]
    public void InferCause_明显欠量判为提前离场()
    {
        // 欠量 20% → 执行环境问题
        Assert.Equal(
            DeviationCauseType.EarlyDeparture,
            WorkOrderMetrics.InferCause(20m, -0.2m));
    }

    [Theory]
    [InlineData(2.0)]   // 正常波动边界
    [InlineData(3.5)]   // 明显但成因不唯一
    [InlineData(5.0)]   // 分类边界，正好 5% 仍判待定
    public void InferCause_阈值以内判为待定(double rate)
    {
        Assert.Equal(
            DeviationCauseType.Undetermined,
            WorkOrderMetrics.InferCause((decimal)rate, -0.05m));
    }

    [Fact]
    public void InferCause_刚过五分点阈值的欠量判为提前离场()
    {
        // 5.1% 已越过阈值，应能自动分类
        Assert.Equal(
            DeviationCauseType.EarlyDeparture,
            WorkOrderMetrics.InferCause(5.1m, -0.051m));
    }

    [Fact]
    public void InferCause_指标缺失时判为待定()
    {
        Assert.Equal(DeviationCauseType.Undetermined, WorkOrderMetrics.InferCause(null, null));
        Assert.Equal(DeviationCauseType.Undetermined, WorkOrderMetrics.InferCause(20m, null));
    }

    [Fact]
    public void DeviationCauseLabels_区分控制精度与执行环境问题()
    {
        // REQ-025：能区分控制精度问题与执行环境问题
        Assert.True(DeviationCauseLabels.IsControlPrecisionIssue(DeviationCauseType.ParameterError));
        Assert.False(DeviationCauseLabels.IsControlPrecisionIssue(DeviationCauseType.SensorJitter));

        Assert.True(DeviationCauseLabels.IsEnvironmentIssue(DeviationCauseType.SensorJitter));
        Assert.True(DeviationCauseLabels.IsEnvironmentIssue(DeviationCauseType.EarlyDeparture));
        Assert.True(DeviationCauseLabels.IsEnvironmentIssue(DeviationCauseType.ShapeAnomaly));

        Assert.Equal("参数错", DeviationCauseLabels.Label(DeviationCauseType.ParameterError));
        Assert.Equal("传感器抖动", DeviationCauseLabels.Label(DeviationCauseType.SensorJitter));
    }

    // ==================== S3.2.4 配对回填 ====================

    [Fact]
    public void ApplyPairing_回填实际量并算出三项指标()
    {
        var order = CreateOrder(planQty: 100m, issuedAt: new DateTime(2026, 11, 2, 8, 0, 0, DateTimeKind.Utc));
        var calibAt = new DateTime(2026, 11, 2, 8, 30, 0, DateTimeKind.Utc);

        order.ApplyPairing(85m, calibAt, "V20261102-01", calibAt);

        Assert.Equal(85m, order.ActualQty);
        Assert.Equal(WorkOrderStatus.Completed, order.Status);
        Assert.Equal(calibAt, order.FinishedAt);
        Assert.Equal("V20261102-01", order.PairedCalibVer);

        // 偏差率 15%
        Assert.Equal(15m, order.DeviationRate!.Value, 3);
        // 响应时间 30 分钟
        Assert.Equal(30, order.ResponseMinutes);
        // 超调幅度 -15%（欠量）
        Assert.Equal(-0.15m, order.SupershootRatio!.Value, 5);
        // 欠量超过 5% 阈值，判为提前离场（执行环境问题）
        Assert.Equal(DeviationCauseType.EarlyDeparture, order.DeviationCause);
    }

    [Fact]
    public void ApplyPairing_可显式指定偏差原因()
    {
        var order = CreateOrder();
        var calibAt = new DateTime(2026, 11, 2, 8, 30, 0, DateTimeKind.Utc);

        order.ApplyPairing(120m, calibAt, "V20261102-02", calibAt, DeviationCauseType.SensorJitter);

        Assert.Equal(DeviationCauseType.SensorJitter, order.DeviationCause);
        Assert.Equal(20m, order.DeviationRate!.Value, 3);
    }

    [Fact]
    public void ApplyPairing_已完成指令不可重复配对()
    {
        var order = CreateOrder();
        var calibAt = new DateTime(2026, 11, 2, 8, 30, 0, DateTimeKind.Utc);
        order.ApplyPairing(90m, calibAt, "V20261102-01", calibAt);

        var ex = Assert.Throws<InvalidOperationException>(() =>
            order.ApplyPairing(95m, calibAt, "V20261102-02", calibAt));
        Assert.Contains("不能重复配对", ex.Message);
    }

    [Fact]
    public void ApplyPairing_已取消指令不可配对()
    {
        var order = CreateOrder();
        order.Cancel();

        var calibAt = new DateTime(2026, 11, 2, 8, 30, 0, DateTimeKind.Utc);
        var ex = Assert.Throws<InvalidOperationException>(() =>
            order.ApplyPairing(90m, calibAt, "V20261102-01", calibAt));
        Assert.Contains("已取消", ex.Message);
    }

    [Fact]
    public void ApplyPairing_实际量为负时拒绝()
    {
        var order = CreateOrder();
        var calibAt = new DateTime(2026, 11, 2, 8, 30, 0, DateTimeKind.Utc);

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            order.ApplyPairing(-1m, calibAt, "V20261102-01", calibAt));
    }

    [Fact]
    public void ApplyPairing_缺少标定版本号时拒绝_保证实际量可追溯()
    {
        var order = CreateOrder();
        var calibAt = new DateTime(2026, 11, 2, 8, 30, 0, DateTimeKind.Utc);

        var ex = Assert.Throws<ArgumentException>(() =>
            order.ApplyPairing(90m, calibAt, "  ", calibAt));
        Assert.Contains("无法追溯", ex.Message);
    }

    // ==================== 标定增量语义 ====================

    [Fact]
    public void 标定增量语义_取料使吨位减少_实际量取绝对值()
    {
        // 场景：取料作业，上次标定 1000t，本次标定 920t → 增量 -80t → 实际量 80t
        var previousTonnage = 1000m;
        var currentTonnage = 920m;
        var delta = currentTonnage - previousTonnage;

        Assert.Equal(-80m, delta);
        Assert.Equal(80m, Math.Abs(delta));
    }

    [Fact]
    public void 标定增量语义_装料使吨位增加_实际量同样取绝对值()
    {
        // 场景：装料作业，上次标定 1000t，本次标定 1080t → 增量 +80t → 实际量 80t
        var previousTonnage = 1000m;
        var currentTonnage = 1080m;
        var delta = currentTonnage - previousTonnage;

        Assert.Equal(80m, delta);
        Assert.Equal(80m, Math.Abs(delta));
    }
}
