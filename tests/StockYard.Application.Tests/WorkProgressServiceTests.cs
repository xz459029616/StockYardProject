using Microsoft.Extensions.Logging.Abstractions;
using StockYard.Application.Interfaces;
using StockYard.Application.Services;
using StockYard.Domain.Entities;
using StockYard.Domain.Enums;
using StockYard.Shared;
using Xunit;

namespace StockYard.Application.Tests;

/// <summary>
/// S2.4 作业进度看板服务测试：计划/实际自动配对、来源标注、CR-010 七日趋势。
/// </summary>
public class WorkProgressServiceTests
{
    private sealed class FakePlanRepo : IWorkPlanRepository
    {
        public List<WorkPlan> Records { get; } = new();

        public Task<long> AddAsync(WorkPlan plan, CancellationToken ct = default)
        {
            plan.GetType().GetProperty("Id")!.SetValue(plan, (long)(Records.Count + 1));
            Records.Add(plan);
            return Task.FromResult(plan.Id);
        }

        public Task<List<WorkPlan>> GetByPeriodAsync(DateTime from, DateTime to, CancellationToken ct = default)
            => Task.FromResult(Records.Where(x => x.PlanDate >= from.Date && x.PlanDate <= to.Date).ToList());

        public Task<List<WorkPlan>> GetByDateAsync(DateTime date, CancellationToken ct = default)
            => Task.FromResult(Records.Where(x => x.PlanDate == date.Date).ToList());

        public Task<(List<WorkPlan> Items, long Total)> PagedAsync(
            PlanTaskType? taskType, DateTime? from, DateTime? to, int page, int size, CancellationToken ct = default)
        {
            var q = Records.AsQueryable();
            if (taskType.HasValue) q = q.Where(x => x.TaskType == taskType.Value);
            if (from.HasValue) q = q.Where(x => x.PlanDate >= from.Value.Date);
            if (to.HasValue) q = q.Where(x => x.PlanDate <= to.Value.Date);
            var all = q.ToList();
            return Task.FromResult((all.Skip((page - 1) * size).Take(size).ToList(), (long)all.Count));
        }
    }

    private sealed class FakeOrderRepo : IWorkOrderRepository
    {
        public List<WorkOrder> Records { get; } = new();

        public Task AddAsync(WorkOrder o, CancellationToken ct = default) { Records.Add(o); return Task.CompletedTask; }
        public Task<WorkOrder?> GetByIdAsync(long id, CancellationToken ct = default) => Task.FromResult(Records.FirstOrDefault(x => x.Id == id));
        public Task<List<WorkOrder>> GetByIssuedPeriodAsync(DateTime from, DateTime to, CancellationToken ct = default)
            => Task.FromResult(Records.Where(x => x.IssuedAt >= from && x.IssuedAt < to).ToList());
        public Task<List<WorkOrder>> GetOpenByPileAsync(string pile, DateTime before, CancellationToken ct = default)
            => Task.FromResult(Records.Where(x => x.PileNo == pile && x.IssuedAt < before
                && x.Status is WorkOrderStatus.Pending or WorkOrderStatus.InProgress).ToList());
        public Task<WorkOrder?> GetByOrderNoAsync(string no, CancellationToken ct = default) => Task.FromResult(Records.FirstOrDefault(x => x.OrderNo == no));
        public Task UpdateAsync(WorkOrder o, CancellationToken ct = default) => Task.CompletedTask;
        public Task<(List<WorkOrder> Items, long Total)> PagedAsync(string? machine, WorkOrderStatus? status, int page, int size, CancellationToken ct = default)
        {
            var q = Records.AsQueryable();
            if (!string.IsNullOrWhiteSpace(machine)) q = q.Where(x => x.MachineNo == machine);
            if (status.HasValue) q = q.Where(x => x.Status == status.Value);
            var all = q.ToList();
            return Task.FromResult((all.Skip((page - 1) * size).Take(size).ToList(), (long)all.Count));
        }
    }

    private static WorkProgressService Create(FakePlanRepo plans, FakeOrderRepo orders)
        => new(plans, orders, NullLogger<WorkProgressService>.Instance);

