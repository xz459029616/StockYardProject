namespace StockYard.Shared;

/// <summary>
/// 智能作业（3D 可视化料场）料堆基础信息。
/// </summary>
public sealed class SmartPileDto
{
    /// <summary>料堆编号，如 A01。</summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>料堆名称。</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>所属料条编码，如 A、B、C1、C2、D、E。</summary>
    public string BarCode { get; set; } = string.Empty;

    /// <summary>起始位置（米）。</summary>
    public double StartStation { get; set; }

    /// <summary>结束位置（米）。</summary>
    public double EndStation { get; set; }

    /// <summary>体积（立方米）。</summary>
    public double Volume { get; set; }

    /// <summary>实际存量（吨）。</summary>
    public double RealityQuantity { get; set; }

    /// <summary>高度（米）。</summary>
    public double Height { get; set; }

    /// <summary>物料名称。</summary>
    public string MaterialName { get; set; } = string.Empty;

    /// <summary>物料类型（用于匹配 MachineConfigurations.xml）。</summary>
    public string MaterialType { get; set; } = "通用";
}

/// <summary>
/// 3D 页面展示用单个料堆条目。
/// </summary>
public sealed class SmartPileViewDto
{
    /// <summary>料条内序号（从 1 开始）。</summary>
    public int Id { get; set; }

    /// <summary>料堆名称。</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>料堆编号。</summary>
    public string Number { get; set; } = string.Empty;

    /// <summary>起始位置（米）。</summary>
    public double Start { get; set; }

    /// <summary>结束位置（米）。</summary>
    public double End { get; set; }

    /// <summary>体积。</summary>
    public double Volume { get; set; }

    /// <summary>重量（吨）。</summary>
    public double Weight { get; set; }

    /// <summary>物料类型。</summary>
    public string MaterialType { get; set; } = "通用";
}

/// <summary>
/// 料条（跨）维度展示数据，含默认初始模型路径。
/// </summary>
public sealed class SmartMaterialDto
{
    /// <summary>料条 ID（1~6）。</summary>
    public int Id { get; set; }

    /// <summary>料条编码。</summary>
    public string BarCode { get; set; } = string.Empty;

    /// <summary>料条名称。</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>状态描述。</summary>
    public string Status { get; set; } = "正常";

    /// <summary>展示颜色。</summary>
    public string Color { get; set; } = "#1f6feb";

    /// <summary>总体积。</summary>
    public double Volume { get; set; }

    /// <summary>总重量（吨）。</summary>
    public double Weight { get; set; }

    /// <summary>GLB 模型访问路径。</summary>
    public string ModelFile { get; set; } = string.Empty;

    /// <summary>料条下的料堆列表。</summary>
    public IReadOnlyList<SmartPileViewDto> Piles { get; set; } = Array.Empty<SmartPileViewDto>();
}

/// <summary>
/// 大机-料条堆取料角度配置（来自 MachineConfigurations.xml）。
/// </summary>
public sealed class SmartMachineConfigDto
{
    /// <summary>机号（2~5）。</summary>
    public int MachineNo { get; set; }

    /// <summary>料条编码。</summary>
    public string PileCode { get; set; } = string.Empty;

    /// <summary>料条名称。</summary>
    public string PileName { get; set; } = string.Empty;

    /// <summary>堆料起始角。</summary>
    public double StackingStartAngle { get; set; }

    /// <summary>堆料结束角。</summary>
    public double StackingEndAngle { get; set; }

    /// <summary>取料起始角。</summary>
    public double ReclaimingStartAngle { get; set; }

    /// <summary>取料结束角。</summary>
    public double ReclaimingEndAngle { get; set; }

    /// <summary>最大堆高（米）。</summary>
    public double MaxHeight { get; set; }

    /// <summary>最大俯仰角。</summary>
    public double MaxPitchAngle { get; set; }

    /// <summary>混料俯仰角。</summary>
    public double MixPitchAngle { get; set; }

    /// <summary>适用的物料类型。</summary>
    public string MaterialType { get; set; } = string.Empty;
}

/// <summary>
/// 写入 PLC 分发服务的一个点位。
/// </summary>
public sealed class SmartPlcTagDto
{
    /// <summary>点位序号（分发服务要求，从 0 开始）。</summary>
    public int Index { get; set; }

    /// <summary>完整 OPC 地址（OPC 前缀 + 点位名）。</summary>
    public string Address { get; set; } = string.Empty;

    /// <summary>写入类型。</summary>
    public string WriteType { get; set; } = "string";

    /// <summary>延时类型。</summary>
    public string DelayType { get; set; } = "0";

    /// <summary>延时毫秒。</summary>
    public int DelayTime { get; set; }

    /// <summary>写入值。</summary>
    public string WriteValue { get; set; } = string.Empty;
}

/// <summary>
/// 用户在 3D 模型中双击料堆后提交的堆取料参数。
/// </summary>
public sealed class SmartPileClickRequest
{
    /// <summary>料条 ID（1~6）。</summary>
    public int MaterialId { get; set; }

    /// <summary>料条名称。</summary>
    public string MaterialName { get; set; } = string.Empty;

