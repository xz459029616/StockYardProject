using StockYard.Domain.Enums;

namespace StockYard.Domain.Entities;

/// <summary>
/// 参数模板（作业参数下发模板）。
/// </summary>
/// <remarks>
/// 模板内容以 JSON 保存（速度、堆高、倾角等），供现场作业直接套用。
/// </remarks>
public class ParamTemplate
{
    /// <summary>自增主键。</summary>
    public long Id { get; private set; }

    /// <summary>模板名称。</summary>
    public string TemplateName { get; private set; }

    /// <summary>适用料堆编号，为空表示通用模板。</summary>
    public string? PileNo { get; private set; }

    /// <summary>适用指令类型。</summary>
    public OrderType OrderType { get; private set; }

    /// <summary>模板参数 JSON。</summary>
    public string? ParamsJson { get; private set; }

    /// <summary>创建人。</summary>
    public string? CreatedBy { get; private set; }

    /// <summary>创建时间（UTC）。</summary>
    public DateTime CreatedAt { get; private set; }

    /// <summary>EF Core 专用无参构造。</summary>
    private ParamTemplate()
    {
        TemplateName = string.Empty;
    }

    /// <summary>创建参数模板。</summary>
    /// <param name="templateName">模板名称。</param>
    /// <param name="pileNo">适用料堆编号。</param>
    /// <param name="orderType">适用指令类型。</param>
    /// <param name="paramsJson">模板参数 JSON。</param>
    /// <param name="createdBy">创建人。</param>
    /// <param name="createdAt">创建时间。</param>
    public ParamTemplate(
        string templateName,
        string? pileNo,
        OrderType orderType,
        string? paramsJson,
        string? createdBy,
        DateTime createdAt)
    {
        if (string.IsNullOrWhiteSpace(templateName))
        {
            throw new ArgumentException("模板名称不能为空。", nameof(templateName));
        }

        Id = 0L;
        TemplateName = templateName;
        PileNo = pileNo;
        OrderType = orderType;
        ParamsJson = paramsJson;
        CreatedBy = createdBy;
        CreatedAt = createdAt;
    }

    /// <summary>
    /// 更新模板内容。
    /// </summary>
    /// <param name="templateName">模板名称。</param>
    /// <param name="pileNo">适用料堆编号。</param>
    /// <param name="orderType">适用指令类型。</param>
    /// <param name="paramsJson">模板参数 JSON。</param>
    public void Update(string templateName, string? pileNo, OrderType orderType, string? paramsJson)
    {
        if (string.IsNullOrWhiteSpace(templateName))
        {
            throw new ArgumentException("模板名称不能为空。", nameof(templateName));
        }

        TemplateName = templateName;
        PileNo = pileNo;
        OrderType = orderType;
        ParamsJson = paramsJson;
    }
}
