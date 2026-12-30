/**
 * 料堆台账 API
 * 对应后端 CalibrationController 的 GET /api/stockpile
 */
import { get, put } from './request'
import type { PileDto } from '@/types/business'
import type { DailyTrend } from '@/types/analytics'

/**
 * 查询料堆当前状态。
 * 返回值不带分页包装——台账数据量小（料堆数量有限），一次取全量更简单。
 */
export function listStockpile(params?: {
  pileNo?: string
  pileType?: string
}): Promise<PileDto[]> {
  return get<PileDto[]>('/stockpile', params as Record<string, unknown>, { silent: true })
}

/* ---------- 兼容别名（供既有页面使用） ---------- */

/**
 * 更新料堆料种（把 UNKNOWN 补录为实际物料名称）。
 * 只改 pile_type，不影响吨位/体积/标定版本。
 */
export function updatePileType(pileNo: string, pileType: string): Promise<PileDto> {
  return put<PileDto>(`/stockpile/${encodeURIComponent(pileNo)}/pile-type`, { pileType })
}

/** @deprecated 请改用 listStockpile */
export const fetchPiles = listStockpile

/** @deprecated 料种列表可由 listStockpile 的结果推导，此处返回去重后的料种 */
export async function fetchPileTypes(): Promise<string[]> {
  const piles = await listStockpile()
  return Array.from(new Set(piles.map((p) => p.pileType)))
}

/** 料堆库存趋势点（看板图表用的简化形状） */
export interface PileTrendPoint {
  /** 日期（yyyy-MM-dd） */
  date: string
  /** 当日总吨位 */
  tonnage: number
  /** 当日总体积 m³ */
  volume: number
}

/**
 * 近 N 日真实库存趋势（S2.5 / REQ-017）。
 *
 * <para>早期版本只把「当前台账快照」包装成一个点返回，图上永远只有一天，
 * 却被标成「近 7 日趋势」。现在改为调用 GET /api/report/trend：
 * 后端逐日汇总各堆最新标定值，并补齐无数据日期，保证时间轴连续。</para>
 *
 * <para>数据源是本地 MySQL 的标定流水与作业单，不依赖任何现场设备。</para>
 */
export async function fetchPileTrend(days = 7): Promise<PileTrendPoint[]> {
  const trend = await get<DailyTrend>('/report/trend', { days }, { silent: true })
  return (trend.points ?? []).map((p) => ({
    date: String(p.date).slice(0, 10),
    tonnage: Number(p.totalTonnage),
    volume: Number(p.totalVolume)
  }))
}
