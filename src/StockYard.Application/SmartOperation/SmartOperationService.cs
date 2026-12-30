using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using StockYard.Application.Interfaces;
using StockYard.Application.Options;
using StockYard.Shared;

namespace StockYard.Application.SmartOperation;

/// <summary>
/// 智能作业核心服务：统一协调 3D 点击下发、PLC 信号调度、历史记录分析、参数点位下发与自动定位状态。
/// </summary>
/// <remarks>
/// <para>原 LglcThreeJSViewer 把状态放在多个无锁静态字段里，在构造函数中同步登录、同步等待调度，
/// 并长期丢弃 PLC 写入结果。本实现使用单实例 + 状态锁 + 全异步调用，确保下发结果真实可靠。</para>
/// </remarks>
public sealed class SmartOperationService
{
    private static readonly string[] SupportedMachines = { "2", "3", "4", "5" };

    /// <summary>大机几何参数（走行位置 = 实际位置 + 臂长 + 偏移；俯仰限位）。</summary>
    private static readonly Dictionary<string, (double ArmLength, double Offset, double MinAngle, double MaxAngle)> MachineGeometry =
        new()
        {
            ["2"] = (33.2, 7.413, -9.3, 13.0),
            ["3"] = (33.2, 7.336, -9.3, 10.0),
            ["4"] = (33.2, 7.158, -9.3, 8.5),
            ["5"] = (29.2, 6.913, -9.3, 3.4)
        };

    private readonly ISmartPlcGateway _plc;
    private readonly ISmartPileDataProvider _pileData;
    private readonly ISmartMachineConfigProvider _machineConfig;
    private readonly IOptions<SmartOperationOptions> _options;
    private readonly ILogger<SmartOperationService> _logger;
    private readonly object _stateLock = new();
    private readonly Dictionary<string, bool> _lastSignalStates = new();
    private readonly Dictionary<string, (double Position, string OperationType)> _lastSignalByMachine = new();

    private SmartOperationAnalysisDto _analysis = new()
    {
        PlcStatus = "等待 PLC 下发料位号或模拟下发"
    };

    /// <summary>创建服务。</summary>
    public SmartOperationService(
        ISmartPlcGateway plc,
        ISmartPileDataProvider pileData,
        ISmartMachineConfigProvider machineConfig,
        IOptions<SmartOperationOptions> options,
        ILogger<SmartOperationService> logger)
    {
        _plc = plc;
        _pileData = pileData;
        _machineConfig = machineConfig;
        _options = options;
        _logger = logger;
    }

    /// <summary>获取当前配置。</summary>
    public SmartOperationOptions Options => _options.Value;

    /// <summary>获取 6 条料条及其默认模型路径与料堆分区。</summary>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>(料条视图, 数据来源)。</returns>
    public async Task<(IReadOnlyList<SmartMaterialDto> Materials, string Source)> GetMaterialsAsync(
        CancellationToken cancellationToken = default)
    {
        var (piles, source) = await _pileData.GetPilesAsync(cancellationToken);
        return (SmartOperationRules.BuildMaterialViews(piles), source);
    }

    /// <summary>查询大机-料条角度配置。</summary>
    /// <param name="machineNo">机号。</param>
    /// <param name="pileCode">料条编码。</param>
    /// <param name="materialType">物料类型。</param>
    /// <returns>配置对象；不存在返回 null。</returns>
    public SmartMachineConfigDto? GetMachineConfig(string machineNo, string pileCode, string? materialType)
    {
        return int.TryParse(machineNo, out var no)
            ? _machineConfig.Find(no, pileCode, materialType)
            : null;
    }

    /// <summary>获取当前 PLC 下发目标料堆与方案分析结果。</summary>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>分析结果快照。</returns>
    public Task<SmartOperationAnalysisDto> GetAnalysisResultAsync(CancellationToken cancellationToken = default)
    {
        lock (_stateLock)
        {
            return Task.FromResult(Clone(_analysis));
        }
    }

    /// <summary>获取最近一次目标料堆（供前端加载后自动定位）。</summary>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>分析结果快照。</returns>
    public Task<SmartOperationAnalysisDto> GetLatestTargetPileAsync(CancellationToken cancellationToken = default)
    {
        return GetAnalysisResultAsync(cancellationToken);
    }

