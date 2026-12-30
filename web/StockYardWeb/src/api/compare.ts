/**
 * 双库对比与偏差归因 API
 * 对应后端 CompareController
 */
import { get, post } from './request'
import type { CompareResultDto, AssignCauseRequestDto } from '@/types/business'
import type { CompareAnalytics, CompareRunRequest } from '@/types/analytics'
import type { DualSourceInsight } from '@/types/dualSource'
import type { PagedResult } from '@/types/api'

/** 对比台账分页查询（严重偏差项置顶） */
export function listCompare(params?: {
  pileNo?: string
  level?: number
  /** 仅返回有偏差项；由服务端过滤，保证分页 total 准确 */
  onlyDeviation?: boolean
  page?: number
  pageSize?: number
}): Promise<PagedResult<CompareResultDto>> {
  return get<PagedResult<CompareResultDto>>('/compare', params as Record<string, unknown>, {
    silent: true
  })
}

/**
 * 提交偏差归因。
 * causeType 必填——归因字段与对比同时上线，不允许留空。
 */
export function assignCause(payload: AssignCauseRequestDto): Promise<CompareResultDto> {
  return post<CompareResultDto>('/compare/cause', payload, { silent: true })
}

/**
 * 手动补算一次双库对比（A4）。
 *
 * pileNo / scanQty / meterQty 都必须由调用方明确给出——
 * 定时任务曾用空请求体触发对比，结果全部被服务端以「料堆编号不能为空」拒绝，
 * 每日对比其实一条都没生成。这里不做任何「自动猜值」。
 */
export function runCompare(payload: CompareRunRequest): Promise<CompareResultDto> {
  return post<CompareResultDto>('/compare/run', payload, { silent: true })
}

/**
 * 对比归因趋势分析（S1.5）：归因分布、待归因挂账、疑似设备问题、
 * 今日对比缺口、每日偏差走势。只读，基于 MySQL 已有对比记录。
 */
export function fetchCompareAnalytics(days = 30): Promise<CompareAnalytics> {
  return get<CompareAnalytics>('/compare/trend', { days }, { silent: true })
}

/* ---------- 标定 × 皮带秤 双源核对 ---------- */

/**
 * 读取双源核对结果（只读）。
 * hours 为窗口长度；后端按「基线标定 + 区间增量积分」推算库存，不写偏差台账。
 */
export function fetchDualSourceInsight(params: {
  hours?: number
  from?: string
  to?: string
  pileNo?: string
}): Promise<DualSourceInsight> {
  return get<DualSourceInsight>('/meter/compare/insight', params as Record<string, unknown>, {
    silent: true
  })
}

/* ---------- 兼容别名（供既有页面使用） ---------- */

/** @deprecated 请改用 listCompare */
export const fetchCompareResults = listCompare

/** @deprecated 请改用 assignCause */
export const submitCause = assignCause
