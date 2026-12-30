using StockYard.Domain.Enums;

namespace StockYard.Shared;

/// <summary>
/// 智能建议级别。
/// </summary>
/// <remarks>
/// 确定性规则（守恒、阈值、连续同向）给出的是可裁决结论；
/// 趋势外推给出的是"建议"，两者级别分开，避免把推测当成事实。
/// </remarks>
public enum AdviceLevel
{
    /// <summary>提示：数据或无异常，仅作参考。</summary>
    Info = 0,

    /// <summary>关注：出现趋势性苗头，需要人工留意。</summary>
    Warning = 1,

    /// <summary>预警：已达阈值，需要人工处置；系统不自动改数据。</summary>
    Critical = 2
}

/// <summary>
/// 单条智能建议（统一建议中心的最小单元）。
/// </summary>
/// <remarks>
/// <para><strong>可追溯三要素</strong>：<see cref="Evidence"/>（输入依据）、
/// <see cref="DataAt"/>（输入数据时间）、<see cref="RuleVersion"/>（规则版本）。
/// 现场任何一条建议都能回答"凭什么这么说"，这是"低误判"的前提——
/// 不能追溯的建议，操作员只能凭经验猜，反而增加误判。</para>
/// <para><strong>只建议不执行</strong>：本 DTO 没有任何"确认/执行"字段，
/// 建议中心只把人和数据连起来，不改变台账、不下发指令。</para>
/// </remarks>
public class SmartAdviceDto
{
    /// <summary>建议唯一标识，形如 M2-P01-device。</summary>
    public string Id { get; set; } = string.Empty;

    /// <summary>来源模块：device / material / compare / mix。</summary>
    public string Category { get; set; } = string.Empty;

    /// <summary>来源模块中文名。</summary>
    public string CategoryText { get; set; } = string.Empty;

    /// <summary>建议级别。</summary>
    public AdviceLevel Level { get; set; }

    /// <summary>排序优先级，数值越小越靠前。</summary>
    public int Priority { get; set; }

    /// <summary>标题（一句话说清是什么问题）。</summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>详细说明（现象 + 影响）。</summary>
    public string Detail { get; set; } = string.Empty;

    /// <summary>建议动作（人工可执行的具体步骤）。</summary>
    public string Suggestion { get; set; } = string.Empty;

    /// <summary>判定依据列表（输入数据、阈值、规则），每条一行。</summary>
    public List<string> Evidence { get; set; } = new();

    /// <summary>输入数据的最新时间（UTC）。</summary>
    public DateTime? DataAt { get; set; }

    /// <summary>置信度 0~1。确定性规则为 1；趋势外推按样本量给折算值。</summary>
    public decimal Confidence { get; set; } = 1m;

    /// <summary>规则版本，与规则实现中的常量保持一致。</summary>
    public string RuleVersion { get; set; } = string.Empty;

    /// <summary>关联堆号（如果有）。</summary>
    public string? PileNo { get; set; }

    /// <summary>前端跳转到对应业务页的路由。</summary>
    public string? Route { get; set; }
}

/// <summary>
/// 智能建议中心聚合结果。
/// </summary>
public class SmartAdviceCenterDto
{
    /// <summary>生成时间（UTC）。</summary>
    public DateTime GeneratedAt { get; set; }

    /// <summary>规则版本。</summary>
    public string RuleVersion { get; set; } = string.Empty;

    /// <summary>代码版本（与 VERSION.json 一致）。</summary>
    public string CodeVersion { get; set; } = string.Empty;

    /// <summary>建议总数。</summary>
    public int TotalCount { get; set; }

    /// <summary>预警条数。</summary>
    public int CriticalCount { get; set; }

    /// <summary>关注条数。</summary>
    public int WarningCount { get; set; }

    /// <summary>按级别与优先级排序后的建议。</summary>
    public List<SmartAdviceDto> Items { get; set; } = new();

    /// <summary>各来源模块的数据条数，说明"看了哪些数据"。</summary>
    public List<AdviceSourceStatDto> Sources { get; set; } = new();
}

/// <summary>建议中心数据来源统计。</summary>
public class AdviceSourceStatDto
{
    public string Category { get; set; } = string.Empty;
    public string CategoryText { get; set; } = string.Empty;
    public int Count { get; set; }
}

