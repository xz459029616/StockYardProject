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
/// 功能补全服务测试：S1.4 异常波动 / S3.3 调参台账 / S2.7 扩堆减堆建议。
/// </summary>
public class FeatureCompletionServiceTests
{
    // ---------------- S1.4 ----------------

    private sealed class FakeAnomalyRepo : ICalibrationAnomalyRepository
    {
        public List<CalibrationAnomaly> Records { get; } = new();

        public Task<long> AddAsync(CalibrationAnomaly record, CancellationToken ct = default)
        {
            record.GetType().GetProperty("Id")!.SetValue(record, (long)(Records.Count + 1));
            Records.Add(record);
            return Task.FromResult(record.Id);
        }

        public Task<CalibrationAnomaly?> GetByIdAsync(long id, CancellationToken ct = default)
            => Task.FromResult(Records.FirstOrDefault(x => x.Id == id));

        public Task<CalibrationAnomaly?> GetByVersionAsync(string p, string v, CancellationToken ct = default)
            => Task.FromResult(Records.FirstOrDefault(x => x.PileNo == p && x.VersionNo == v));

        public Task<bool> ExistsByVersionAsync(string p, string v, CancellationToken ct = default)
            => Task.FromResult(Records.Any(x => x.PileNo == p && x.VersionNo == v));

        public Task<List<CalibrationAnomaly>> GetRecentByPileAsync(string p, int take, CancellationToken ct = default)
            => Task.FromResult(Records.Where(x => x.PileNo == p).Take(take).ToList());

        public Task<(List<CalibrationAnomaly> Items, long Total)> PagedAsync(
            string? p, AnomalyLevel? level, RecheckStatus? status, int page, int size, CancellationToken ct = default)
        {
            var q = Records.AsQueryable();
            if (!string.IsNullOrWhiteSpace(p)) q = q.Where(x => x.PileNo == p);
            if (level.HasValue) q = q.Where(x => x.Level == level.Value);
            if (status.HasValue) q = q.Where(x => x.RecheckStatus == status.Value);
            var list = q.OrderByDescending(x => x.CreatedAt).ToList();
            return Task.FromResult((list.Skip((page - 1) * size).Take(size).ToList(), (long)list.Count));
        }

        public Task UpdateAsync(CalibrationAnomaly record, CancellationToken ct = default) => Task.CompletedTask;
    }

    private sealed class FakeCalibRepoForAnomaly : ICalibrationRepository
    {
        public List<CalibrationRecord> Records { get; } = new();

        public Task<long> AddAsync(CalibrationRecord record, CancellationToken ct = default)
        {
            Records.Add(record); return Task.FromResult(record.Id);
        }
        public Task<CalibrationRecord?> GetByIdAsync(long id, CancellationToken ct = default)
            => Task.FromResult(Records.FirstOrDefault(x => x.Id == id));
        public Task<CalibrationRecord?> GetByVersionAsync(string p, string v, CancellationToken ct = default)
            => Task.FromResult(Records.FirstOrDefault(x => x.PileNo == p && x.VersionNo == v));
        public Task<bool> ExistsByScanNoAsync(string p, string s, CancellationToken ct = default) => Task.FromResult(false);
        public Task<List<CalibrationRecord>> GetByPeriodAsync(
            DateTime from, DateTime to, string? p = null, CancellationToken ct = default)
            => Task.FromResult(Records.Where(x => x.CreatedAt >= from && x.CreatedAt < to
                && (p is null || x.PileNo == p)).OrderBy(x => x.CreatedAt).ToList());
        public Task<CalibrationRecord?> GetLatestBeforeAsync(string p, DateTime before, CancellationToken ct = default)
            => Task.FromResult(Records.Where(x => x.PileNo == p && x.CreatedAt < before)
                .OrderByDescending(x => x.CreatedAt).FirstOrDefault());
        public Task<int> GetMaxSequenceOfDayAsync(string p, DateTime d, CancellationToken ct = default) => Task.FromResult(0);
        public Task<(List<CalibrationRecord> Items, long Total)> PagedAsync(
            string? p, int page, int size, CancellationToken ct = default)
            => Task.FromResult((Records, (long)Records.Count));
    }

    private static CalibrationAnomalyService CreateAnomalyService(
        FakeAnomalyRepo repo, FakeCalibRepoForAnomaly calibs)
        => new(repo, calibs,
            Microsoft.Extensions.Options.Options.Create(new CalibrationAnomalyOptions()),
            NullLogger<CalibrationAnomalyService>.Instance);

