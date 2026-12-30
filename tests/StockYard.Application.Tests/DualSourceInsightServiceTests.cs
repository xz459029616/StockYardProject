using Microsoft.Extensions.Logging.Abstractions;
using StockYard.Application.Interfaces;
using StockYard.Application.Services;
using StockYard.Domain.Entities;
using StockYard.Domain.Enums;
using StockYard.Shared;
using Xunit;

namespace StockYard.Application.Tests;

/// <summary>
/// 标定（存量）+ 皮带秤（增量）双源核对测试。
/// </summary>
public class DualSourceInsightServiceTests
{
    private static readonly DateTime Start = new(2026, 11, 24, 0, 0, 0);
    private static readonly DateTime End = new(2026, 11, 24, 12, 0, 0);

    private sealed class FakeMeterRepository : IMeterStockRepository
    {
        public List<MeterStock> Records { get; } = new();

        public Task<long> AddAsync(MeterStock reading, CancellationToken ct = default)
        {
            Records.Add(reading);
            return Task.FromResult(reading.Id);
        }

        public Task<int> AddRangeAsync(IReadOnlyList<MeterStock> readings, CancellationToken ct = default)
        {
            Records.AddRange(readings);
            return Task.FromResult(readings.Count);
        }

        public Task<bool> ExistsByFingerprintAsync(string p, string s, DateTime t, CancellationToken ct = default)
            => Task.FromResult(Records.Any(r => r.PileNo == p && r.ScaleNo == s && r.ReadingAt == t));

        public Task<List<MeterStock>> GetByPileAndDateAsync(
            string p, DateTime d, bool eff = false, CancellationToken ct = default)
            => Task.FromResult(Records.Where(r => r.PileNo == p && r.StatDate == d.Date
                && (!eff || r.QualityFlag != MeterQualityFlag.Abnormal)).ToList());

        public Task<MeterStock?> GetEffectiveAtAsync(
            string p, DateTime d, DateTime cutoff, CancellationToken ct = default)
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

    private sealed class FakeCalibrationRepository : ICalibrationRepository
    {
        public List<CalibrationRecord> Records { get; } = new();

        public Task<long> AddAsync(CalibrationRecord record, CancellationToken ct = default)
        {
            Records.Add(record);
            return Task.FromResult(record.Id);
        }

        public Task<CalibrationRecord?> GetByIdAsync(long id, CancellationToken ct = default)
            => Task.FromResult(Records.FirstOrDefault(x => x.Id == id));

        public Task<CalibrationRecord?> GetByVersionAsync(string pileNo, string versionNo, CancellationToken ct = default)
            => Task.FromResult(Records.FirstOrDefault(x => x.PileNo == pileNo && x.VersionNo == versionNo));

        public Task<bool> ExistsByScanNoAsync(string pileNo, string scanNo, CancellationToken ct = default)
            => Task.FromResult(Records.Any(x => x.PileNo == pileNo && x.ScanNo == scanNo));

        public Task<List<CalibrationRecord>> GetByPeriodAsync(
            DateTime fromUtc, DateTime toUtc, string? pileNo = null, CancellationToken ct = default)
            => Task.FromResult(Records.Where(x => x.CreatedAt >= fromUtc && x.CreatedAt < toUtc
                    && (pileNo is null || x.PileNo == pileNo))
                .OrderBy(x => x.CreatedAt).ToList());

        public Task<CalibrationRecord?> GetLatestBeforeAsync(
            string pileNo, DateTime before, CancellationToken ct = default)
            => Task.FromResult(Records.Where(x => x.PileNo == pileNo && x.CreatedAt < before)
                .OrderByDescending(x => x.CreatedAt).FirstOrDefault());

        public Task<int> GetMaxSequenceOfDayAsync(string pileNo, DateTime date, CancellationToken ct = default)
            => Task.FromResult(0);

