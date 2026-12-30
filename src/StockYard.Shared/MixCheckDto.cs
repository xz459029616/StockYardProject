using StockYard.Domain.Enums;

namespace StockYard.Shared;

/// <summary>
/// 防混料检查 DTO。
/// </summary>
public class MixCheckDto
{
    /// <summary>记录主键。</summary>
    public long Id { get; set; }

    /// <summary>批次号。</summary>
    public string BatchNo { get; set; } = string.Empty;

    /// <summary>料仓称重值（千克 kg）。</summary>
    public decimal HopperWeight { get; set; }

    /// <summary>皮带秤累计走量（千克 kg）。</summary>
    public decimal BeltQty { get; set; }

    /// <summary>残料量（千克 kg）。</summary>
    public decimal ResidueQty { get; set; }

    /// <summary>处置动作。</summary>
    public MixAction Action { get; set; }

    /// <summary>豁免操作人。</summary>
    public string? WaivedBy { get; set; }

    /// <summary>豁免原因。</summary>
    public string? WaivedReason { get; set; }

    /// <summary>独立审批人（V3）：与操作人不同，防止自己批准自己。</summary>
    public string? ApprovedBy { get; set; }

    /// <summary>创建时间。</summary>
    public DateTime CreatedAt { get; set; }
}

/// <summary>
/// 防混料记录查询条件（V3）。
/// </summary>
public class MixCheckQueryDto
{
    /// <summary>批次号过滤，为空不限。</summary>
    public string? BatchNo { get; set; }

    /// <summary>处置动作过滤，为空不限。</summary>
    public MixAction? Action { get; set; }

    /// <summary>起始时间（UTC，含）。</summary>
    public DateTime? From { get; set; }

    /// <summary>结束时间（UTC，不含）。</summary>
    public DateTime? To { get; set; }

    /// <summary>页码（从 1 开始）。</summary>
    public int Page { get; set; } = 1;

    /// <summary>每页条数。</summary>
    public int PageSize { get; set; } = 50;
}

/// <summary>
/// 批次切换检查请求 DTO。
/// </summary>
public class MixSwitchRequestDto
{
    /// <summary>批次号。</summary>
    public string BatchNo { get; set; } = string.Empty;

    /// <summary>料仓称重值（千克 kg）。</summary>
    public decimal HopperWeight { get; set; }

    /// <summary>皮带秤累计走量（千克 kg）。</summary>
    public decimal BeltQty { get; set; }

    /// <summary>
    /// 残料阈值（千克 kg）。为空时使用配置中的默认阈值（由外部注入，不硬编码在领域规则中）。
    /// </summary>
    public decimal? Threshold { get; set; }
}

/// <summary>
/// 批次切换检查响应 DTO。
/// </summary>
public class MixSwitchResponseDto
{
    /// <summary>是否允许切换批次。</summary>
    public bool Allowed { get; set; }

    /// <summary>残料量（千克 kg）。</summary>
    public decimal ResidueQty { get; set; }

    /// <summary>裁决理由。</summary>
    public string Reason { get; set; } = string.Empty;

    /// <summary>是否需要执行清空作业。</summary>
    public bool NeedClear { get; set; }

    /// <summary>实际使用的阈值（千克 kg）。</summary>
    public decimal Threshold { get; set; }

    /// <summary>已落库的检查记录主键（豁免或清空场景）。</summary>
    public long? MixCheckId { get; set; }
}

/// <summary>
/// 防混料豁免请求 DTO。
/// </summary>
public class MixWaiveRequestDto
{
    /// <summary>批次号。</summary>
    public string BatchNo { get; set; } = string.Empty;

    /// <summary>料仓称重值（千克 kg）。</summary>
    public decimal HopperWeight { get; set; }

    /// <summary>皮带秤累计走量（千克 kg）。</summary>
    public decimal BeltQty { get; set; }

    /// <summary>豁免原因，必填。</summary>
    public string? WaivedReason { get; set; }

    /// <summary>豁免操作人，必填；为空时取当前登录用户。</summary>
    public string? WaivedBy { get; set; }

    /// <summary>
    /// 独立审批人，必填，且不得与操作人是同一人（V3）。
    /// 高风险豁免必须双人参与，防止操作员自己跳批自己放行。
    /// </summary>
    public string? ApprovedBy { get; set; }
}

/// <summary>
/// 批次切换执行请求。
/// </summary>
/// <remarks>
/// 与 <see cref="MixSwitchRequestDto"/> 的字段相同，但语义不同：
/// 校验（/switch）只是"看一眼能不能切"，执行（/execute）会真正改变批次状态并落库。
/// </remarks>
public class MixExecuteRequestDto
{
    /// <summary>目标批次号。</summary>
    public string BatchNo { get; set; } = string.Empty;

    /// <summary>料仓称重值（千克 kg）。</summary>
    public decimal HopperWeight { get; set; }

    /// <summary>皮带秤累计走量（千克 kg）。</summary>
    public decimal BeltQty { get; set; }

    /// <summary>
    /// 残料阈值（千克 kg）。为空时使用配置默认值。
    /// </summary>
    public decimal? Threshold { get; set; }

    /// <summary>
    /// 豁免记录主键。传入表示本次切换基于已批准的豁免放行。
    /// </summary>
    /// <remarks>
    /// 豁免必须由有权限的人单独申请（/waive），执行时引用那条记录，
    /// 不能由操作员在切换时顺带申请——那等于自己批准自己。
    /// </remarks>
    public long? WaiveId { get; set; }
}

/// <summary>
/// 批次切换执行结果。
/// </summary>
public class MixExecuteResultDto
{
    /// <summary>是否执行成功。</summary>
    public bool Success { get; set; }

    /// <summary>当前批次号。</summary>
    public string BatchNo { get; set; } = string.Empty;

    /// <summary>切换时的残料量（千克 kg）。</summary>
    public decimal ResidueQty { get; set; }

    /// <summary>使用的阈值（千克 kg）。</summary>
    public decimal Threshold { get; set; }

    /// <summary>执行时间（UTC）。</summary>
    public DateTime ExecutedAt { get; set; }

    /// <summary>落库的防混料记录主键。</summary>
    public long? MixCheckId { get; set; }

    /// <summary>说明。</summary>
    public string Message { get; set; } = string.Empty;
}
