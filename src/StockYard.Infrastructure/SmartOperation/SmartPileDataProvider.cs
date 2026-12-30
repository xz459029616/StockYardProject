using System.Globalization;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using StockYard.Application.Interfaces;
using StockYard.Application.Options;
using StockYard.Application.SmartOperation;
using StockYard.Shared;

namespace StockYard.Infrastructure.SmartOperation;

/// <summary>
/// 智能作业料堆数据提供者：优先第三方业务系统，不可用时回退到项目自带初始默认数据。
/// </summary>
public sealed class SmartPileDataProvider : ISmartPileDataProvider
{
    private static readonly HttpClient SharedClient = new() { Timeout = TimeSpan.FromSeconds(8) };
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    private readonly IOptions<SmartOperationOptions> _options;
    private readonly IThirdPartyTokenProvider _tokenProvider;
    private readonly ILogger<SmartPileDataProvider> _logger;
    private readonly Lazy<IReadOnlyList<SmartPileDto>> _demoPiles = new(SmartDemoPiles.Create);

    /// <summary>创建数据提供者。</summary>
    public SmartPileDataProvider(
        IOptions<SmartOperationOptions> options,
        IThirdPartyTokenProvider tokenProvider,
        ILogger<SmartPileDataProvider> logger)
    {
        _options = options;
        _tokenProvider = tokenProvider;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<(IReadOnlyList<SmartPileDto> Piles, string Source)> GetPilesAsync(
        CancellationToken cancellationToken = default)
    {
        var baseUrl = _options.Value.BusinessServerHost;
        if (string.IsNullOrWhiteSpace(baseUrl))
        {
            return (_demoPiles.Value, SmartDemoPiles.Source);
        }

        try
        {
            using var request = new HttpRequestMessage(
                HttpMethod.Get,
                baseUrl.TrimEnd('/') + "/operationSys/selectOperationPileVOList");
            await ApplyTokenAsync(request, cancellationToken);

            using var response = await SharedClient.SendAsync(request, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                return Fallback($"HTTP {(int)response.StatusCode}");
            }

            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            using var doc = JsonDocument.Parse(body);
            if (!doc.RootElement.TryGetProperty("data", out var dataElement) ||
                dataElement.ValueKind != JsonValueKind.Array)
            {
                return Fallback("第三方响应缺少 data 数组");
            }

            var piles = new List<SmartPileDto>();
            foreach (var item in dataElement.EnumerateArray())
            {
                var barCode = ReadString(item, "barCode");
                var code = ReadString(item, "code");
                if (string.IsNullOrWhiteSpace(barCode) || string.IsNullOrWhiteSpace(code))
                {
                    continue;
                }

                piles.Add(new SmartPileDto
                {
                    Code = code,
                    Name = ReadString(item, "name") is { Length: > 0 } name ? name : code,
                    BarCode = barCode,
                    StartStation = ReadDouble(item, "startStation"),
                    EndStation = ReadDouble(item, "endStation"),
                    Volume = ReadDouble(item, "volume"),
                    RealityQuantity = ReadDouble(item, "realityQuantity"),
                    Height = ReadDouble(item, "height"),
                    MaterialName = ReadMaterialName(item),
                    MaterialType = GuessMaterialType(barCode)
                });
            }

            if (piles.Count == 0)
            {
                return Fallback("第三方返回空料堆列表");
            }

            return (piles, "第三方业务系统");
        }
        catch (Exception ex)
        {
            return Fallback(ex.Message);
        }
    }

    /// <inheritdoc />
    public async Task<SmartHistoryRecordDto?> GetLatestRecordAsync(
        string pileCode,
        string machineNo,
        int operationCode,
        CancellationToken cancellationToken = default)
    {
        var records = await FetchRecordsAsync(pileCode, cancellationToken);
        return records
            .Where(r => r.OperationMode == operationCode && r.MachineNo.ToString(CultureInfo.InvariantCulture) == machineNo)
            .OrderByDescending(r => r.CreateTime)
            .FirstOrDefault();
    }

    /// <inheritdoc />
    public async Task<SmartHistoryRecordDto?> GetLastPileRecordAsync(
        string pileCode, CancellationToken cancellationToken = default)
    {
        var records = await FetchRecordsAsync(pileCode, cancellationToken);
        return records.OrderByDescending(r => r.CreateTime).FirstOrDefault();
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<SmartHistoryRecordDto>> GetLatestRecordsAsync(
        string pileCode,
        string machineNo,
        CancellationToken cancellationToken = default)
    {
        var records = await FetchRecordsAsync(pileCode, cancellationToken);
        return records
            .Where(r => r.OperationMode == 1 && r.MachineNo.ToString(CultureInfo.InvariantCulture) == machineNo)
            .OrderBy(r => r.LayerCount)
            .ToList();
    }

    /// <inheritdoc />
    public async Task<bool> IsSingleModeAsync(string pileCode, CancellationToken cancellationToken = default)
    {
        var baseUrl = _options.Value.BusinessServerHost;
        if (string.IsNullOrWhiteSpace(baseUrl))
        {
            return false;
        }

        try
        {
            var url = baseUrl.TrimEnd('/') +
                      $"/repDqlZyTzWzDataRecords/page?current=1&size=1&wcMs=0&ldCode={Uri.EscapeDataString(pileCode)}";
            using var request = new HttpRequestMessage(HttpMethod.Get, url);
            await ApplyTokenAsync(request, cancellationToken);

            using var response = await SharedClient.SendAsync(request, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                return false;
            }

            using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellationToken));
            if (!doc.RootElement.TryGetProperty("data", out var data) ||
                data.ValueKind != JsonValueKind.Object ||
                !data.TryGetProperty("records", out var records) ||
                records.ValueKind != JsonValueKind.Array)
            {
                return false;
            }

            var first = records.EnumerateArray().FirstOrDefault();
            if (first.ValueKind != JsonValueKind.Object)
            {
                return false;
            }

            // 与原版 GetLatestCheckModelByPileCode 一致：czMs==2 或 wcMs==0 视为单动
            return (int)ReadDouble(first, "czMs") == 2 || (int)ReadDouble(first, "wcMs") == 0;
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "判断料堆 {PileCode} 单动模式失败", pileCode);
            return false;
        }
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<SmartPoint3Dto>> GetReclaimingPointsAsync(
        string pileCode,
        CancellationToken cancellationToken = default)
    {
        var baseUrl = _options.Value.BusinessServerHost;
        if (string.IsNullOrWhiteSpace(baseUrl))
        {
            return Array.Empty<SmartPoint3Dto>();
        }

        try
        {
            using var request = new HttpRequestMessage(
                HttpMethod.Get,
                baseUrl.TrimEnd('/') + "/busStock/selectByPileCode/" + Uri.EscapeDataString(pileCode));
            await ApplyTokenAsync(request, cancellationToken);

            using var response = await SharedClient.SendAsync(request, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                return Array.Empty<SmartPoint3Dto>();
            }

            using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellationToken));
            if (!doc.RootElement.TryGetProperty("data", out var data) || data.ValueKind != JsonValueKind.Object)
            {
                return Array.Empty<SmartPoint3Dto>();
            }

