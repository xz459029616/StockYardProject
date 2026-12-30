namespace StockYard.Domain.Entities;

/// <summary>
/// 标定流水记录（只增不改）。
/// </summary>
/// <remarks>
/// <para>本实体是料场标定的<strong>不可变审计流水</strong>：一旦落库就不允许修改、删除。</para>
/// <para>唯一键为 (PileNo, VersionNo)，由数据库 uk_ver 索引兜底，防止并发写入产生重复版本。</para>
/// <para>领域层不提供任何"更新"方法，Application 层也不提供更新 calib_record 的路径，
/// 从代码结构上保证只增不改。</para>
/// </remarks>
public class CalibrationRecord
{
    /// <summary>自增主键。</summary>
    public long Id { get; private set; }

    /// <summary>料堆编号。</summary>
    public string PileNo { get; private set; }

    /// <summary>标定版本号，格式 V{yyyyMMdd}-{序号:00}，服务端生成。</summary>
    public string VersionNo { get; private set; }

    /// <summary>标定体积（方）。</summary>
    public decimal Volume { get; private set; }

    /// <summary>标定吨位（吨）。</summary>
    public decimal Tonnage { get; private set; }

    /// <summary>料堆边界点几何数据（GeoJSON / 自定义多边形串）。</summary>
    public string? BoundaryJson { get; private set; }

    /// <summary>操作人工号。</summary>
    public string? OperatorId { get; private set; }

    /// <summary>关联的扫描单号（点云/无人机扫描任务编号）。</summary>
    public string? ScanNo { get; private set; }

    /// <summary>是否为复标（复核）记录。</summary>
    public bool RecheckFlag { get; private set; }

    /// <summary>创建时间（UTC）。</summary>
    public DateTime CreatedAt { get; private set; }

    /// <summary>EF Core 专用无参构造。</summary>
    private CalibrationRecord()
    {
        PileNo = string.Empty;
        VersionNo = string.Empty;
    }

    /// <summary>创建一条标定流水。</summary>
    /// <param name="pileNo">料堆编号。</param>
    /// <param name="versionNo">服务端生成的版本号。</param>
    /// <param name="volume">标定体积。</param>
    /// <param name="tonnage">标定吨位。</param>
    /// <param name="boundaryJson">边界几何数据。</param>
    /// <param name="operatorId">操作人工号。</param>
    /// <param name="scanNo">扫描单号。</param>
    /// <param name="recheckFlag">是否复标。</param>
    /// <param name="createdAt">创建时间。</param>
    public CalibrationRecord(
        string pileNo,
        string versionNo,
        decimal volume,
        decimal tonnage,
        string? boundaryJson,
        string? operatorId,
        string? scanNo,
        bool recheckFlag,
        DateTime createdAt)
    {
        if (string.IsNullOrWhiteSpace(pileNo))
        {
            throw new ArgumentException("料堆编号不能为空。", nameof(pileNo));
        }

        if (string.IsNullOrWhiteSpace(versionNo))
        {
            throw new ArgumentException("标定版本号不能为空。", nameof(versionNo));
        }

        if (volume < 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(volume), "体积不能为负数。");
        }

        if (tonnage < 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(tonnage), "吨位不能为负数。");
        }

        Id = 0L;
        PileNo = pileNo;
        VersionNo = versionNo;
        Volume = volume;
        Tonnage = tonnage;
        BoundaryJson = boundaryJson;
        OperatorId = operatorId;
        ScanNo = scanNo;
        RecheckFlag = recheckFlag;
        CreatedAt = createdAt;
    }
}
