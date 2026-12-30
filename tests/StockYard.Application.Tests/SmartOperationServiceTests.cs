using Microsoft.Extensions.Logging.Abstractions;
using StockYard.Application.Interfaces;
using StockYard.Application.Options;
using StockYard.Application.SmartOperation;
using StockYard.Shared;

namespace StockYard.Application.Tests;

/// <summary>
/// 智能作业服务动态方案分析单测：验证机号、作业、PLC 料位随料条与 PLC 状态动态联动，不存在固定值。
/// </summary>
public class SmartOperationServiceTests
{
    private static readonly IReadOnlyList<SmartPileDto> DemoPiles = SmartDemoPiles.Create();

    [Fact]
    public async Task 初始方案分析不预设固定机号与料位()
    {
        var service = CreateService();
        var initial = await service.GetAnalysisResultAsync();

        Assert.False(initial.Success);
        Assert.Equal(string.Empty, initial.MachineNo);
        Assert.Equal(0, initial.Position);
    }

    [Fact]
    public async Task 按料条动态解析机号作业料位且严格遵循正负角规则()
    {
        var service = CreateService();
        var expected = new (int MaterialId, string Machine, int Position, string BarCode, int Sign)[]
        {
            (1, "2", 1, "A", 1),
            (2, "2", 16, "B", -1),
            (3, "3", 16, "C1", -1),
            (4, "4", 1, "C2", 1),
            (5, "4", 16, "D", -1),
            (6, "5", 16, "E", -1)
        };

        foreach (var item in expected)
        {
            var analysis = await service.ResolveMaterialAnalysisAsync(item.MaterialId);
            Assert.True(analysis.Success, analysis.AnalysisResult);
            Assert.Equal(item.Machine, analysis.MachineNo);
            Assert.Equal(item.Position, analysis.Position);
            Assert.Equal(item.BarCode, analysis.TargetPile!.BarCode);
            Assert.Equal(item.Machine, analysis.TargetPile.CurrentMachine);
            Assert.Contains("堆料", analysis.OperationType);
            Assert.Equal(item.Sign, SmartOperationRules.GetAngleSign(analysis.MachineNo, analysis.TargetPile.BarCode));
        }
    }

    [Fact]
    public async Task 真实信号与模拟下发后方案分析动态跟随实际机号料位与作业()
    {
        var service = CreateService();
        var simulated = await service.SimulateMaterialSignalAsync(6);
        Assert.True(simulated.Success, simulated.AnalysisResult);
        Assert.Equal("5", simulated.MachineNo);
        Assert.Equal(16, simulated.Position);
        Assert.Equal("E", simulated.TargetPile!.BarCode);

        var current = await service.GetAnalysisResultAsync();
        Assert.Equal("5", current.MachineNo);
        Assert.Equal(16, current.Position);

        // 5 号机覆盖 D 跨上区，切换到 D 跨后应转正角并落入 1~15 料位区间
        var d = await service.ResolveMaterialAnalysisAsync(5);
        Assert.Equal("5", d.MachineNo);
        Assert.Equal(1, d.Position);
        Assert.Equal("D", d.TargetPile!.BarCode);
        Assert.Equal(1, SmartOperationRules.GetAngleSign("5", "D"));

        // 真实下发 3 号机 7 号料位取料后，B 跨应由 3 号机以正角沿用真实机号、料位与作业模式
        var real = await service.ProcessSignalForMachineAsync("3", 7, "半自动取料");
        Assert.True(real.Success, real.AnalysisResult);
        Assert.Contains("取料", real.OperationType);

        var b = await service.ResolveMaterialAnalysisAsync(2);
        Assert.Equal("3", b.MachineNo);
        // 按料堆解析后，B 跨默认取 B01，对应 3 号机料位号 1（正角），而非料条泛化的料位 7
        Assert.Equal(1, b.Position);
        Assert.Contains("取料", b.OperationType);
        Assert.Equal("B01", b.TargetPile!.PileCode);
        Assert.Equal(1, SmartOperationRules.GetAngleSign("3", "B"));
    }

    [Fact]
    public async Task 模拟下发按当前料条推导而非固定二机六料位()
    {
        var service = CreateService();

        var a = await service.SimulateMaterialSignalAsync(1);
        Assert.Equal("2", a.MachineNo);
        Assert.Equal(1, a.Position);
        Assert.Equal("A01", a.TargetPile!.PileCode);

        var e = await service.SimulateMaterialSignalAsync(6);
        Assert.Equal("5", e.MachineNo);
        Assert.Equal(16, e.Position);
        Assert.Equal("E01", e.TargetPile!.PileCode);
    }