    /// <summary>获取运行状态摘要。</summary>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>状态对象。</returns>
    public async Task<SmartOperationStatusDto> GetStatusAsync(CancellationToken cancellationToken = default)
    {
        var (_, source) = await _pileData.GetPilesAsync(cancellationToken);
        return new SmartOperationStatusDto
        {
            Simulation = _options.Value.Simulation,
            RedisAvailable = await _plc.CheckRedisAsync(cancellationToken),
            PlcConfigured = !string.IsNullOrWhiteSpace(_options.Value.PlcDistributionUrl),
            ThirdPartyAvailable = !source.StartsWith(SmartDemoPiles.Source, StringComparison.Ordinal),
            PileDataSource = source,
            Timestamp = DateTime.Now
        };
    }

    /// <summary>按指定料条的首个料堆解析方案分析（兼容旧接口，内部委托给按料堆解析）。</summary>
    /// <param name="materialId">料条 ID（1~6）。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>该料条首个料堆对应的方案分析结果。</returns>
    public async Task<SmartOperationAnalysisDto> ResolveMaterialAnalysisAsync(
        int materialId, CancellationToken cancellationToken = default)
    {
        var config = SmartOperationRules.MaterialConfigs.FirstOrDefault(m => m.Id == materialId);
        if (string.IsNullOrEmpty(config.BarCode))
        {
            return Failure($"料条 ID {materialId} 无效");
        }

        var (piles, _) = await _pileData.GetPilesAsync(cancellationToken);
        var firstPile = piles
            .Where(p => string.Equals(p.BarCode, config.BarCode, StringComparison.OrdinalIgnoreCase))
            .OrderBy(p => p.Code, StringComparer.Ordinal)
            .FirstOrDefault();
        if (firstPile is null)
        {
            return Failure($"料条 {config.BarCode} 暂无料堆数据");
        }

        return await ResolvePileAnalysisAsync(firstPile.Code, cancellationToken);
    }

    /// <summary>
    /// 按具体料堆解析实际机号、作业模式、PLC 料位与该料堆历史记录对应的方案分析。
    /// </summary>
    /// <remarks>
    /// 与原版 HomeController.ProcessSelectedPile / AnalyzeOperation 一致，分析粒度为料堆：
    /// 同机同模式历史记录给出采用历史数据建议，异机/异模式给出不建议直接采用历史数据的提示，
    /// 无历史记录时建议通过 3D 模型重定位作业。机号与料位严格遵循上下区及回转角正负规则
    /// （上区 1~15 为正角，下区 16~30 为负角），PLC 料位号由料堆编号反推，与料堆一一对应。
    /// </remarks>
    /// <param name="pileCode">料堆编号，如 B07。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>该料堆对应的方案分析结果。</returns>
    public async Task<SmartOperationAnalysisDto> ResolvePileAnalysisAsync(
        string pileCode, CancellationToken cancellationToken = default)
    {
        var (piles, pile, machineNo, position, operationType, current, error) =
            await ResolvePileTargetAsync(pileCode, cancellationToken);
        if (error is not null)
        {
            return Failure(error);
        }

        var result = await BuildAnalysisAsync(machineNo!, position, operationType!, piles!, writePlc: false, cancellationToken);
        if (!result.Success)
        {
            return result;
        }

        var isRealTarget = current!.Success &&
                           string.Equals(current.TargetPile?.PileCode, result.TargetPile?.PileCode, StringComparison.OrdinalIgnoreCase) &&
                           current.MachineNo == machineNo;
        var signText = SmartOperationRules.GetAngleSign(machineNo!, pile!.BarCode) > 0 ? "正角" : "负角";
        result.PlcStatus = isRealTarget
            ? current.PlcStatus
            : $"当前料堆对应 {machineNo}号机 · 料位 {position} · {signText}（尚未下发 PLC）";
        return result;
    }

    /// <summary>按具体料堆动态解析机号与料位，执行与真实 PLC 信号一致的模拟下发与自动定位。</summary>
    /// <param name="pileCode">料堆编号，如 B07。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>调度与分析结果。</returns>
    public async Task<SmartOperationAnalysisDto> SimulatePileSignalAsync(
        string pileCode, CancellationToken cancellationToken = default)
    {
        var (piles, _, machineNo, position, operationType, _, error) =
            await ResolvePileTargetAsync(pileCode, cancellationToken);
        if (error is not null)
        {
            return Failure(error);
        }

        // 与方案分析共用同一次解析结果，避免二次解析导致并发状态下目标漂移
        return await BuildAnalysisAsync(machineNo!, position, operationType!, piles!, writePlc: true, cancellationToken);
    }

