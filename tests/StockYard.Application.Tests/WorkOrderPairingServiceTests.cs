using Microsoft.Extensions.Logging.Abstractions;
using StockYard.Application.Interfaces;
using StockYard.Application.Services;
using StockYard.Domain.Entities;
using StockYard.Domain.Enums;
using Xunit;

namespace StockYard.Application.Tests;

/// <summary>
/// 指令-反馈配对服务测试。
/// </summary>
/// <remarks>
/// <para>这是此前最大的测试缺口：已有用例全测<b>领域层</b>（直接调
/// <c>WorkOrder.ApplyPairing</c>），配对服务本身一个用例都没有，
/// 导致"增量为 0 误配对""方向不符仍配对""配到 30 天前老指令"三个缺陷全部漏网。</para>
/// </remarks>
public class WorkOrderPairingServiceTests
{
    private static readonly DateTime T0 = new(2026, 11, 2, 8, 0, 0, DateTimeKind.Utc);

    /// <summary>内存标定仓储（测试替身）</summary>
    private sealed class FakeCalibrationRepository : ICalibrationRepository
    {
        public List<CalibrationRecord> Records { get; } = new();

        public Task<long> AddAsync(CalibrationRecord record, CancellationToken ct = default)
        {
            Records.Add(record);
            return Task.FromResult(record.Id);
        }

        public Task<CalibrationRecord?> GetByIdAsync(long id, CancellationToken ct = default)
            => Task.FromResult(Records.FirstOrDefault(r => r.Id == id));

        public Task<CalibrationRecord?> GetByVersionAsync(string pileNo, string versionNo, CancellationToken ct = default)
            => Task.FromResult(Records.FirstOrDefault(r => r.VersionNo == versionNo));

        public Task<bool> ExistsByScanNoAsync(string pileNo, string scanNo, CancellationToken ct = default)
            => Task.FromResult(Records.Any(r => r.PileNo == pileNo && r.ScanNo == scanNo));

        public Task<List<CalibrationRecord>> GetByPeriodAsync(
            DateTime fromUtc, DateTime toUtc, string? pileNo = null, CancellationToken ct = default)
            => Task.FromResult(
                Records.Where(r => r.CreatedAt >= fromUtc && r.CreatedAt < toUtc
                    && (pileNo is null || r.PileNo == pileNo)).ToList());

        public Task<CalibrationRecord?> GetLatestBeforeAsync(
            string pileNo, DateTime before, CancellationToken ct = default)
            => Task.FromResult(
                Records.Where(r => r.PileNo == pileNo && r.CreatedAt < before)
                    .OrderByDescending(r => r.CreatedAt)
                    .FirstOrDefault());

        public Task<int> GetMaxSequenceOfDayAsync(string pileNo, DateTime date, CancellationToken ct = default)
            => Task.FromResult(Records.Count(r => r.PileNo == pileNo && r.CreatedAt.Date == date.Date));

        public Task<(List<CalibrationRecord> Items, long Total)> PagedAsync(
            string? pileNo, int page, int pageSize, CancellationToken ct = default)
        {
            var list = pileNo is null ? Records : Records.Where(r => r.PileNo == pileNo).ToList();
            return Task.FromResult(((List<CalibrationRecord>)list, (long)list.Count));
        }
    }

    /// <summary>内存作业仓储（测试替身）</summary>
    private sealed class FakeWorkOrderRepository : IWorkOrderRepository
    {
        public List<WorkOrder> Orders { get; } = new();

        public Task AddAsync(WorkOrder order, CancellationToken ct = default)
        {
            Orders.Add(order);
            return Task.CompletedTask;
        }

        public Task UpdateAsync(WorkOrder order, CancellationToken ct = default)
        {
            var idx = Orders.FindIndex(o => o.OrderNo == order.OrderNo);
            if (idx >= 0) Orders[idx] = order;
            return Task.CompletedTask;
        }

        public Task<WorkOrder?> GetByIdAsync(long id, CancellationToken ct = default)
            => Task.FromResult(Orders.FirstOrDefault(o => o.Id == id));

        public Task<WorkOrder?> GetByOrderNoAsync(string orderNo, CancellationToken ct = default)
            => Task.FromResult(Orders.FirstOrDefault(o => o.OrderNo == orderNo));

