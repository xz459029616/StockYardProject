using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using StockYard.Application.Interfaces;
using StockYard.Application.Options;
using StockYard.Application.Services;
using StockYard.Domain.Entities;
using StockYard.Domain.Enums;
using StockYard.Shared;
using Xunit;

namespace StockYard.Application.Tests;

/// <summary>
/// 标定批量上报（POST /api/calibration/batch）服务层测试。
/// </summary>
/// <remarks>
/// 重点验证第三方批量重传场景的四个契约：
/// 1. 每条成功记录都拿到服务端生成的版本号；
/// 2. 同批重复 ScanNo 只入库一条；
/// 3. 库中已有 ScanNo 幂等跳过；
/// 4. 单条失败不中断整批。
/// </remarks>
public class CalibrationBatchUploadTests
{
    private static readonly DateTime T0 = new(2026, 11, 2, 8, 0, 0, DateTimeKind.Utc);

    /// <summary>内存标定仓储；FailPileNo 用于模拟单条入库异常。</summary>
    private sealed class FakeCalibrationRepository : ICalibrationRepository
    {
        public List<CalibrationRecord> Records { get; } = new();

        /// <summary>该堆号的 AddAsync 直接抛错，用于验证“失败条跳过”。</summary>
        public string? FailPileNo { get; set; }

        public Task<long> AddAsync(CalibrationRecord record, CancellationToken ct = default)
        {
            if (!string.IsNullOrWhiteSpace(FailPileNo)
                && string.Equals(record.PileNo, FailPileNo, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException($"模拟入库失败：{record.PileNo}");
            }

            Records.Add(record);
            return Task.FromResult((long)Records.Count);
        }

        public Task<CalibrationRecord?> GetByIdAsync(long id, CancellationToken ct = default)
            => Task.FromResult(Records.FirstOrDefault(r => r.Id == id));

        public Task<CalibrationRecord?> GetByVersionAsync(
            string pileNo, string versionNo, CancellationToken ct = default)
            => Task.FromResult(Records.FirstOrDefault(
                r => r.PileNo == pileNo && r.VersionNo == versionNo));

        public Task<bool> ExistsByScanNoAsync(
            string pileNo, string scanNo, CancellationToken ct = default)
            => Task.FromResult(Records.Any(r =>
                r.PileNo == pileNo
                && string.Equals(r.ScanNo, scanNo, StringComparison.OrdinalIgnoreCase)));

        public Task<List<CalibrationRecord>> GetByPeriodAsync(
            DateTime fromUtc, DateTime toUtc, string? pileNo = null, CancellationToken ct = default)
            => Task.FromResult(Records
                .Where(r => r.CreatedAt >= fromUtc && r.CreatedAt < toUtc
                    && (pileNo is null || r.PileNo == pileNo))
                .ToList());

        public Task<CalibrationRecord?> GetLatestBeforeAsync(
            string pileNo, DateTime before, CancellationToken ct = default)
            => Task.FromResult(Records
                .Where(r => r.PileNo == pileNo && r.CreatedAt < before)
                .OrderByDescending(r => r.CreatedAt)
                .FirstOrDefault());

        public Task<int> GetMaxSequenceOfDayAsync(
            string pileNo, DateTime date, CancellationToken ct = default)
            => Task.FromResult(Records.Count(
                r => r.PileNo == pileNo && r.CreatedAt.Date == date.Date));

        public Task<(List<CalibrationRecord> Items, long Total)> PagedAsync(
            string? pileNo, int page, int pageSize, CancellationToken ct = default)
        {
            var list = pileNo is null
                ? Records.ToList()
                : Records.Where(r => r.PileNo == pileNo).ToList();
            return Task.FromResult(((List<CalibrationRecord>)list, (long)list.Count));
        }
    }

    /// <summary>内存料堆台账仓储。</summary>
    private sealed class FakeStockpileRepository : IStockpileRepository
    {
        private readonly Dictionary<string, Pile> _piles = new(StringComparer.OrdinalIgnoreCase);