        public Task<(List<CalibrationRecord> Items, long Total)> PagedAsync(
            string? pileNo, int page, int pageSize, CancellationToken ct = default)
            => Task.FromResult((Records, (long)Records.Count));
    }

    private sealed class FakeStockpileRepository : IStockpileRepository
    {
        public List<Pile> Records { get; } = new();

        public Task<Pile?> GetByPileNoAsync(string pileNo, CancellationToken ct = default)
            => Task.FromResult(Records.FirstOrDefault(x => x.PileNo == pileNo));

        public Task<List<Pile>> ListAsync(CancellationToken ct = default) => Task.FromResult(Records);

        public Task AddAsync(Pile pile, CancellationToken ct = default)
        {
            Records.Add(pile);
            return Task.CompletedTask;
        }

        public Task UpdateAsync(Pile pile, CancellationToken ct = default) => Task.CompletedTask;
    }

    private sealed class FakeTaskRepository : IScannerCalibTaskRepository
    {
        public List<ScannerCalibTask> Records { get; } = new();

        public Task<long> AddAsync(ScannerCalibTask task, CancellationToken ct = default)
        {
            Records.Add(task);
            return Task.FromResult(task.Id);
        }

        public Task<ScannerCalibTask?> GetByBatchNoAsync(string batchNo, CancellationToken ct = default)
            => Task.FromResult(Records.FirstOrDefault(x => x.BatchNo == batchNo));

        public Task<bool> ExistsTriggeredInHourAsync(DateTime a, DateTime b, CancellationToken ct = default)
            => Task.FromResult(false);

        public Task<List<ScannerCalibTask>> GetPendingFetchAsync(DateTime now, CancellationToken ct = default)
            => Task.FromResult(new List<ScannerCalibTask>());

        public Task<List<ScannerCalibTask>> GetRetryableAsync(
            DateTime now, int max, int backoff, CancellationToken ct = default)
            => Task.FromResult(new List<ScannerCalibTask>());

        public Task UpdateAsync(ScannerCalibTask task, CancellationToken ct = default) => Task.CompletedTask;

        public Task<List<ScannerCalibTask>> GetRecentFailuresAsync(
            DateTime sinceUtc, int take, CancellationToken ct = default)
            => Task.FromResult(Records.Where(x => x.UpdatedAt >= sinceUtc).Take(take).ToList());
    }

    private static (DualSourceInsightService Service, FakeMeterRepository Meters,
        FakeCalibrationRepository Calibs, FakeStockpileRepository Piles, FakeTaskRepository Tasks) Create()
    {
        var meters = new FakeMeterRepository();
        var calibs = new FakeCalibrationRepository();
        var piles = new FakeStockpileRepository();
        var tasks = new FakeTaskRepository();
        var service = new DualSourceInsightService(
            piles, calibs, meters, tasks, NullLogger<DualSourceInsightService>.Instance);
        return (service, meters, calibs, piles, tasks);
    }

    private static void AddCalib(
        FakeCalibrationRepository repo, DateTime localAt, decimal volume, decimal tonnage,
        string? scanNo = null, DateTime? resultAt = null)
    {
        // 库内落库时间统一本地北京时间，测试也直接存本地时刻，不再转 UTC。
        var record = new CalibrationRecord(
            "A-01", "V" + localAt.ToString("yyyyMMddHHmm"), volume, tonnage,
            null, "SYSTEM", scanNo, false, resultAt ?? localAt);
        repo.Records.Add(record);
    }

    /// <summary>
    /// 构造皮带秤读数。按现场约定 reading_at 为本地北京时间（24 小时制），直接入库不做转换。
    /// </summary>
    private static MeterStock Reading(DateTime at, decimal delta, MeterQualityFlag flag = MeterQualityFlag.Normal)
        => new("A-01", "SCALE-01", at.Date, at, 0m, 0m, null, "Interface", flag, at, delta);