        public Task<List<WorkOrder>> GetByIssuedPeriodAsync(
            DateTime fromUtc, DateTime toUtc, CancellationToken ct = default)
            => Task.FromResult(Orders.Where(o => o.IssuedAt >= fromUtc && o.IssuedAt < toUtc).ToList());

        public Task<List<WorkOrder>> GetOpenByPileAsync(
            string pileNo, DateTime before, CancellationToken ct = default)
            => Task.FromResult(Orders
                .Where(o => o.PileNo == pileNo
                    && o.IssuedAt <= before
                    && (o.Status == WorkOrderStatus.Pending || o.Status == WorkOrderStatus.InProgress))
                .OrderBy(o => o.IssuedAt)
                .ToList());

        public Task<(List<WorkOrder> Items, long Total)> PagedAsync(
            string? machineNo, WorkOrderStatus? status, int page, int pageSize, CancellationToken ct = default)
        {
            var list = Orders.AsEnumerable();
            if (machineNo is not null) list = list.Where(o => o.MachineNo == machineNo);
            if (status is not null) list = list.Where(o => o.Status == status);
            var arr = list.ToList();
            return Task.FromResult((arr, (long)arr.Count));
        }
    }

    /// <summary>空工作单元</summary>
    private sealed class FakeUnitOfWork : IUnitOfWork
    {
        public Task BeginTransactionAsync(CancellationToken ct = default) => Task.CompletedTask;

        public Task<int> SaveChangesAsync(CancellationToken ct = default) => Task.FromResult(0);

        public Task<int> CommitAsync(CancellationToken ct = default) => Task.FromResult(0);

        public Task RollbackAsync(CancellationToken ct = default) => Task.CompletedTask;
    }

    private static WorkOrder MakeOrder(
        string orderNo,
        string pileNo,
        OrderType type,
        decimal planQty,
        DateTime issuedAt)
        => new(orderNo, "EX-01", pileNo, type, planQty, "u1001", issuedAt);

    private static CalibrationRecord MakeCalibration(
        string pileNo, string versionNo, decimal tonnage, DateTime createdAt)
        // 构造函数顺序：pileNo, versionNo, volume, tonnage, boundaryJson, operatorId, scanNo, recheckFlag, createdAt
        => new(pileNo, versionNo, 1000m, tonnage, null, "u1003", null, false, createdAt);

    private static (WorkOrderPairingService svc, FakeWorkOrderRepository orders, FakeCalibrationRepository cals)
        CreateService()
    {
        var orders = new FakeWorkOrderRepository();
        var cals = new FakeCalibrationRepository();
        var svc = new WorkOrderPairingService(
            orders, cals, new FakeUnitOfWork(), NullLogger<WorkOrderPairingService>.Instance);
        return (svc, orders, cals);
    }

    [Fact]
    public async Task 配对成功_取料指令吨位减少_算出实际量与三项指标()
    {
        var (svc, orders, cals) = CreateService();
        orders.Orders.Add(MakeOrder("WO-001", "A-01", OrderType.Reclaiming, 50m, T0));

        // 增量 = 本次标定量 - 上一次标定量，必须有基线才能算
        cals.Records.Add(MakeCalibration("A-01", "V-01", 1000m, T0.AddMinutes(-30)));

        var result = await svc.TryPairAsync(
            MakeCalibration("A-01", "V-02", 955m, T0.AddHours(1)));

        Assert.Equal("WO-001", result.OrderNo);
        Assert.Equal(45m, result.ActualQty);
        Assert.Equal(10m, result.DeviationRate!.Value, 3);
        Assert.Equal(-0.1m, result.SupershootRatio!.Value, 5);
        Assert.Equal(60, result.ResponseMinutes);
        Assert.Equal(WorkOrderStatus.Completed, orders.Orders[0].Status);
    }

    [Fact]
    public async Task 增量为零_不配对_指令保持未完成()
    {
        // 操作员还没干活，标定员做了一次例行复核，吨位没变。
        // 之前会把这条从未执行的指令标记成"已完成、实际量 0"，并归因为"提前离场"。
        var (svc, orders, cals) = CreateService();
        orders.Orders.Add(MakeOrder("WO-001", "A-01", OrderType.Reclaiming, 50m, T0));

        cals.Records.Add(MakeCalibration("A-01", "V-01", 1000m, T0.AddMinutes(-30)));

        var result = await svc.TryPairAsync(
            MakeCalibration("A-01", "V-02", 1000m, T0.AddHours(1)));

        Assert.Null(result.OrderNo);
        Assert.Null(result.ActualQty);
        Assert.Equal(WorkOrderStatus.Pending, orders.Orders[0].Status);
        Assert.Equal(0m, orders.Orders[0].ActualQty);
    }

