using StockYard.Domain.Enums;

namespace StockYard.Domain.Entities;

/// <summary>
/// 标定异常波动检测记录（任务 S1.4 / REQ-006）。
/// </summary>
/// <remarks>
/// <para><strong>只增不改</strong>：检测流水不可修改；复核结论通过本记录的复核字段表达，
/// 不回头修改 calib_record（标定流水仍严格只增不改）。</para>
/// <para>判定口径来自任务表 S1.4：单次 ±15% 提示、±30% 拦截、体积 ≤0 直接拦截、
/// 连续 3 次同向累计 &gt;10% 标记趋势。</para>
/// </remarks>
public class CalibrationAnomaly
{
    public long Id { get; private set; }
    public string PileNo { get; private set; }
    public string VersionNo { get; private set; }
    public string? PrevVersionNo { get; private set; }
    public decimal CurrentVolume { get; private set; }
    public decimal? PrevVolume { get; private set; }
    public decimal? ChangeRate { get; private set; }
    public AnomalyLevel Level { get; private set; }
    public bool TrendFlag { get; private set; }
    public RecheckStatus RecheckStatus { get; private set; }
    public string? RecheckBy { get; private set; }
    public DateTime? RecheckAt { get; private set; }
    public string? RecheckNote { get; private set; }
    public string? Reason { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private CalibrationAnomaly()
    {
        PileNo = string.Empty;
        VersionNo = string.Empty;
    }

    public CalibrationAnomaly(
        string pileNo,
        string versionNo,
        string? prevVersionNo,
        decimal currentVolume,
        decimal? prevVolume,
        decimal? changeRate,
        AnomalyLevel level,
        bool trendFlag,
        string? reason,
        DateTime createdAt)
    {
        if (string.IsNullOrWhiteSpace(pileNo))
        {
            throw new ArgumentException("堆号不能为空。", nameof(pileNo));
        }
        if (string.IsNullOrWhiteSpace(versionNo))
        {
            throw new ArgumentException("标定版本号不能为空。", nameof(versionNo));
        }
        if (currentVolume < 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(currentVolume), "体积不能为负数。");
        }

        PileNo = pileNo;
        VersionNo = versionNo;
        PrevVersionNo = string.IsNullOrWhiteSpace(prevVersionNo) ? null : prevVersionNo;
        CurrentVolume = currentVolume;
        PrevVolume = prevVolume;
        ChangeRate = changeRate;
        Level = level;
        TrendFlag = trendFlag;
        Reason = reason;
        CreatedAt = createdAt;
        RecheckStatus = RecheckStatus.Pending;
    }

    /// <summary>标记复核完成；已复核的记录不允许再次改写（只增不改语义）。</summary>
    public void MarkRechecked(string reviewer, string note, DateTime at)
    {
        if (string.IsNullOrWhiteSpace(reviewer))
        {
            throw new ArgumentException("复核人不能为空。", nameof(reviewer));
        }
        if (RecheckStatus != RecheckStatus.Pending)
        {
            throw new InvalidOperationException("该异常记录已复核，不可重复复核。");
        }

        RecheckStatus = RecheckStatus.Reviewed;
        RecheckBy = reviewer;
        RecheckNote = note;
        RecheckAt = at;
    }

    /// <summary>标记豁免（经上级确认后放行，与复核分开留痕）。</summary>
    public void MarkWaived(string reviewer, string note, DateTime at)
    {
        if (string.IsNullOrWhiteSpace(reviewer))
        {
            throw new ArgumentException("批准人不能为空。", nameof(reviewer));
        }
        if (RecheckStatus != RecheckStatus.Pending)
        {
            throw new InvalidOperationException("该异常记录已处理，不可重复豁免。");
        }

        RecheckStatus = RecheckStatus.Waived;
        RecheckBy = reviewer;
        RecheckNote = note;
        RecheckAt = at;
    }
}
