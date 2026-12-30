using Microsoft.Extensions.Logging.Abstractions;
using StockYard.Application.Interfaces;
using StockYard.Application.Services;
using StockYard.Domain.Entities;
using StockYard.Domain.Enums;
using StockYard.Shared;
using Xunit;

namespace StockYard.Application.Tests;

/// <summary>
/// 计量秤实时库存服务测试（S1.31 / P5 第二路数据源）。
/// </summary>
public class MeterStockAppServiceTests
{
    private static readonly DateTime T0 = new(2026, 10, 21, 8, 0, 0, DateTimeKind.Utc);

    private sealed class FakeMeterStockRepository : IMeterStockRepository
    {
        public List<MeterStock> Records { get; } = new();

        public Task<long> AddAsync(MeterStock reading, CancellationToken ct = default)
        {
            reading.GetType().GetProperty("Id")!.SetValue(reading, (long)(Records.Count + 1));
            Records.Add(reading);
            return Task.FromResult(reading.Id);
        }

        public Task<int> AddRangeAsync(IReadOnlyList<MeterStock> readings, CancellationToken ct = default)
        {
            foreach (var r in readings)
            {
                r.GetType().GetProperty("Id")!.SetValue(r, (long)(Records.Count + 1));
                Records.Add(r);
            }
            return Task.FromResult(readings.Count);
        }

        public Task<bool> ExistsByFingerprintAsync(
            string pileNo, string scaleNo, DateTime readingAt, CancellationToken ct = default)
            => Task.FromResult(Records.Any(r =>
                r.PileNo == pileNo && r.ScaleNo == scaleNo && r.ReadingAt == readingAt));

        public Task<List<MeterStock>> GetByPileAndDateAsync(
            string pileNo, DateTime statDate, bool effectiveOnly = false, CancellationToken ct = default)
        {
            var list = Records.Where(r =>
                r.PileNo == pileNo && r.StatDate == statDate.Date
                && (!effectiveOnly || r.QualityFlag != MeterQualityFlag.Abnormal)).ToList();
            return Task.FromResult(list);
        }

        public Task<MeterStock?> GetEffectiveAtAsync(
            string pileNo, DateTime statDate, DateTime cutoffAt, CancellationToken ct = default)
        {
            var item = Records
                .Where(r => r.PileNo == pileNo && r.StatDate == statDate.Date
                            && r.ReadingAt <= cutoffAt && r.QualityFlag != MeterQualityFlag.Abnormal)
                .OrderByDescending(r => r.ReadingAt)
                .FirstOrDefault();
            return Task.FromResult(item);
        }

        public Task<List<MeterStock>> GetByPeriodAsync(
            DateTime from, DateTime to, CancellationToken ct = default)
        {
            var list = Records.Where(r => r.ReadingAt >= from && r.ReadingAt <= to)
                .OrderBy(r => r.ReadingAt).ToList();
            return Task.FromResult(list);
        }

        public Task<(List<MeterStock> Items, long Total)> PagedAsync(
            string? pileNo, DateTime? from, DateTime? to, MeterQualityFlag? qualityFlag,
            int page, int pageSize, CancellationToken ct = default)
        {
            var q = Records.AsQueryable();
            if (!string.IsNullOrWhiteSpace(pileNo)) q = q.Where(r => r.PileNo == pileNo);
            if (from.HasValue) q = q.Where(r => r.StatDate >= from.Value.Date);
            if (to.HasValue) q = q.Where(r => r.StatDate <= to.Value.Date);
            if (qualityFlag.HasValue) q = q.Where(r => r.QualityFlag == qualityFlag.Value);
            var list = q.OrderByDescending(r => r.ReadingAt).ToList();
            return Task.FromResult((list, (long)list.Count));
        }
    }

    private static MeterStockAppService CreateService(FakeMeterStockRepository repo)
        => new(repo, NullLogger<MeterStockAppService>.Instance);

    private static MeterStockRequestDto MakeRequest(
        string pile = "A-01", string scale = "SCALE-01", decimal balance = 19000m,
        decimal reduce = 179.9m, DateTime? readingAt = null, MeterQualityFlag flag = MeterQualityFlag.Normal)
        => new()
        {
            PileNo = pile,
            ScaleNo = scale,
            ReadingAt = readingAt ?? T0,
            StockBalance = balance,
            RealtimeReduce = reduce,
            Source = "Interface",
            QualityFlag = flag
        };

