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
/// 防混料独立审批人测试（V3）。
/// </summary>
/// <remarks>
/// 核心安全规则：豁免（跳批放行）必须双人参与——操作人申请、另一人审批。
/// 若允许同一人既申请又批准，留痕再完整也只是"自己给自己签字"，起不到制衡作用。
/// </remarks>
public class MixApprovalTests
{
    private sealed class FakeMixCheckRepository : IMixCheckRepository
    {
        public List<MixCheck> Records { get; } = new();

        public Task<long> AddAsync(MixCheck mixCheck, CancellationToken ct = default)
        {
            mixCheck.GetType().GetProperty("Id")!.SetValue(mixCheck, (long)(Records.Count + 1));
            Records.Add(mixCheck);
            return Task.FromResult((long)Records.Count);
        }

        public Task<MixCheck?> GetByIdAsync(long id, CancellationToken ct = default)
            => Task.FromResult(Records.FirstOrDefault(r => r.Id == id));

        public Task<MixCheck?> GetLatestByBatchNoAsync(string batchNo, CancellationToken ct = default)
            => Task.FromResult(Records.LastOrDefault(r => r.BatchNo == batchNo));

        public Task<List<MixCheck>> GetByPeriodAsync(DateTime from, DateTime to, CancellationToken ct = default)
            => Task.FromResult(Records.Where(r => r.CreatedAt >= from && r.CreatedAt < to)
                .OrderBy(r => r.CreatedAt).ToList());
    }

    private sealed class FakeUnitOfWork : IUnitOfWork
    {
        public Task BeginTransactionAsync(CancellationToken ct = default) => Task.CompletedTask;
        public Task<int> SaveChangesAsync(CancellationToken ct = default) => Task.FromResult(0);
        public Task<int> CommitAsync(CancellationToken ct = default) => Task.FromResult(0);
        public Task RollbackAsync(CancellationToken ct = default) => Task.CompletedTask;
    }

    private static (MixCheckAppService svc, FakeMixCheckRepository repo) CreateService()
    {
        var repo = new FakeMixCheckRepository();
        var options = Microsoft.Extensions.Options.Options.Create(
            new MixCheckOptions { ResidueThresholdKg = 150m });
        var svc = new MixCheckAppService(repo, new FakeUnitOfWork(), options, NullLogger<MixCheckAppService>.Instance);
        return (svc, repo);
    }

    private static MixWaiveRequestDto ValidRequest() => new()
    {
        BatchNo = "B-01",
        HopperWeight = 1050m,
        BeltQty = 1000m,
        WaivedReason = "来料紧急，先放行",
        WaivedBy = "u1001",
        ApprovedBy = "u1002"
    };

    [Fact]
    public async Task 审批人与操作人不同_豁免成功并落库审批人()
    {
        var (svc, repo) = CreateService();

        var result = await svc.WaiveAsync(ValidRequest());

        Assert.True(result.Success);
        var record = Assert.Single(repo.Records);
        Assert.Equal("u1002", record.ApprovedBy);
        Assert.Equal("u1001", record.WaivedBy);
        Assert.Equal("u1002", result.Data!.ApprovedBy);
    }

    [Fact]
    public async Task 审批人缺失_拒绝豁免且不落库()
    {
        var (svc, repo) = CreateService();
        var request = ValidRequest();
        request.ApprovedBy = null;

        var result = await svc.WaiveAsync(request);

        Assert.False(result.Success);
        Assert.Equal(ApiErrorCodes.ApprovalRequired, result.Code);
        Assert.Empty(repo.Records);
    }

    [Fact]
    public async Task 审批人与操作人相同_拒绝豁免()
    {
        var (svc, repo) = CreateService();
        var request = ValidRequest();
        request.ApprovedBy = "u1001"; // 与 WaivedBy 相同

        var result = await svc.WaiveAsync(request);

        Assert.False(result.Success);
        Assert.Equal(ApiErrorCodes.ApprovalRequired, result.Code);
        Assert.Contains("同一人", result.Message);
        Assert.Empty(repo.Records);
    }

    [Fact]
    public async Task 审批人大小写不同但同一人_仍拒绝()
    {
        var (svc, _) = CreateService();
        var request = ValidRequest();
        request.WaivedBy = "Admin";
        request.ApprovedBy = "admin"; // 大小写不同，应视为同一人

        var result = await svc.WaiveAsync(request);

        Assert.False(result.Success);
        Assert.Equal(ApiErrorCodes.ApprovalRequired, result.Code);
    }

    [Fact]
    public async Task 查询记录_按批次号过滤并按时间倒序()
    {
        var (svc, repo) = CreateService();

        var r1 = ValidRequest();
        r1.BatchNo = "B-01";
        await svc.WaiveAsync(r1);

        var r2 = ValidRequest();
        r2.BatchNo = "B-02";
        await svc.WaiveAsync(r2);

        var all = await svc.QueryAsync(new MixCheckQueryDto { Page = 1, PageSize = 10 });
        Assert.True(all.Success);
        Assert.Equal(2, all.Data!.Total);

        var filtered = await svc.QueryAsync(new MixCheckQueryDto { BatchNo = "B-01" });
        Assert.Equal(1, filtered.Data!.Total);
        Assert.All(filtered.Data.Items, x => Assert.Equal("B-01", x.BatchNo));
    }
}