/// <summary>
/// 设备健康度（M2）：按堆给出 0~100 评分与风险等级。
/// </summary>
/// <remarks>评分只读取现有台账，不改任何数据；同一份评分同时供建议中心使用。</remarks>
public class DeviceHealthDto
{
    public DateTime GeneratedAt { get; set; }
    public string RuleVersion { get; set; } = string.Empty;
    public int WindowDays { get; set; }
    public List<DeviceHealthItemDto> Items { get; set; } = new();
}

/// <summary>单个料堆的设备健康度。</summary>
public class DeviceHealthItemDto
{
    public string PileNo { get; set; } = string.Empty;
    public string PileType { get; set; } = string.Empty;

    /// <summary>健康分 0~100，越高越健康。</summary>
    public int Score { get; set; }

    /// <summary>风险等级：healthy / warning / critical。</summary>
    public string Level { get; set; } = string.Empty;

    /// <summary>窗口内偏差记录数。</summary>
    public int CompareCount { get; set; }

    /// <summary>窗口内警告 + 严重偏差数。</summary>
    public int DeviatedCount { get; set; }

    /// <summary>严重偏差数。</summary>
    public int SevereCount { get; set; }

    /// <summary>最长连续同向偏移天数。</summary>
    public int ConsecutiveDays { get; set; }

    /// <summary>窗口内最大绝对偏差率（%）。</summary>
    public decimal MaxAbsDiffRate { get; set; }

    /// <summary>待复核标定异常数。</summary>
    public int PendingAnomalyCount { get; set; }

    /// <summary>有效标定异常数（提示 + 拦截）。</summary>
    public int AnomalyCount { get; set; }

    /// <summary>计量秤异常质量标记条数。</summary>
    public int AbnormalMeterCount { get; set; }

    /// <summary>扣分明细（供追溯）。</summary>
    public List<string> Deductions { get; set; } = new();

    /// <summary>数据最新时间（UTC）。</summary>
    public DateTime? DataAt { get; set; }
}

/// <summary>
/// 物料需求预测（M3）：未来 1~2 班的缺料风险与补料建议。
/// </summary>
/// <remarks>只算建议不自动下发；所有输入来自现有料堆台账、作业单与作业计划。</remarks>
public class MaterialForecastDto
{
    public DateTime GeneratedAt { get; set; }
    public string RuleVersion { get; set; } = string.Empty;

    /// <summary>预测班次数量（1 或 2）。</summary>
    public int ShiftCount { get; set; }

    /// <summary>每班小时数。</summary>
    public decimal HoursPerShift { get; set; }

    /// <summary>日均消耗回溯天数。</summary>
    public int WindowDays { get; set; }

    public List<RefillAdviceItemDto> Items { get; set; } = new();
}

/// <summary>单个料堆的补料建议。</summary>
public class RefillAdviceItemDto
{
    public string PileNo { get; set; } = string.Empty;
    public string PileType { get; set; } = string.Empty;

    /// <summary>当前库存（吨）。</summary>
    public decimal CurrentTonnage { get; set; }

    /// <summary>日均消耗（吨/天）。</summary>
    public decimal DailyConsumption { get; set; }

    /// <summary>预测窗口内消耗（吨）。</summary>
    public decimal ForecastConsumption { get; set; }

    /// <summary>预测窗口内计划来料（吨）。</summary>
    public decimal PlannedInbound { get; set; }

    /// <summary>预测期末库存（吨）。</summary>
    public decimal ProjectedTonnage { get; set; }

    /// <summary>按当前消耗速度可支撑天数；无消耗记录为 null。</summary>
    public decimal? AvailableDays { get; set; }

    /// <summary>建议补料量（吨），0 表示无需补料。</summary>
    public decimal SuggestedRefillQty { get; set; }

    /// <summary>风险等级：normal / warning / critical。</summary>
    public string Level { get; set; } = string.Empty;

    /// <summary>置信度 0~1，按历史样本天数折算。</summary>
    public decimal Confidence { get; set; }

    /// <summary>判定依据。</summary>
    public List<string> Evidence { get; set; } = new();

    /// <summary>输入数据最新时间（UTC）。</summary>
    public DateTime? DataAt { get; set; }
}
