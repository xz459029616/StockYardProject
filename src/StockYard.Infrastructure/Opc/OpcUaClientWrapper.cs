using System.Collections.Concurrent;
using System.Threading.Channels;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Opc.Ua;
using Opc.Ua.Client;
using Opc.Ua.Configuration;
using StockYard.Infrastructure.Opc;

namespace StockYard.Infrastructure.Opc;

/// <summary>
/// OPC UA 客户端封装。
/// </summary>
/// <remarks>
/// <para><strong>设计要点</strong></para>
/// <list type="bullet">
///   <item><strong>会话复用</strong>：读、写、订阅共用同一个 <see cref="Session"/>，不每次调用重建连接。
///   原 WPF 实现中 <c>BStockOPCClient</c> 为静态单例，且高频读取时反复建会话，这里改为长连接 + 复用。</item>
///   <item><strong>回调只做投递</strong>：OPC 接收线程上的回调只把数据放进队列，耗时处理交给后台消费者。
///   直接在回调里做业务会阻塞 OPC 接收循环，导致数据丢包甚至会话超时。</item>
///   <item><strong>依赖倒置</strong>：注册为 DI 单例而非静态类，便于注入日志、便于测试替换。</item>
/// </list>
/// <para><strong>版本说明</strong>：基于 OPCFoundation.NetStandard.Opc.Ua.Client 1.5.376.213。
/// 该版本的订阅采用 <see cref="Subscription"/> + <c>AddItem</c> 模式，
/// 通知数据通过 <see cref="MonitoredItem.Notification"/> 事件回调获取（参数为 <c>MonitoredItemNotificationEventArgs</c>）。</para>
/// </remarks>
public sealed class OpcUaClientWrapper : IDisposable
{
    private readonly OpcUaOptions _options;
    private readonly ILogger<OpcUaClientWrapper> _logger;
    private readonly SemaphoreSlim _connectLock = new(1, 1);

    private Session? _session;
    private readonly ConcurrentDictionary<string, Subscription> _subscriptions = new(StringComparer.Ordinal);
    private readonly ConcurrentDictionary<string, ConcurrentQueue<OpcDataChange>> _queues = new(StringComparer.Ordinal);
    private bool _disposed;

    /// <summary>构造 OPC UA 客户端封装。</summary>
    /// <param name="options">连接配置（由 DI 绑定自配置节 OpcUa）。</param>
    /// <param name="logger">日志记录器。</param>
    public OpcUaClientWrapper(IOptions<OpcUaOptions> options, ILogger<OpcUaClientWrapper> logger)
    {
        _options = options.Value;
        _logger = logger;
    }

    /// <summary>会话是否已建立且处于连接状态。</summary>
    public bool IsConnected => _session is { Connected: true };

    /// <summary>
    /// 数据变更通道。OPC 回调线程只负责投递，实际消费在后台服务中进行。
    /// </summary>
    public ChannelReader<OpcDataChange> DataChannel => _channel.Reader;

    private readonly Channel<OpcDataChange> _channel =
        Channel.CreateBounded<OpcDataChange>(new BoundedChannelOptions(10_000)
        {
            FullMode = BoundedChannelFullMode.DropOldest
        });

    /// <summary>
    /// 建立会话。等价于 <see cref="EnsureConnectedAsync"/>，保留此方法名以便调用方语义更清晰。
    /// </summary>
    /// <param name="cancellationToken">取消令牌。</param>
    public Task ConnectAsync(CancellationToken cancellationToken = default) => EnsureConnectedAsync(cancellationToken);

    /// <summary>
    /// 断开连接。等价于 <see cref="Disconnect"/>，保留异步签名以便与后台服务生命周期统一。
    /// </summary>
    /// <param name="cancellationToken">取消令牌。</param>
    public Task DisconnectAsync(CancellationToken cancellationToken = default)
    {
        Disconnect();
        return Task.CompletedTask;
    }

    /// <summary>
    /// 确保会话已建立。未连接时尝试建立，已连接时直接返回。
    /// </summary>
    /// <param name="cancellationToken">取消令牌。</param>
    public async Task EnsureConnectedAsync(CancellationToken cancellationToken = default)
    {
        if (IsConnected)
        {
            return;
        }

        await _connectLock.WaitAsync(cancellationToken);
        try
        {
            if (IsConnected)
            {
                return;
            }

            await CreateSessionAsync(cancellationToken);
        }
        finally
        {
            _connectLock.Release();
        }
    }

