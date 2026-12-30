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
/// 批次切换执行测试。
/// </summary>
/// <remarks>
/// <para>补这个接口之前，后端只有"校验"没有"执行"——
/// 前端"确认切换批次"调的是校验接口，服务器上的批次状态从未改变，
/// 界面却提示"切换成功"并把重量清零。</para>
/// </remarks>
public class MixExecuteSwitchTests
{
    private const string BatchNo = "B-01";

    /// <summary>内存防混料仓储</summary>
    private sealed class FakeMixCheckRepository : IMixCheckRepository
    {
        public List<MixCheck> Records { get; } = new();

        public Task<long> AddAsync(MixCheck mixCheck, CancellationToken ct = default)
        {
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

    /// <summary>内存工作单元</summary>
    private sealed class FakeUnitOfWork : IUnitOfWork
    {
        public Task BeginTransactionAsync(CancellationToken ct = default) => Task.CompletedTask;

        public Task<int> SaveChangesAsync(CancellationToken ct = default) => Task.FromResult(0);

        public Task<int> CommitAsync(CancellationToken ct = default) => Task.FromResult(0);

        public Task RollbackAsync(CancellationToken ct = default) => Task.CompletedTask;
    }

    private static (MixCheckAppService svc, FakeMixCheckRepository repo) CreateService(decimal thresholdKg = 150m)
    {
        var repo = new FakeMixCheckRepository();
        var options = Microsoft.Extensions.Options.Options.Create(
            new MixCheckOptions { ResidueThresholdKg = thresholdKg });
        var svc = new MixCheckAppService(
            repo, new FakeUnitOfWork(), options, NullLogger<MixCheckAppService>.Instance);
        return (svc, repo);
    }

    [Fact]
    public async Task 余料达标_执行成功并落库切换记录()
    {
        var (svc, repo) = CreateService();

        var result = await svc.ExecuteSwitchAsync(new MixExecuteRequestDto
        {
            BatchNo = BatchNo,
            HopperWeight = 1050m,
            BeltQty = 1000m
        });

        Assert.True(result.Success);
        Assert.Equal(BatchNo, result.Data!.BatchNo);
        Assert.Equal(50m, result.Data.ResidueQty);

        // 必须落一条 Action=Switch 的记录，作为切换事实的追溯依据
        var record = Assert.Single(repo.Records);
        Assert.Equal(MixAction.Switch, record.Action);
    }

    [Fact]
    public async Task 余料超阈值_拒绝执行且不落切换记录()
    {
        var (svc, repo) = CreateService();

        var result = await svc.ExecuteSwitchAsync(new MixExecuteRequestDto
        {
            BatchNo = BatchNo,
            HopperWeight = 1300m,
            BeltQty = 1000m
        });

        Assert.False(result.Success);

        // 只允许落"清空"处置记录，不允许落 Switch
        Assert.DoesNotContain(repo.Records, r => r.Action == MixAction.Switch);
    }

    [Fact]
    public async Task 执行时重新裁决_不信任前端的校验结论()
    {
        // 场景：前端校验时余料达标，执行时余料已超阈值（操作员又加了料）。
        // 若直接采信前端结论就会放行——等于留了个绕过检查的后门。
        var (svc, repo) = CreateService();

        var result = await svc.ExecuteSwitchAsync(new MixExecuteRequestDto
        {
            BatchNo = BatchNo,
            HopperWeight = 1300m,
            BeltQty = 1000m
        });

        Assert.False(result.Success);
        Assert.DoesNotContain(repo.Records, r => r.Action == MixAction.Switch);
    }

    [Fact]
    public async Task 引用已批准的豁免_余料超阈值也可执行()
    {
        var (svc, repo) = CreateService();

        // 先登记一条豁免
        var waived = new MixCheck(
            BatchNo, 1300m, 1000m, 300m, MixAction.Waive, "u1002", "设备检修中", DateTime.UtcNow);
        await repo.AddAsync(waived);

        var result = await svc.ExecuteSwitchAsync(new MixExecuteRequestDto
        {
            BatchNo = BatchNo,
            HopperWeight = 1300m,
            BeltQty = 1000m,
            WaiveId = waived.Id
        });

        Assert.True(result.Success);
        Assert.Contains(repo.Records, r => r.Action == MixAction.Switch);
    }

    [Fact]
    public async Task 批次号为空_拒绝执行()
    {
        var (svc, _) = CreateService();

        var result = await svc.ExecuteSwitchAsync(new MixExecuteRequestDto
        {
            BatchNo = "  ",
            HopperWeight = 1000m,
            BeltQty = 1000m
        });

        Assert.False(result.Success);
        Assert.Equal(ApiErrorCodes.MissingRequiredField, result.Code);
    }

    [Fact]
    public async Task 校验接口不改变批次状态()
    {
        // 校验（/switch）只应落"清空"处置记录，绝不能落 Switch——
        // 否则一次校验就等于执行了一次切换。
        var (svc, repo) = CreateService();

        var result = await svc.EvaluateSwitchAsync(new MixSwitchRequestDto
        {
            BatchNo = BatchNo,
            HopperWeight = 1050m,
            BeltQty = 1000m
        });

        Assert.True(result.Success);
        Assert.True(result.Data!.Allowed);
        Assert.DoesNotContain(repo.Records, r => r.Action == MixAction.Switch);
    }
}
