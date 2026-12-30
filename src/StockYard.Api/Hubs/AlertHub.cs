using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace StockYard.Api.Hubs;

/// <summary>
/// 物料预警实时推送 Hub。
/// </summary>
/// <remarks>
/// <para><strong>用途</strong>：物料充足性预警产生后，通过 SignalR 主动推送到看板，
/// 避免前端轮询造成的延迟与无效请求。</para>
/// <para><strong>推送内容</strong>：预警对象数组，含堆号、当前吨位、日均消耗、可支撑天数与预警级别。
/// 前端按级别决定展示顺序——红色预警必须置顶且不可折叠。</para>
/// <para><strong>与轮询的关系</strong>：SignalR 是主通道，轮询是兜底。
/// 若车间网络不通导致 WebSocket 断开，前端应退化为 60 秒轮询，功能不能因此失效。</para>
/// </remarks>
[Authorize]
public sealed class AlertHub : Hub
{
    /// <summary>预警推送的方法名，前端通过此名注册接收回调。</summary>
    public const string ReceiveMethod = "ReceiveMaterialAlerts";

    /// <summary>
    /// 智能建议中心推送的方法名。与物料预警分不同方法，
    /// 前端可各自订阅——只看预警的页面不必处理建议载荷。
    /// </summary>
    public const string ReceiveAdviceMethod = "ReceiveSmartAdvices";

    private readonly ILogger<AlertHub> _logger;

    /// <summary>构造预警 Hub。</summary>
    public AlertHub(ILogger<AlertHub> logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// 建立连接时记录客户端，便于运维排查连接数与断连情况。
    /// </summary>
    public override Task OnConnectedAsync()
    {
        _logger.LogInformation("预警客户端已连接：{ConnectionId}", Context.ConnectionId);
        return base.OnConnectedAsync();
    }

    /// <summary>
    /// 断开连接时记录日志。断连是常见现象（页面刷新、网络波动），不应视为异常。
    /// </summary>
    public override Task OnDisconnectedAsync(Exception? exception)
    {
        if (exception is not null)
        {
            _logger.LogWarning(exception, "预警客户端异常断开：{ConnectionId}", Context.ConnectionId);
        }
        else
        {
            _logger.LogInformation("预警客户端正常断开：{ConnectionId}", Context.ConnectionId);
        }

        return base.OnDisconnectedAsync(exception);
    }
}
