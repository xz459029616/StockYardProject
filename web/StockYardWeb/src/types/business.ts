/**
 * 业务 DTO 类型 —— 与后端 StockYard.Shared 一一对应。
 *
 * 重要：本文件由后端契约驱动，任何字段变更都必须同步后端 DTO。
 * 校验命令：python tools/check_api_contract.py
 */

/** 作业类型（对应后端 OrderType 枚举） */
export const OrderType = {
  // 键名与后端 StockYard.Domain.Enums.OrderType 严格一致。
  // 之前前端叫 Stock/Fetch/Expand/Reduce，后端叫 Stocking/Reclaiming/Expanding/Reducing，
  // 数值虽相同但名字对不上，维护时极易看错。
  Stocking: 0,
  Reclaiming: 1,
  Expanding: 2,
  Reducing: 3
} as const
export type OrderTypeValue = (typeof OrderType)[keyof typeof OrderType]

/** 作业指令状态（对应后端 WorkOrderStatus 枚举） */
export const WorkOrderStatus = {
  Pending: 0,
  InProgress: 1,
  Completed: 2,
  Cancelled: 3
} as const
export type WorkOrderStatusValue = (typeof WorkOrderStatus)[keyof typeof WorkOrderStatus]

/** 偏差分级（对应后端 CompareLevel 枚举） */
export const CompareLevel = {
  Normal: 0,
  Warning: 1,
  Severe: 2
} as const
export type CompareLevelValue = (typeof CompareLevel)[keyof typeof CompareLevel]

/** 偏差归因类型（对应后端 CauseType 枚举） */
export const CauseType = {
  MeterDrift: 0,
  ScanDeviation: 1,
  BeltScaleError: 2,
  ManualEntryError: 3,
  ActualMixing: 4,
  Undetermined: 5
} as const
export type CauseTypeValue = (typeof CauseType)[keyof typeof CauseType]

/**
 * 归因类型 → 中文文案。
 *
 * <para>放在类型层是作为<b>单一来源</b>：对比页的标签与下拉选项都从这里取，
 * 避免各处各写一份 switch 而出现不一致（曾出现"下拉用函数、标签用另一套映射"的情况）。</para>
 */
export const CauseTypeLabel: Record<CauseTypeValue, string> = {
  [CauseType.MeterDrift]: '计量秤漂移',
  [CauseType.ScanDeviation]: '扫描标定偏差',
  [CauseType.BeltScaleError]: '皮带称重误差',
  [CauseType.ManualEntryError]: '人工录入错误',
  [CauseType.ActualMixing]: '实际混料',
  [CauseType.Undetermined]: '待定'
}

/**
 * 指令执行偏差原因（对应后端 DeviationCauseType 枚举，需求 S3.2.8）。
 *
 * 与 CauseType 的区别：CauseType 解释"两个库存为什么对不上"，
 * 本枚举解释"这单活为什么干成这样"。
 * 只有 ParameterError 属于控制精度问题（要调参），其余属于执行环境问题（要修仪表/现场）。
 */
export const DeviationCauseType = {
  ParameterError: 0,
  SensorJitter: 1,
  EarlyDeparture: 2,
  ShapeAnomaly: 3,
  Undetermined: 4
} as const
export type DeviationCauseTypeValue =
  (typeof DeviationCauseType)[keyof typeof DeviationCauseType]

/** 偏差原因 → 中文文案（与后端 DeviationCauseLabels 一致） */
export const DeviationCauseLabel: Record<DeviationCauseTypeValue, string> = {
  [DeviationCauseType.ParameterError]: '参数错',
  [DeviationCauseType.SensorJitter]: '传感器抖动',
  [DeviationCauseType.EarlyDeparture]: '提前离场',
  [DeviationCauseType.ShapeAnomaly]: '形态异常',
  [DeviationCauseType.Undetermined]: '待定'
}

/** 防混料处理动作（对应后端 MixAction 枚举） */
export const MixAction = {
  Clear: 0,
  Waive: 1,
  /** 批次切换已实际执行（追溯切换历史用） */
  Switch: 2
} as const
export type MixActionValue = (typeof MixAction)[keyof typeof MixAction]

