using StockYard.Domain.Enums;

namespace StockYard.Domain.Rules;

/// <summary>
/// 物料可用天数计算结果。
/// </summary>
/// <param name="Level">预警级别。</param>
/// <param name="AvailableDays">可用天数；无法计算时为 <see cref="decimal.MaxValue"/>。</param>
/// <param name="CurrentTonnage">参与计算的当前吨位（已做非负归一）。</param>
/// <param name="DailyConsumption">参与计算的日均消耗量（已做非负归一）。</param>
/// <param name="Reason">判定说明。</param>
public readonly record struct MaterialAlertResult(
    AlertLevel Level,
    decimal AvailableDays,
    decimal CurrentTonnage,
    decimal DailyConsumption,
    string Reason);

/// <summary>
/// 物料库存预警计算器。
/// </summary>
/// <remarks>
/// <para>核心公式：<c>可用天数 = 当前吨位 / 日均消耗量</c>。</para>
/// <para>预警分级：可用天数 ≤ 红色阈值 → 红色预警；≤ 黄色阈值 → 黄色预警；否则正常。</para>
/// <para><strong>健壮性约定</strong>（现场数据常出现 0 或负值，必须保证不抛异常、不产生除零）：</para>
/// <list type="bullet">
///   <item>当前吨位 ≤ 0 → 视为缺料，直接红色预警（此时无论日均消耗是否为 0）。</item>
///   <item>日均消耗 ≤ 0 → 视为"无消耗"，可用天数记为无穷大；若同时吨位为 0 仍按缺料红色预警。</item>
///   <item>负值输入统一按 0 归一处理，避免出现负可用天数这种无意义结果。</item>
/// </list>
/// <para>红/黄阈值由构造参数注入，不同料场可按实际情况配置，避免阈值硬编码。</para>
/// </remarks>
public sealed class MaterialAlertCalculator
{
    /// <summary>默认红色预警阈值（可用天数 ≤ 3 天）。</summary>
    public const decimal DefaultRedDays = 3m;

    /// <summary>默认黄色预警阈值（可用天数 ≤ 7 天）。</summary>
    public const decimal DefaultYellowDays = 7m;

    /// <summary>红色预警阈值（天）。</summary>
    public decimal RedDays { get; }

    /// <summary>黄色预警阈值（天）。</summary>
    public decimal YellowDays { get; }

    /// <summary>
    /// 创建预警计算器。
    /// </summary>
    /// <param name="redDays">红色预警阈值（天）。</param>
    /// <param name="yellowDays">黄色预警阈值（天）。</param>
    public MaterialAlertCalculator(decimal redDays = DefaultRedDays, decimal yellowDays = DefaultYellowDays)
    {
        if (redDays < 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(redDays), "红色预警阈值不能为负数。");
        }

        if (yellowDays < 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(yellowDays), "黄色预警阈值不能为负数。");
        }

        if (redDays > yellowDays)
        {
            throw new ArgumentException("红色预警阈值不能大于黄色预警阈值。", nameof(redDays));
        }

        RedDays = redDays;
        YellowDays = yellowDays;
    }

    /// <summary>
    /// 计算物料预警。
    /// </summary>
    /// <param name="currentTonnage">当前库存吨位（吨）。</param>
    /// <param name="dailyConsumption">日均消耗量（吨/天）。</param>
    /// <returns>预警计算结果。</returns>
    public MaterialAlertResult Evaluate(decimal currentTonnage, decimal dailyConsumption)
    {
        var tonnage = currentTonnage < 0m ? 0m : currentTonnage;
        var consumption = dailyConsumption < 0m ? 0m : dailyConsumption;

        // 库存为 0（或输入为负）即视为缺料，直接红色预警。
        if (tonnage == 0m)
        {
            return new MaterialAlertResult(
                AlertLevel.Red,
                0m,
                tonnage,
                consumption,
                "当前库存为 0，料场已缺料，需立即补料。");
        }

        // 无消耗记录时可用天数视为无穷，不触发预警。
        if (consumption == 0m)
        {
            return new MaterialAlertResult(
                AlertLevel.None,
                decimal.MaxValue,
                tonnage,
                consumption,
                "日均消耗量为 0（无消耗记录），暂不触发预警。");
        }

        var availableDays = tonnage / consumption;

        if (availableDays <= RedDays)
        {
            return new MaterialAlertResult(
                AlertLevel.Red,
                availableDays,
                tonnage,
                consumption,
                $"可用天数 {availableDays:F1} 天已低于红色预警阈值 {RedDays:F1} 天，需立即补料。");
        }

        if (availableDays <= YellowDays)
        {
            return new MaterialAlertResult(
                AlertLevel.Yellow,
                availableDays,
                tonnage,
                consumption,
                $"可用天数 {availableDays:F1} 天已低于黄色预警阈值 {YellowDays:F1} 天，请关注补料计划。");
        }

        return new MaterialAlertResult(
            AlertLevel.None,
            availableDays,
            tonnage,
            consumption,
            $"可用天数 {availableDays:F1} 天，库存充足。");
    }
}
