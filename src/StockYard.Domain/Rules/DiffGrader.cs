using StockYard.Domain.Enums;

namespace StockYard.Domain.Rules;

/// <summary>
/// 双库偏差分级规则。
/// </summary>
/// <remarks>
/// <para>分级口径（差异率取绝对值，单位 %）：</para>
/// <list type="bullet">
///   <item>小于 2% → <see cref="CompareLevel.Normal"/>（正常）</item>
///   <item>2%（含）至 5%（含）→ <see cref="CompareLevel.Warning"/>（警告）</item>
///   <item>大于 5% → <see cref="CompareLevel.Severe"/>（严重）</item>
/// </list>
/// </remarks>
public static class DiffGrader
{
    /// <summary>警告下限（%），差异率达到该值即为警告。</summary>
    public const decimal WarningThreshold = 2m;

    /// <summary>严重下限（%），差异率超过该值即为严重。</summary>
    public const decimal SevereThreshold = 5m;

    /// <summary>
    /// 按差异率分级。
    /// </summary>
    /// <param name="diffRate">差异率（百分比数值，例如 2.5 表示 2.5%）。</param>
    /// <returns>偏差等级。</returns>
    public static CompareLevel Grade(decimal diffRate)
    {
        var rate = Math.Abs(diffRate);

        // 边界约定与业务定义一致：偏差率 < 2% 正常，2%–5%（含 5%）警告，> 5% 严重。
        // 因此严重级别用严格大于判定，恰好 5% 归入警告。
        if (rate > SevereThreshold)
        {
            return CompareLevel.Severe;
        }

        if (rate >= WarningThreshold)
        {
            return CompareLevel.Warning;
        }

        return CompareLevel.Normal;
    }

    /// <summary>
    /// 按扫描量与计量量计算差异率并分级。
    /// </summary>
    /// <param name="scanQty">扫描库数量（吨）。</param>
    /// <param name="meterQty">计量秤数量（吨）。</param>
    /// <returns>偏差等级。</returns>
    public static CompareLevel Grade(decimal scanQty, decimal meterQty)
    {
        var rate = CalculateDiffRate(scanQty, meterQty);

        // 计量量为 0 时分两种情况：
        //   扫描也为 0 → 空料堆，属正常；
        //   扫描不为 0 → 计量秤故障或数据异常，属严重偏差。
        // 之前一律返回 0 偏差率，会把"扫描 1000t vs 计量 0t"这种巨大差异判成正常，
        // 而双库对比正是为了发现这种异常。
        if (rate is null)
        {
            return scanQty > 0m ? CompareLevel.Severe : CompareLevel.Normal;
        }

        return Grade(rate.Value);
    }

    /// <summary>
    /// 计算差异率（%）。
    /// </summary>
    /// <param name="scanQty">扫描库数量（吨）。</param>
    /// <param name="meterQty">计量秤数量（吨）。</param>
    /// <returns>差异率百分比；计量量为 0 时无法计算，返回 null。</returns>
    public static decimal? CalculateDiffRate(decimal scanQty, decimal meterQty)
    {
        if (meterQty == 0m)
        {
            // 计量库为 0 时不能返回 0——那会把"扫描 1000t vs 计量 0t"
            // 这种 100% 的巨大差异判成"正常"，双库对比正是为了发现这种异常。
            // 返回 null 表示"无法计算偏差率"，由调用方按业务语义处理。
            return null;
        }

        return (scanQty - meterQty) / meterQty * 100m;
    }
}
