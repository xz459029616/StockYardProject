using Microsoft.Extensions.Logging.Abstractions;
using StockYard.Application.Common;
using StockYard.Application.Interfaces;
using StockYard.Application.Services;
using StockYard.Domain.Entities;
using StockYard.Domain.Enums;
using Xunit;

namespace StockYard.Application.Tests;

/// <summary>
/// 自动双库对比服务测试：验证第一路（扫描台账）与第二路（计量秤）的对齐、分级与"不造假数据"。
/// </summary>
public class AutoCompareAppServiceTests
{
    private static readonly DateTime DATE = new(2026, 10, 21);

    // ---------- 测试替身 ----------

    private sealed class FakeUnitOfWork : IUnitOfWork
    {
        public Task BeginTransactionAsync(CancellationToken ct = default) => Task.CompletedTask;
        public Task<int> SaveChangesAsync(CancellationToken ct = default) => Task.FromResult(0);
        public Task<int> CommitAsync(CancellationToken ct = default) => Task.FromResult(0);
        public Task RollbackAsync(CancellationToken ct = default) => Task.CompletedTask;
    }

    private sealed class FakeStockpileRepository : IStockpileRepository
    {
        public List<Pile> Piles { get; } = new();

        public Task<Pile?> GetByPileNoAsync(string pileNo, CancellationToken ct = default)
            => Task.FromResult(Piles.FirstOrDefault(p => p.PileNo == pileNo));
        public Task<List<Pile>> ListAsync(CancellationToken ct = default) => Task.FromResult(Piles);
        public Task AddAsync(Pile pile, CancellationToken ct = default) { Piles.Add(pile); return Task.CompletedTask; }
        public Task UpdateAsync(Pile pile, CancellationToken ct = default) => Task.CompletedTask;
    }

    private sealed class FakeCompareRepository : ICompareRepository
    {
        public List<InventoryCompare> Records { get; } = new();
        private long _seq = 0;

        public Task AddAsync(InventoryCompare compare, CancellationToken ct = default)
        {
            typeof(InventoryCompare).GetProperty("Id")!.SetValue(compare, ++_seq);
            Records.Add(compare);
            return Task.CompletedTask;
        }
        public Task<InventoryCompare?> GetByIdAsync(long id, CancellationToken ct = default)
            => Task.FromResult(Records.FirstOrDefault(r => r.Id == id));
        public Task UpdateAsync(InventoryCompare compare, CancellationToken ct = default) => Task.CompletedTask;
        public Task<(List<InventoryCompare> Items, long Total)> PagedAsync(
            string? pileNo, CompareLevel? level, int page, int pageSize,
            bool onlyDeviation = false, CancellationToken ct = default)
        {
            var q = Records.AsQueryable();
            if (!string.IsNullOrWhiteSpace(pileNo)) q = q.Where(r => r.PileNo == pileNo);
            if (level.HasValue) q = q.Where(r => r.Level == level.Value);
            var list = q.ToList();
            return Task.FromResult((list, (long)list.Count));
        }
        public Task<List<InventoryCompare>> GetByStatPeriodAsync(
            DateTime fromUtc, DateTime toUtc, CancellationToken ct = default)
            => Task.FromResult(Records.Where(r => r.StatDate >= fromUtc && r.StatDate < toUtc).ToList());
        public Task<List<InventoryCompare>> GetRecentAsync(
            string pileNo, int take, CancellationToken ct = default)
            => Task.FromResult(Records.Where(r => r.PileNo == pileNo)
                .OrderByDescending(r => r.StatDate).Take(take).ToList());
    }

    private sealed class FakeMeterStockRepository : IMeterStockRepository
    {
        public List<MeterStock> Records { get; } = new();

        public Task<long> AddAsync(MeterStock reading, CancellationToken ct = default)
        {
            Records.Add(reading); return Task.FromResult(reading.Id);
        }
        public Task<int> AddRangeAsync(IReadOnlyList<MeterStock> readings, CancellationToken ct = default)
        {
            Records.AddRange(readings); return Task.FromResult(readings.Count);
        }
        public Task<bool> ExistsByFingerprintAsync(string p, string s, DateTime t, CancellationToken ct = default)
            => Task.FromResult(Records.Any(r => r.PileNo == p && r.ScaleNo == s && r.ReadingAt == t));
        public Task<List<MeterStock>> GetByPileAndDateAsync(string p, DateTime d, bool eff = false, CancellationToken ct = default)
            => Task.FromResult(Records.Where(r => r.PileNo == p && r.StatDate == d.Date
                && (!eff || r.QualityFlag != MeterQualityFlag.Abnormal)).ToList());
        public Task<MeterStock?> GetEffectiveAtAsync(string p, DateTime d, DateTime cutoff, CancellationToken ct = default)
            => Task.FromResult(Records.Where(r => r.PileNo == p && r.StatDate == d.Date
                    && r.ReadingAt <= cutoff && r.QualityFlag != MeterQualityFlag.Abnormal)
                .OrderByDescending(r => r.ReadingAt).FirstOrDefault());
        public Task<List<MeterStock>> GetByPeriodAsync(DateTime from, DateTime to, CancellationToken ct = default)
            => Task.FromResult(Records.Where(r => r.ReadingAt >= from && r.ReadingAt <= to)
                .OrderBy(r => r.ReadingAt).ToList());
        public Task<(List<MeterStock> Items, long Total)> PagedAsync(
            string? p, DateTime? f, DateTime? t, MeterQualityFlag? q, int page, int size, CancellationToken ct = default)
            => Task.FromResult((Records, (long)Records.Count));
    }