    [Fact]
    public async Task 基线标定加皮带秤增量_能推算出与下一轮标定一致的库存()
    {
        var (svc, meters, calibs, piles, _) = Create();
        var pile = new Pile("A-01", "铁矿粉");
        pile.ApplyCalibration(560m, 1120m, "V202611241000", null, Start);
        piles.Records.Add(pile);

        AddCalib(calibs, new DateTime(2026, 11, 23, 9, 0, 0), 500m, 1000m);
        AddCalib(calibs, new DateTime(2026, 11, 24, 10, 0, 0), 560m, 1120m);
        meters.Records.Add(Reading(new DateTime(2026, 11, 24, 8, 0, 0), 80m));
        meters.Records.Add(Reading(new DateTime(2026, 11, 24, 9, 0, 0), 40m));

        var result = await svc.GetAsync(Start, End);
        var item = Assert.Single(result.Piles);

        Assert.Equal(2.0m, item.Baseline!.Density);
        Assert.Equal(120m, item.CumulativeDelta);
        Assert.Equal(1120m, item.PredictedQty);
        Assert.Equal(1120m, item.ActualQty);
        Assert.Equal(0m, item.DiffQty);
        Assert.Equal("已核对", item.Status);
    }

    [Fact]
    public async Task 异常剔除读数不参与积分_但会在健康度中暴露()
    {
        var (svc, meters, calibs, piles, _) = Create();
        piles.Records.Add(new Pile("A-01", "铁矿粉"));
        AddCalib(calibs, new DateTime(2026, 11, 23, 9, 0, 0), 500m, 1000m);
        AddCalib(calibs, new DateTime(2026, 11, 24, 10, 0, 0), 520m, 1040m);
        meters.Records.Add(Reading(new DateTime(2026, 11, 24, 8, 0, 0), 40m));
        meters.Records.Add(Reading(new DateTime(2026, 11, 24, 9, 0, 0), 999m, MeterQualityFlag.Abnormal));

        var result = await svc.GetAsync(Start, End);
        var item = Assert.Single(result.Piles);

        Assert.Equal(40m, item.CumulativeDelta);
        Assert.Equal(1, item.AbnormalReadingCount);
        Assert.Equal("含异常剔除", item.Status);
        Assert.Equal(0m, item.DiffQty);
        Assert.Contains("被异常剔除", result.Health.Message);
    }

    [Fact]
    public async Task 定时标定的采样时刻从批次号解析_结果晚10分钟也不改变分段边界()
    {
        var (svc, meters, calibs, piles, _) = Create();
        piles.Records.Add(new Pile("A-01", "铁矿粉"));

        // 09:00 扫描、09:10 入库；10:00 扫描、10:10 入库
        AddCalib(calibs, new DateTime(2026, 11, 24, 9, 0, 0), 500m, 1000m,
            "SCAN20261124090000:B1", new DateTime(2026, 11, 24, 9, 10, 0));
        AddCalib(calibs, new DateTime(2026, 11, 24, 10, 0, 0), 520m, 1040m,
            "SCAN20261124100000:B2", new DateTime(2026, 11, 24, 10, 10, 0));

        // 09:05 属于 (09:00, 10:00] 这一段；10:05 属于下一段。
        meters.Records.Add(Reading(new DateTime(2026, 11, 24, 9, 5, 0), 40m));
        meters.Records.Add(Reading(new DateTime(2026, 11, 24, 10, 5, 0), 50m));

        var result = await svc.GetAsync(Start, End);
        var item = Assert.Single(result.Piles);
        var check = Assert.Single(item.Checks);

        Assert.True(item.LatestCalibration!.ScanAtTrusted);
        Assert.Equal(new DateTime(2026, 11, 24, 9, 0, 0), check.BaselineAt);
        Assert.Equal(new DateTime(2026, 11, 24, 10, 0, 0), check.CalibrationAt);
        Assert.Equal(40m, check.DeltaQty);
        Assert.Equal(1040m, check.PredictedQty);
        Assert.Equal(0m, check.DiffQty);
        Assert.Equal(12, check.ExpectedReadingCount);
        Assert.True(check.ReadingGap);
        Assert.Equal(5, result.Health.BeltIntervalMinutes);
        Assert.Equal(60, result.Health.CalibrationIntervalMinutes);
        Assert.Equal(10, result.Health.CalibrationResultDelayMinutes);
    }