    /// <summary>料堆编号。</summary>
    public string PileCode { get; set; } = string.Empty;

    /// <summary>料堆名称。</summary>
    public string PileName { get; set; } = string.Empty;

    /// <summary>机号（2~5）。</summary>
    public string MachineNo { get; set; } = "2";

    /// <summary>操作类型文本（堆料 / 取料）。</summary>
    public string OperationType { get; set; } = "堆料";

    /// <summary>料堆起点（米）。</summary>
    public double Start { get; set; }

    /// <summary>料堆终点（米）。</summary>
    public double End { get; set; }

    /// <summary>第一点走行位置（米，X 值）。</summary>
    public double X { get; set; }

    /// <summary>第一点回转角（度，Y 值）。</summary>
    public double Y { get; set; }

    /// <summary>第一点俯仰角（度，Z 值）。</summary>
    public double Z { get; set; }

    /// <summary>点击点实际走行位置（米）。</summary>
    public double ActualPosition { get; set; }

    /// <summary>第二点走行位置（米）。</summary>
    public double? Point2X { get; set; }

    /// <summary>第二点回转角（度）。</summary>
    public double? Point2Y { get; set; }

    /// <summary>第二点俯仰角（度）。</summary>
    public double? Point2Z { get; set; }

    /// <summary>是否优先使用历史数据（仅在历史操作正常时生效）。</summary>
    public bool UseHistoryData { get; set; }

    /// <summary>点击时间（ISO 字符串）。</summary>
    public string ClickTime { get; set; } = string.Empty;
}

/// <summary>
/// 3D 点击提交的处理结果。
/// </summary>
public sealed class SmartPileClickResponse
{
    /// <summary>PLC 下发是否成功。</summary>
    public bool Success { get; set; }

    /// <summary>结果说明。</summary>
    public string Message { get; set; } = string.Empty;

    /// <summary>解析后的操作模式。</summary>
    public string OperationType { get; set; } = string.Empty;

    /// <summary>机号。</summary>
    public string MachineNo { get; set; } = string.Empty;

    /// <summary>是否实际采用了历史数据。</summary>
    public bool UseHistoryData { get; set; }

    /// <summary>写入 PLC 的点位数量。</summary>
    public int TagsWritten { get; set; }
}

/// <summary>
/// PLC 下发的目标料堆信息，供前端自动定位。
/// </summary>
public sealed class SmartTargetPileDto
{
    /// <summary>目标料堆 ID。</summary>
    public string PileId { get; set; } = string.Empty;

    /// <summary>料堆名称。</summary>
    public string PileName { get; set; } = string.Empty;

    /// <summary>料堆编号。</summary>
    public string PileCode { get; set; } = string.Empty;

    /// <summary>所属料条编码。</summary>
    public string BarCode { get; set; } = string.Empty;

    /// <summary>起点（米）。</summary>
    public double StartStation { get; set; }

    /// <summary>终点（米）。</summary>
    public double EndStation { get; set; }

    /// <summary>料条 ID（1~6）。</summary>
    public int MaterialId { get; set; }

    /// <summary>当前机号。</summary>
    public string CurrentMachine { get; set; } = string.Empty;

    /// <summary>操作模式文本。</summary>
    public string OperationType { get; set; } = string.Empty;

    /// <summary>是否为正常连续操作。</summary>
    public bool IsNormalOperation { get; set; }
}

/// <summary>
/// 历史作业记录（用于方案分析与推送取值）。
/// </summary>
public sealed class SmartHistoryRecordDto
{
    /// <summary>大机号。</summary>
    public int MachineNo { get; set; }

    /// <summary>作业模式：0 堆料、1 取料、2 远程单动。</summary>
    public int OperationMode { get; set; }

    /// <summary>作业模式中文名。</summary>
    public string OperationModeText { get; set; } = string.Empty;

    /// <summary>大机走行位置。</summary>
    public double XPosition { get; set; }

    /// <summary>大机回转位置。</summary>
    public double YPosition { get; set; }

    /// <summary>大机俯仰位置。</summary>
    public double ZPosition { get; set; }

    /// <summary>回转初始角。</summary>
    public double StartAngle { get; set; }

    /// <summary>回转终止角。</summary>
    public double EndAngle { get; set; }

    /// <summary>取料起始层（1~5）。</summary>
    public int LayerCount { get; set; }

    /// <summary>首次回转方向（1 左转 / 2 右转）。</summary>
    public int RotateDirection { get; set; } = 1;

    /// <summary>模型 X 起始位置。</summary>
    public double XStartPosition { get; set; }

    /// <summary>步进总距离。</summary>
    public double TotalStepDistance { get; set; }

    /// <summary>已步进距离。</summary>
    public double AlreadyStepDistance { get; set; }

    /// <summary>记录时间。</summary>
    public DateTime CreateTime { get; set; }
}

/// <summary>料堆模型三维点（取料层计算用）。</summary>
public sealed class SmartPoint3Dto
{
    /// <summary>X 坐标。</summary>
    public double X { get; set; }

    /// <summary>Y 坐标（回转相关）。</summary>
    public double Y { get; set; }

