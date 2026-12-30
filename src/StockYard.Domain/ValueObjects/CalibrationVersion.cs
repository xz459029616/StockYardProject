using System.Collections.Concurrent;

namespace StockYard.Domain.ValueObjects;

/// <summary>
/// 标定版本号生成器。
/// </summary>
/// <remarks>
/// <para>版本号格式：<c>V{yyyyMMdd}-{序号:00}</c>，例如 <c>V20261029-03</c>。</para>
/// <para>序号规则：<strong>同一料堆、同一自然日内</strong>从 01 开始递增，跨日自动归零。</para>
/// <para><strong>为什么必须由服务端生成？</strong></para>
/// <list type="bullet">
///   <item>客户端（现场终端/平板）可能离线重试或被多台设备同时操作，若由客户端生成版本号，
///   无法保证全局唯一与严格递增，会出现同一料堆同一天的版本号冲突，破坏审计流水。</item>
///   <item>标定流水是"只增不改"的审计证据，版本号是它的业务主键的一部分，必须由唯一的权威节点（服务端）
///   分配，才能与数据库唯一索引 uk_ver(pile_no, version_no) 形成一致的双重保障。</item>
///   <item>服务端生成还能把"生成时刻"与服务器时钟绑定，避免现场设备时钟漂移导致的版本号乱序。</item>
/// </list>
/// <para><strong>并发安全</strong>：使用 <see cref="ConcurrentDictionary{TKey,TValue}"/> 保存计数器，
/// 序号自增通过 <see cref="Interlocked"/> 完成，多线程并发调用不会产生重复版本号。</para>
/// </remarks>
public static class CalibrationVersion
{
    /// <summary>计数器键：料堆编号 + 日期，保证跨日自动归零。</summary>
    private static readonly ConcurrentDictionary<string, Counter> Counters = new(StringComparer.Ordinal);

    /// <summary>
    /// 为指定料堆生成下一个标定版本号。
    /// </summary>
    /// <param name="pileNo">料堆编号。</param>
    /// <param name="now">生成时刻，默认取当前本地时间（北京时间）。</param>
    /// <returns>形如 <c>V20261029-01</c> 的版本号。</returns>
    /// <exception cref="ArgumentException">料堆编号为空。</exception>
    public static string Generate(string pileNo, DateTime? now = null)
    {
        if (string.IsNullOrWhiteSpace(pileNo))
        {
            throw new ArgumentException("料堆编号不能为空。", nameof(pileNo));
        }

        // 版本号日期部分与库内 StatDate 口径一致，统一用本地时间，不再转 UTC。
        var moment = now ?? DateTime.Now;
        var key = string.Concat(pileNo, "|", moment.ToString("yyyyMMdd"));

        var counter = Counters.GetOrAdd(key, static _ => new Counter());
        var seq = Interlocked.Increment(ref counter.Value);

        return string.Concat("V", moment.ToString("yyyyMMdd"), "-", seq.ToString("00", System.Globalization.CultureInfo.InvariantCulture));
    }

    /// <summary>
    /// 确保某个料堆当日计数器不小于给定值。
    /// </summary>
    /// <remarks>
    /// 服务重启后内存计数器会归零，若直接使用可能与数据库中已有的版本号冲突。
    /// Application 层在写入前查询数据库当日最大序号，并通过本方法把内存计数器"顶"上去，
    /// 从而避免唯一键冲突。此方法只增不减，且线程安全。
    /// </remarks>
    /// <param name="pileNo">料堆编号。</param>
    /// <param name="now">基准时刻。</param>
    /// <param name="minSequence">数据库中已存在的最大序号。</param>
    public static void EnsureAtLeast(string pileNo, DateTime now, int minSequence)
    {
        if (string.IsNullOrWhiteSpace(pileNo))
        {
            throw new ArgumentException("料堆编号不能为空。", nameof(pileNo));
        }

        if (minSequence <= 0)
        {
            return;
        }

        // 与 Generate 同一口径：本地日期，不转 UTC。
        var moment = now;
        var key = string.Concat(pileNo, "|", moment.ToString("yyyyMMdd"));
        var counter = Counters.GetOrAdd(key, static _ => new Counter());

        int current;
        do
        {
            current = Volatile.Read(ref counter.Value);
            if (current >= minSequence)
            {
                return;
            }
        }
        while (Interlocked.CompareExchange(ref counter.Value, minSequence, current) != current);
    }

    /// <summary>
    /// 解析版本号中的序号部分。
    /// </summary>
    /// <param name="versionNo">版本号。</param>
    /// <returns>序号；无法解析时返回 0。</returns>
    public static int ParseSequence(string? versionNo)
    {
        if (string.IsNullOrWhiteSpace(versionNo))
        {
            return 0;
        }

        var dashIndex = versionNo.LastIndexOf('-');
        if (dashIndex < 0 || dashIndex == versionNo.Length - 1)
        {
            return 0;
        }

        var seqText = versionNo[(dashIndex + 1)..];
        return int.TryParse(seqText, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out var seq)
            ? seq
            : 0;
    }

    /// <summary>
    /// 清空内存计数器。仅供单元测试与运维重置使用。
    /// </summary>
    public static void Reset()
    {
        Counters.Clear();
    }

    /// <summary>线程安全的计数器载体。</summary>
    private sealed class Counter
    {
        /// <summary>当前序号。</summary>
        public int Value;
    }
}
