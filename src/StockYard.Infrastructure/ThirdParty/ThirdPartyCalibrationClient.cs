using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;
using StockYard.Application.Interfaces;
using StockYard.Application.Options;
using StockYard.Shared;

namespace StockYard.Infrastructure.ThirdParty;

/// <summary>
/// 第三方业务系统客户端实现。
/// </summary>
/// <remarks>
/// <para>原 WPF 代码：</para>
/// <list type="bullet">
///   <item>PUT {BusinessServerHost}/busStockUpdateTag/updateFlag/1，body 为数字 1，带 token。</item>
///   <item>GET {BusinessServerHost}/operationSys/selectOperationPileVOList，带 token。</item>
///   <item>响应判据为 code == 0。</item>
/// </list>
/// <para>所有异常都转成 (false, error) 返回，不向定时服务抛异常——上报失败不能中断作业。</para>
/// </remarks>
public sealed class ThirdPartyCalibrationClient : IThirdPartyCalibrationClient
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
    private readonly IThirdPartyTokenProvider _tokenProvider;

    /// <summary>创建客户端。</summary>
    public ThirdPartyCalibrationClient(
        IOptions<ScannerCalibrationOptions> options,
        IThirdPartyTokenProvider tokenProvider)
    {
        _options = options;
        _tokenProvider = tokenProvider;
    }

    /// <inheritdoc />
    public async Task<(bool Success, string? Error)> TriggerScanAsync(CancellationToken cancellationToken)
    {
        var options = _options.Value;
        if (!options.IsConfigured)
        {
            return (false, "第三方地址或 Token 未配置");
        }

        try
        {
            using var request = new HttpRequestMessage(
                HttpMethod.Put,
                BuildUrl(options.BaseUrl, options.TriggerPath))
            {
                Content = new StringContent("1", Encoding.UTF8, "application/json")
            };
            var tokenError = await ApplyTokenAsync(request, cancellationToken);
            if (tokenError is not null)
            {
                return (false, tokenError);
            }

            using var response = await SharedClient.SendAsync(request, cancellationToken);
            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                return (false, $"HTTP {(int)response.StatusCode}: {Trim(body)}");
            }

            var envelope = JsonSerializer.Deserialize<ThirdPartyResponseDto<object>>(body, JsonOptions);
            if (envelope is null)
            {
                return (false, "第三方响应为空或格式不正确");
            }

            return envelope.Success
                ? (true, null)
                : (false, $"code={envelope.Code}, message={envelope.Message}");
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return (false, "请求第三方超时");
        }
        catch (Exception ex)
        {
            return (false, ex.Message);
        }
    }

    /// <inheritdoc />
    public async Task<(IReadOnlyList<ThirdPartyPileDto>? Piles, string? Error)> GetPilesAsync(
        CancellationToken cancellationToken)
    {
        var options = _options.Value;
        if (!options.IsConfigured)
        {
            return (null, "第三方地址或 Token 未配置");
        }

        try
        {
            using var request = new HttpRequestMessage(
                HttpMethod.Get,
                BuildUrl(options.BaseUrl, options.PileListPath));
            var tokenError = await ApplyTokenAsync(request, cancellationToken);
            if (tokenError is not null)
            {
                return (null, tokenError);
            }

            using var response = await SharedClient.SendAsync(request, cancellationToken);
            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                return (null, $"HTTP {(int)response.StatusCode}: {Trim(body)}");
            }

            var envelope = JsonSerializer.Deserialize<ThirdPartyResponseDto<List<ThirdPartyPileDto>>>(body, JsonOptions);
            if (envelope is null)
            {
                return (null, "第三方响应为空或格式不正确");
            }
            if (!envelope.Success)
            {
                return (null, $"code={envelope.Code}, message={envelope.Message}");
            }

            return (envelope.Data ?? new List<ThirdPartyPileDto>(), null);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return (null, "请求第三方超时");
        }
        catch (Exception ex)
        {
            return (null, ex.Message);
        }
    }

    private static string BuildUrl(string baseUrl, string path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return baseUrl.TrimEnd('/');
        }

        return baseUrl.TrimEnd('/') + "/" + path.TrimStart('/');
    }

    private async Task<string?> ApplyTokenAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        var options = _options.Value;
        var token = await _tokenProvider.GetTokenAsync(cancellationToken);
        if (string.IsNullOrWhiteSpace(token))
        {
            return "未获取到第三方 Token，请检查 ScannerCalibration 的登录配置";
        }

        var scheme = string.IsNullOrWhiteSpace(options.TokenScheme) ? "Bearer" : options.TokenScheme.Trim();
        request.Headers.Authorization = new AuthenticationHeaderValue(scheme, token.Trim());
        return null;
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