    [Fact]
    public async Task 点击下发拒绝机号与料条归属不符()
    {
        var service = CreateService();
        var pile = DemoPiles.First(p => p.Code == "C101");
        var result = await service.ProcessPileClickAsync(new SmartPileClickRequest
        {
            MachineNo = "2",
            PileCode = pile.Code,
            Start = pile.StartStation,
            End = pile.EndStation
        });

        Assert.False(result.Success);
        Assert.Contains("不负责", result.Message);
    }

    [Fact]
    public async Task 历史数据下发拒绝机号与历史记录不符()
    {
        var history = new SmartHistoryRecordDto
        {
            MachineNo = 3, OperationMode = 0, XPosition = 120,
            StartAngle = 20, EndAngle = 40, ZPosition = -2
        };
        var service = CreateService(history);
        var signal = await service.ProcessSignalForMachineAsync("3", 1, "半自动堆料");
        Assert.True(signal.IsNormalOperation);

        // 以 2 号机名义套用 3 号机历史数据，应回退到坐标核对而非直接复用历史点位
        var pile = DemoPiles.First(p => p.Code == "B01");
        var result = await service.ProcessPileClickAsync(new SmartPileClickRequest
        {
            MachineNo = "2",
            PileCode = pile.Code,
            Start = pile.StartStation,
            End = pile.EndStation,
            OperationType = "堆料",
            X = 10,
            Y = -20,
            Z = -2,
            ActualPosition = 20,
            Point2Y = -40,
            UseHistoryData = true
        });

        Assert.False(result.Success);
        Assert.Contains("走行位置核对不通过", result.Message);
    }

    [Fact]
    public async Task PLC料位小数规范化为整数以与定位料堆一致()
    {
        var service = CreateService();
        var result = await service.ProcessSignalForMachineAsync("3", 7.9, "半自动取料");

        Assert.True(result.Success, result.AnalysisResult);
        Assert.Equal(7, result.Position);
        Assert.Equal("B07", result.TargetPile!.PileCode);
    }

    [Fact]
    public async Task 按料堆解析使用料堆精确料位号与同机同模式历史记录()
    {
        var history = new SmartHistoryRecordDto
        {
            MachineNo = 3, OperationMode = 0, XPosition = 120,
            StartAngle = 20, EndAngle = 35, ZPosition = -2
        };
        var service = CreateService(history);
        // 先建立 3 号机 B07 的当前 PLC 上下文，B 跨双归属料条按当前实际机号选 3 号机（正角）
        await service.ProcessSignalForMachineAsync("3", 7, "半自动堆料");
        var analysis = await service.ResolvePileAnalysisAsync("B07");

        Assert.True(analysis.Success, analysis.AnalysisResult);
        Assert.Equal("3", analysis.MachineNo);
        Assert.Equal(7, analysis.Position);
        Assert.Equal("B07", analysis.TargetPile!.PileCode);
        Assert.True(analysis.IsNormalOperation);
        Assert.Contains("建议采用历史数据", analysis.Recommendation);
        Assert.Same(history, analysis.HistoryRecord);
    }

    [Fact]
    public async Task 无历史记录料堆建议通过3D模型重定位作业()
    {
        var service = CreateService();
        var analysis = await service.ResolvePileAnalysisAsync("E15");

        Assert.True(analysis.Success, analysis.AnalysisResult);
        Assert.Equal("5", analysis.MachineNo);
        Assert.Equal(30, analysis.Position);
        Assert.Equal("E15", analysis.TargetPile!.PileCode);
        Assert.False(analysis.IsNormalOperation);
        Assert.Null(analysis.HistoryRecord);
        Assert.Contains("3D 模型", analysis.Recommendation);
    }

    [Fact]
    public async Task 异机历史记录按料堆给出调车参考但不自动下发()
    {
        var history = new SmartHistoryRecordDto
        {
            MachineNo = 2, OperationMode = 0, XPosition = 120,
            StartAngle = -20, EndAngle = -35, ZPosition = -2
        };
        var service = CreateService(history);
        await service.ProcessSignalForMachineAsync("3", 7, "半自动堆料");

        var analysis = await service.ResolvePileAnalysisAsync("B07");
        Assert.Equal("3", analysis.MachineNo);
        Assert.Equal(7, analysis.Position);
        Assert.False(analysis.IsNormalOperation);
        Assert.Contains("不同机器", analysis.AnalysisResult);
        Assert.Null(analysis.HistoryRecord);

        var simulated = await service.SimulatePileSignalAsync("B07");
        Assert.True(simulated.Success, simulated.AnalysisResult);
        Assert.Equal("B07", simulated.TargetPile!.PileCode);
        Assert.Equal(7, simulated.Position);
        Assert.Contains("跳过自动下发", simulated.PlcStatus);
    }