    private async Task CreateSessionAsync(CancellationToken cancellationToken)
    {
        var configuration = new ApplicationConfiguration
        {
            ApplicationName = _options.ApplicationName,
            ApplicationUri = _options.ApplicationUri,
            ApplicationType = ApplicationType.Client,
            SecurityConfiguration = new SecurityConfiguration
            {
                ApplicationCertificate = new CertificateIdentifier { StoreType = CertificateStoreType.Directory, StorePath = _options.CertificateStorePath, SubjectName = _options.ApplicationName },
                TrustedIssuerCertificates = new CertificateTrustList { StoreType = CertificateStoreType.Directory, StorePath = _options.CertificateStorePath },
                TrustedPeerCertificates = new CertificateTrustList { StoreType = CertificateStoreType.Directory, StorePath = _options.CertificateStorePath },
                RejectedCertificateStore = new CertificateTrustList { StoreType = CertificateStoreType.Directory, StorePath = _options.CertificateStorePath },
                AutoAcceptUntrustedCertificates = true,
                RejectSHA1SignedCertificates = false,
                MinimumCertificateKeySize = 2048
            },
            TransportConfigurations = new TransportConfigurationCollection(),
            TransportQuotas = new TransportQuotas { OperationTimeout = _options.OperationTimeout },
            ClientConfiguration = new ClientConfiguration { DefaultSessionTimeout = _options.SessionTimeout },
            DisableHiResClock = false
        };

        await configuration.Validate(ApplicationType.Client);

        // EndpointDescription 用于描述服务端端点；ConfiguredEndpoint 才是建立会话所需的包装。
        var endpointDescription = new EndpointDescription(_options.EndpointUrl)
        {
            SecurityMode = MessageSecurityMode.None,
            SecurityPolicyUri = SecurityPolicies.None
        };

        var endpointConfiguration = EndpointConfiguration.Create(configuration);
        var configuredEndpoint = new ConfiguredEndpoint(null, endpointDescription, endpointConfiguration);

        _session = await Session.Create(
            configuration,
            configuredEndpoint,
            updateBeforeConnect: false,
            sessionName: _options.ApplicationName,
            sessionTimeout: (uint)_options.SessionTimeout,
            identity: new UserIdentity(new AnonymousIdentityToken()),
            preferredLocales: null,
            ct: cancellationToken);

        _logger.LogInformation("OPC UA 会话已建立：{Endpoint}", _options.EndpointUrl);
    }

    /// <summary>
    /// 读取单个点位值。
    /// </summary>
    /// <param name="tagName">点位名称。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>读取到的值；失败返回 null。</returns>
    public async Task<object?> ReadNodeAsync(string tagName, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(tagName))
        {
            return null;
        }