    [Fact]
    public async Task 正常上报_净库存按仓料余量减实时减少量计算()
    {
        var repo = new FakeMeterStockRepository();
        var svc = CreateService(repo);

        var result = await svc.IngestAsync(MakeRequest(balance: 19000m, reduce: 179.9m));

        Assert.True(result.Success);
        Assert.Equal(18820.1m, result.Data!.NetQty);
        Assert.Equal(new DateTime(2026, 10, 21), result.Data.StatDate);
        Assert.True(result.Data.IsEffectiveForCompare);
    }

    [Fact]
    public async Task 重复上报_幂等跳过不产生第二条()
    {
        var repo = new FakeMeterStockRepository();
        var svc = CreateService(repo);

        await svc.IngestAsync(MakeRequest());
        var again = await svc.IngestAsync(MakeRequest());

        Assert.Single(repo.Records);
        Assert.Contains("幂等", again.Message);
    }

    [Theory]
    [InlineData(0, 10)]   // 减少量大于仓料余量
    [InlineData(-1, 0)]   // 负仓料余量
    public async Task 非法数据_校验失败不入库(decimal balance, decimal reduce)
    {
        var repo = new FakeMeterStockRepository();
        var svc = CreateService(repo);

        var result = await svc.IngestAsync(MakeRequest(balance: balance, reduce: reduce));

        Assert.False(result.Success);
        Assert.Empty(repo.Records);
    }

    [Fact]
    public async Task 批量补传_部分非法部分重复_逐条处理不中断()
    {
        var repo = new FakeMeterStockRepository();
        var svc = CreateService(repo);

        await svc.IngestAsync(MakeRequest(pile: "A-01")); // 先入一条，用于制造重复
        var batch = new List<MeterStockRequestDto>
        {
            MakeRequest(pile: "A-01"),                                  // 重复
            MakeRequest(pile: "A-02", scale: "SCALE-02", balance: 15200m, reduce: 900m), // 正常
            MakeRequest(pile: "A-03", scale: "SCALE-03", balance: 0m, reduce: 10m)        // 非法
        };

        var result = await svc.IngestBatchAsync(batch);

        Assert.True(result.Success);
        Assert.Equal(3, result.Data!.Submitted);
        Assert.Equal(1, result.Data.Accepted);
        Assert.Equal(1, result.Data.Duplicated);
        Assert.Equal(1, result.Data.Rejected);
    }

    [Fact]
    public async Task 取有效净库存_剔除异常批次并按时点取最近一条()
    {
        var repo = new FakeMeterStockRepository();
        var svc = CreateService(repo);

        await svc.IngestAsync(MakeRequest(readingAt: T0, balance: 19000m, reduce: 100m));           // net 18900
        await svc.IngestAsync(MakeRequest(readingAt: T0.AddHours(8), balance: 19000m, reduce: 200m));// net 18800 正常较新
        await svc.IngestAsync(MakeRequest(
            readingAt: T0.AddHours(9), balance: 19000m, reduce: 300m,
            flag: MeterQualityFlag.Abnormal));                                                       // 异常，应剔除

        var effective = await svc.GetEffectiveNetQtyAsync("A-01", T0.Date, T0.AddDays(1));

        Assert.NotNull(effective);
        Assert.Equal(18800m, effective!.MeterQty);         // 取到 16:00 的正常读数，而非 17:00 的异常读数
        Assert.Equal(T0.AddHours(8), effective.ReadingAt);
    }

    [Fact]
    public async Task 取有效净库存_截止时点之前的才参与_时点对齐()
    {
        var repo = new FakeMeterStockRepository();
        var svc = CreateService(repo);

        await svc.IngestAsync(MakeRequest(readingAt: T0, balance: 19000m, reduce: 100m));            // 08:00
        await svc.IngestAsync(MakeRequest(readingAt: T0.AddHours(8), balance: 19000m, reduce: 500m)); // 16:00

        // 截止到 12:00，只能取到 08:00 的读数（R12 时点对齐）
        var effective = await svc.GetEffectiveNetQtyAsync("A-01", T0.Date, T0.AddHours(4));

        Assert.NotNull(effective);
        Assert.Equal(18900m, effective!.MeterQty);
        Assert.Equal(T0, effective.ReadingAt);
    }

