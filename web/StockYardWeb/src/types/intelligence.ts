/**
 * 智能洞察类型定义
 * 对应后端 IntelligenceController 的三个只读接口：
 *   GET /api/intelligence/advices          统一建议中心
 *   GET /api/intelligence/device-health    设备健康度（M2）
 *   GET /api/intelligence/material-forecast 物料需求预测（M3）
 */

/** 建议级别数值（与后端 AdviceLevel 枚举一致） */
export enum AdviceLevel {
  Info = 0,
  Warning = 1,
  Critical = 2
}

/** SignalR 智能建议推送方法名（与后端 AlertHub.ReceiveAdviceMethod 一致） */
export const SIGNALR_ADVICE_METHOD = 'ReceiveSmartAdvices'

/** 单条智能建议 */
export interface SmartAdvice {
  id: string
  category: string
  categoryText: string
  level: AdviceLevel
  priority: number
  title: string
  detail: string
  suggestion: string
  evidence: string[]
  dataAt: string | null
  confidence: number
  ruleVersion: string
  pileNo: string | null
  route: string | null
}

/** 数据来源统计 */
export interface AdviceSourceStat {
  category: string
  categoryText: string
  count: number
}

/** 统一建议中心 */
export interface SmartAdviceCenter {
  generatedAt: string
  ruleVersion: string
  codeVersion: string
  totalCount: number
  criticalCount: number
  warningCount: number
  items: SmartAdvice[]
  sources: AdviceSourceStat[]
}

/** 设备健康度单项（M2） */
export interface DeviceHealthItem {
  pileNo: string
  pileType: string
  score: number
  level: string
  compareCount: number
  deviatedCount: number
  severeCount: number
  consecutiveDays: number
  maxAbsDiffRate: number
  pendingAnomalyCount: number
  anomalyCount: number
  abnormalMeterCount: number
  deductions: string[]
  dataAt: string | null
}

/** 设备健康度（M2） */
export interface DeviceHealth {
  generatedAt: string
  ruleVersion: string
  windowDays: number
  items: DeviceHealthItem[]
}

/** 补料建议单项（M3） */
export interface RefillAdviceItem {
  pileNo: string
  pileType: string
  currentTonnage: number
  dailyConsumption: number
  forecastConsumption: number
  plannedInbound: number
  projectedTonnage: number
  availableDays: number | null
  suggestedRefillQty: number
  level: string
  confidence: number
  evidence: string[]
  dataAt: string | null
}

/** 物料需求预测（M3） */
export interface MaterialForecast {
  generatedAt: string
  ruleVersion: string
  shiftCount: number
  hoursPerShift: number
  windowDays: number
  items: RefillAdviceItem[]
}
