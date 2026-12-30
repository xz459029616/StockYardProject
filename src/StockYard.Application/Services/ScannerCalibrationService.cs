using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using StockYard.Application.Interfaces;
using StockYard.Application.Options;
using StockYard.Domain.Entities;
using StockYard.Shared;

namespace StockYard.Application.Services;

/// <summary>
/// 扫描仪定时标定服务：把原 WPF 点击触发的逻辑搬到服务端。
/// </summary>
/// <remarks>
/// <para>流程：整点通知扫描仪更新模型 → 等 20 分钟 → 抓第三方料堆数据 →
/// 通过 <see cref="CalibrationAppService.CreateAsync"/> 写入 calib_record（只增）。</para>
/// <para>任何一步失败都只更新任务队列状态并返回，不抛异常、不中断现场作业；
/// 失败任务按指数退避自动重传。</para>
/// </remarks>
public sealed class ScannerCalibrationService
{
    private readonly IScannerCalibTaskRepository _taskRepository;
    private readonly IThirdPartyCalibrationClient _client;
    private readonly ICalibrationRepository _calibrationRepository;
    private readonly CalibrationAppService _calibrationService;
    private readonly IOptions<ScannerCalibrationOptions> _options;
    private readonly ILogger<ScannerCalibrationService> _logger;

    /// <summary>创建定时标定服务。</summary>
    public ScannerCalibrationService(
        IScannerCalibTaskRepository taskRepository,
        IThirdPartyCalibrationClient client,
        ICalibrationRepository calibrationRepository,
        CalibrationAppService calibrationService,
        IOptions<ScannerCalibrationOptions> options,
        ILogger<ScannerCalibrationService> logger)
    {
        _taskRepository = taskRepository;
        _client = client;
        _calibrationRepository = calibrationRepository;
        _calibrationService = calibrationService;
        _options = options;
        _logger = logger;
    }

    /// <summary>
    /// 整点通知扫描仪更新标定模型，并创建一轮任务记录。
    /// </summary>
    /// <param name="localNow">当前本地时间。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    public async Task TriggerAsync(DateTime localNow, CancellationToken cancellationToken)
    {
        var options = _options.Value;
        if (!options.Enabled || !options.IsConfigured)
        {
            _logger.LogWarning(
                "扫描仪定时标定未执行：配置不完整（Enabled={Enabled}, BaseUrl 是否为空={BaseUrlEmpty}, Token 是否为空={TokenEmpty}）。",
                options.Enabled,
                string.IsNullOrWhiteSpace(options.BaseUrl),
                string.IsNullOrWhiteSpace(options.Token));
            return;
        }

        var nowLocal = DateTime.Now;
        var hourStartLocal = new DateTime(localNow.Year, localNow.Month, localNow.Day, localNow.Hour, 0, 0);

        // 服务重启后同一小时不会重复触发（任务表时间统一本地，直接用本地小时窗口）。
        if (await _taskRepository.ExistsTriggeredInHourAsync(hourStartLocal, hourStartLocal.AddHours(1), cancellationToken))
        {
            _logger.LogInformation("本小时已存在标定任务，跳过重复触发。Hour={Hour:yyyy-MM-dd HH:00}", hourStartLocal);
            return;
        }

        var batchNo = "SCAN" + localNow.ToString("yyyyMMddHHmmss");
        var task = new ScannerCalibTask(
            batchNo,
            nowLocal,
            nowLocal.AddMinutes(Math.Max(1, options.FetchDelayMinutes)));

        var (success, error) = await _client.TriggerScanAsync(cancellationToken);
        if (success)
        {
            task.MarkTriggered(nowLocal);
            _logger.LogInformation("已通知扫描仪更新标定模型：批次 {BatchNo}，{Minutes} 分钟后抓取。", batchNo, options.FetchDelayMinutes);
        }
        else
        {
            task.MarkTriggerFailed(error ?? "未知错误", nowLocal);
            _logger.LogWarning("通知扫描仪失败（已入本地队列待重传）：批次 {BatchNo}，原因 {Error}", batchNo, error);
        }

        await _taskRepository.AddAsync(task, cancellationToken);
    }

    /// <summary>
    /// 处理到点抓取的任务与失败重试任务。由后台服务每分钟调用一次。
    /// </summary>
    /// <param name="cancellationToken">取消令牌。</param>
    public async Task ProcessAsync(CancellationToken cancellationToken)
    {
        var options = _options.Value;
        if (!options.Enabled || !options.IsConfigured)
        {
            return;
        }

        var now = DateTime.Now;

        var pending = await _taskRepository.GetPendingFetchAsync(now, cancellationToken);
        foreach (var task in pending)
        {
            await SafeExecuteAsync(task, FetchAndWriteAsync, cancellationToken);
        }

        var retryable = await _taskRepository.GetRetryableAsync(
            now,
            Math.Max(1, options.MaxAttempts),
            Math.Max(1, options.RetryBaseMinutes),
            cancellationToken);
        foreach (var task in retryable)
        {
            await SafeExecuteAsync(task, RetryAsync, cancellationToken);
        }
    }

