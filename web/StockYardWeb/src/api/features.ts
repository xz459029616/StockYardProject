/**
 * 任务表补全功能 API 与类型
 * S1.4 异常波动拦截 / S3.3 参数调优台账 / S2.7 扩堆减堆建议
 */
import { get, post } from './request'
import type { PagedResult } from '@/types/api'

export const enum AnomalyLevel {
  Normal = 0,
  Warning = 1,
  Block = 2
}

export const enum RecheckStatus {
  Pending = 0,
  Reviewed = 1,
  Waived = 2
}

export const enum AdviceStatus {
  Pending = 0,
  Accepted = 1,
  Ignored = 2
}

export interface CalibrationAnomaly {
  id: number
  pileNo: string
  versionNo: string
  prevVersionNo: string | null
  currentVolume: number
  prevVolume: number | null
  changeRate: number | null
  level: AnomalyLevel
  trendFlag: boolean
  recheckStatus: RecheckStatus
  recheckBy: string | null
  recheckAt: string | null
  recheckNote: string | null
  reason: string | null
  createdAt: string
}

export interface AnomalySummary {
  total: number
  warningCount: number
  blockCount: number
  pendingRecheckCount: number
  trendCount: number
  warningPercent: number
  blockPercent: number
  trendWindow: number
  trendCumulativePercent: number
}

export interface TuningRecord {
  id: number
  scene: string
  pileNo: string | null
  orderType: number | null
  oldParamsJson: string
  newParamsJson: string
  reason: string
  adjustedBy: string
  actualEffectJson: string | null
  conclusion: string | null
  relatedOrderNo: string | null
  createdAt: string
}

export interface TuningSceneStat {
  scene: string
  total: number
  effective: number
  ineffective: number
  pending: number
  effectiveRate: number
}

export interface TuningStats {
  total: number
  scenes: TuningSceneStat[]
}

export interface PileAdvice {
  id: number
  pileNo: string
  adviceType: number
  currentTonnage: number
  suggestedQty: number
  availableDays: number | null
  reason: string
  basisJson: string | null
  status: AdviceStatus
  decidedBy: string | null
  decidedAt: string | null
  createdAt: string
}

export interface AdviceStats {
  total: number
  pending: number
  accepted: number
  ignored: number
  adoptionRate: number
}

/* ---------- S1.4 ---------- */

export function fetchAnomalies(params: {
  pileNo?: string
  level?: number
  status?: number
  page?: number
  pageSize?: number
}): Promise<PagedResult<CalibrationAnomaly>> {
  return get<PagedResult<CalibrationAnomaly>>('/calibration/anomaly', params as Record<string, unknown>, { silent: true })
}

export function fetchAnomalySummary(): Promise<AnomalySummary> {
  return get<AnomalySummary>('/calibration/anomaly/summary', undefined, { silent: true })
}

export function recheckAnomaly(payload: {
  id: number
  reviewer: string
  note: string
  waive?: boolean
}): Promise<CalibrationAnomaly> {
  return post<CalibrationAnomaly>('/calibration/anomaly/recheck', payload, { silent: true })
}

/* ---------- S3.3 ---------- */

export function fetchTunings(params: {
  scene?: string
  pileNo?: string
  page?: number
  pageSize?: number
}): Promise<PagedResult<TuningRecord>> {
  return get<PagedResult<TuningRecord>>('/tuning', params as Record<string, unknown>, { silent: true })
}

export function fetchTuningStats(): Promise<TuningStats> {
  return get<TuningStats>('/tuning/stats', undefined, { silent: true })
}

export function createTuning(payload: {
  scene: string
  pileNo?: string
  orderType?: number
  oldParamsJson: string
  newParamsJson: string
  reason: string
  adjustedBy: string
  relatedOrderNo?: string
}): Promise<TuningRecord> {
  return post<TuningRecord>('/tuning', payload, { silent: true })
}

export function applyTuningEffect(payload: {
  id: number
  effectJson: string
  conclusion: string
}): Promise<TuningRecord> {
  return post<TuningRecord>('/tuning/effect', payload, { silent: true })
}

/* ---------- S2.7 ---------- */

export function fetchAdvice(params: {
  pileNo?: string
  status?: number
  page?: number
  pageSize?: number
}): Promise<PagedResult<PileAdvice>> {
  return get<PagedResult<PileAdvice>>('/pile-advice', params as Record<string, unknown>, { silent: true })
}

export function fetchAdviceStats(): Promise<AdviceStats> {
  return get<AdviceStats>('/pile-advice/stats', undefined, { silent: true })
}

export function generateAdvice(payload: {
  dailyUseTons?: Record<string, number>
  pileNo?: string
  decidedBy?: string
}): Promise<PileAdvice[]> {
  return post<PileAdvice[]>('/pile-advice/generate', payload, { silent: true })
}

export function decideAdvice(payload: {
  id: number
  decidedBy: string
  accepted: boolean
}): Promise<PileAdvice> {
  return post<PileAdvice>('/pile-advice/decide', payload, { silent: true })
}