    [Fact]
    public async Task 取料指令遇到吨位增加_方向不符不配对()
    {
        // 取料指令，但这次标定吨位反而增加了（别的作业或扫错堆）。
        // 之前盲目取绝对值，会把"加了 45t"记成"取了 45t"，方向信息被销毁。
        var (svc, orders, cals) = CreateService();
        orders.Orders.Add(MakeOrder("WO-001", "A-01", OrderType.Reclaiming, 50m, T0));

        cals.Records.Add(MakeCalibration("A-01", "V-01", 1000m, T0.AddMinutes(-30)));

        var result = await svc.TryPairAsync(
            MakeCalibration("A-01", "V-02", 1045m, T0.AddHours(1)));

        Assert.Null(result.OrderNo);
        Assert.Equal(WorkOrderStatus.Pending, orders.Orders[0].Status);
    }

    [Fact]
    public async Task 装料指令遇到吨位增加_方向正确可以配对()
    {
        var (svc, orders, cals) = CreateService();
        orders.Orders.Add(MakeOrder("WO-001", "A-01", OrderType.Stocking, 50m, T0));

        cals.Records.Add(MakeCalibration("A-01", "V-01", 1000m, T0.AddMinutes(-30)));

        var result = await svc.TryPairAsync(
            MakeCalibration("A-01", "V-02", 1045m, T0.AddHours(1)));

        Assert.Equal("WO-001", result.OrderNo);
        Assert.Equal(45m, result.ActualQty);
    }

    [Fact]
    public async Task 多张未完成指令_取最近下发的那条()
    {
        // 30 天前有一条卡住的指令，今天的指令才是真指令。
        // 之前取"最早下发"，会让老指令抢走今天的配对，而今天的真指令永远配不上。
        var (svc, orders, cals) = CreateService();

        var stuck = MakeOrder("WO-STUCK", "A-01", OrderType.Reclaiming, 100m, T0.AddDays(-30));
        orders.Orders.Add(stuck);
        orders.Orders.Add(MakeOrder("WO-TODAY", "A-01", OrderType.Reclaiming, 50m, T0));

        cals.Records.Add(MakeCalibration("A-01", "V-01", 1000m, T0.AddMinutes(-10)));

        var result = await svc.TryPairAsync(
            MakeCalibration("A-01", "V-02", 955m, T0.AddHours(1)));

        Assert.Equal("WO-TODAY", result.OrderNo);
        Assert.Equal(WorkOrderStatus.Pending, stuck.Status);
    }

    [Fact]
    public async Task 指令先下作业后标定_正常时序能配上()
    {
        // 业务时序：09:00 下发指令 → 10:00 作业前基线标定 → 11:00 作业后标定。
        // 指令的下发时间必然早于基线标定，因此候选<b>不能</b>按增量区间筛——
        // 那样这张指令永远落在候选之外、配不上。
        var (svc, orders, cals) = CreateService();
        orders.Orders.Add(MakeOrder("WO-001", "A-01", OrderType.Reclaiming, 50m, T0));

        cals.Records.Add(MakeCalibration("A-01", "V-01", 1000m, T0.AddHours(1)));

        var result = await svc.TryPairAsync(
            MakeCalibration("A-01", "V-02", 955m, T0.AddHours(2)));

        Assert.Equal("WO-001", result.OrderNo);
        Assert.Equal(45m, result.ActualQty);
    }

    [Fact]
    public async Task 无历史标定_无法算增量不配对()
    {
        var (svc, orders, _) = CreateService();
        orders.Orders.Add(MakeOrder("WO-001", "A-01", OrderType.Reclaiming, 50m, T0));

        var result = await svc.TryPairAsync(
            MakeCalibration("A-01", "V-01", 955m, T0));

        Assert.Null(result.OrderNo);
        Assert.Equal(WorkOrderStatus.Pending, orders.Orders[0].Status);
    }

    [Fact]
    public async Task 该堆没有待执行指令_不配对()
    {
        var (svc, _, _) = CreateService();

        var result = await svc.TryPairAsync(
            MakeCalibration("A-01", "V-02", 955m, T0.AddHours(1)));

        Assert.Null(result.OrderNo);
    }
}