/** 物料预警级别（对应后端 AlertLevel 枚举） */
export const AlertLevel = {
  None: 0,
  Yellow: 1,
  Red: 2
} as const
export type AlertLevelValue = (typeof AlertLevel)[keyof typeof AlertLevel]

/** 料堆当前状态 */
export interface PileDto {
  pileNo: string
  pileType: string
  /** 体积 m³ */
  volume: number
  /** 吨位 t */
  tonnage: number
  /** 当前标定版本号，用于追溯 */
  calibVer: string
  /** 点云文件路径引用 */
  cloudPath: string | null
  updatedAt: string
  /** 所属料场（服务端暂未提供，保留占位） */
  yard?: string
  /** 标定状态（服务端暂未提供，保留占位） */
  postStatus?: string
  /** 备注（服务端暂未提供，保留占位） */
  remark?: string
}

/** 标定上报请求 */
export interface CalibrationRequestDto {
  pileNo: string
  pileType?: string | null
  /** 体积 m³ */
  volume: number
  /** 吨位 t */
  tonnage: number
  /** 边界参数 JSON（面与分割点） */
  boundaryJson?: string | null
  /** 点云文件路径（只传路径，不传本体） */
  cloudPath?: string | null
  operatorId?: string | null
  scanNo?: string | null
  /** 是否为异常波动后的复核标定 */
  recheckFlag?: boolean
}

/** 标定上报响应 */
export interface CalibrationResponseDto {
  /** 服务端生成的标定版本号 */
  versionNo: string
  /** 料堆存量是否已同步更新 */
  stockpileUpdated: boolean
  createdAt: string
  recordId: number

  /* ---------- 指令-反馈配对结果（S3.2） ---------- */
  /** 配对到的作业指令单号；未配对为 null */
  pairedOrderNo?: string | null
  /** 配对出的实际完成量 t；未配对为 null */
  pairedActualQty?: number | null
  /** 偏差率 %；未配对为 null */
  deviationRate?: number | null
  /** 响应时间（分钟）；未配对为 null */
  responseMinutes?: number | null
  /** 超调幅度（比例，正值超调、负值欠量）；未配对为 null */
  supershootRatio?: number | null
  /** 偏差原因分类；未配对为 null */
  deviationCause?: DeviationCauseTypeValue | null
}

/** 标定批量上报中单条成功记录（对应后端 CalibrationBatchItemDto） */
export interface CalibrationBatchItemDto {
  /** 批次内序号（从 1 开始） */
  index: number
  pileNo: string
  /** 扫描单号/批次号 */
  scanNo?: string | null
  /** 服务端生成的版本号 */
  versionNo: string
  recordId: number
  createdAt: string
  pairedOrderNo?: string | null
  anomalyLevel?: number | null
}

/**
 * 标定批量上报结果（对应后端 CalibrationBatchResultDto）。
 *
 * 与单条上报不同：整体 code=0 只代表请求被受理，必须检查 accepted / duplicated / rejected。
 */
export interface CalibrationBatchResultDto {
  submitted: number
  accepted: number
  duplicated: number
  rejected: number
  /** 失败/重复明细，最多前 20 条 */
  errors: string[]
  /** 成功入库明细，含服务端生成的版本号 */
  items: CalibrationBatchItemDto[]
}

/** 标定历史记录 */
export interface CalibrationHistoryDto {
  id: number
  pileNo: string
  versionNo: string
  volume: number
  tonnage: number
  boundaryJson?: string | null
  operatorId?: string | null
  scanNo?: string | null
  recheckFlag: boolean
  createdAt: string
}

/** 作业指令 */
export interface WorkOrderDto {
  id: number
  orderNo: string
  machineNo: string | null
  pileNo: string | null
  orderType: OrderTypeValue
  /** 计划量 t */
  planQty: number
  /** 实际完成量 t，由标定增量自动回填 */
  actualQty: number
  status: WorkOrderStatusValue
  issuedBy: string | null
  issuedAt: string
  finishedAt: string | null