        try
        {
            await EnsureConnectedAsync(cancellationToken);
            var value = await _session!.ReadValueAsync(BuildNodeId(tagName), cancellationToken);
            return value?.Value;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "读取 OPC UA 点位失败：{Tag}", tagName);
            return null;
        }
    }

    /// <summary>
    /// 批量读取点位值。批量读取可显著降低网络往返次数，是高频采集的关键优化。
    /// </summary>
    /// <param name="tagNames">点位名称集合。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>点位名与值的字典；失败的点位不出现在结果中。</returns>
    public async Task<Dictionary<string, object?>> ReadNodesAsync(
        IEnumerable<string> tagNames,
        CancellationToken cancellationToken = default)
    {
        var result = new Dictionary<string, object?>(StringComparer.Ordinal);
        var tags = tagNames.Where(t => !string.IsNullOrWhiteSpace(t)).Distinct(StringComparer.Ordinal).ToList();
        if (tags.Count == 0)
        {
            return result;
        }

        try
        {
            await EnsureConnectedAsync(cancellationToken);

            var nodeIds = new List<NodeId>(tags.Count);
            foreach (var tag in tags)
            {
                nodeIds.Add(BuildNodeId(tag));
            }

            // 该版本的批量读取签名为 ReadValuesAsync(IList<NodeId>, CancellationToken)，
            // 返回 (DataValueCollection, IList<ServiceResult>) 元组。
            var (values, errors) = await _session!.ReadValuesAsync(nodeIds, cancellationToken);
            for (var i = 0; i < tags.Count && i < values.Count; i++)
            {
                result[tags[i]] = values[i]?.Value;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "批量读取 OPC UA 点位失败，共 {Count} 个点位", tags.Count);
        }

        return result;
    }

    /// <summary>
    /// 写入点位值。
    /// </summary>
    /// <param name="tagName">点位名称。</param>
    /// <param name="value">要写入的值。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>写入是否成功。</returns>
    public async Task<bool> WriteNodeAsync(string tagName, object? value, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(tagName))
        {
            return false;
        }

        try
        {
            await EnsureConnectedAsync(cancellationToken);

            var nodeId = BuildNodeId(tagName);
            var variant = new WriteValue
            {
                NodeId = nodeId,
                AttributeId = Attributes.Value,
                Value = new DataValue(new Variant(value))
            };

            // 该版本 Session 未提供 WriteValuesAsync 便捷方法，使用底层写入接口。
            var response = await _session!.WriteAsync(
                new RequestHeader { Timestamp = DateTime.UtcNow, RequestHandle = 0 },
                new WriteValueCollection { variant },
                cancellationToken);

            var statusCode = response.Results.Count > 0 ? response.Results[0] : StatusCodes.Good;
            if (StatusCode.IsGood(statusCode))
            {
                return true;
            }

            _logger.LogWarning("写入 OPC UA 点位返回异常状态：{Tag} {Status}", tagName, statusCode);
            return false;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "写入 OPC UA 点位失败：{Tag}", tagName);
            return false;
        }
    }

    /// <summary>
    /// 订阅点位变更。
    /// </summary>
    /// <param name="key">订阅分组键，用于后续移除订阅。</param>
    /// <param name="tagNames">点位名称集合。</param>
    /// <param name="onChange">
    /// 数据变更回调。<b>回调运行在 OPC 接收线程上，实现方必须快速返回</b>。
    /// 若回调内部有耗时操作，应改为只调用 <see cref="DataChannel"/> 消费端。
    /// </param>
    /// <param name="cancellationToken">取消令牌。</param>
    public async Task SubscribeAsync(
        string key,
        IEnumerable<string> tagNames,
        Action<OpcDataChange> onChange,
        CancellationToken cancellationToken = default)
    {
        await SubscribeCoreAsync(key, tagNames, onChange, cancellationToken);
    }

    /// <summary>
    /// 订阅点位变更，数据统一投递到 <see cref="DataChannel"/>。
    /// </summary>
    /// <remarks>
    /// <b>推荐使用此重载</b>：回调线程只做投递，耗时处理由后台服务消费，
    /// 避免阻塞 OPC 接收循环导致丢包。
    /// </remarks>
    /// <param name="key">订阅分组键。</param>
    /// <param name="tagNames">点位名称集合。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    public Task SubscribeAsync(string key, IEnumerable<string> tagNames, CancellationToken cancellationToken = default)
        => SubscribeCoreAsync(key, tagNames, null, cancellationToken);

    private async Task SubscribeCoreAsync(
        string key,
        IEnumerable<string> tagNames,
        Action<OpcDataChange>? onChange,
        CancellationToken cancellationToken)
    {
        var tags = tagNames.Where(t => !string.IsNullOrWhiteSpace(t)).Distinct(StringComparer.Ordinal).ToList();
        if (tags.Count == 0)
        {
            return;
        }

        await EnsureConnectedAsync(cancellationToken);

        if (_subscriptions.TryGetValue(key, out var existing))
        {
            _session!.RemoveSubscription(existing);
            _subscriptions.TryRemove(key, out _);
        }

        // 该版本的 Subscription.Session 为 internal setter，无法直接赋值。
        // 正确做法：用 session.DefaultSubscription 作模板复制构造——模板内部已绑定 Session，
        // 复制出来的实例会继承该关联，AddItem 后再由 Session.AddSubscription 注册到服务端。
        var session = _session;
        if (session is null)
        {
            _logger.LogWarning("OPC UA 会话尚未建立，跳过订阅：{Key}", key);
            return;
        }

        var subscription = new Subscription(session.DefaultSubscription)
        {
            DisplayName = key,
            PublishingInterval = _options.SubscriptionIntervalMs,
            PublishingEnabled = true,
            TimestampsToReturn = TimestampsToReturn.Both
        };

        foreach (var tag in tags)
        {
            // MonitoredItem.Subscription 同为 internal setter，通过 subscription.AddItem() 建立关联。
            var monitoredItem = new MonitoredItem
            {
                DisplayName = tag,
                StartNodeId = BuildNodeId(tag),
                AttributeId = Attributes.Value,
                SamplingInterval = _options.SubscriptionIntervalMs,
                QueueSize = 10,
                DiscardOldest = true
            };

            // 该版本的变更通知通过 MonitoredItem.Notification 事件获取，
            // 回调参数为 MonitoredItemNotificationEventArgs，其中 NotificationValue 是 IEncodeable，
            // 需解码为 MonitoredItemNotification 才能取出数据值。
            monitoredItem.Notification += (monitored, args) =>
            {
                // 回调线程只做"投递"，耗时处理交给后台服务，避免阻塞 OPC 接收循环。
                foreach (var value in DecodeNotification(args.NotificationValue))
                {
                    var change = new OpcDataChange
                    {
                        Key = key,
                        Tag = tag,
                        Value = value.Value?.Value,
                        SourceTimestamp = value.Value?.SourceTimestamp ?? DateTime.UtcNow,
                        StatusCode = value.Value?.StatusCode ?? StatusCodes.BadUnexpectedError
                    };

                    if (onChange is not null)
                    {
                        onChange(change);
                    }
                    else
                    {
                        _channel.Writer.TryWrite(change);
                    }
                }
            };

            subscription.AddItem(monitoredItem);
        }

        session.AddSubscription(subscription);
        await subscription.CreateAsync(cancellationToken);
        _subscriptions[key] = subscription;

        _logger.LogInformation("OPC UA 订阅已建立：{Key}，共 {Count} 个点位", key, tags.Count);
    }

    /// <summary>
    /// 将通知负载解码为监控项通知集合。
    /// </summary>
    /// <remarks>
    /// 该版本的 <c>MonitoredItemNotificationEventArgs.NotificationValue</c> 类型为 <see cref="IEncodeable"/>，
    /// 实际运行时可能是：
    /// <list type="bullet">
    ///   <item><see cref="MonitoredItemNotification"/> —— 单条通知；</item>
    ///   <item><see cref="ExtensionObject"/> 的集合 —— 批量通知，需取其 <c>Body</c>。</item>
    /// </list>
    /// 因此这里做运行时类型判定，避免依赖具体泛型签名。
    /// </remarks>
    /// <param name="notificationValue">原始通知负载。</param>
    /// <returns>解码后的监控项通知列表；无法解码时返回空集合。</returns>
    private static IReadOnlyList<MonitoredItemNotification> DecodeNotification(IEncodeable? notificationValue)
    {
        if (notificationValue is null)
        {
            return Array.Empty<MonitoredItemNotification>();
        }

        // 单条通知
        if (notificationValue is MonitoredItemNotification single)
        {
            return new[] { single };
        }

        var result = new List<MonitoredItemNotification>();

        // 批量通知：ExtensionObject 集合
        if (notificationValue is System.Collections.IEnumerable enumerable)
        {
            foreach (var item in enumerable)
            {
                if (item is MonitoredItemNotification direct)
                {
                    result.Add(direct);
                    continue;
                }

                if (item is ExtensionObject extension && extension.Body is MonitoredItemNotification body)
                {
                    result.Add(body);
                }
            }
        }

        return result;
    }

    /// <summary>
    /// 移除订阅。
    /// </summary>
    /// <param name="key">订阅分组键。</param>
    public void RemoveSubscription(string key)
    {
        if (_subscriptions.TryRemove(key, out var subscription))
        {
            try
            {
                _session?.RemoveSubscription(subscription);
                _logger.LogInformation("OPC UA 订阅已移除：{Key}", key);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "移除 OPC UA 订阅异常：{Key}", key);
            }
        }
    }

    /// <summary>断开连接并释放资源。</summary>
    public void Disconnect()
    {
        try
        {
            foreach (var subscription in _subscriptions.Values)
            {
                _session?.RemoveSubscription(subscription);
            }

            _subscriptions.Clear();
            _session?.Close();
            _session?.Dispose();
            _session = null;
            _logger.LogInformation("OPC UA 会话已断开");
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "断开 OPC UA 会话异常");
        }
    }

    /// <summary>释放资源。</summary>
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        Disconnect();
        _connectLock.Dispose();
    }

    /// <summary>
    /// 根据点位名构造节点标识。点位名即节点标识字符串。
    /// </summary>
    /// <param name="tagName">点位名称。</param>
    /// <returns>节点标识。</returns>
    private static NodeId BuildNodeId(string tagName) => new(tagName);
}

/// <summary>一次 OPC UA 数据变更。</summary>
public sealed class OpcDataChange
{
    /// <summary>订阅分组键。</summary>
    public string Key { get; init; } = string.Empty;

    /// <summary>点位名称。</summary>
    public string Tag { get; init; } = string.Empty;

    /// <summary>点位值。</summary>
    public object? Value { get; init; }

    /// <summary>源时间戳。</summary>
    public DateTime SourceTimestamp { get; init; }

    /// <summary>状态码。</summary>
    public StatusCode StatusCode { get; init; }
}