    [Fact]
    public async Task 实时减少量为负_表示堆料增加_允许入库()
    {
        var repo = new FakeMeterStockRepository();
        var svc = CreateService(repo);

        var result = await svc.IngestAsync(MakeRequest(balance: 1000m, reduce: -50m));

        Assert.True(result.Success);
        Assert.Equal(1050m, result.Data!.NetQty);
    }

    [Fact]
    public async Task 同一时刻多秤并行_净库存聚合求和()
    {
        var repo = new FakeMeterStockRepository();
        var svc = CreateService(repo);

        await svc.IngestAsync(MakeRequest(scale: "BELT-01", balance: 1000m, reduce: 20m));
        await svc.IngestAsync(MakeRequest(scale: "BELT-02", balance: 1000m, reduce: -50m));

        var aggregate = await svc.GetEffectiveNetQtyAsync("A-01", T0.Date, T0.AddDays(1));

        Assert.NotNull(aggregate);
        Assert.Equal(2030m, aggregate!.MeterQty); // 980 + 1050
        Assert.Equal(2, aggregate.ScaleCount);
        Assert.False(aggregate.UsedDelta);
    }

    [Fact]
    public async Task 存在增量时_按delta_qty积分推算库存()
    {
        var repo = new FakeMeterStockRepository();
        var svc = CreateService(repo);

        await svc.IngestAsync(new MeterStockRequestDto
        {
            PileNo = "A-01", ScaleNo = "BELT-01", ReadingAt = T0,
            StockBalance = 1000m, RealtimeReduce = 0m, DeltaQty = 30m, Source = "Interface"
        });
        await svc.IngestAsync(new MeterStockRequestDto
        {
            PileNo = "A-01", ScaleNo = "BELT-01", ReadingAt = T0.AddMinutes(5),
            StockBalance = 1000m, RealtimeReduce = 0m, DeltaQty = -10m, Source = "Interface"
        });

        var aggregate = await svc.GetEffectiveNetQtyAsync("A-01", T0.Date, T0.AddDays(1));

        Assert.NotNull(aggregate);
        Assert.True(aggregate!.UsedDelta);
        Assert.Equal(990m, aggregate.MeterQty); // 首条净库存 1000 作基线，仅累加其后增量 -10
    }

    [Fact]
    public async Task 存量快照带delta时_取最新净库存不重复累加()
    {
        // 现场第三方口径：每 5 分钟上报"当前净库存"快照，同时带一个 delta 字段。
        // net_qty 随时间变化即为存量快照，必须取最新值；不能把 delta 再累加到存量上。
        // 复现 B-09 问题：14311 → 13257(d126) → 13847，旧逻辑算成 14437，正确应为 13847。
        var repo = new FakeMeterStockRepository();
        var svc = CreateService(repo);

        await svc.IngestAsync(new MeterStockRequestDto
        {
            PileNo = "B-09", ScaleNo = "L214", ReadingAt = T0,
            StockBalance = 14311m, RealtimeReduce = 0m, DeltaQty = 0m, Source = "Interface"
        });
        await svc.IngestAsync(new MeterStockRequestDto
        {
            PileNo = "B-09", ScaleNo = "L214", ReadingAt = T0.AddMinutes(5),
            StockBalance = 13847m, RealtimeReduce = 590m, DeltaQty = 126m, Source = "Interface"
        });
        await svc.IngestAsync(new MeterStockRequestDto
        {
            PileNo = "B-09", ScaleNo = "L214", ReadingAt = T0.AddMinutes(10),
            StockBalance = 13847m, RealtimeReduce = 0m, DeltaQty = 0m, Source = "Interface"
        });

        var aggregate = await svc.GetEffectiveNetQtyAsync("B-09", T0.Date, T0.AddDays(1));

        Assert.NotNull(aggregate);
        Assert.Equal(13847m, aggregate!.MeterQty); // 取最新净库存快照，而非 14311+126
        Assert.False(aggregate.UsedDelta);
    }
}
