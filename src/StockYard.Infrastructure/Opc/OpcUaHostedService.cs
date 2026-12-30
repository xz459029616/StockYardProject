using System.Threading.Channels;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace StockYard.Infrastructure.Opc;

/// <summary>
/// OPC UA 后台服务：管理连接生命周期并消费订阅数据队列。
/// </summary>
/// <remarks>
/// <para>职责：</para>
/// <list type="bullet">
///   <item>启动时建立 OPC UA 会话；断线时按配置的间隔自动重连（现场网络抖动是常态）。</item>
///   <item>消费 <see cref="OpcUaClientWrapper.DataChannel"/> 中的数据，交给注册的处理器，
///   把"OPC 回调线程"与"业务处理"彻底解耦。</item>
///   <item>应用停止时优雅断开连接。</item>
/// </list>
/// </remarks>
public class OpcUaHostedService : BackgroundService
{
    private readonly OpcUaClientWrapper _client;
    private readonly OpcUaOptions _options;
    private readonly ILogger<OpcUaHostedService> _logger;

    /// <summary>数据处理器（由 API 层注册，用于把 OPC 数据推送到 SignalR 等）。</summary>
    private readonly IEnumerable<IOpcDataHandler> _handlers;

    /// <summary>创建 OPC UA 后台服务。</summary>
    /// <param name="client">OPC UA 客户端封装。</param>
    /// <param name="options">连接配置。</param>
    /// <param name="handlers">数据处理器集合。</param>
    /// <param name="logger">日志器。</param>
    public OpcUaHostedService(
        OpcUaClientWrapper client,
        IOptions<OpcUaOptions> options,
        IEnumerable<IOpcDataHandler> handlers,
        ILogger<OpcUaHostedService> logger)
    {
        _client = client;
        _options = options.Value;
        _handlers = handlers;
        _logger = logger;
    }

    /// <inheritdoc />
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_options.Enabled)
        {
            _logger.LogInformation("OPC UA 未启用（OpcUa:Enabled=false），后台服务跳过连接。");
            return;
        }

        // 连接守护：断线自动重连。
        _ = Task.Run(() => MaintainConnectionAsync(stoppingToken), CancellationToken.None);

        // 消费订阅数据队列。
        await ConsumeAsync(stoppingToken);
    }

    /// <summary>
    /// 保持连接：失败则按间隔重试。
    /// </summary>
    private async Task MaintainConnectionAsync(CancellationToken stoppingToken)
    {
        var delaySeconds = _options.ReconnectDelaySeconds < 1 ? 5 : _options.ReconnectDelaySeconds;

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                if (!_client.IsConnected)
                {
                    await _client.ConnectAsync(stoppingToken);
                }

                await Task.Delay(TimeSpan.FromSeconds(delaySeconds), stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "OPC UA 连接异常，{Delay}s 后重试。", delaySeconds);
                try
                {
                    await Task.Delay(TimeSpan.FromSeconds(delaySeconds), stoppingToken);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
            }
        }
    }

    /// <summary>
    /// 消费 OPC 数据队列并分发给处理器。
    /// </summary>
    private async Task ConsumeAsync(CancellationToken stoppingToken)
    {
        var reader = _client.DataChannel;

        try
        {
            await foreach (var change in reader.ReadAllAsync(stoppingToken))
            {
                foreach (var handler in _handlers)
                {
                    try
                    {
                        await handler.HandleAsync(change, stoppingToken);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "OPC 数据处理异常：{Tag}", change.Tag);
                    }
                }
            }
        }
        catch (OperationCanceledException)
        {
            // 正常退出。
        }
    }

    /// <inheritdoc />
    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        try
        {
            await _client.DisconnectAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "断开 OPC UA 连接时发生异常。");
        }

        await base.StopAsync(cancellationToken);
    }
}

/// <summary>
/// OPC UA 数据处理器抽象。
/// </summary>
public interface IOpcDataHandler
{
    /// <summary>
    /// 处理一条 OPC UA 数据变化。
    /// </summary>
    /// <param name="change">数据变化。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    Task HandleAsync(OpcDataChange change, CancellationToken cancellationToken);
}