    [Fact]
    public async Task 每轮标定都单独核对_增量按两轮之间分段累计()
    {
        var (svc, meters, calibs, piles, _) = Create();
        piles.Records.Add(new Pile("A-01", "铁矿粉"));

        AddCalib(calibs, new DateTime(2026, 11, 23, 9, 0, 0), 500m, 1000m);
        AddCalib(calibs, new DateTime(2026, 11, 24, 9, 0, 0), 520m, 1040m);
        AddCalib(calibs, new DateTime(2026, 11, 24, 11, 0, 0), 540m, 1090m);

        meters.Records.Add(Reading(new DateTime(2026, 11, 24, 8, 0, 0), 40m));
        meters.Records.Add(Reading(new DateTime(2026, 11, 24, 10, 0, 0), 50m));

        var result = await svc.GetAsync(Start, End);
        var item = Assert.Single(result.Piles);

        Assert.Equal(2, item.Checks.Count);

        var first = item.Checks[0];
        Assert.Equal(1000m, first.BaselineTonnage);
        Assert.Equal(1040m, first.ActualQty);
        Assert.Equal(40m, first.DeltaQty);
        Assert.Equal(1040m, first.PredictedQty);
        Assert.Equal(0m, first.DiffQty);
        Assert.Equal(2.0m, first.Density);

        var second = item.Checks[1];
        Assert.Equal(1040m, second.BaselineTonnage);
        Assert.Equal(1090m, second.ActualQty);
        Assert.Equal(50m, second.DeltaQty);
        Assert.Equal(1090m, second.PredictedQty);
        Assert.Equal(0m, second.DiffQty);
    }

    [Fact]
    public async Task 无delta字段时按净库存差分推算增量()
    {
        var (svc, meters, calibs, piles, _) = Create();
        piles.Records.Add(new Pile("A-01", "铁矿粉"));
        AddCalib(calibs, new DateTime(2026, 11, 23, 9, 0, 0), 500m, 1000m);
        AddCalib(calibs, new DateTime(2026, 11, 24, 10, 0, 0), 530m, 1060m);
        meters.Records.Add(new MeterStock("A-01", "SCALE-01", Start.Date,
            new DateTime(2026, 11, 24, 8, 0, 0), 100m, 0m, null, "Interface",
            MeterQualityFlag.Normal, Start));
        meters.Records.Add(new MeterStock("A-01", "SCALE-01", Start.Date,
            new DateTime(2026, 11, 24, 9, 0, 0), 130m, 0m, null, "Interface",
            MeterQualityFlag.Normal, Start));

        var result = await svc.GetAsync(Start, End);
        var item = Assert.Single(result.Piles);

        Assert.Equal(30m, item.CumulativeDelta);
        Assert.Equal(1030m, item.PredictedQty);
        Assert.Equal(30m, item.DiffQty);
    }

    [Fact]
    public async Task 皮带秤堆号不在台账时标记为未匹配且不参与核对()
    {
        var (svc, meters, _, _, _) = Create();
        meters.Records.Add(new MeterStock("P001", "S001", Start.Date,
            new DateTime(2026, 11, 24, 8, 0, 0), 1500.5m, 120.3m, null, "智能料场系统",
            MeterQualityFlag.Abnormal, Start, 0m));

        var result = await svc.GetAsync(Start, End);
        var item = Assert.Single(result.Piles);

        Assert.False(item.IsKnownPile);
        Assert.Equal("未匹配台账", item.Status);
        Assert.Contains("P001", result.Health.UnmatchedPileNos);
        Assert.Null(item.PredictedQty);
    }
}