    [Fact]
    public async Task 按料堆模拟下发严格定位到对应料堆与料位()
    {
        var service = CreateService();
        var result = await service.SimulatePileSignalAsync("C107");

        Assert.True(result.Success, result.AnalysisResult);
        Assert.Equal("3", result.MachineNo);
        Assert.Equal(22, result.Position);
        Assert.Equal("C107", result.TargetPile!.PileCode);
    }

    [Fact]
    public async Task 并发按料堆模拟下发各自严格定位到目标料堆()
    {
        var service = CreateService();
        // 选取单一归属料堆，避免并发下共享料条按上下文选择不同机号带来的非确定性
        var targets = new (string PileCode, string MachineNo, int Position)[]
        {
            ("A01", "2", 1),
            ("C201", "4", 1),
            ("C107", "3", 22),
            ("E15", "5", 30)
        };

        var results = await Task.WhenAll(targets.Select(t => service.SimulatePileSignalAsync(t.PileCode)));
        for (var i = 0; i < targets.Length; i++)
        {
            Assert.True(results[i].Success, results[i].AnalysisResult);
            Assert.Equal(targets[i].PileCode, results[i].TargetPile!.PileCode);
            Assert.Equal(targets[i].MachineNo, results[i].MachineNo);
            Assert.Equal(targets[i].Position, results[i].Position);
        }
    }

    private static SmartOperationService CreateService(SmartHistoryRecordDto? history = null)
    {
        return new SmartOperationService(
            new FakePlcGateway(),
            new FakePileDataProvider(history),
            new FakeMachineConfigProvider(),
            Microsoft.Extensions.Options.Options.Create(new SmartOperationOptions { Simulation = true, Enabled = false }),
            NullLogger<SmartOperationService>.Instance);
    }

    private sealed class FakePlcGateway : ISmartPlcGateway
    {
        public Task<string?> ReadTagAsync(string machineNo, string tagName, CancellationToken cancellationToken = default)
            => Task.FromResult<string?>(null);

        public Task<IReadOnlyDictionary<string, string>> ReadTagsAsync(
            string machineNo, IEnumerable<string> tagNames, CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyDictionary<string, string>>(new Dictionary<string, string>());

        public Task<(bool Success, string? Error)> WriteAsync(
            string machineNo, IReadOnlyList<SmartPlcTagDto> tags, CancellationToken cancellationToken = default)
            => Task.FromResult((true, (string?)null));

        public Task<bool> CheckRedisAsync(CancellationToken cancellationToken = default)
            => Task.FromResult(false);
    }

    private sealed class FakePileDataProvider : ISmartPileDataProvider
    {
        private readonly SmartHistoryRecordDto? _history;

        public FakePileDataProvider(SmartHistoryRecordDto? history = null)
        {
            _history = history;
        }

        public Task<(IReadOnlyList<SmartPileDto> Piles, string Source)> GetPilesAsync(CancellationToken cancellationToken = default)
            => Task.FromResult((DemoPiles, SmartDemoPiles.Source));

        public Task<SmartHistoryRecordDto?> GetLatestRecordAsync(
            string pileCode, string machineNo, int operationCode, CancellationToken cancellationToken = default)
            => Task.FromResult(_history is not null && _history.MachineNo.ToString() == machineNo && _history.OperationMode == operationCode
                ? _history
                : null);

        public Task<SmartHistoryRecordDto?> GetLastPileRecordAsync(
            string pileCode, CancellationToken cancellationToken = default)
            => Task.FromResult(_history);

        public Task<IReadOnlyList<SmartHistoryRecordDto>> GetLatestRecordsAsync(
            string pileCode, string machineNo, CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<SmartHistoryRecordDto>>(Array.Empty<SmartHistoryRecordDto>());

        public Task<bool> IsSingleModeAsync(string pileCode, CancellationToken cancellationToken = default)
            => Task.FromResult(false);

        public Task<IReadOnlyList<SmartPoint3Dto>> GetReclaimingPointsAsync(
            string pileCode, CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<SmartPoint3Dto>>(Array.Empty<SmartPoint3Dto>());
    }

    private sealed class FakeMachineConfigProvider : ISmartMachineConfigProvider
    {
        public SmartMachineConfigDto? Find(int machineNo, string pileCode, string? materialType) => null;
        public SmartMachineConfigDto? FindByPileCode(int machineNo, string pileCode) => null;
    }
}