    /// <summary>按料堆编号一次性解析料堆、归属机号、PLC 料位与作业模式，供方案分析与模拟下发共用。</summary>
    /// <param name="pileCode">料堆编号。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>解析成功时 Error 为 null，否则返回失败原因。</returns>
    private async Task<(
        IReadOnlyList<SmartPileDto>? Piles,
        SmartPileDto? Pile,
        string? MachineNo,
        int Position,
        string? OperationType,
        SmartOperationAnalysisDto? Current,
        string? Error)> ResolvePileTargetAsync(string pileCode, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(pileCode))
        {
            return (null, null, null, 0, null, null, "料堆编号不能为空");
        }

        var (piles, _) = await _pileData.GetPilesAsync(cancellationToken);
        var pile = piles.FirstOrDefault(p =>
            string.Equals(p.Code, pileCode.Trim(), StringComparison.OrdinalIgnoreCase));
        if (pile is null)
        {
            return (null, null, null, 0, null, null, $"未找到料堆 {pileCode}");
        }

        var owners = SmartOperationRules.GetMachineNumbersForStrip(pile.BarCode);
        if (owners.Count == 0)
        {
            return (null, null, null, 0, null, null, $"料条 {pile.BarCode} 未配置大机归属");
        }

        SmartOperationAnalysisDto current;
        Dictionary<string, (double Position, string OperationType)> lastSignals;
        lock (_stateLock)
        {
            current = Clone(_analysis);
            lastSignals = new Dictionary<string, (double Position, string OperationType)>(_lastSignalByMachine);
        }

        var upperRegionMax = _options.Value.UpperRegionMax;
        // 只有能反推出该料堆料位号的机号才负责该料堆上下区，避免双归属料条跨区误选
        var candidates = owners
            .Select(no => (MachineNo: no, Position: SmartOperationRules.GetPositionByPileCode(no, pile.Code, piles, upperRegionMax)))
            .Where(c => c.Position > 0)
            .ToList();
        if (candidates.Count == 0)
        {
            return (null, null, null, 0, null, null, $"料堆 {pile.Code} 未匹配到任何大机料位号");
        }

        var selected = candidates.FirstOrDefault(c => c.MachineNo == current.MachineNo);
        if (string.IsNullOrEmpty(selected.MachineNo))
        {
            selected = candidates.FirstOrDefault(c => lastSignals.ContainsKey(c.MachineNo));
            if (string.IsNullOrEmpty(selected.MachineNo))
            {
                selected = candidates[0];
            }
        }

        var machineNo = selected.MachineNo;
        var position = selected.Position;
        var operationType = current.Success && current.MachineNo == machineNo && !string.IsNullOrWhiteSpace(current.OperationType)
            ? current.OperationType
            : lastSignals.TryGetValue(machineNo, out var lastOp) && !string.IsNullOrWhiteSpace(lastOp.OperationType)
                ? lastOp.OperationType
                : current.Success && !string.IsNullOrWhiteSpace(current.OperationType)
                    ? current.OperationType
                    : "半自动堆料";

