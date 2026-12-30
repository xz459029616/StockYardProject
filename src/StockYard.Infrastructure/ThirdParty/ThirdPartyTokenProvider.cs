using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using StockYard.Application.Interfaces;
using StockYard.Application.Options;
using StockYard.Shared;

namespace StockYard.Infrastructure.ThirdParty;

/// <summary>
/// 第三方权限服务器 Token 提供器（全局单例）。
/// </summary>
/// <remarks>
/// <para>原 WPF 登录逻辑：用户名 + AES 加密后的密码 + scope=server，
/// Basic 认证头 dGVzdDp0ZXN0，POST /auth/oauth2/token?grant_type=password，
/// 取返回的 access_token 作为全局 Token。</para>
/// <para>服务端每 11 小时定时刷新；并发调用由 SemaphoreSlim 串行化，只发一次登录请求。</para>
/// </remarks>
public sealed class ThirdPartyTokenProvider : IThirdPartyTokenProvider
{
    private static readonly HttpClient SharedClient = new()
    {
        Timeout = TimeSpan.FromSeconds(30)
    };

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly IOptions<ScannerCalibrationOptions> _options;
    private readonly ILogger<ThirdPartyTokenProvider> _logger;
    private readonly SemaphoreSlim _semaphore = new(1, 1);

    private string? _token;
    private DateTime _expiresAt = DateTime.MinValue;

    /// <summary>创建 Token 提供器。</summary>
    public ThirdPartyTokenProvider(
        IOptions<ScannerCalibrationOptions> options,
        ILogger<ThirdPartyTokenProvider> logger)
    {
        _options = options;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<string?> GetTokenAsync(CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        if (!string.IsNullOrWhiteSpace(_token) && now < _expiresAt)
        {
            return _token;
        }

        var options = _options.Value;
        if (!options.CanAutoLogin)
        {
            // 没有自动登录配置时退回静态 Token（老配置兼容）。
            return string.IsNullOrWhiteSpace(options.Token) ? null : options.Token;
        }

        await RefreshCoreAsync(force: false, cancellationToken);
        return _token ?? (string.IsNullOrWhiteSpace(options.Token) ? null : options.Token);
    }

    /// <inheritdoc />
    public Task<bool> RefreshAsync(CancellationToken cancellationToken = default)
        => RefreshCoreAsync(force: true, cancellationToken);

    private async Task<bool> RefreshCoreAsync(bool force, CancellationToken cancellationToken)
    {
        var options = _options.Value;
        if (!options.CanAutoLogin)
        {
            _logger.LogWarning("第三方 Token 刷新跳过：BaseServerHost / LoginName / LoginPassword 未配置完整。");
            return false;
        }

        await _semaphore.WaitAsync(cancellationToken);
        try
        {
            var now = DateTime.UtcNow;
            if (!force && !string.IsNullOrWhiteSpace(_token) && now < _expiresAt)
            {
                return true;
            }

            var encryptedPassword = WpfAesHelper.Encrypt(options.LoginPassword, options.AesKey, options.AesIv);
            var url = BuildTokenUrl(options);

            // 原 WPF HttpPostDic 不做 URL 编码，这里保持一致：
            // 服务端按 x-www-form-urlencoded 解析，末尾的 '=' 属于密码值的一部分。
            var body = string.Join(
                "&",
                "username=" + options.LoginName,
                "password=" + encryptedPassword,
                "scope=" + options.Scope);

            using var request = new HttpRequestMessage(HttpMethod.Post, url)
            {
                Content = new StringContent(body, Encoding.UTF8, "application/x-www-form-urlencoded")
            };
            request.Headers.Authorization = new AuthenticationHeaderValue("Basic", options.BasicAuthorization);

            using var response = await SharedClient.SendAsync(request, cancellationToken);
            var responseBody = await response.Content.ReadAsStringAsync(cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning(
                    "第三方 Token 刷新失败：HTTP {Status}，响应 {Body}",
                    (int)response.StatusCode,
                    Trim(responseBody));
                return false;
            }

            var tokenInfo = JsonSerializer.Deserialize<ThirdPartyTokenDto>(responseBody, JsonOptions);
            if (tokenInfo is null || string.IsNullOrWhiteSpace(tokenInfo.AccessToken))
            {
                _logger.LogWarning("第三方 Token 刷新失败：响应中没有 access_token。响应 {Body}", Trim(responseBody));
                return false;
            }

            _token = tokenInfo.AccessToken;

            // 服务端若返回 expires_in，以更早的到期时间为准；没有则按配置的 11 小时。
            var configuredLifetime = TimeSpan.FromHours(Math.Max(1, options.TokenRefreshHours));
            var serverLifetime = tokenInfo.ExpiresIn > 0
                ? TimeSpan.FromSeconds(tokenInfo.ExpiresIn)
                : configuredLifetime;
            _expiresAt = DateTime.UtcNow + (serverLifetime < configuredLifetime ? serverLifetime : configuredLifetime);

            _logger.LogInformation(
                "第三方 Token 已刷新：用户 {User}，有效期至 {ExpiresAt:yyyy-MM-dd HH:mm:ss}。",
                options.LoginName,
                _expiresAt.ToLocalTime());
            return true;
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            _logger.LogWarning("第三方 Token 刷新超时。");
            return false;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "第三方 Token 刷新异常。");
            return false;
        }
        finally
        {
            _semaphore.Release();
        }
    }

    private static string BuildTokenUrl(ScannerCalibrationOptions options)
    {
        var path = options.TokenPath.TrimStart('/');
        return options.BaseServerHost.TrimEnd('/') + "/" + path;
    }

    private static string Trim(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return string.Empty;
        }

        return value.Length <= 512 ? value : value[..512];
    }
}