    private static WorkPlan Plan(DateTime date, PlanTaskType type, decimal qty, PlanSourceKind kind = PlanSourceKind.Automatic,
        string source = "APS生产排程", string? enteredBy = null)
        => new(date, type, qty, kind, source, date.AddDays(-1).AddHours(22), null, null,
            kind == PlanSourceKind.Manual ? enteredBy : null, null, DateTime.Now);

    private static WorkOrder Order(string no, DateTime issued, string machine, decimal plan, decimal actual, WorkOrderStatus status)
    {
        var o = new WorkOrder(no, machine, "A-01", OrderType.Reclaiming, plan, "u1001", issued);
        if (status == WorkOrderStatus.Completed)
        {
            o.Complete(actual, issued.AddHours(2));
        }
        else if (status == WorkOrderStatus.InProgress)
        {
            o.MarkInProgress(issued.AddMinutes(30));
        }
        return o;
    }

    [Fact]
    public async Task 看板按任务类型自动配对计划与实际()
    {
        var date = new DateTime(2026, 11, 30);
        var plans = new FakePlanRepo();
        plans.Records.Add(Plan(date, PlanTaskType.CarDumper, 1000m));
        plans.Records.Add(Plan(date, PlanTaskType.Machine, 500m));
        var orders = new FakeOrderRepo();
        orders.Records.Add(Order("WO1", date.AddHours(8), "EX-01", 1000m, 960m, WorkOrderStatus.Completed));
        orders.Records.Add(Order("WO2", date.AddHours(8), "M-101", 500m, 480m, WorkOrderStatus.Completed));

        var result = await Create(plans, orders).GetDashboardAsync(date);

        Assert.True(result.Success);
        var car = result.Data!.Blocks.Single(x => x.TaskType == PlanTaskType.CarDumper);
        Assert.Equal(1000m, car.PlanQty);
        Assert.Equal(960m, car.ActualQty);
        Assert.Equal(ProgressState.UnderTarget, car.State);
        Assert.Equal(96m, car.CompletionRate);
        Assert.Equal(1, car.CompletedOrderCount);

        var machine = result.Data.Blocks.Single(x => x.TaskType == PlanTaskType.Machine);
        Assert.Equal(500m, machine.PlanQty);
        Assert.Equal(480m, machine.ActualQty);
    }

    [Fact]
    public async Task 进行中指令使状态判定为进行中并出现在执行列表()
    {
        var date = new DateTime(2026, 11, 30);
        var plans = new FakePlanRepo();
        plans.Records.Add(Plan(date, PlanTaskType.CarDumper, 1000m));
        var orders = new FakeOrderRepo();
        orders.Records.Add(Order("WO1", date.AddHours(8), "EX-01", 1000m, 400m, WorkOrderStatus.InProgress));

        var result = await Create(plans, orders).GetDashboardAsync(date);

        var car = result.Data!.Blocks.Single(x => x.TaskType == PlanTaskType.CarDumper);
        Assert.Equal(ProgressState.InProgress, car.State);
        Assert.Equal(1, car.RunningOrderCount);
        Assert.Equal(1, result.Data.RunningMachineOrderCount);
        Assert.Single(result.Data.RunningMachineOrders);
    }

    [Fact]
    public async Task 来源标注区分自动与人工补录()
    {
        var date = new DateTime(2026, 11, 30);
        var plans = new FakePlanRepo();
        plans.Records.Add(Plan(date, PlanTaskType.TruckOre, 800m, PlanSourceKind.Automatic, "APS生产排程"));
        plans.Records.Add(Plan(date, PlanTaskType.Excavator, 600m, PlanSourceKind.Manual, "作业区纸面台账", "u1001"));
        var orders = new FakeOrderRepo();

        var result = await Create(plans, orders).GetDashboardAsync(date);

        var truck = result.Data!.Blocks.Single(x => x.TaskType == PlanTaskType.TruckOre);
        Assert.True(truck.IsAutomatic);
        Assert.Contains("自动", truck.SourceLabel);

        var excavator = result.Data.Blocks.Single(x => x.TaskType == PlanTaskType.Excavator);
        Assert.False(excavator.IsAutomatic);
        Assert.Contains("人工补录", excavator.SourceLabel);
        Assert.NotNull(excavator.SourceUpdatedAt);
    }

