using System.Text.Json.Serialization;

namespace StockYard.Shared;

/// <summary>
/// 第三方业务系统统一响应信封。
/// </summary>
/// <remarks>
/// 原 WPF 用 Json.NET 反序列化 dto.Response，判据是 code == 0。
/// 这里保持同样的字段名和判据，避免新旧系统行为不一致。
/// </remarks>
public class ThirdPartyResponseDto<T>
{
    /// <summary>返回码，0 表示成功。</summary>
    [JsonPropertyName("code")]
    public int Code { get; set; }

    /// <summary>返回消息。</summary>
    [JsonPropertyName("message")]
    public string? Message { get; set; }

    /// <summary>业务数据。</summary>
    [JsonPropertyName("data")]
    public T? Data { get; set; }

    /// <summary>是否成功。</summary>
    [JsonIgnore]
    public bool Success => Code == 0;
}

/// <summary>
/// 第三方料堆主数据（对应原 WPF BasePile）。
/// </summary>
public class ThirdPartyPileDto
{
    [JsonPropertyName("id")]
    public string? Id { get; set; }

    [JsonPropertyName("warehouseId")]
    public int WarehouseId { get; set; }

    [JsonPropertyName("barCode")]
    public string? BarCode { get; set; }

    /// <summary>料堆编码，映射为 calib_record.pile_no。</summary>
    [JsonPropertyName("code")]
    public string? Code { get; set; }

    [JsonPropertyName("name")]
    public string? Name { get; set; }

    /// <summary>物料批号。</summary>
    [JsonPropertyName("batchcode")]
    public string? BatchCode { get; set; }

    [JsonPropertyName("startStation")]
    public float StartStation { get; set; }

    [JsonPropertyName("endStation")]
    public float EndStation { get; set; }

    /// <summary>体积（m³），映射为 calib_record.volume。</summary>
    [JsonPropertyName("volume")]
    public float Volume { get; set; }

    /// <summary>库存吨位（t），映射为 calib_record.tonnage。</summary>
    [JsonPropertyName("realityQuantity")]
    public float RealityQuantity { get; set; }

    [JsonPropertyName("stackingStatus")]
    public string? StackingStatus { get; set; }

    [JsonPropertyName("pickingStatus")]
    public string? PickingStatus { get; set; }

    [JsonPropertyName("remarks")]
    public string? Remarks { get; set; }

    [JsonPropertyName("materialCode")]
    public string? MaterialCode { get; set; }

    /// <summary>物料信息，用于推导料堆类型。</summary>
    [JsonPropertyName("operationMaterialVO")]
    public ThirdPartyMaterialDto? OperationMaterial { get; set; }
}

/// <summary>第三方物料信息。</summary>
public class ThirdPartyMaterialDto
{
    [JsonPropertyName("name")]
    public string? Name { get; set; }

    [JsonPropertyName("code")]
    public string? Code { get; set; }
}