    private static (AutoCompareAppService Svc, FakeCompareRepository Cmp, FakeStockpileRepository Piles,
        FakeMeterStockRepository Meters) Create(out MeterStockAppService meterSvc)
    {
        var piles = new FakeStockpileRepository();
        var meters = new FakeMeterStockRepository();
        var cmp = new FakeCompareRepository();
        meterSvc = new MeterStockAppService(meters, NullLogger<MeterStockAppService>.Instance);
        var compareSvc = new CompareAppService(cmp, new FakeUnitOfWork(), NullLogger<CompareAppService>.Instance);
        var svc = new AutoCompareAppService(
            piles, meterSvc, compareSvc, cmp, NullLogger<AutoCompareAppService>.Instance);
        return (svc, cmp, piles, meters);
    }

    private static Pile MakePile(string no, decimal tonnage)
    {
        var p = new Pile(no, "铁矿粉");
        p.ApplyCalibration(1000m, tonnage, "V20261021-01", null, DATE);
        return p;
    }

    private static MeterStock MakeMeter(string pile, decimal balance, decimal reduce, DateTime at,
        MeterQualityFlag flag = MeterQualityFlag.Normal)
        => new(pile, "SCALE-01", DATE, at, balance, reduce, "B01", "Interface", flag, at);

    // ---------- 用例 ----------

    [Fact]
    public async Task 两路都就绪_自动对比落库并算出正确偏差率()
    {
        var (svc, cmp, piles, meters) = Create(out _);
        piles.Piles.Add(MakePile("A-01", 18760.250m));                    // 扫描库存
        meters.Records.Add(MakeMeter("A-01", 19000m, 179.9m, DATE.AddHours(8))); // 计量净库存 18820.1

        var result = await svc.RunAsync(DATE, DATE.AddDays(1).AddMilliseconds(-1));

        Assert.True(result.Success);
        Assert.Single(result.Data!.Compared);
        Assert.Single(cmp.Records);
        Assert.Equal(18820.1m, cmp.Records[0].MeterQty);
        Assert.Equal(18760.250m, cmp.Records[0].ScanQty);
        Assert.Equal(-0.32m, cmp.Records[0].DiffRate, 1); // (18760.25-18820.1)/18820.1*100 ≈ -0.32%
        Assert.Equal(CompareLevel.Normal, cmp.Records[0].Level);
    }

    [Fact]
    public async Task 严重偏差_分级为严重()
    {
        var (svc, cmp, piles, meters) = Create(out _);
        piles.Piles.Add(MakePile("A-03", 20000m));
        meters.Records.Add(MakeMeter("A-03", 20000m, 1500m, DATE.AddHours(8))); // 计量 18500

        var result = await svc.RunAsync(DATE);

        Assert.True(result.Success);
        Assert.Single(cmp.Records);
        Assert.Equal(CompareLevel.Severe, cmp.Records[0].Level); // 8.11% > 5%
    }

    [Fact]
    public async Task 无计量数据_跳过且不生成假记录()
    {
        var (svc, cmp, piles, _) = Create(out _);
        piles.Piles.Add(MakePile("A-01", 18760m));
        // 没有计量读数

        var result = await svc.RunAsync(DATE);

        Assert.True(result.Success);
        Assert.Empty(cmp.Records);
        Assert.Contains("A-01", result.Data!.SkippedNoMeterData);
    }

    [Fact]
    public async Task 只有异常批次_视为无有效数据跳过()
    {
        var (svc, cmp, piles, meters) = Create(out _);
        piles.Piles.Add(MakePile("A-04", 16000m));
        meters.Records.Add(MakeMeter("A-04", 17600m, 800m, DATE.AddHours(8), MeterQualityFlag.Abnormal));

        var result = await svc.RunAsync(DATE);

        Assert.Empty(cmp.Records);
        Assert.Contains("A-04", result.Data!.SkippedNoMeterData);
    }

    [Fact]
    public async Task 重复运行_当日已对比过的堆幂等跳过()
    {
        var (svc, cmp, piles, meters) = Create(out _);
        piles.Piles.Add(MakePile("A-01", 18760m));
        meters.Records.Add(MakeMeter("A-01", 19000m, 179.9m, DATE.AddHours(8)));

        await svc.RunAsync(DATE);
        var second = await svc.RunAsync(DATE);

        Assert.Single(cmp.Records);                       // 仍只有一条
        Assert.Contains("A-01", second.Data!.SkippedAlreadyCompared);
    }

    [Fact]
    public async Task 时点对齐_只取截止时点之前的计量读数()
    {
        var (svc, cmp, piles, meters) = Create(out _);
        piles.Piles.Add(MakePile("A-01", 19000m));
        meters.Records.Add(MakeMeter("A-01", 19500m, 0m, DATE.AddHours(8))); // 08:00 净 19500
        meters.Records.Add(MakeMeter("A-01", 19500m, 500m, DATE.AddHours(16))); // 16:00 净 19000

        // 截止 12:00，只取 08:00 的 19500；扫描 19000 → 偏差 -2.56% 警告
        var result = await svc.RunAsync(DATE, DATE.AddHours(12));

        Assert.Single(cmp.Records);
        Assert.Equal(19500m, cmp.Records[0].MeterQty);
        Assert.Equal(CompareLevel.Warning, cmp.Records[0].Level);
    }
}