    [Fact]
    public async Task 实际量只统计统计日当天不累加七日()
    {
        // 回归用例：黑盒测试发现实际量把 7 天指令都累加到单日计划上
        var date = new DateTime(2026, 11, 30);
        var plans = new FakePlanRepo();
        plans.Records.Add(Plan(date, PlanTaskType.CarDumper, 1000m));
        var orders = new FakeOrderRepo();
        // 前一日同类指令不能计入当日实际
        orders.Records.Add(Order("WO-old", date.AddDays(-1).AddHours(8), "EX-01", 1000m, 900m, WorkOrderStatus.Completed));
        orders.Records.Add(Order("WO-today", date.AddHours(8), "EX-01", 1000m, 960m, WorkOrderStatus.Completed));

        var result = await Create(plans, orders).GetDashboardAsync(date);

        var car = result.Data!.Blocks.Single(x => x.TaskType == PlanTaskType.CarDumper);
        Assert.Equal(960m, car.ActualQty);
        Assert.Equal(1, car.CompletedOrderCount);
    }

    [Fact]
    public async Task 执行中指令的部分实际量计入进度()
    {
        var date = new DateTime(2026, 11, 30);
        var plans = new FakePlanRepo();
        plans.Records.Add(Plan(date, PlanTaskType.CarDumper, 1000m));
        var orders = new FakeOrderRepo();
        var running = Order("WO-run", date.AddHours(8), "EX-01", 1000m, 400m, WorkOrderStatus.InProgress);
        running.Complete(400m, date.AddHours(10)); // 回填部分量后置为完成，保留部分量语义
        orders.Records.Add(running);

        var result = await Create(plans, orders).GetDashboardAsync(date);
        var car = result.Data!.Blocks.Single(x => x.TaskType == PlanTaskType.CarDumper);
        Assert.Equal(400m, car.ActualQty);
    }

    [Fact]
    public async Task CR010_趋势固定返回近七日()
    {
        var date = new DateTime(2026, 11, 30);
        var plans = new FakePlanRepo();
        for (var i = 6; i >= 0; i--)
        {
            plans.Records.Add(Plan(date.AddDays(-i), PlanTaskType.CarDumper, 1000m));
        }
        var orders = new FakeOrderRepo();
        for (var i = 6; i >= 0; i--)
        {
            var d = date.AddDays(-i);
            orders.Records.Add(Order($"WO{i}", d.AddHours(8), "EX-01", 1000m, 900m, WorkOrderStatus.Completed));
        }

        var result = await Create(plans, orders).GetDashboardAsync(date);

        Assert.Equal(7, result.Data!.Trend.Count);
        Assert.Equal(date.AddDays(-6).Date, result.Data.Trend.First().StatDate);
        Assert.Equal(date.Date, result.Data.Trend.Last().StatDate);
        Assert.All(result.Data.Trend, x => Assert.Equal(90m, x.CompletionRate));
    }

    [Fact]
    public async Task 人工补录缺录入人被拒绝()
    {
        var plans = new FakePlanRepo();
        var orders = new FakeOrderRepo();
        var service = Create(plans, orders);

        var result = await service.CreatePlanAsync(new WorkPlanCreateDto
        {
            PlanDate = new DateTime(2026, 11, 30),
            TaskType = PlanTaskType.Excavator,
            PlanQty = 100m,
            SourceKind = PlanSourceKind.Manual,
            SourceName = "纸面台账",
            EnteredBy = string.Empty
        });

        Assert.False(result.Success);
        Assert.Empty(plans.Records);
    }

    [Fact]
    public async Task 人工补录带录入人成功入库()
    {
        var plans = new FakePlanRepo();
        var service = Create(plans, new FakeOrderRepo());

        var result = await service.CreatePlanAsync(new WorkPlanCreateDto
        {
            PlanDate = new DateTime(2026, 11, 30),
            TaskType = PlanTaskType.Excavator,
            PlanQty = 100m,
            SourceKind = PlanSourceKind.Manual,
            SourceName = "纸面台账",
            EnteredBy = "u1001",
            Remark = "现场补录"
        });

        Assert.True(result.Success);
        Assert.Single(plans.Records);
        Assert.Equal("u1001", result.Data!.EnteredBy);
    }
}