        return (piles, pile, machineNo, position, operationType, current, null);
    }

    /// <summary>按当前选中料条首个料堆模拟 PLC 下发（兼容旧接口，委托给按料堆模拟）。</summary>
    /// <param name="materialId">料条 ID（1~6）。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>调度与分析结果。</returns>
    public async Task<SmartOperationAnalysisDto> SimulateMaterialSignalAsync(
        int materialId, CancellationToken cancellationToken = default)
    {
        var config = SmartOperationRules.MaterialConfigs.FirstOrDefault(m => m.Id == materialId);
        if (string.IsNullOrEmpty(config.BarCode))
        {
            return Failure($"料条 ID {materialId} 无效");
        }

        var (piles, _) = await _pileData.GetPilesAsync(cancellationToken);
        var firstPile = piles
            .Where(p => string.Equals(p.BarCode, config.BarCode, StringComparison.OrdinalIgnoreCase))
            .OrderBy(p => p.Code, StringComparer.Ordinal)
            .FirstOrDefault();
        if (firstPile is null)
        {
            return Failure($"料条 {config.BarCode} 暂无料堆数据");
        }

        return await SimulatePileSignalAsync(firstPile.Code, cancellationToken);
    }

    /// <summary>处理 3D 点击提交的堆取料参数并下发 PLC（仅双击确认后调用）。</summary>
    /// <param name="request">点击数据。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>真实下发结果。</returns>
    public async Task<SmartPileClickResponse> ProcessPileClickAsync(
        SmartPileClickRequest request,
        CancellationToken cancellationToken = default)
    {
        var machineNo = request.MachineNo?.Trim();
        if (string.IsNullOrWhiteSpace(machineNo) || !SupportedMachines.Contains(machineNo))
        {
            return Fail("机号无效，仅支持 2~5 号大机");
        }

        var prefix = _options.Value.GetPrefix(machineNo);
        if (!_options.Value.Simulation && string.IsNullOrWhiteSpace(prefix))
        {
            return Fail($"机号 {machineNo} 未配置 OPC 前缀");
        }

        var (piles, _) = await _pileData.GetPilesAsync(cancellationToken);
        var pile = FindPile(piles, request);
        if (pile is null)
        {
            return Fail("未找到点击对应的料堆，请重新选择");
        }

        // 机号与料条上下区必须归属一致，避免 B/D 双归属料条把参数发到不负责该区的大机
        if (!SmartOperationRules.GetMachineNumbersForStrip(pile.BarCode).Contains(machineNo))
        {
            return Fail($"机号 {machineNo} 不负责 {pile.BarCode} 跨料条，请核对大机与料条归属");
        }

        var (mode, operationCode) = await ResolveModeAsync(machineNo, request.OperationType, cancellationToken);
        if (mode is null)
        {
            return Fail("当前大机模式未知，请先检查远程半自动/全自动状态与堆取料反馈");
        }

        string? historyNote = null;
        SmartHistoryRecordDto? record = null;
        var useHistory = false;
        var isNormalOperation = false;

        lock (_stateLock)
        {
            isNormalOperation = _analysis.IsNormalOperation;
            if (request.UseHistoryData && isNormalOperation &&
                _analysis.TargetPile is not null &&
                string.Equals(_analysis.TargetPile.PileCode, pile.Code, StringComparison.OrdinalIgnoreCase) &&
                _analysis.HistoryRecord is not null &&
                int.TryParse(machineNo, out var parsedMachineNo) &&
                _analysis.HistoryRecord.MachineNo == parsedMachineNo)
            {
                useHistory = true;
                record = _analysis.HistoryRecord;
                historyNote = "采用历史数据下发";
            }
        }

        var config = _machineConfig.FindByPileCode(int.Parse(machineNo), pile.Code);
        if (!useHistory || record is null)
        {
            if (!MachineGeometry.TryGetValue(machineNo, out var geometry))
            {
                return Fail($"机号 {machineNo} 缺少大机几何参数");
            }

            var (valid, verifyError) = SmartOperationRules.VerifyClickPosition(pile, request, machineNo, geometry, config);
            if (!valid)
            {
                return Fail(verifyError ?? "坐标核对未通过");
            }

            record = SmartOperationRules.BuildRecordFromClick(pile, request, machineNo, operationCode, config);
        }
        else
        {
            historyNote = "采用历史数据下发";
        }

        var normalizedPrefix = (prefix ?? string.Empty).TrimEnd('.') + ".";
        // 与原版激活作业路径一致：仅在"未确定操作模式、给大机预置初值"时才写料名点位
        var tags = SmartOperationRules.BuildPlcTags(
            machineNo, normalizedPrefix, pile, mode, record, writeMaterialName: true);

        var (success, error) = await _plc.WriteAsync(machineNo, tags, cancellationToken);
        var extraTags = 0;
        if (success)
        {
            var (paramSuccess, paramError, count) = await WriteModeParametersAsync(
                machineNo, normalizedPrefix, pile, mode, operationCode, cancellationToken);
            if (!paramSuccess)
            {
                success = false;
                error = paramError;
            }
            else
            {
                extraTags = count;
            }
        }

        var message = success
            ? $"{historyNote ?? "3D 点击新位置"}已下发至 PLC（位置 {tags.Count} 点 + 运行参数 {extraTags} 点）"
            : $"PLC 下发失败：{error ?? "分发服务返回失败"}";

        lock (_stateLock)
        {
            _analysis.PlcStatus = message;
            _analysis.UpdatedAt = DateTime.Now;
        }

        _logger.LogInformation("智能作业点击下发：机号={MachineNo} 料堆={PileCode} 模式={Mode} 成功={Success} 点位={Count}",
            machineNo, pile.Code, mode, success, tags.Count + extraTags);

        return new SmartPileClickResponse
        {
            Success = success,
            Message = message,
            OperationType = mode,
            MachineNo = machineNo,
            UseHistoryData = useHistory,
            TagsWritten = success ? tags.Count + extraTags : 0
        };
    }

    /// <summary>
    /// 按 PLC 指定料位号执行调度：单动校验 + 定位目标料堆 + 历史分析 + 位置/参数下发 + 更新自动定位状态。
    /// </summary>
    /// <param name="machineNo">机号（2~5）。</param>
    /// <param name="position">料位号（1~30）。</param>
    /// <param name="operationType">仿真模式下的作业类型（堆料 / 取料）。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>分析结果；料位号无效或找不到料堆时 Success=false。</returns>
    public async Task<SmartOperationAnalysisDto> ProcessSignalForMachineAsync(
        string machineNo,
        double position,
        string? operationType = null,
        CancellationToken cancellationToken = default)
    {
        if (!SupportedMachines.Contains(machineNo))
        {
            return Failure($"机号 {machineNo} 不受支持");
        }

        var options = _options.Value;
        if (position < options.PositionMin || position > options.PositionMax)
        {
            return Failure($"料位号 {position} 超出有效范围 {options.PositionMin}~{options.PositionMax}");
        }

        // PLC 料位号为整数；兼容 Redis 中的浮点字符串，保证显示料位与定位料堆一致
        position = Math.Truncate(position);

        var (piles, _) = await _pileData.GetPilesAsync(cancellationToken);
        return await BuildAnalysisAsync(machineNo, position, operationType, piles, writePlc: true, cancellationToken);
    }

    /// <summary>构建 PLC 信号/料条解析共用的方案分析结果；仅在真实信号或模拟下发时写入 PLC 并更新状态。</summary>
    private async Task<SmartOperationAnalysisDto> BuildAnalysisAsync(
        string machineNo,
        double position,
        string? operationType,
        IReadOnlyList<SmartPileDto> piles,
        bool writePlc,
        CancellationToken cancellationToken)
    {
        var options = _options.Value;
        var pile = SmartOperationRules.GetTargetPileByPosition(
            machineNo, position, piles, options.UpperRegionMax);
        if (pile is null)
        {
            return Failure($"机号 {machineNo} 料位号 {position} 未匹配到料堆");
        }

        var (mode, operationCode) = await ResolveModeAsync(machineNo, operationType, cancellationToken);
        var currentOperationCode = Math.Max(operationCode, 0);
        var isSingleMode = await _pileData.IsSingleModeAsync(pile.Code, cancellationToken);
        SmartHistoryRecordDto? history = null;
        if (!isSingleMode)
        {
            history = await _pileData.GetLatestRecordAsync(pile.Code, machineNo, currentOperationCode, cancellationToken);
        }

        // 与原版 GetHistoricalRecords / GetLastPileRecordByPileCode 一致：
        // 无同机同模式记录时，取该料堆任意机号/模式的最新记录作为调车参考，给出按料堆的准确分析建议
        var reference = history ?? (isSingleMode ? null : await _pileData.GetLastPileRecordAsync(pile.Code, cancellationToken));
        var (isNormal, analysisText, recommendation) =
            SmartOperationRules.AnalyzeOperation(machineNo, pile, currentOperationCode, reference);

        var signText = SmartOperationRules.GetAngleSign(machineNo, pile.BarCode) > 0 ? "正角" : "负角";
        var plcStatus = writePlc
            ? "无可用同机同模式历史数据，跳过自动下发，请通过 3D 模型定位下发"
            : $"当前料堆对应 {machineNo}号机 · 料位 {position:0.##} · {signText}（尚未下发 PLC）";
        var prefix = (options.GetPrefix(machineNo) ?? string.Empty).TrimEnd('.') + ".";
        // 仅同机同模式历史记录允许自动推送，避免把异机/异模式点位写入当前大机
        if (writePlc && isNormal && history is not null)
        {
            var tags = SmartOperationRules.BuildPlcTags(
                machineNo, prefix, pile, mode ?? "半自动堆料", history, writeMaterialName: true);
            var (ok, err) = await _plc.WriteAsync(machineNo, tags, cancellationToken);
            if (ok)
            {
                var (paramOk, paramErr, extra) = await WriteModeParametersAsync(
                    machineNo, prefix, pile, mode ?? "半自动堆料", currentOperationCode, cancellationToken);
                ok = paramOk;
                err = paramErr;
                plcStatus = ok
                    ? $"历史数据已自动下发至 PLC（位置 {tags.Count} 点 + 运行参数 {extra} 点）"
                    : $"PLC 运行参数下发失败：{paramErr}";
            }
            else
            {
                plcStatus = $"PLC 自动下发失败：{err ?? "分发服务返回失败"}";
            }
        }

        var result = new SmartOperationAnalysisDto
        {
            Success = true,
            AnalysisResult = analysisText,
            Recommendation = recommendation,
            IsNormalOperation = isNormal,
            MachineNo = machineNo,
            OperationType = mode ?? "模式未确定",
            Position = position,
            HistoryRecord = history,
            PlcStatus = plcStatus,
            UpdatedAt = DateTime.Now,
            TargetPile = new SmartTargetPileDto
            {
                PileId = pile.Code,
                PileName = pile.Name,
                PileCode = pile.Code,
                BarCode = pile.BarCode,
                StartStation = pile.StartStation,
                EndStation = pile.EndStation,
                MaterialId = SmartOperationRules.GetMaterialId(pile.BarCode),
                CurrentMachine = machineNo,
                OperationType = mode ?? "模式未确定",
                IsNormalOperation = isNormal
            }
        };

        if (writePlc)
        {
            lock (_stateLock)
            {
                _analysis = result;
                _lastSignalByMachine[machineNo] = (position, result.OperationType);
            }

            _logger.LogInformation("PLC 信号调度：机号={MachineNo} 料位={Position} 目标={PileCode} 正常={IsNormal} 单动={Single}",
                machineNo, position, pile.Code, isNormal, isSingleMode);
        }

        return result;
    }

    /// <summary>轮询 Redis 中的脉冲信号，检测 false→true 上升沿并触发调度。</summary>
    /// <param name="cancellationToken">取消令牌。</param>
    public async Task DetectSignalChangesAsync(CancellationToken cancellationToken = default)
    {
        foreach (var machineNo in SupportedMachines)
        {
            if (cancellationToken.IsCancellationRequested)
            {
                return;
            }

            var signal = await _plc.ReadTagAsync(machineNo, $"LDXZ_{machineNo}_Signal", cancellationToken);
            var current = SmartOperationRules.ParseBool(signal);

            bool previous;
            lock (_lastSignalStates)
            {
                previous = _lastSignalStates.GetValueOrDefault(machineNo);
                _lastSignalStates[machineNo] = current;
            }

            if (!current || previous)
            {
                continue;
            }

            var positionText = await _plc.ReadTagAsync(machineNo, $"LDXZ_{machineNo}", cancellationToken);
            if (double.TryParse(positionText,
                    System.Globalization.NumberStyles.Float,
                    System.Globalization.CultureInfo.InvariantCulture,
                    out var position))
            {
                await ProcessSignalForMachineAsync(machineNo, position, cancellationToken: cancellationToken);
            }
        }
    }

    private async Task<(bool Success, string? Error, int Count)> WriteModeParametersAsync(
        string machineNo,
        string prefix,
        SmartPileDto pile,
        string mode,
        int operationCode,
        CancellationToken cancellationToken)
    {
        if (!mode.Contains("全自动", StringComparison.Ordinal))
        {
            return (true, null, 0);
        }

        if (operationCode == 0)
        {
            var tags = SmartOperationRules.BuildStackerParameterTags(machineNo, prefix, pile.Height);
            var (ok, err) = await _plc.WriteAsync(machineNo, tags, cancellationToken);
            return (ok, err, ok ? tags.Count : 0);
        }

        var records = await _pileData.GetLatestRecordsAsync(pile.Code, machineNo, cancellationToken);
        var points = await _pileData.GetReclaimingPointsAsync(pile.Code, cancellationToken);
        // 与原版一致：非仿真环境缺少第三方模型取料点时不盲发取料层参数
        if (points.Count == 0 && !_options.Value.Simulation && !string.IsNullOrWhiteSpace(_options.Value.BusinessServerHost))
        {
            return (false, $"料堆 {pile.Code} 无模型取料点数据，跳过全自动取料参数下发", 0);
        }

        var config = _machineConfig.FindByPileCode(int.Parse(machineNo), pile.Code);
        var startLayer = SmartOperationRules.CalculateStartLayer(records);
        var layers = SmartOperationRules.PrepareLayerParameters(machineNo, pile, points, records, startLayer, config);
        var layerTags = SmartOperationRules.BuildReclaimerParameterTags(machineNo, prefix, layers, startLayer);
        var (layerOk, layerErr) = await _plc.WriteAsync(machineNo, layerTags, cancellationToken);
        return (layerOk, layerErr, layerOk ? layerTags.Count : 0);
    }

    private async Task<(string? Mode, int Code)> ResolveModeAsync(
        string machineNo,
        string? fallbackType,
        CancellationToken cancellationToken)
    {
        if (_options.Value.Simulation)
        {
            // 仿真模式下以用户在页面上选择的堆料/取料为准，保证离线可完整演练。
            var isReclaim = fallbackType?.Contains("取料", StringComparison.Ordinal) == true;
            return ("半自动" + (isReclaim ? "取料" : "堆料"), isReclaim ? 1 : 0);
        }

        var tags = new[]
        {
            $"dldqlj{machineNo}YcBzd",
            $"dldqlj{machineNo}YcQzd",
            "BzdDlZxMs",
            "BzdQlZxMs",
            "DjMsDl",
            "DjMsQl"
        };
        var values = await _plc.ReadTagsAsync(machineNo, tags, cancellationToken);
        var result = SmartOperationRules.DetermineOperationMode(
            SmartOperationRules.ParseBool(values.GetValueOrDefault(tags[0])),
            SmartOperationRules.ParseBool(values.GetValueOrDefault(tags[1])),
            SmartOperationRules.ParseBool(values.GetValueOrDefault(tags[2])),
            SmartOperationRules.ParseBool(values.GetValueOrDefault(tags[3])),
            SmartOperationRules.ParseBool(values.GetValueOrDefault(tags[4])),
            SmartOperationRules.ParseBool(values.GetValueOrDefault(tags[5])));

        return result.Valid ? (result.Type, result.Code) : (null, -1);
    }

    private static SmartPileDto? FindPile(IReadOnlyList<SmartPileDto> piles, SmartPileClickRequest request)
    {
        if (!string.IsNullOrWhiteSpace(request.PileCode))
        {
            var byCode = piles.FirstOrDefault(p =>
                string.Equals(p.Code, request.PileCode, StringComparison.OrdinalIgnoreCase));
            if (byCode is not null)
            {
                return byCode;
            }
        }

        return piles.FirstOrDefault(p =>
            Math.Abs(p.StartStation - request.Start) < 0.5 &&
            Math.Abs(p.EndStation - request.End) < 0.5);
    }

    private static SmartPileClickResponse Fail(string message)
    {
        return new SmartPileClickResponse { Message = message };
    }

    private static SmartOperationAnalysisDto Failure(string message)
    {
        return new SmartOperationAnalysisDto
        {
            Success = false,
            AnalysisResult = message,
            Recommendation = message,
            PlcStatus = message,
            UpdatedAt = DateTime.Now
        };
    }

    private static SmartOperationAnalysisDto Clone(SmartOperationAnalysisDto source)
    {
        return new SmartOperationAnalysisDto
        {
            Success = source.Success,
            AnalysisResult = source.AnalysisResult,
            Recommendation = source.Recommendation,
            IsNormalOperation = source.IsNormalOperation,
            MachineNo = source.MachineNo,
            OperationType = source.OperationType,
            Position = source.Position,
            TargetPile = source.TargetPile,
            HistoryRecord = source.HistoryRecord,
            PlcStatus = source.PlcStatus,
            UpdatedAt = source.UpdatedAt
        };
    }
}
