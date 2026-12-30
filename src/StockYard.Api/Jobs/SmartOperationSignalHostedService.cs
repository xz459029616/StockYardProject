using Microsoft.Extensions.Options;
using StockYard.Application.Options;
using StockYard.Application.SmartOperation;

namespace StockYard.Api.Jobs;

/// <summary>
/// 智能作业 PLC 信号检测后台服务：按配置间隔轮询 Redis 上升沿并触发料堆调度。
/// </summary>
/// <remarks>
/// <para>原实现使用实例字段 Timer 且静态锁只初始化首个实例，存在多实例与释放不可靠的问题；
/// 这里使用标准 BackgroundService，随应用生命周期启停。</para>
/// </remarks>
public sealed class SmartOperationSignalHostedService : BackgroundService
{
    private readonly SmartOperationService _service;
    private readonly IOptions<SmartOperationOptions> _options;
    private readonly ILogger<SmartOperationSignalHostedService> _logger;

    /// <summary>创建后台服务。</summary>
    public SmartOperationSignalHostedService(
        SmartOperationService service,
        IOptions<SmartOperationOptions> options,
        ILogger<SmartOperationSignalHostedService> logger)
    {
        _service = service;
        _options = options;
        _logger = logger;
    }

    /// <inheritdoc />
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_options.Value.Enabled)
        {
            _logger.LogInformation("智能作业 PLC 信号轮询未启用（SmartOperation:Enabled=false）");
            return;
        }

        if (_options.Value.Simulation)
        {
            _logger.LogInformation("智能作业处于仿真模式，跳过 PLC 信号轮询");
            return;
        }

        var interval = Math.Max(500, _options.Value.SignalPollIntervalMs);
        _logger.LogInformation("智能作业 PLC 信号轮询已启动，间隔 {Interval} ms", interval);

        using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(interval));
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await _service.DetectSignalChangesAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "智能作业 PLC 信号检测异常，下一轮继续");
            }

            try
            {
                await timer.WaitForNextTickAsync(stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }
}
