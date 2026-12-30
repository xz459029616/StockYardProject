/**
 * 作业指令与交接班 API
 * 对应后端 WorkOrderController 与 HandoverController
 */
import { get, post } from './request'
import type {
  WorkOrderDto,
  CreateWorkOrderRequestDto,
  CompleteWorkOrderRequestDto,
  ShiftHandoverDto,
  ShiftHandoverRequestDto
} from '@/types/business'
import type { PagedResult } from '@/types/api'
import { WorkOrderStatus } from '@/types/business'
import { ApiError } from './request'

/** 页面使用的作业指令视图模型 */
export interface WorkOrderViewDto {
  id: string
  orderNo: string
  /** 作业类型文案 */
  workType: string
  pileNo: string
  pileType: string
  /** 计划吨位 */
  planTonnage: number
  /** 实际吨位 */
  actualTonnage: number
  /** 设备编号 */
  equipment?: string
  /** 状态文案 */
  statusText?: string
  /** 状态数值（用于与后端枚举比较） */
  status?: number
  /** 班组（服务端暂未提供，保留占位） */
  team?: string
  issuedAt?: string
  remark?: string

  /* ---------- 指令-反馈配对评价指标（S3.2） ---------- */
  /** 偏差率 %；未完成配对为 null */
  deviationRate?: number | null
  /** 响应时间（分钟）；未配对为 null */
  responseMinutes?: number | null
  /** 超调幅度（比例，正值超调负值欠量）；未配对为 null */
  supershootRatio?: number | null
  /** 偏差原因中文文案（后端已给出） */
  deviationCauseLabel?: string | null
  /** 配对到的标定版本号，用于追溯实际量来源 */
  pairedCalibVer?: string | null
}

const ORDER_TYPE_TEXT: Record<number, string> = {
  0: '堆料',
  1: '取料',
  2: '扩堆',
  3: '减堆'
}

const STATUS_TEXT: Record<number, string> = {
  0: '待执行',
  1: '执行中',
  2: '已完成',
  3: '已取消'
}

/** 后端 DTO → 页面视图模型 */
function toView(d: WorkOrderDto): WorkOrderViewDto {
  return {
    id: String(d.id),
    orderNo: d.orderNo,
    workType: ORDER_TYPE_TEXT[d.orderType] ?? '其他',
    pileNo: d.pileNo ?? '',
    pileType: '',
    planTonnage: d.planQty,
    actualTonnage: d.actualQty,
    equipment: d.machineNo ?? undefined,
    statusText: STATUS_TEXT[d.status] ?? '',
    status: d.status,
    issuedAt: d.issuedAt,
    deviationRate: d.deviationRate ?? null,
    responseMinutes: d.responseMinutes ?? null,
    supershootRatio: d.supershootRatio ?? null,
    deviationCauseLabel: d.deviationCauseLabel ?? null,
    pairedCalibVer: d.pairedCalibVer ?? null
  }
}

/** 作业指令分页查询 */
export function listWorkOrder(params?: {
  machineNo?: string
  status?: number
  page?: number
  pageSize?: number
}): Promise<PagedResult<WorkOrderViewDto>> {
  return get<PagedResult<WorkOrderDto>>('/workorder', params as Record<string, unknown>, {
    silent: true
  }).then((r) => ({
    ...r,
    items: (r.items ?? []).map(toView)
  }))
}

/** 下发作业指令（指令编号由服务端生成） */
export function issueWorkOrder(payload: CreateWorkOrderRequestDto): Promise<WorkOrderDto> {
  return post<WorkOrderDto>('/workorder', payload, { silent: true })
}

/** 完成作业指令并回填实际量 */
export function completeWorkOrder(
  payload: CompleteWorkOrderRequestDto
): Promise<WorkOrderDto> {
  return post<WorkOrderDto>('/workorder/complete', payload, { silent: true })
}

/** 提交交接班确认（双方身份与时间落库） */
export function submitHandover(
  payload: ShiftHandoverRequestDto
): Promise<ShiftHandoverDto> {
  return post<ShiftHandoverDto>('/handover', payload, { silent: true })
}

/* ---------- 兼容别名（供既有页面使用） ---------- */

/** @deprecated 请改用 listWorkOrder */
export const fetchWorkOrders = listWorkOrder

/** @deprecated 服务端未提供交接班列表查询，此处返回空数组 */
export async function fetchHandovers(_params?: Record<string, unknown>): Promise<never[]> {
  return []
}

/** @deprecated 请改用 submitHandover */
export const confirmHandover = submitHandover

/**
 * 更新作业指令状态。
 *
 * 后端只提供"完成并回填实际量"一个写接口（POST /workorder/complete），
 * 这里是页面"改状态"的统一出口：非完成状态在服务端语义上属于"取消"，
 * 这里做一层映射，避免页面直接拼请求体。
 */
export async function updateWorkOrderStatus(
  id: string,
  status: number
): Promise<WorkOrderViewDto> {
  const numericId = Number(id)
  if (status === WorkOrderStatus.Completed) {
    // 完成：实际量由标定增量自动回填，此处传 0 触发服务端配对逻辑
    const dto = await completeWorkOrder({ id: numericId, actualQty: 0 })
    return toView(dto)
  }

  // 非完成状态：服务端暂未开放取消接口，提示由服务端统一管控
  throw new ApiError(
    '服务端暂未开放该状态变更操作，请通过作业完成接口回填实际量',
    20001 // BusinessRuleViolation
  )
}