    /// <summary>Z 坐标（俯仰相关）。</summary>
    public double Z { get; set; }
}

/// <summary>全自动取料单层参数。</summary>
public sealed class SmartLayerParameterDto
{
    /// <summary>层号（1~5）。</summary>
    public int LayerNumber { get; set; }

    /// <summary>回转角度第一次。</summary>
    public double RotateAngleFirst { get; set; }

    /// <summary>回转角度初始。</summary>
    public double RotateAngleStart { get; set; }

    /// <summary>回转角度终止。</summary>
    public double RotateAngleEnd { get; set; }

    /// <summary>首次回转方向。</summary>
    public int RotateDirectionFirst { get; set; } = 1;

    /// <summary>俯仰角度。</summary>
    public double PitchAngle { get; set; } = -2;

    /// <summary>X 轴向起始位。</summary>
    public double XStartPosition { get; set; }

    /// <summary>步进总距离。</summary>
    public double TotalStepDistance { get; set; }
}

/// <summary>
/// PLC 下发指定料堆后的方案分析结果。
/// </summary>
public sealed class SmartOperationAnalysisDto
{
    /// <summary>是否已有有效目标料堆。</summary>
    public bool Success { get; set; }

    /// <summary>方案分析文本。</summary>
    public string AnalysisResult { get; set; } = string.Empty;

    /// <summary>推荐操作文本。</summary>
    public string Recommendation { get; set; } = string.Empty;

    /// <summary>是否正常连续操作（同一机、同堆取类型且有历史记录）。</summary>
    public bool IsNormalOperation { get; set; }

    /// <summary>机号。</summary>
    public string MachineNo { get; set; } = string.Empty;

    /// <summary>操作类型文本。</summary>
    public string OperationType { get; set; } = string.Empty;

    /// <summary>PLC 下发料位号（1~30），未下发时为 0。</summary>
    public double Position { get; set; }

    /// <summary>目标料堆。</summary>
    public SmartTargetPileDto? TargetPile { get; set; }

    /// <summary>参考历史记录。</summary>
    public SmartHistoryRecordDto? HistoryRecord { get; set; }

    /// <summary>最近一次 PLC 下发说明。</summary>
    public string PlcStatus { get; set; } = string.Empty;

    /// <summary>状态更新时间。</summary>
    public DateTime UpdatedAt { get; set; }
}

/// <summary>
/// 模拟 PLC 下发料位号的请求（用于无实机环境下的功能验证）。
/// </summary>
public sealed class SmartPlcSignalRequest
{
    /// <summary>机号（2~5）。</summary>
    public string MachineNo { get; set; } = string.Empty;

    /// <summary>料位号（1~30）。</summary>
    public double Position { get; set; }

    /// <summary>仿真模式下页面当前的作业类型（堆料 / 取料）。</summary>
    public string? OperationType { get; set; }
}

/// <summary>
/// 按当前选中料条动态解析并模拟 PLC 下发料位号的请求（机号、作业、料位均由后端按方案规则推导）。
/// </summary>
public sealed class SmartMaterialSignalRequest
{
    /// <summary>料条 ID（1~6）。</summary>
    public int MaterialId { get; set; }
}

/// <summary>
/// 按具体料堆模拟 PLC 下发料位号的请求（机号、作业、料位均由后端按该料堆规则与历史记录推导）。
/// </summary>
public sealed class SmartPileSignalRequest
{
    /// <summary>料堆编号，如 B07。</summary>
    public string PileCode { get; set; } = string.Empty;
}

/// <summary>
/// 智能作业数据源与 PLC 通道的运行状态。
/// </summary>
public sealed class SmartOperationStatusDto
{
    /// <summary>是否运行在离线/仿真模式（不写真实 PLC）。</summary>
    public bool Simulation { get; set; }

    /// <summary>Redis 是否可用。</summary>
    public bool RedisAvailable { get; set; }

    /// <summary>PLC 分发服务是否已配置。</summary>
    public bool PlcConfigured { get; set; }

    /// <summary>第三方业务接口是否可用。</summary>
    public bool ThirdPartyAvailable { get; set; }

    /// <summary>当前料堆数据来源。</summary>
    public string PileDataSource { get; set; } = string.Empty;

    /// <summary>状态采集时间。</summary>
    public DateTime Timestamp { get; set; }
}

/// <summary>
/// 生产模型同步结果。
/// </summary>
public sealed class SmartModelSyncResultDto
{
    /// <summary>是否配置了生产模型下载地址。</summary>
    public bool Configured { get; set; }

    /// <summary>成功覆盖的模型文件名。</summary>
    public List<string> UpdatedFiles { get; set; } = new();

    /// <summary>沿用现有模型的数量。</summary>
    public int SkippedFiles { get; set; }

    /// <summary>同步失败的文件及原因。</summary>
    public Dictionary<string, string> FailedFiles { get; set; } = new();

    /// <summary>结果说明。</summary>
    public string Message { get; set; } = string.Empty;

    /// <summary>同步完成时间。</summary>
    public DateTime SyncedAt { get; set; } = DateTime.Now;
}
