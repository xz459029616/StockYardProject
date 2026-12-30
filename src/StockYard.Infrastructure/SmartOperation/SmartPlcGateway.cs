using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using StackExchange.Redis;
using StockYard.Application.Interfaces;
using StockYard.Application.Options;
using StockYard.Shared;

namespace StockYard.Infrastructure.SmartOperation;

/// <summary>
/// 智能作业 PLC 通道：Redis 读取同步点位，HTTP OPC 分发服务写入点位。
/// </summary>
/// <remarks>
/// <para>修复了原 OpcClient.WriteNodes 忽略 HTTP 响应、恒返回 true 的问题；
/// 连接串来自配置，不再硬编码内网 IP 与密码。</para>
/// </remarks>
public sealed class SmartPlcGateway : ISmartPlcGateway, IDisposable
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true
    };

    private static readonly HttpClient SharedClient = new() { Timeout = TimeSpan.FromSeconds(10) };

    private readonly IOptions<SmartOperationOptions> _options;
    private readonly ILogger<SmartPlcGateway> _logger;
    private readonly Lazy<IConnectionMultiplexer?> _redis;

    /// <summary>创建网关。</summary>
    public SmartPlcGateway(IOptions<SmartOperationOptions> options, ILogger<SmartPlcGateway> logger)
    {
        _options = options;
        _logger = logger;
        _redis = new Lazy<IConnectionMultiplexer?>(ConnectRedis);
    }

    /// <inheritdoc />
    public async Task<string?> ReadTagAsync(string machineNo, string tagName, CancellationToken cancellationToken = default)
    {
        var database = GetDatabase();
        if (database is null)
        {
            return null;
        }

        try
        {
            var prefix = _options.Value.GetPrefix(machineNo);
            if (string.IsNullOrWhiteSpace(prefix))
            {
                return null;
            }

            var key = prefix.TrimEnd('.') + "." + tagName.TrimStart('.');
            var value = await database.StringGetAsync(key);
            return value.HasValue ? value.ToString() : null;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "读取 PLC Redis 点位失败：{MachineNo} {TagName}", machineNo, tagName);
            return null;
        }
    }

    /// <inheritdoc />
    public async Task<IReadOnlyDictionary<string, string>> ReadTagsAsync(
        string machineNo,
        IEnumerable<string> tagNames,
        CancellationToken cancellationToken = default)
    {
        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var tag in tagNames)
        {
            var value = await ReadTagAsync(machineNo, tag, cancellationToken);
            if (value is not null)
            {
                result[tag] = value;
            }
        }

        return result;
    }

    /// <inheritdoc />
    public async Task<(bool Success, string? Error)> WriteAsync(
        string machineNo,
        IReadOnlyList<SmartPlcTagDto> tags,
        CancellationToken cancellationToken = default)
    {
        if (tags.Count == 0)
        {
            return (false, "没有需要写入的点位");
        }

        var options = _options.Value;
        if (options.Simulation)
        {
            _logger.LogInformation("[仿真] 不写真实 PLC：机号={MachineNo} 点位={Count} 内容={Tags}",
                machineNo, tags.Count, JsonSerializer.Serialize(tags, JsonOptions));
            return (true, null);
        }

        if (string.IsNullOrWhiteSpace(options.PlcDistributionUrl))
        {
            return (false, "未配置 SmartOperation:PlcDistributionUrl，且未开启仿真模式");
        }

        try
        {
            var url = options.PlcDistributionUrl.TrimEnd('/') + "/distribute/distribute";
            using var content = new StringContent(JsonSerializer.Serialize(tags, JsonOptions), Encoding.UTF8, "application/json");
            using var response = await SharedClient.PostAsync(url, content, cancellationToken);
            var body = await response.Content.ReadAsStringAsync(cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                return (false, $"HTTP {(int)response.StatusCode}: {Truncate(body)}");
            }

            if (IsSuccessBody(body))
            {
                return (true, null);
            }

            return (false, $"分发服务返回失败：{Truncate(body)}");
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return (false, "PLC 分发服务请求超时");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "写入 PLC 分发服务异常：机号={MachineNo}", machineNo);
            return (false, ex.Message);
        }
    }

    /// <inheritdoc />
    public async Task<bool> CheckRedisAsync(CancellationToken cancellationToken = default)
    {
        var database = GetDatabase();
        if (database is null)
        {
            return false;
        }

        try
        {
            return await database.PingAsync() < TimeSpan.FromSeconds(2);
        }
        catch
        {
            return false;
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (_redis.IsValueCreated)
        {
            _redis.Value?.Dispose();
        }
    }

    private IDatabase? GetDatabase()
    {
        var multiplexer = _redis.Value;
        return multiplexer?.GetDatabase(_options.Value.RedisDatabase);
    }

#pragma warning disable CA1859 // Connect 接口返回 IConnectionMultiplexer，此处需要保留接口类型
    private IConnectionMultiplexer? ConnectRedis()
    {
        var connectionString = _options.Value.RedisConnectionString;
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            return null;
        }

        try
        {
            var config = ConfigurationOptions.Parse(connectionString);
            config.AbortOnConnectFail = false;
            config.ConnectTimeout = 2000;
            config.SyncTimeout = 2000;
            return ConnectionMultiplexer.Connect(config);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "智能作业 Redis 连接失败，信号轮询将跳过");
            return null;
        }
    }
#pragma warning restore CA1859

    private static bool IsSuccessBody(string body)
    {
        if (string.IsNullOrWhiteSpace(body))
        {
            return false;
        }

        var trimmed = body.Trim();
        if (trimmed.Equals("true", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        try
        {
            using var doc = JsonDocument.Parse(trimmed);
            var root = doc.RootElement;
            if (root.ValueKind == JsonValueKind.Object)
            {
                foreach (var key in new[] { "success", "ok" })
                {
                    if (root.TryGetProperty(key, out var flag) &&
                        (flag.ValueKind == JsonValueKind.True ||
                         (flag.ValueKind == JsonValueKind.Number && flag.TryGetInt32(out var flagValue) && flagValue == 1)))
                    {
                        return true;
                    }
                }

                if (root.TryGetProperty("code", out var code) &&
                    code.ValueKind == JsonValueKind.Number && code.TryGetInt32(out var codeValue) && codeValue == 0)
                {
                    return true;
                }
            }
        }
        catch (JsonException)
        {
            // 分发服务可能返回纯文本，按失败处理。
        }

        return false;
    }

    private static string Truncate(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return string.Empty;
        }

        return value.Length <= 300 ? value : value[..300];
    }
}
