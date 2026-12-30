using StockYard.Domain.Enums;

namespace StockYard.Shared;

/// <summary>
/// 参数模板 DTO。
/// </summary>
public class ParamTemplateDto
{
    /// <summary>模板主键。</summary>
    public long Id { get; set; }

    /// <summary>模板名称。</summary>
    public string TemplateName { get; set; } = string.Empty;

    /// <summary>适用料堆编号。</summary>
    public string? PileNo { get; set; }

    /// <summary>适用指令类型。</summary>
    public OrderType OrderType { get; set; }

    /// <summary>模板参数 JSON。</summary>
    public string? ParamsJson { get; set; }

    /// <summary>创建人。</summary>
    public string? CreatedBy { get; set; }

    /// <summary>创建时间。</summary>
    public DateTime CreatedAt { get; set; }
}

/// <summary>
/// 参数模板请求 DTO。
/// </summary>
public class ParamTemplateRequestDto
{
    /// <summary>模板名称。</summary>
    public string TemplateName { get; set; } = string.Empty;

    /// <summary>适用料堆编号。</summary>
    public string? PileNo { get; set; }

    /// <summary>适用指令类型。</summary>
    public OrderType OrderType { get; set; }

    /// <summary>模板参数 JSON。</summary>
    public string? ParamsJson { get; set; }

    /// <summary>创建人。</summary>
    public string? CreatedBy { get; set; }
}
