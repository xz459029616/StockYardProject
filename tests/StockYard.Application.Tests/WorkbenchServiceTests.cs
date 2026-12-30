using Microsoft.Extensions.Logging.Abstractions;
using StockYard.Application.Interfaces;
using StockYard.Application.Services;
using StockYard.Domain.Entities;
using StockYard.Domain.Enums;
using Xunit;

namespace StockYard.Application.Tests;

/// <summary>
/// S3.5 岗位工作台测试：四岗位各看各的模块、底层同源、操作人身份贯通。
/// </summary>
public class WorkbenchServiceTests
{
    private sealed class EmptyStockpileRepo : IStockpileRepository
    {
        public List<Pile> Data { get; } = new();
        public Task<Pile?> GetByPileNoAsync(string p, CancellationToken ct = default) => Task.FromResult(Data.FirstOrDefault(x => x.PileNo == p));
        public Task<List<Pile>> ListAsync(CancellationToken ct = default) => Task.FromResult(Data);
        public Task AddAsync(Pile p, CancellationToken ct = default) { Data.Add(p); return Task.CompletedTask; }
        public Task UpdateAsync(Pile p, CancellationToken ct = default) => Task.CompletedTask;
    }

    private sealed class EmptyCalibRepo : ICalibrationRepository
    {
        public Task<long> AddAsync(CalibrationRecord r, CancellationToken ct = default) => Task.FromResult(0L);
        public Task<CalibrationRecord?> GetByIdAsync(long id, CancellationToken ct = default) => Task.FromResult<CalibrationRecord?>(null);
        public Task<CalibrationRecord?> GetByVersionAsync(string p, string v, CancellationToken ct = default) => Task.FromResult<CalibrationRecord?>(null);
        public Task<bool> ExistsByScanNoAsync(string p, string s, CancellationToken ct = default) => Task.FromResult(false);
        public Task<List<CalibrationRecord>> GetByPeriodAsync(DateTime f, DateTime t, string? p = null, CancellationToken ct = default) => Task.FromResult(new List<CalibrationRecord>());
        public Task<CalibrationRecord?> GetLatestBeforeAsync(string p, DateTime b, CancellationToken ct = default) => Task.FromResult<CalibrationRecord?>(null);
        public Task<int> GetMaxSequenceOfDayAsync(string p, DateTime d, CancellationToken ct = default) => Task.FromResult(0);
        public Task<(List<CalibrationRecord> Items, long Total)> PagedAsync(string? p, int page, int size, CancellationToken ct = default) => Task.FromResult((new List<CalibrationRecord>(), 0L));
    }

    private sealed class EmptyOrderRepo : IWorkOrderRepository
    {
        public Task AddAsync(WorkOrder o, CancellationToken ct = default) => Task.CompletedTask;
        public Task<WorkOrder?> GetByIdAsync(long id, CancellationToken ct = default) => Task.FromResult<WorkOrder?>(null);
        public Task<List<WorkOrder>> GetByIssuedPeriodAsync(DateTime f, DateTime t, CancellationToken ct = default) => Task.FromResult(new List<WorkOrder>());
        public Task<List<WorkOrder>> GetOpenByPileAsync(string p, DateTime b, CancellationToken ct = default) => Task.FromResult(new List<WorkOrder>());
        public Task<WorkOrder?> GetByOrderNoAsync(string no, CancellationToken ct = default) => Task.FromResult<WorkOrder?>(null);
        public Task UpdateAsync(WorkOrder o, CancellationToken ct = default) => Task.CompletedTask;
        public Task<(List<WorkOrder> Items, long Total)> PagedAsync(string? m, WorkOrderStatus? s, int page, int size, CancellationToken ct = default) => Task.FromResult((new List<WorkOrder>(), 0L));
    }

    private sealed class EmptyCompareRepo : ICompareRepository
    {
        public Task AddAsync(InventoryCompare c, CancellationToken ct = default) => Task.CompletedTask;
        public Task<InventoryCompare?> GetByIdAsync(long id, CancellationToken ct = default) => Task.FromResult<InventoryCompare?>(null);
        public Task UpdateAsync(InventoryCompare c, CancellationToken ct = default) => Task.CompletedTask;
        public Task<(List<InventoryCompare> Items, long Total)> PagedAsync(string? p, CompareLevel? l, int page, int size, bool onlyDeviation = false, CancellationToken ct = default) => Task.FromResult((new List<InventoryCompare>(), 0L));
        public Task<List<InventoryCompare>> GetByStatPeriodAsync(DateTime f, DateTime t, CancellationToken ct = default) => Task.FromResult(new List<InventoryCompare>());
        public Task<List<InventoryCompare>> GetRecentAsync(string p, int take, CancellationToken ct = default) => Task.FromResult(new List<InventoryCompare>());
    }

    private sealed class EmptyMixRepo : IMixCheckRepository
    {
        public Task<long> AddAsync(MixCheck x, CancellationToken ct = default) => Task.FromResult(0L);
        public Task<MixCheck?> GetByIdAsync(long id, CancellationToken ct = default) => Task.FromResult<MixCheck?>(null);
        public Task<MixCheck?> GetLatestByBatchNoAsync(string b, CancellationToken ct = default) => Task.FromResult<MixCheck?>(null);
        public Task<List<MixCheck>> GetByPeriodAsync(DateTime f, DateTime t, CancellationToken ct = default) => Task.FromResult(new List<MixCheck>());
    }