    private async Task SafeExecuteAsync(
        ScannerCalibTask task,
        Func<ScannerCalibTask, CancellationToken, Task> action,
        CancellationToken cancellationToken)
    {
        try
        {
            await action(task, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "扫描仪标定任务处理异常：批次 {BatchNo}", task.BatchNo);
        }
    }

    private async Task FetchAndWriteAsync(ScannerCalibTask task, CancellationToken cancellationToken)
    {
        if (task.FetchStatus == Domain.Enums.ScannerFetchStatus.Pending)
        {
            var (piles, error) = await _client.GetPilesAsync(cancellationToken);
            if (piles is null)
            {
                task.MarkFetchFailed(error ?? "第三方数据抓取失败", DateTime.Now);
                await _taskRepository.UpdateAsync(task, cancellationToken);
                _logger.LogWarning("第三方料堆数据抓取失败（已入本地队列待重传）：批次 {BatchNo}，原因 {Error}", task.BatchNo, error);
                return;
            }

            task.MarkFetched(JsonSerializer.Serialize(piles), DateTime.Now);
            await _taskRepository.UpdateAsync(task, cancellationToken);
            _logger.LogInformation("第三方料堆数据已抓取并暂存：批次 {BatchNo}，料堆 {Count} 个", task.BatchNo, piles.Count);
        }

        await WriteToCalibRecordAsync(task, cancellationToken);
    }

    private async Task WriteToCalibRecordAsync(ScannerCalibTask task, CancellationToken cancellationToken)
    {
        List<ThirdPartyPileDto> piles;
        try
        {
            piles = JsonSerializer.Deserialize<List<ThirdPartyPileDto>>(task.PayloadJson ?? "[]")
                    ?? new List<ThirdPartyPileDto>();
        }
        catch (Exception ex)
        {
            task.MarkWriteFailed("暂存数据解析失败：" + ex.Message, DateTime.Now);
            await _taskRepository.UpdateAsync(task, cancellationToken);
            return;
        }

        var errors = new List<string>();
        var written = 0;
        var skipped = 0;

        foreach (var pile in piles)
        {
            if (string.IsNullOrWhiteSpace(pile.Code))
            {
                errors.Add("第三方料堆编码为空，已跳过");
                continue;
            }

            // scan_no 带本轮批次号，保证每小时每堆唯一；原 batchcode 保留在后面便于追溯。
            // 只写 batchcode 会导致同一批次连续几小时的数据被幂等检查当成重复记录。
            var scanNo = string.IsNullOrWhiteSpace(pile.BatchCode)
                ? task.BatchNo
                : $"{task.BatchNo}:{pile.BatchCode}";

            if (await _calibrationRepository.ExistsByScanNoAsync(pile.Code, scanNo, cancellationToken))
            {
                skipped++;
                continue;
            }

            var request = new CalibrationRequestDto
            {
                PileNo = pile.Code,
                PileType = pile.OperationMaterial?.Name
                           ?? pile.OperationMaterial?.Code
                           ?? "UNKNOWN",
                Volume = (decimal)pile.Volume,
                Tonnage = (decimal)pile.RealityQuantity,
                BoundaryJson = JsonSerializer.Serialize(pile),
                CloudPath = null,
                OperatorId = _options.Value.OperatorId,
                ScanNo = scanNo,
                RecheckFlag = false
            };

            var result = await _calibrationService.CreateAsync(request, cancellationToken);
            if (result.Success)
            {
                written++;
            }
            else
            {
                errors.Add($"{pile.Code}: code={result.Code} {result.Message}");
            }
        }

        var now = DateTime.Now;
        if (errors.Count == 0)
        {
            task.MarkWritten(now);
            _logger.LogInformation(
                "扫描仪标定入库完成：批次 {BatchNo}，新增 {Written} 条，跳过重复 {Skipped} 条。",
                task.BatchNo, written, skipped);
        }
        else
        {
            task.MarkWriteFailed(string.Join("; ", errors.Take(5)), now);
            _logger.LogWarning(
                "扫描仪标定部分入库失败（已入本地队列待重传）：批次 {BatchNo}，成功 {Written} 条，失败 {Failed} 条。",
                task.BatchNo, written, errors.Count);
        }

        await _taskRepository.UpdateAsync(task, cancellationToken);
    }

    private async Task RetryAsync(ScannerCalibTask task, CancellationToken cancellationToken)
    {
        if (task.TriggerStatus == Domain.Enums.ScannerTriggerStatus.Failed)
        {
            var (success, error) = await _client.TriggerScanAsync(cancellationToken);
            if (success)
            {
                task.MarkTriggerRetried(DateTime.Now);
                _logger.LogInformation("扫描仪通知重试成功：批次 {BatchNo}", task.BatchNo);
            }
            else
            {
                task.MarkTriggerFailed(error ?? "重试通知失败", DateTime.Now);
            }

            await _taskRepository.UpdateAsync(task, cancellationToken);
            return;
        }

        if (task.FetchStatus == Domain.Enums.ScannerFetchStatus.Failed)
        {
            await FetchAndWriteAsync(task, cancellationToken);
            return;
        }

        if (task.WriteStatus == Domain.Enums.ScannerWriteStatus.Failed)
        {
            await WriteToCalibRecordAsync(task, cancellationToken);
        }
    }
}