  /* ---------- 三项评价指标（S3.2.5 / S3.2.6 / S3.2.7） ---------- */
  /** 偏差率 %：|实际量-计划量| / 计划量 × 100；未配对为 null */
  deviationRate?: number | null
  /** 响应时间（分钟）：完成时间 - 下发时间；未配对为 null */
  responseMinutes?: number | null
  /** 超调幅度（比例，保留符号）；未配对为 null */
  supershootRatio?: number | null
  /** 偏差原因分类；未配对为 null */
  deviationCause?: DeviationCauseTypeValue | null
  /** 偏差原因中文文案（后端已给出，前端直接展示） */
  deviationCauseLabel?: string | null
  /** 配对到的标定版本号（追溯实际量来源） */
  pairedCalibVer?: string | null
}

/** 作业指令下发请求 */
export interface CreateWorkOrderRequestDto {
  orderNo?: string | null
  machineNo?: string | null
  pileNo?: string | null
  orderType: OrderTypeValue
  /** 计划量 t */
  planQty: number
  issuedBy?: string | null
}

/** 实际量回填请求 */
export interface CompleteWorkOrderRequestDto {
  id: number
  /** 实际完成量 t */
  actualQty: number
  finishedAt?: string | null
}

/** 双库对比结果 */
export interface CompareResultDto {
  id: number
  pileNo: string
  statDate: string
  /** 扫描库存 t */
  scanQty: number
  /** 计量库存 t */
  meterQty: number
  diffQty: number
  /** 偏差率（百分数数值，2.5 表示 2.5%） */
  diffRate: number
  level: CompareLevelValue
  causeType: CauseTypeValue | null
  causeNote: string | null
  /** 是否为趋势性偏移（连续同向） */
  trendFlag: boolean
  handledBy: string | null
  handledAt: string | null
}

/** 归因提交请求 */
export interface AssignCauseRequestDto {
  id: number
  causeType: CauseTypeValue
  causeNote?: string | null
  handledBy?: string | null
}

/** 批次切换校验请求 */
export interface MixSwitchRequestDto {
  batchNo: string
  /** 受料槽实时称重（千克 kg） */
  hopperWeight: number
  /** 本批皮带累计（千克 kg） */
  beltQty: number
  /** 余料阈值（千克 kg），为空则用服务端配置 */
  threshold?: number | null
}

/** 批次切换校验响应 */
export interface MixSwitchResponseDto {
  /** 是否允许切换 */
  allowed: boolean
  /** 余料量（千克 kg） */
  residueQty: number
  reason: string
  /** 是否需要执行清空作业 */
  needClear: boolean
  /** 实际使用的阈值（千克 kg） */
  threshold: number
  mixCheckId?: number | null
}

/** 余料豁免请求 */
export interface MixWaiveRequestDto {
  batchNo: string
  hopperWeight: number
  beltQty: number
  /** 豁免原因（必填） */
  waivedReason: string
  /** 批准人（必填，不可由操作员自行放行） */
  waivedBy: string
}

/** 防混料记录 */
export interface MixCheckDto {
  id: number
  batchNo: string
  hopperWeight: number
  beltQty: number
  residueQty: number
  action: MixActionValue
  waivedBy: string | null
  waivedReason: string | null
  createdAt: string
}

/** 交接班记录 */
export interface ShiftHandoverDto {
  id: number
  shiftFrom: string
  shiftTo: string
  handoverBy: string | null
  receiverBy: string | null
  /** 遗留待处理事项 JSON */
  pendingItemsJson: string | null
  notes: string | null
  confirmedAt: string | null
}

/** 交接班请求 */
export interface ShiftHandoverRequestDto {
  shiftFrom: string
  shiftTo: string
  handoverBy?: string | null
  receiverBy?: string | null
  pendingItemsJson?: string | null
  notes?: string | null
}

/** 物料充足性预警 */
export interface MaterialAlertDto {
  pileNo: string
  pileType: string
  /** 当前库存吨位 t */
  currentTonnage: number
  /** 日均消耗量 t/天 */
  dailyConsumption: number
  /** 可支撑天数；null 表示无消耗记录、天数无意义 */
  availableDays: number | null
  level: AlertLevelValue
  /** 预警类型：normal 正常 / shortage 缺料 / overstock 料多（S1.6） */
  alertType?: 'normal' | 'shortage' | 'overstock'
  reason: string
  calculatedAt: string
}