        public Task<Pile?> GetByPileNoAsync(string pileNo, CancellationToken ct = default)
            => Task.FromResult(_piles.TryGetValue(pileNo, out var pile) ? pile : null);

        public Task<List<Pile>> ListAsync(CancellationToken ct = default)
            => Task.FromResult(_piles.Values.ToList());

        public Task AddAsync(Pile pile, CancellationToken ct = default)
        {
            _piles[pile.PileNo] = pile;
            return Task.CompletedTask;
        }

        public Task UpdateAsync(Pile pile, CancellationToken ct = default)
        {
            _piles[pile.PileNo] = pile;
            return Task.CompletedTask;
        }
    }

    /// <summary>内存作业指令仓储；批量标定测试不预置指令。</summary>
    private sealed class FakeWorkOrderRepository : IWorkOrderRepository
    {
        public List<WorkOrder> Orders { get; } = new();

        public Task AddAsync(WorkOrder workOrder, CancellationToken ct = default)
        {
            Orders.Add(workOrder);
            return Task.CompletedTask;
        }

        public Task<WorkOrder?> GetByIdAsync(long id, CancellationToken ct = default)
            => Task.FromResult(Orders.FirstOrDefault(o => o.Id == id));

        public Task<WorkOrder?> GetByOrderNoAsync(string orderNo, CancellationToken ct = default)
            => Task.FromResult(Orders.FirstOrDefault(o => o.OrderNo == orderNo));

        public Task<List<WorkOrder>> GetByIssuedPeriodAsync(
            DateTime fromUtc, DateTime toUtc, CancellationToken ct = default)
            => Task.FromResult(Orders
                .Where(o => o.IssuedAt >= fromUtc && o.IssuedAt < toUtc)
                .ToList());

        public Task<List<WorkOrder>> GetOpenByPileAsync(
            string pileNo, DateTime before, CancellationToken ct = default)
            => Task.FromResult(Orders
                .Where(o => o.PileNo == pileNo
                    && o.IssuedAt <= before
                    && (o.Status == WorkOrderStatus.Pending || o.Status == WorkOrderStatus.InProgress))
                .OrderByDescending(o => o.IssuedAt)
                .ToList());

        public Task UpdateAsync(WorkOrder workOrder, CancellationToken ct = default)
            => Task.CompletedTask;

        public Task<(List<WorkOrder> Items, long Total)> PagedAsync(
            string? machineNo, WorkOrderStatus? status, int page, int pageSize, CancellationToken ct = default)
        {
            var list = Orders.AsEnumerable();
            if (!string.IsNullOrWhiteSpace(machineNo))
            {
                list = list.Where(o => o.MachineNo == machineNo);
            }

            if (status.HasValue)
            {
                list = list.Where(o => o.Status == status.Value);
            }

            var items = list.ToList();
            return Task.FromResult((items, (long)items.Count));
        }
    }

    /// <summary>内存异常检测仓储。</summary>
    private sealed class FakeCalibrationAnomalyRepository : ICalibrationAnomalyRepository
    {
        public List<CalibrationAnomaly> Records { get; } = new();

        public Task<long> AddAsync(CalibrationAnomaly record, CancellationToken ct = default)
        {
            Records.Add(record);
            return Task.FromResult((long)Records.Count);
        }

        public Task<CalibrationAnomaly?> GetByVersionAsync(
            string pileNo, string versionNo, CancellationToken ct = default)
            => Task.FromResult(Records.FirstOrDefault(
                r => r.PileNo == pileNo && r.VersionNo == versionNo));

        public Task<CalibrationAnomaly?> GetByIdAsync(long id, CancellationToken ct = default)
            => Task.FromResult(Records.FirstOrDefault(r => r.Id == id));

        public Task<bool> ExistsByVersionAsync(
            string pileNo, string versionNo, CancellationToken ct = default)
            => Task.FromResult(Records.Any(
                r => r.PileNo == pileNo && r.VersionNo == versionNo));

