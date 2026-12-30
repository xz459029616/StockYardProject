namespace StockYard.Domain.Rules;

/// <summary>
/// 批次切换裁决规则（防混料核心规则）。
/// </summary>
/// <remarks>
/// <para>规则说明：切换批次前，料仓中可能残留上一批物料。残料量 = 料仓称重 - 皮带秤走量。</para>
/// <para>当残料量 <strong>大于</strong>阈值时，禁止直接切换，必须先执行清空作业；
/// 当残料量 <strong>小于等于</strong>阈值时（恰好等于阈值同样放行），允许切换。</para>
/// <para><strong>阈值必须由外部注入</strong>：不同料场、不同物料、不同设备的残料容忍度不同，
/// 把阈值写死在领域规则里会导致现场无法调整、也无法按物料差异化配置。
/// 因此本规则不提供默认阈值，调用方必须显式传入。</para>
/// </remarks>
public static class BatchSwitchRule
{
    /// <summary>
    /// 执行批次切换裁决。
    /// </summary>
    /// <param name="hopper">料仓当前称重值（千克 kg）。</param>
    /// <param name="belt">皮带秤累计走量（千克 kg）。</param>
    /// <param name="threshold">残料阈值（千克 kg），必须由外部注入。</param>
    /// <returns>裁决结果。</returns>
    /// <exception cref="ArgumentOutOfRangeException">阈值非法。</exception>
    public static SwitchBatchDecision Evaluate(decimal hopper, decimal belt, decimal threshold)
    {
        if (threshold < 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(threshold), "残料阈值不能为负数（单位：千克 kg）。");
        }

        var residue = hopper - belt;

        // 负残料说明称重与计量数据不一致（皮带走量大于料仓存量），一律按 0 处理，避免出现"负余料"。
        if (residue < 0m)
        {
            residue = 0m;
        }

        if (residue <= threshold)
        {
            return new SwitchBatchDecision(
                Allowed: true,
                ResidueQty: residue,
                Reason: $"残料 {residue.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture)} kg 未超过阈值 " +
                         $"{threshold.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture)} kg，允许切换批次。");
        }

        return new SwitchBatchDecision(
            Allowed: false,
            ResidueQty: residue,
            Reason: $"残料 {residue.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture)} kg 已超过阈值 " +
                     $"{threshold.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture)} kg，禁止切换批次，必须先执行清空作业。");
    }
}
