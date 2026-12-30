/**
 * 标定（存量）与皮带秤（增量）双源核对类型
 * 与后端 StockYard.Shared/DualSourceInsightDto.cs 一一对应
 */

export interface DualSourceCalibration {
  id: number
  versionNo: string
  atLocal: string
  /** 结果入库时刻（采样时刻 + 结果延迟） */
  resultAtLocal: string
  /** 采样时刻是否来自定时任务批次号 */
  scanAtTrusted: boolean
  volume: number
  tonnage: number
  /** 堆积密度 t/m³ = tonnage / volume */
  density: number | null
}

export interface DualSourcePoint {
  at: string
  /** calibration | meter */
  kind: 'calibration' | 'meter' | string
  calibrationQty: number | null
  density: number | null
  predictedQty: number | null
  delta: number | null
}

export interface DualSourceCheck {
  /** 上一轮标定时刻与吨位（推算起点） */
  baselineAt: string
  baselineTonnage: number
  /** 本轮标定扫描时刻 */
  calibrationAt: string
  /** 本轮结果入库时刻 */
  resultAt: string
  scanAtTrusted: boolean
  versionNo: string
  volume: number
  density: number | null
  /** 两轮标定之间的皮带秤增量累计 */
  deltaQty: number
  readingCount: number
  /** 按 5 分钟粒度本段应有读数和 */
  expectedReadingCount: number
  /** 有效读数是否明显不足 */
  readingGap: boolean
  abnormalReadingCount: number
  /** 推算库存 = baselineTonnage + deltaQty */
  predictedQty: number
  /** 核对库存 = 本轮标定吨位 */
  actualQty: number
  diffQty: number
  /** 百分数 */
  diffRate: number | null
  note: string
}

export interface DualSourcePile {
  pileNo: string
  pileType: string | null
  isKnownPile: boolean
  baseline: DualSourceCalibration | null
  latestCalibration: DualSourceCalibration | null
  cumulativeDelta: number
  readingCount: number
  abnormalReadingCount: number
  predictedQty: number | null
  actualQty: number | null
  actualSource: string
  diffQty: number | null
  /** 百分数，例如 1.25 表示 1.25% */
  diffRate: number | null
  status: string
  note: string
  /** 每轮标定的逐条核对明细 */
  checks: DualSourceCheck[]
  points: DualSourcePoint[]
}

export interface DualSourceHealth {
  meterReadingCount: number
  abnormalReadingCount: number
  calibrationCountInWindow: number
  /** 上报周期（分钟）：皮带秤 5、标定 60、结果延迟 10 */
  beltIntervalMinutes: number
  calibrationIntervalMinutes: number
  calibrationResultDelayMinutes: number
  /** 时标模型说明 */
  timingNote: string
  lastCalibrationAtLocal: string | null
  unmatchedPileNos: string[]
  recentCalibTaskErrors: string[]
  message: string
}

export interface DualSourceInsight {
  generatedAt: string
  from: string
  to: string
  piles: DualSourcePile[]
  health: DualSourceHealth
}