/** 作业参数模板 */
export interface ParamTemplateDto {
  id: number
  templateName: string
  pileNo: string | null
  orderType: OrderTypeValue
  /** 参数集合 JSON */
  paramsJson: string | null
  createdBy: string | null
  createdAt: string
}

/** 作业参数模板请求 */
export interface ParamTemplateRequestDto {
  templateName: string
  pileNo?: string | null
  orderType: OrderTypeValue
  paramsJson?: string | null
  createdBy?: string | null
}



/** 标定上报后的界面状态 */

/* ============================================================
 * 标定页视图模型
 * 这些类型是页面内部使用的形状，与后端 DTO 的差异由 API 层转换。
 * ============================================================ */

/** 标定页用的标定记录视图模型 */
export interface CalibrationDto {
  pileNo: string
  versionNo: string
  /** 与 versionNo 同值，页面多处按"标定版本"语义引用 */
  calibVer: string
  volume: number
  tonnage: number
  boundaryJson?: string | null
  operatorId?: string | null
  /** 与 operatorId 同值，页面用"操作人"语义引用 */
  operator: string
  scanNo?: string | null
  recheckFlag: boolean
  createdAt: string
  /** 与 createdAt 同值 */
  updatedAt: string
}


/**
 * 标定上报后的界面状态。
 *
 * 核心语义：<b>标定完成 ≠ 入库完成</b>。
 * 标定完成表示界面已算出体积吨位（操作员的活干完了）；
 * 入库完成表示数据已进入台账（其他人能看到）。
 * 入库失败时现场作业不得中断——由前端入队重传。
 */
export interface CalibrationSubmitResult {
  /** 标定是否完成 */
  calibrated: boolean
  /** 是否已入库 */
  posted: boolean
  /** 服务端返回的版本号 */
  versionNo?: string
  /** 标定版本号（与 versionNo 同值，兼容旧引用） */
  calibVer?: string
  /** 流水主键（与 versionNo 同源，兼容旧引用） */
  calibrationId?: string
  /** 入库失败原因 */
  postError?: string
  /** 提示信息 */
  message?: string
  /** 入库完成时刻 */
  updatedAt?: string
  /**
   * 指令-反馈配对摘要（S3.2）。
   * 标定落库后若与待执行作业指令配对成功，后端会返回偏差率/响应时间/超调幅度/偏差原因，
   * 由 API 层拼成一段可直接展示的中文文本，避免页面再解析一遍后端字段。
   */
  pairingText?: string
}

/** 料堆简要信息（标定页下拉用） */
export interface PileBriefDto {
  pileNo: string
  pileType: string
  volume: number
  tonnage: number
  calibVer: string
}

/** 标定页的离线队列条目 */
export interface CalibrationQueueItem {
  /** 队列唯一标识 */
  id: string
  /** 待上报的标定数据 */
  payload: CalibrationRequestDto
  /** 入队时间 */
  queuedAt: string
  /** 已重试次数 */
  retryCount: number
  /** 最后一次失败原因 */
  lastError?: string
}

/** 作业指令状态 → 中文文案 */
export const WorkOrderStatusLabel: Record<number, string> = {
  [WorkOrderStatus.Pending]: '待执行',
  [WorkOrderStatus.InProgress]: '执行中',
  [WorkOrderStatus.Completed]: '已完成',
  [WorkOrderStatus.Cancelled]: '已取消'
}

/**
 * SignalR 推送契约。
 *
 * <para><b>必须与后端一致</b>：后端 <c>StockYard.Api.Hubs.AlertHub.ReceiveMethod</c>
 * 推的是方法名 <c>ReceiveMaterialAlerts</c>，载荷是<b>预警数组本体</b>（不是包了一层的对象）。</para>
 *
 * <para>之前前端监听的是 <c>ReceiveAlert</c> 且按 <c>{ alerts: [...] }</c> 解构，
 * 两处都不匹配——推送<b>从未被接收过</b>，页面却显示"实时连接已建立"，
 * 实际只有 60 秒轮询在生效。</para>
 */
export const SIGNALR_ALERT_METHOD = 'ReceiveMaterialAlerts'