    private sealed class EmptyAnomalyRepo : ICalibrationAnomalyRepository
    {
        public Task<long> AddAsync(CalibrationAnomaly r, CancellationToken ct = default) => Task.FromResult(0L);
        public Task<CalibrationAnomaly?> GetByVersionAsync(string p, string v, CancellationToken ct = default) => Task.FromResult<CalibrationAnomaly?>(null);
        public Task<CalibrationAnomaly?> GetByIdAsync(long id, CancellationToken ct = default) => Task.FromResult<CalibrationAnomaly?>(null);
        public Task<bool> ExistsByVersionAsync(string p, string v, CancellationToken ct = default) => Task.FromResult(false);
        public Task<List<CalibrationAnomaly>> GetRecentByPileAsync(string p, int take, CancellationToken ct = default) => Task.FromResult(new List<CalibrationAnomaly>());
        public Task<(List<CalibrationAnomaly> Items, long Total)> PagedAsync(string? p, AnomalyLevel? l, RecheckStatus? s, int page, int size, CancellationToken ct = default) => Task.FromResult((new List<CalibrationAnomaly>(), 0L));
        public Task UpdateAsync(CalibrationAnomaly r, CancellationToken ct = default) => Task.CompletedTask;
    }

    private sealed class EmptyAdviceRepo : IPileAdviceRepository
    {
        public Task<long> AddAsync(PileAdvice a, CancellationToken ct = default) => Task.FromResult(0L);
        public Task<PileAdvice?> GetByIdAsync(long id, CancellationToken ct = default) => Task.FromResult<PileAdvice?>(null);
        public Task<(List<PileAdvice> Items, long Total)> PagedAsync(string? p, AdviceStatus? s, int page, int size, CancellationToken ct = default) => Task.FromResult((new List<PileAdvice>(), 0L));
        public Task<Dictionary<AdviceStatus, int>> CountByStatusAsync(CancellationToken ct = default) => Task.FromResult(new Dictionary<AdviceStatus, int>());
        public Task UpdateAsync(PileAdvice a, CancellationToken ct = default) => Task.CompletedTask;
    }

    private sealed class FakeUserRepo : ISysUserRepository
    {
        public List<SysUser> Users { get; } = new();
        public Task<SysUser?> GetByUserNameAsync(string n, CancellationToken ct = default) => Task.FromResult(Users.FirstOrDefault(x => x.UserName == n));
        public Task<SysUser?> GetByIdAsync(long id, CancellationToken ct = default) => Task.FromResult(Users.FirstOrDefault(x => x.Id == id));
        public Task<long> AddAsync(SysUser u, CancellationToken ct = default) { Users.Add(u); return Task.FromResult((long)Users.Count); }
        public Task UpdateAsync(SysUser u, CancellationToken ct = default) => Task.CompletedTask;
        public Task<List<SysUser>> ListAsync(CancellationToken ct = default) => Task.FromResult(Users);
    }

    private static WorkbenchService Create(FakeUserRepo users)
        => new(new EmptyStockpileRepo(), new EmptyCalibRepo(), new EmptyOrderRepo(),
            new EmptyCompareRepo(), new EmptyMixRepo(), new EmptyAnomalyRepo(),
            new EmptyAdviceRepo(), users, NullLogger<WorkbenchService>.Instance);

    [Theory]
    [InlineData(JobRole.Scheduler, "work-progress")]
    [InlineData(JobRole.Inventory, "compare")]
    [InlineData(JobRole.Operator, "calibration")]
    [InlineData(JobRole.Reporter, "report")]
    public async Task 四岗位各看到自己的岗位模块(JobRole role, string expectedModule)
    {
        var users = new FakeUserRepo();
        users.Users.Add(new SysUser("u1", "测试用户", "hash", role, "甲班"));

        var result = await Create(users).GetAsync("u1");

        Assert.True(result.Success);
        Assert.Equal(role, result.Data!.Role);
        Assert.Contains(result.Data.Modules, m => m.Key == expectedModule);
        Assert.All(result.Data.Modules, m => Assert.False(string.IsNullOrWhiteSpace(m.Route)));
    }

    [Fact]
    public async Task 调度员看不到标定页与豁免统计()
    {
        var users = new FakeUserRepo();
        users.Users.Add(new SysUser("u1", "调度员", "hash", JobRole.Scheduler));

        var result = await Create(users).GetAsync("u1");

        Assert.DoesNotContain(result.Data!.Modules, m => m.Key == "calibration");
        Assert.DoesNotContain(result.Data.Modules, m => m.Key == "residue-report");
    }

    [Fact]
    public async Task 管理员看到全部模块()
    {
        var users = new FakeUserRepo();
        users.Users.Add(new SysUser("admin", "管理员", "hash", JobRole.Administrator));

        var result = await Create(users).GetAsync("admin");

        Assert.Equal(11, result.Data!.Modules.Count);
        Assert.Contains(result.Data.Modules, m => m.Key == "calibration");
        Assert.Contains(result.Data.Modules, m => m.Key == "compare");
        Assert.Contains(result.Data.Modules, m => m.Key == "report");
    }

    [Fact]
    public async Task 身份字段贯通到工作台()
    {
        var users = new FakeUserRepo();
        users.Users.Add(new SysUser("u1002", "库存员李四", "hash", JobRole.Inventory, "乙班"));

        var result = await Create(users).GetAsync("u1002");

        Assert.Equal("u1002", result.Data!.UserName);
        Assert.Equal("库存员李四", result.Data.RealName);
        Assert.Equal("乙班", result.Data.Shift);
        Assert.Contains("人员2", result.Data.RoleName);
    }

    [Fact]
    public async Task 不存在的用户返回失败()
    {
        var result = await Create(new FakeUserRepo()).GetAsync("nobody");
        Assert.False(result.Success);
    }
}
