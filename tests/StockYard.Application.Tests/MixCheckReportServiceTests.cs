using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using StockYard.Application.Interfaces;
using StockYard.Application.Options;
using StockYard.Application.Services;
using StockYard.Domain.Entities;
using StockYard.Domain.Enums;
using StockYard.Domain.Rules;
using Xunit;

namespace StockYard.Application.Tests;

/// <summary>
/// S2.1 余料分布报告 / S2.2 豁免统计测试。
/// </summary>
public class MixCheckReportServiceTests
{
    private sealed class FakeRepo : IMixCheckRepository
    {
        public List<MixCheck> Records { get; } = new();
        public Task<long> AddAsync(MixCheck x, CancellationToken ct = default) { Records.Add(x); return Task.FromResult((long)Records.Count); }
        public Task<MixCheck?> GetByIdAsync(long id, CancellationToken ct = default) => Task.FromResult(Records.FirstOrDefault(x => x.Id == id));
        public Task<MixCheck?> GetLatestByBatchNoAsync(string b, CancellationToken ct = default) => Task.FromResult(Records.LastOrDefault(x => x.BatchNo == b));
        public Task<List<MixCheck>> GetByPeriodAsync(DateTime f, DateTime t, CancellationToken ct = default)
            => Task.FromResult(Records.Where(x => x.CreatedAt >= f && x.CreatedAt < t).OrderBy(x => x.CreatedAt).ToList());
    }

    private static MixCheck MakeRecord(decimal residue, MixAction action, string by, string reason, DateTime at)
        => new("B-01", 1000m + residue, 1000m, residue, action, by, reason, at);

    private static MixCheckReportService Create(FakeRepo repo, decimal threshold = 150m)
        => new(repo, Microsoft.Extensions.Options.Options.Create(new MixCheckOptions { ResidueThresholdKg = threshold }),
            NullLogger<MixCheckReportService>.Instance);

    [Fact]
    public void 分位数采用最近秩且不含插值()
    {
        var r = ResidueDistributionRule.Evaluate(new[] { 50m, 100m, 150m, 200m, 1000m }, 150m);
        Assert.Equal(5, r.SampleCount);
        Assert.Equal(150m, r.P50);
        Assert.Equal(1000m, r.P90);
        Assert.Equal(1000m, r.Max);
        Assert.Equal(2, r.OverThresholdCount); // 200 与 1000 均 > 150
        Assert.Equal(40m, r.OverThresholdRate);
    }

    [Fact]
    public void 波动幅度取相邻样本绝对差均值()
    {
        var r = ResidueDistributionRule.Evaluate(new[] { 100m, 130m, 120m }, 150m);
        Assert.Equal(20m, r.Volatility); // (30 + 10) / 2
    }

    [Fact]
    public void 建议阈值不低于P90和波动三倍()
    {
        var r = ResidueDistributionRule.Evaluate(new[] { 100m, 120m, 800m }, 150m);
        var suggested = ResidueDistributionRule.SuggestThreshold(r);
        Assert.True(suggested >= r.P90);
        Assert.True(suggested >= r.Volatility * 3m);
        Assert.Equal(0m, suggested % 10m);
    }

    [Fact]
    public void 空样本返回零值且不除零()
    {
        var r = ResidueDistributionRule.Evaluate(Array.Empty<decimal>(), 150m);
        Assert.Equal(0, r.SampleCount);
        Assert.Equal(0m, r.OverThresholdRate);
        Assert.Equal(0m, ResidueDistributionRule.SuggestThreshold(r));
    }

    [Fact]
    public async Task 报告按两周窗口统计余料与豁免()
    {
        var repo = new FakeRepo();
        var now = DateTime.UtcNow;
        repo.Records.Add(MakeRecord(50m, MixAction.Clear, "", "", now.AddDays(-10)));
        repo.Records.Add(MakeRecord(200m, MixAction.Switch, "", "", now.AddDays(-9)));
        repo.Records.Add(MakeRecord(300m, MixAction.Waive, "admin", "紧急保供", now.AddDays(-8)));
        repo.Records.Add(MakeRecord(80m, MixAction.Waive, "u1001", "设备异常", now.AddDays(-3)));
        repo.Records.Add(MakeRecord(90m, MixAction.Clear, "", "", now.AddDays(-30))); // 超窗口

        var result = await Create(repo).GetReportAsync();

        Assert.True(result.Success);
        Assert.Equal(4, result.Data!.Distribution.SampleCount);
        Assert.Equal(2, result.Data.Waives.TotalWaives);
        Assert.Equal(2, result.Data.Waives.ByOperator.Count);
        Assert.Contains(result.Data.Waives.RecentRecords, x => x.WaivedReason == "紧急保供");
        Assert.DoesNotContain(result.Data.Waives.RecentRecords, x => x.WaivedReason == "超窗口");
    }

    [Fact]
    public async Task 样本不足时给出明确提示()
    {
        var repo = new FakeRepo();
        var result = await Create(repo).GetReportAsync();
        Assert.Contains("样本不足", result.Data!.Distribution.Suggestion);
        Assert.Equal(0m, result.Data.Distribution.SuggestedThresholdKg);
    }
}