        public Task<List<CalibrationAnomaly>> GetRecentByPileAsync(
            string pileNo, int take, CancellationToken ct = default)
            => Task.FromResult(Records
                .Where(r => r.PileNo == pileNo)
                .OrderByDescending(r => r.Id)
                .Take(take)
                .ToList());

        public Task<(List<CalibrationAnomaly> Items, long Total)> PagedAsync(
            string? pileNo, AnomalyLevel? level, RecheckStatus? status,
            int page, int pageSize, CancellationToken ct = default)
        {
            var list = Records.AsEnumerable();
            if (!string.IsNullOrWhiteSpace(pileNo))
            {
                list = list.Where(r => r.PileNo == pileNo);
            }

            if (level.HasValue)
            {
                list = list.Where(r => r.Level == level.Value);
            }

            if (status.HasValue)
            {
                list = list.Where(r => r.RecheckStatus == status.Value);
            }

            var items = list.ToList();
            return Task.FromResult((items, (long)items.Count));
        }

        public Task UpdateAsync(CalibrationAnomaly record, CancellationToken ct = default)
            => Task.CompletedTask;
    }

    /// <summary>空工作单元，记录回滚次数。</summary>
    private sealed class FakeUnitOfWork : IUnitOfWork
    {
        public int CommitCount { get; private set; }
        public int RollbackCount { get; private set; }

        public Task BeginTransactionAsync(CancellationToken ct = default) => Task.CompletedTask;

        public Task<int> CommitAsync(CancellationToken ct = default)
        {
            CommitCount++;
            return Task.FromResult(1);
        }

        public Task RollbackAsync(CancellationToken ct = default)
        {
            RollbackCount++;
            return Task.CompletedTask;
        }

        public Task<int> SaveChangesAsync(CancellationToken ct = default) => Task.FromResult(1);
    }

    private static (
        CalibrationAppService Service,
        FakeCalibrationRepository Calibrations,
        FakeStockpileRepository Stockpiles,
        FakeUnitOfWork UnitOfWork)
        CreateService()
    {
        var calibrations = new FakeCalibrationRepository();
        var stockpiles = new FakeStockpileRepository();
        var unitOfWork = new FakeUnitOfWork();

        var pairing = new WorkOrderPairingService(
            new FakeWorkOrderRepository(),
            calibrations,
            unitOfWork,
            NullLogger<WorkOrderPairingService>.Instance);

        var anomaly = new CalibrationAnomalyService(
            new FakeCalibrationAnomalyRepository(),
            calibrations,
            Microsoft.Extensions.Options.Options.Create(new CalibrationAnomalyOptions()),
            NullLogger<CalibrationAnomalyService>.Instance);

        var service = new CalibrationAppService(
            calibrations,
            stockpiles,
            unitOfWork,
            pairing,
            anomaly,
            NullLogger<CalibrationAppService>.Instance);

        return (service, calibrations, stockpiles, unitOfWork);
    }

    private static CalibrationRequestDto MakeRequest(
        string pileNo = "A-01",
        string? scanNo = "SCAN-001",
        decimal volume = 1000m,
        decimal tonnage = 500m)
        => new()
        {
            PileNo = pileNo,
            ScanNo = scanNo,
            Volume = volume,
            Tonnage = tonnage,
            PileType = "ORE",
            OperatorId = "u1001"
        };

    [Fact]
    public async Task 正常批量上报_逐条入库并返回服务端生成的版本号()
    {
        var (service, calibrations, _, _) = CreateService();
        var requests = new List<CalibrationRequestDto>
        {
            MakeRequest(scanNo: "SCAN-001"),
            MakeRequest(scanNo: "SCAN-002"),
            MakeRequest(scanNo: "SCAN-003")
        };

        var result = await service.CreateBatchAsync(requests);

        Assert.True(result.Success);
        Assert.Equal(3, result.Data!.Submitted);
        Assert.Equal(3, result.Data.Accepted);
        Assert.Equal(0, result.Data.Duplicated);
        Assert.Equal(0, result.Data.Rejected);
        Assert.Equal(3, calibrations.Records.Count);
        Assert.Equal(3, result.Data.Items.Count);
        Assert.All(result.Data.Items, x => Assert.False(string.IsNullOrWhiteSpace(x.VersionNo)));
        Assert.Equal(3, result.Data.Items.Select(x => x.VersionNo).Distinct().Count());
        Assert.Equal(new[] { 1, 2, 3 }, result.Data.Items.Select(x => x.Index));
    }

