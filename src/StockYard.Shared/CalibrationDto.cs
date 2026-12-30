using StockYard.Domain.Enums;

namespace StockYard.Shared;

/// <summary>
/// 标定请求 DTO。
/// </summary>
public class CalibrationRequestDto
{
    /// <summary>料堆编号。</summary>
    public string PileNo { get; set; } = string.Empty;

    /// <summary>料堆类型；料堆首次创建时使用。</summary>
    public string? PileType { get; set; }

    /// <summary>标定体积（方）。</summary>
    public decimal Volume { get; set; }

    /// <summary>标定吨位（吨）。</summary>
    public decimal Tonnage { get; set; }

    /// <summary>料堆边界几何数据（GeoJSON / 多边形串）。</summary>
    public string? BoundaryJson { get; set; }

    /// <summary>点云文件存储路径。</summary>
    public string? CloudPath { get; set; }

    /// <summary>操作人工号。</summary>
    public string? OperatorId { get; set; }

    /// <summary>关联扫描单号。</summary>
    public string? ScanNo { get; set; }

    /// <summary>是否为复标记录。</summary>
    public bool RecheckFlag { get; set; }
}

/// <summary>
/// 标定响应 DTO。
/// </summary>
public class CalibrationResponseDto
{
    /// <summary>服务端生成的标定版本号，格式 V{yyyyMMdd}-{序号:00}。</summary>
    public string VersionNo { get; set; } = string.Empty;

    /// <summary>料堆台账是否已同步更新。</summary>
    public bool StockpileUpdated { get; set; }

    /// <summary>标定流水创建时间。</summary>
    public DateTime CreatedAt { get; set; }

    /// <summary>标定流水主键。</summary>
    public long RecordId { get; set; }

    // ---------- 指令-反馈配对结果（需求 S3.2） ----------

    /// <summary>
    /// 配对到的作业指令单号；未配对时为 null。
    /// </summary>
    /// <remarks>
    /// 标定落库后若该堆有待执行指令，会自动用标定增量算出实际完成量并回填。
    /// </remarks>
    public string? PairedOrderNo { get; set; }

    /// <summary>配对出的实际完成量（吨）；未配对时为 null。</summary>
    public decimal? PairedActualQty { get; set; }

    /// <summary>偏差率（百分数）；未配对时为 null。</summary>
    public decimal? DeviationRate { get; set; }

    /// <summary>响应时间（分钟）；未配对时为 null。</summary>
    public int? ResponseMinutes { get; set; }

    /// <summary>超调幅度（比例）；未配对时为 null。</summary>
    public decimal? SupershootRatio { get; set; }

    /// <summary>偏差原因分类；未配对时为 null。</summary>
    public DeviationCauseType? DeviationCause { get; set; }

    /// <summary>
    /// S1.4 本次标定的异常波动等级；未生成检测记录（首次标定/检测跳过）时为 null。
    /// </summary>
    public AnomalyLevel? AnomalyLevel { get; set; }
}

/// <summary>
/// 标定批量上报结果（POST /api/calibration/batch）。
/// </summary>
/// <remarks>
/// 与计量秤批量上报同口径：单条失败不中断整批，整体返回 code=0，
/// 调用方必须检查 accepted/duplicated/rejected 计数，不能只看 code。
/// 与计量秤不同的是，标定会额外返回每条成功记录的版本号——
/// "返回服务端生成的版本号"是 A1 的核心契约，批量路径不能丢。
/// </remarks>
public class CalibrationBatchResultDto
{
    /// <summary>提交条数。</summary>
    public int Submitted { get; set; }

    /// <summary>成功入库条数（含版本号生成）。</summary>
    public int Accepted { get; set; }

    /// <summary>按扫描单号去重跳过的条数（幂等）。</summary>
    public int Duplicated { get; set; }

    /// <summary>校验失败或入库异常被跳过的条数。</summary>
    public int Rejected { get; set; }

    /// <summary>失败明细（含批次内序号，最多保留前 20 条）。</summary>
    public List<string> Errors { get; set; } = new();

    /// <summary>成功入库的逐条明细（供调用方记录服务端生成的版本号）。</summary>
    public List<CalibrationBatchItemDto> Items { get; set; } = new();
}

/// <summary>
/// 批量上报中单条成功记录的结果。
/// </summary>
public class CalibrationBatchItemDto
{
    /// <summary>批次内序号（从 1 开始），便于与提交顺序对应。</summary>
    public int Index { get; set; }

    /// <summary>料堆编号。</summary>
    public string PileNo { get; set; } = string.Empty;

    /// <summary>扫描单号（批次号）。</summary>
    public string? ScanNo { get; set; }

    /// <summary>服务端生成的版本号。</summary>
    public string VersionNo { get; set; } = string.Empty;

    /// <summary>标定流水主键。</summary>
    public long RecordId { get; set; }

    /// <summary>创建时间（UTC）。</summary>
    public DateTime CreatedAt { get; set; }

    /// <summary>配对到的作业指令单号（未配对为 null）。</summary>
    public string? PairedOrderNo { get; set; }

    /// <summary>本次标定的异常波动等级（未检测为 null）。</summary>
    public AnomalyLevel? AnomalyLevel { get; set; }
}

/// <summary>
/// 标定历史条目 DTO。
/// </summary>
public class CalibrationHistoryDto
{
    /// <summary>流水主键。</summary>
    public long Id { get; set; }

    /// <summary>料堆编号。</summary>
    public string PileNo { get; set; } = string.Empty;

    /// <summary>版本号。</summary>
    public string VersionNo { get; set; } = string.Empty;

    /// <summary>体积（方）。</summary>
    public decimal Volume { get; set; }

    /// <summary>吨位（吨）。</summary>
    public decimal Tonnage { get; set; }

    /// <summary>操作人工号。</summary>
    public string? OperatorId { get; set; }

    /// <summary>扫描单号。</summary>
    public string? ScanNo { get; set; }

    /// <summary>是否复标。</summary>
    public bool RecheckFlag { get; set; }

    /// <summary>创建时间。</summary>
    public DateTime CreatedAt { get; set; }
}