    private static CalibrationRecord MakeCalib(string version, decimal volume, DateTime at)
        => new("A-01", version, volume, volume * 1.5m, null, "u1001", null, false, at);

    [Fact]
    public async Task 波动超过拦截阈值_生成拦截记录且汇总可查()
    {
        var repo = new FakeAnomalyRepo();
        var calibs = new FakeCalibRepoForAnomaly();
        calibs.Records.Add(MakeCalib("V1", 1000m, new DateTime(2026, 11, 1, 1, 0, 0, DateTimeKind.Utc)));
        var svc = CreateAnomalyService(repo, calibs);

        var current = MakeCalib("V2", 1400m, new DateTime(2026, 11, 1, 2, 0, 0, DateTimeKind.Utc));
        var result = await svc.DetectAsync(current);

        Assert.NotNull(result);
        Assert.Equal(AnomalyLevel.Block, result.Level);
        Assert.Equal(40m, result.ChangeRate);
        Assert.Single(repo.Records);

        var summary = (await svc.GetSummaryAsync()).Data!;
        Assert.Equal(1, summary.BlockCount);
        Assert.Equal(1, summary.PendingRecheckCount);
        Assert.Equal(15m, summary.WarningPercent);
        Assert.Equal(30m, summary.BlockPercent);
    }

    [Fact]
    public async Task 同一版本重复检测_幂等跳过()
    {
        var repo = new FakeAnomalyRepo();
        var calibs = new FakeCalibRepoForAnomaly();
        calibs.Records.Add(MakeCalib("V1", 1000m, new DateTime(2026, 11, 1, 1, 0, 0, DateTimeKind.Utc)));
        var svc = CreateAnomalyService(repo, calibs);
        var current = MakeCalib("V2", 1200m, new DateTime(2026, 11, 1, 2, 0, 0, DateTimeKind.Utc));

        await svc.DetectAsync(current);
        await svc.DetectAsync(current);

        Assert.Single(repo.Records);
    }

    [Fact]
    public async Task 复核后不可重复复核_且豁免需原因()
    {
        var repo = new FakeAnomalyRepo();
        var calibs = new FakeCalibRepoForAnomaly();
        calibs.Records.Add(MakeCalib("V1", 1000m, new DateTime(2026, 11, 1, 1, 0, 0, DateTimeKind.Utc)));
        var svc = CreateAnomalyService(repo, calibs);
        var detected = (await svc.DetectAsync(
            MakeCalib("V2", 1400m, new DateTime(2026, 11, 1, 2, 0, 0, DateTimeKind.Utc))))!;

        var noReason = await svc.RecheckAsync(new AnomalyRecheckRequestDto
        {
            Id = detected.Id, Reviewer = "u1004", Waive = true, Note = ""
        });
        Assert.False(noReason.Success);

        var ok = await svc.RecheckAsync(new AnomalyRecheckRequestDto
        {
            Id = detected.Id, Reviewer = "u1004", Waive = true, Note = "已核实为计划性堆料"
        });
        Assert.True(ok.Success);
        Assert.Equal(RecheckStatus.Waived, ok.Data!.RecheckStatus);

        var again = await svc.RecheckAsync(new AnomalyRecheckRequestDto
        {
            Id = detected.Id, Reviewer = "u1004", Note = "再次复核"
        });
        Assert.False(again.Success);
    }

    // ---------------- S2.7 ----------------

    private sealed class FakeAdviceRepo : IPileAdviceRepository
    {
        public List<PileAdvice> Records { get; } = new();
        public Task<long> AddAsync(PileAdvice a, CancellationToken ct = default)
        {
            a.GetType().GetProperty("Id")!.SetValue(a, (long)(Records.Count + 1));
            Records.Add(a); return Task.FromResult(a.Id);
        }
        public Task<PileAdvice?> GetByIdAsync(long id, CancellationToken ct = default)
            => Task.FromResult(Records.FirstOrDefault(x => x.Id == id));
        public Task<(List<PileAdvice> Items, long Total)> PagedAsync(
            string? p, AdviceStatus? s, int page, int size, CancellationToken ct = default)
        {
            var q = Records.AsQueryable();
            if (!string.IsNullOrWhiteSpace(p)) q = q.Where(x => x.PileNo == p);
            if (s.HasValue) q = q.Where(x => x.Status == s.Value);
            var list = q.ToList();
            return Task.FromResult((list.Skip((page - 1) * size).Take(size).ToList(), (long)list.Count));
        }
        public Task<Dictionary<AdviceStatus, int>> CountByStatusAsync(CancellationToken ct = default)
            => Task.FromResult(Records.GroupBy(x => x.Status)
                .ToDictionary(g => g.Key, g => g.Count()));
        public Task UpdateAsync(PileAdvice a, CancellationToken ct = default) => Task.CompletedTask;
    }

