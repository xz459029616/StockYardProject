/**
 * 交接班 API（A11）。
 *
 * <para>交接班记录含"交接时点的未完成任务快照"，用于事后追溯，
 * 因此查询接口与提交接口同样重要——只有提交没有查询，
 * 交接班看板就是空的。</para>
 */
import { get, post } from './request'
import type { ShiftHandoverDto } from '@/types/business'

/** 提交交接班请求 */
export interface SubmitHandoverRequest {
  /** 交班班次 */
  shiftFrom: string
  /** 接班班次 */
  shiftTo: string
  /** 交班人 */
  handoverBy?: string
  /** 接班人 */
  receiverBy?: string
  /** 未完成任务快照（JSON 字符串） */
  pendingItemsJson?: string
  /** 备注 */
  notes?: string
}

/**
 * 提交交接班确认。
 */
export function submitHandover(payload: SubmitHandoverRequest): Promise<ShiftHandoverDto> {
  return post<ShiftHandoverDto>('/handover', payload, { silent: true })
}

/**
 * 分页查询交接班记录。
 *
 * @param params 页码与每页条数
 */
export function listHandovers(params: { page?: number; pageSize?: number } = {}): Promise<{
  items: ShiftHandoverDto[]
  total: number
  page: number
  pageSize: number
}> {
  return get<{
    items: ShiftHandoverDto[]
    total: number
    page: number
    pageSize: number
  }>('/handover', params as Record<string, unknown>, { silent: true })
}