            var text = ReadString(data, "reclaimingPoint") ?? ReadString(data, "stackingPoint");
            return SmartOperationRules.ParseStackingPoints(text);
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "获取料堆 {PileCode} 模型取料点失败", pileCode);
            return Array.Empty<SmartPoint3Dto>();
        }
    }

    private async Task<IReadOnlyList<SmartHistoryRecordDto>> FetchRecordsAsync(
        string pileCode,
        CancellationToken cancellationToken)
    {
        var baseUrl = _options.Value.BusinessServerHost;
        if (string.IsNullOrWhiteSpace(baseUrl))
        {
            return Array.Empty<SmartHistoryRecordDto>();
        }

        try
        {
            var url = baseUrl.TrimEnd('/') + "/operationSys/getLastRecordByLdCode/" + Uri.EscapeDataString(pileCode);
            using var request = new HttpRequestMessage(HttpMethod.Post, url)
            {
                Content = new StringContent(JsonSerializer.Serialize(pileCode, JsonOptions), Encoding.UTF8, "application/json")
            };
            await ApplyTokenAsync(request, cancellationToken);

            using var response = await SharedClient.SendAsync(request, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                return Array.Empty<SmartHistoryRecordDto>();
            }

            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            using var doc = JsonDocument.Parse(body);
            if (!doc.RootElement.TryGetProperty("data", out var data) || data.ValueKind != JsonValueKind.Array)
            {
                return Array.Empty<SmartHistoryRecordDto>();
            }

            var result = new List<SmartHistoryRecordDto>();
            foreach (var item in data.EnumerateArray())
            {
                var mode = (int)ReadDouble(item, "zyMs");
                var timeText = ReadString(item, "cfTime") ?? ReadString(item, "createTime");
                var createTime = DateTime.Now;
                if (!string.IsNullOrWhiteSpace(timeText) && DateTime.TryParse(timeText, out var parsed))
                {
                    createTime = parsed;
                }

                result.Add(new SmartHistoryRecordDto
                {
                    MachineNo = (int)ReadDouble(item, "dqljNo"),
                    OperationMode = mode,
                    OperationModeText = mode switch { 0 => "堆料", 1 => "取料", 2 => "远程单动", _ => "未知" },
                    XPosition = ReadDouble(item, "dqljZxWz"),
                    YPosition = ReadDouble(item, "dqljHzWz"),
                    ZPosition = ReadDouble(item, "dqljFyWz"),
                    StartAngle = ReadDouble(item, "csJd"),
                    EndAngle = ReadDouble(item, "zzJd"),
                    LayerCount = (int)ReadDouble(item, "zyCs"),
                    RotateDirection = (int)ReadDouble(item, "zhHzFx"),
                    XStartPosition = ReadDouble(item, "dlXZb"),
                    TotalStepDistance = ReadDouble(item, "totalBj"),
                    AlreadyStepDistance = ReadDouble(item, "alreadyBj"),
                    CreateTime = createTime
                });
            }

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "获取料堆 {PileCode} 历史记录失败", pileCode);
            return Array.Empty<SmartHistoryRecordDto>();
        }
    }

    private async Task ApplyTokenAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var token = await _tokenProvider.GetTokenAsync(cancellationToken);
        if (!string.IsNullOrWhiteSpace(token))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token.Trim());
        }
    }

    private (IReadOnlyList<SmartPileDto> Piles, string Source) Fallback(string reason)
    {
        _logger.LogWarning("第三方料堆数据不可用（{Reason}），回退到初始默认模型数据", reason);
        return (_demoPiles.Value, SmartDemoPiles.Source);
    }

    private static string? ReadString(JsonElement element, string name)
    {
        return element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;
    }

    private static double ReadDouble(JsonElement element, string name)
    {
        if (!element.TryGetProperty(name, out var value))
        {
            return 0;
        }

        return value.ValueKind switch
        {
            JsonValueKind.Number => value.GetDouble(),
            JsonValueKind.String when double.TryParse(value.GetString(), NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed) => parsed,
            _ => 0
        };
    }

    private static string ReadMaterialName(JsonElement element)
    {
        if (element.TryGetProperty("operationMaterialVO", out var vo) &&
            vo.ValueKind == JsonValueKind.Object &&
            ReadString(vo, "name") is { Length: > 0 } name)
        {
            return name;
        }

        return ReadString(element, "materialName") ?? "未知物料";
    }

    private static string GuessMaterialType(string barCode)
    {
        return SmartOperationRules.MaterialConfigs.FirstOrDefault(m =>
            string.Equals(m.BarCode, barCode, StringComparison.OrdinalIgnoreCase)).BarCode switch
        {
            "A" or "C1" or "C2" or "E" => "定点堆",
            "B" => "球矿",
            _ => "通用"
        };
    }
}
