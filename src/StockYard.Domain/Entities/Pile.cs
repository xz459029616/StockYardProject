namespace StockYard.Domain.Entities;

/// <summary>
/// 料堆当前状态（台账快照）。
/// </summary>
/// <remarks>
/// 该实体只保存"最新一次有效标定"的结果，是双库对比、库存查询的快视图。
/// 它是<strong>可更新</strong>的：每次标定成功后覆盖 Volume / Tonnage / CalibVer / CloudPath。
/// 标定流水本身保存在 <see cref="CalibrationRecord"/>，只增不改。
/// </remarks>
public class Pile
{
    /// <summary>料堆编号（主键）。</summary>
    public string PileNo { get; private set; }

    /// <summary>料堆类型（如：矿石 / 煤炭 / 辅料）。</summary>
    public string PileType { get; private set; }

    /// <summary>当前堆存体积（方）。</summary>
    public decimal Volume { get; private set; }

    /// <summary>当前堆存吨位（吨）。</summary>
    public decimal Tonnage { get; private set; }

    /// <summary>当前生效的标定版本号，格式 V{yyyyMMdd}-{序号:00}。</summary>
    public string CalibVer { get; private set; }

    /// <summary>点云/标定文件在对象存储或文件服务器上的相对路径。</summary>
    public string? CloudPath { get; private set; }

    /// <summary>最后更新时间（UTC）。</summary>
    public DateTime UpdatedAt { get; private set; }

    /// <summary>EF Core 专用无参构造。</summary>
    private Pile()
    {
        PileNo = string.Empty;
        PileType = string.Empty;
        CalibVer = string.Empty;
    }

    /// <summary>创建料堆。</summary>
    /// <param name="pileNo">料堆编号。</param>
    /// <param name="pileType">料堆类型。</param>
    public Pile(string pileNo, string pileType)
    {
        if (string.IsNullOrWhiteSpace(pileNo))
        {
            throw new ArgumentException("料堆编号不能为空。", nameof(pileNo));
        }

        if (string.IsNullOrWhiteSpace(pileType))
        {
            throw new ArgumentException("料堆类型不能为空。", nameof(pileType));
        }

        PileNo = pileNo;
        PileType = pileType;
        CalibVer = string.Empty;
        CloudPath = null;
        Volume = 0m;
        Tonnage = 0m;
        UpdatedAt = DateTime.Now;
    }

    /// <summary>
    /// 更新料种（物料类型）。第三方标定未传 pileType 时会以 UNKNOWN 建堆，
    /// 现场核实后可用本方法补全，看板/报表/双库对比随即显示正确料种。
    /// </summary>
    /// <param name="pileType">新的料种名称。</param>
    /// <exception cref="ArgumentException">料种为空或仍为 UNKNOWN 时抛出。</exception>
    public void UpdatePileType(string pileType)
    {
        if (string.IsNullOrWhiteSpace(pileType))
        {
            throw new ArgumentException("料种不能为空。", nameof(pileType));
        }

        var value = pileType.Trim();
        if (string.Equals(value, "UNKNOWN", StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException("料种不能为 UNKNOWN，请填写实际物料名称。", nameof(pileType));
        }

        PileType = value;
    }

    /// <summary>
    /// 应用一次标定结果，覆盖当前台账快照。
    /// </summary>
    /// <param name="volume">标定体积。</param>
    /// <param name="tonnage">标定吨位。</param>
    /// <param name="calibVer">服务端生成的标定版本号。</param>
    /// <param name="cloudPath">点云文件路径。</param>
    /// <param name="updatedAt">更新时间。</param>
    public void ApplyCalibration(decimal volume, decimal tonnage, string calibVer, string? cloudPath, DateTime updatedAt)
    {
        if (volume < 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(volume), "体积不能为负数。");
        }

        if (tonnage < 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(tonnage), "吨位不能为负数。");
        }

        if (string.IsNullOrWhiteSpace(calibVer))
        {
            throw new ArgumentException("标定版本号不能为空。", nameof(calibVer));
        }

        Volume = volume;
        Tonnage = tonnage;
        CalibVer = calibVer;
        CloudPath = cloudPath;
        UpdatedAt = updatedAt;
    }
}