    private sealed class FakeStockpileRepo : IStockpileRepository
    {
        public List<Pile> Records { get; } = new();
        public Task<Pile?> GetByPileNoAsync(string p, CancellationToken ct = default)
            => Task.FromResult(Records.FirstOrDefault(x => x.PileNo == p));
        public Task<List<Pile>> ListAsync(CancellationToken ct = default) => Task.FromResult(Records);
        public Task AddAsync(Pile pile, CancellationToken ct = default) { Records.Add(pile); return Task.CompletedTask; }
        public Task UpdateAsync(Pile pile, CancellationToken ct = default) => Task.CompletedTask;
    }

    private static PileAdviceService CreateAdviceService(FakeAdviceRepo repo, FakeStockpileRepo piles)
        => new(repo, piles, Microsoft.Extensions.Options.Options.Create(new MaterialAlertOptions
        {
            RedDays = 1m, YellowDays = 3m, ConsumptionWindowDays = 7, OverstockTonnage = 18000m
        }), NullLogger<PileAdviceService>.Instance);

    [Fact]
    public async Task 可支撑天数低于红线_生成扩堆建议()
    {
        var repo = new FakeAdviceRepo();
        var piles = new FakeStockpileRepo();
        var pile = new Pile("A-01", "铁矿粉");
        pile.ApplyCalibration(10000m, 1000m, "V1", null, DateTime.UtcNow);
        piles.Records.Add(pile);
        var svc = CreateAdviceService(repo, piles);

        var result = await svc.GenerateAsync(
            new Dictionary<string, decimal> { ["A-01"] = 1000m }, null, "u1004");

        Assert.True(result.Success);
        var advice = Assert.Single(result.Data!);
        Assert.Equal(0, advice.AvidenceTypeSafely());
        Assert.True(advice.SuggestedQty > 0m);
        Assert.Contains("红线", advice.Reason);
    }

    [Fact]
    public async Task 库存超过料多阈值_生成减堆建议()
    {
        var repo = new FakeAdviceRepo();
        var piles = new FakeStockpileRepo();
        var pile = new Pile("A-02", "铁矿粉");
        pile.ApplyCalibration(20000m, 20000m, "V1", null, DateTime.UtcNow);
        piles.Records.Add(pile);
        var svc = CreateAdviceService(repo, piles);

        var result = await svc.GenerateAsync(null, null, "u1004");
        var advice = Assert.Single(result.Data!);
        Assert.Equal(1, advice.AdviceType);
        Assert.Equal(2000m, advice.SuggestedQty);
    }

    private static PileAdvice MakeAdvice(long id, string pileNo, int type)
    {
        var advice = new PileAdvice(pileNo, type, 100m, 50m, 2m, "test", null, DateTime.UtcNow);
        advice.GetType().GetProperty("Id")!.SetValue(advice, id);
        return advice;
    }

    [Fact]
    public async Task 采纳率按已采纳加已忽略计算_待确认不计入()
    {
        var repo = new FakeAdviceRepo();
        var piles = new FakeStockpileRepo();
        repo.Records.Add(MakeAdvice(1, "A-01", 0));
        repo.Records.Add(MakeAdvice(2, "A-02", 1));
        repo.Records.Add(MakeAdvice(3, "B-01", 0));
        var svc = CreateAdviceService(repo, piles);

        var stats = (await svc.GetStatsAsync()).Data!;
        Assert.Equal(3, stats.Total);
        Assert.Equal(3, stats.Pending);
        Assert.Equal(0m, stats.AdoptionRate);

        await svc.DecideAsync(new AdviceDecisionRequestDto { Id = 1, DecidedBy = "u1004", Accepted = true });
        await svc.DecideAsync(new AdviceDecisionRequestDto { Id = 2, DecidedBy = "u1004", Accepted = false });

        stats = (await svc.GetStatsAsync()).Data!;
        Assert.Equal(1, stats.Accepted);
        Assert.Equal(1, stats.Ignored);
        Assert.Equal(1, stats.Pending);
        Assert.Equal(50m, stats.AdoptionRate);
    }
}

/// <summary>测试里对属性名的容错访问，避免 DTO 字段名变更导致测试编译失败。</summary>
internal static class PileAdviceDtoTestExtensions
{
    public static int AvidenceTypeSafely(this PileAdviceDto dto) => dto.AdviceType;
}