    [Fact]
    public async Task 同批重复扫描单号_只入库第一条()
    {
        var (service, calibrations, _, _) = CreateService();
        var requests = new List<CalibrationRequestDto>
        {
            MakeRequest(scanNo: "SCAN-DUP", tonnage: 500m),
            MakeRequest(scanNo: "scan-dup", tonnage: 600m)
        };

        var result = await service.CreateBatchAsync(requests);

        Assert.True(result.Success);
        Assert.Equal(1, result.Data!.Accepted);
        Assert.Equal(1, result.Data.Duplicated);
        Assert.Single(calibrations.Records);
        Assert.Equal(500m, calibrations.Records[0].Tonnage);
        Assert.Contains("本批次内扫描单号重复", result.Data.Errors.Single());
    }

    [Fact]
    public async Task 库中已有扫描单号_按幂等规则跳过()
    {
        var (service, calibrations, _, _) = CreateService();
        calibrations.Records.Add(new CalibrationRecord(
            "A-01", "V-0001", 1000m, 500m, null, "u1001", "SCAN-OLD", false, T0));

        var result = await service.CreateBatchAsync(new[] { MakeRequest(scanNo: "SCAN-OLD") });

        Assert.True(result.Success);
        Assert.Equal(0, result.Data!.Accepted);
        Assert.Equal(1, result.Data.Duplicated);
        Assert.Single(calibrations.Records); // 没有新增
        Assert.Contains("已入库", result.Data.Errors.Single());
    }

    [Fact]
    public async Task 单条校验失败或入库异常_其余记录照常入库()
    {
        var (service, calibrations, stockpiles, unitOfWork) = CreateService();
        calibrations.FailPileNo = "FAIL-01";

        var requests = new List<CalibrationRequestDto>
        {
            MakeRequest(scanNo: "SCAN-BAD", volume: -1m),              // 校验失败
            MakeRequest(pileNo: "FAIL-01", scanNo: "SCAN-ERR"),        // 入库异常
            MakeRequest(scanNo: "SCAN-OK", tonnage: 888m)              // 正常
        };

        var result = await service.CreateBatchAsync(requests);

        Assert.True(result.Success);
        Assert.Equal(3, result.Data!.Submitted);
        Assert.Equal(1, result.Data.Accepted);
        Assert.Equal(0, result.Data.Duplicated);
        Assert.Equal(2, result.Data.Rejected);
        Assert.Equal(2, result.Data.Errors.Count);
        Assert.Equal(888m, Assert.Single(calibrations.Records).Tonnage);
        Assert.Equal(1, unitOfWork.CommitCount); // 只有成功入库的那条提交
        Assert.Equal(1, unitOfWork.RollbackCount); // 仅入库异常那条回滚
        Assert.NotNull(await stockpiles.GetByPileNoAsync("A-01"));
        Assert.Null(await stockpiles.GetByPileNoAsync("FAIL-01"));
    }

    [Fact]
    public async Task 超过五百条_整批拒绝不写入()
    {
        var (service, calibrations, _, _) = CreateService();
        var requests = Enumerable.Range(1, 501)
            .Select(i => MakeRequest(scanNo: $"SCAN-{i:D4}"))
            .ToList();

        var result = await service.CreateBatchAsync(requests);

        Assert.False(result.Success);
        Assert.Contains("最多 500 条", result.Message);
        Assert.Empty(calibrations.Records);
    }

    [Fact]
    public async Task 空列表_整批拒绝()
    {
        var (service, calibrations, _, _) = CreateService();

        var result = await service.CreateBatchAsync(Array.Empty<CalibrationRequestDto>());

        Assert.False(result.Success);
        Assert.Contains("不能为空", result.Message);
        Assert.Empty(calibrations.Records);
    }
}
