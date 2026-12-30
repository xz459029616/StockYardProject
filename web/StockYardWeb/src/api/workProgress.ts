/**
 * 作业进度看板 API（S2.4 + CR-010）。
 *
 * 计划侧来自 work_plan，实际量由后端从 work_order 自动配对；
 * 前端只展示服务端判定结果，不在本地重算，避免口径不一致。
 */
import { get, post } from './request'
import type { PagedResult } from '@/types/api'

export const enum PlanTaskType {
  CarDumper = 0,
  TruckOre = 1,
  Excavator = 2,
  Machine = 3
}

export const enum PlanSourceKind {
  Automatic = 0,
  Manual = 1
}

export const enum ProgressState {
  NoPlan = 0,
  NotStarted = 1,
  InProgress = 2,
  UnderTarget = 3,
  Achieved = 4
}

export interface WorkProgressBlock {
  taskType: PlanTaskType
  taskTypeName: string
  planQty: number
  actualQty: number
  remainingQty: number
  completionRate: number
  state: ProgressState
  stateLabel: string
  runningOrderCount: number
  completedOrderCount: number
  sourceLabel: string
  isAutomatic: boolean
  sourceUpdatedAt: string | null
  planRecordCount: number
}

export interface WorkProgressTrend {
  statDate: string
  planQty: number
  actualQty: number
  completionRate: number
}

export interface RunningMachineOrder {
  orderNo: string
  machineNo: string
  pileNo: string
  orderType: number
  orderTypeName: string
  planQty: number
  actualQty: number
  status: number
  statusLabel: string
  issuedAt: string
  issuedBy: string
}

export interface WorkProgressDashboard {
  statDate: string
  blocks: WorkProgressBlock[]
  trend: WorkProgressTrend[]
  runningMachineOrderCount: number
  runningMachineOrders: RunningMachineOrder[]
  generatedAt: string
}

export interface WorkPlan {
  id: number
  planDate: string
  taskType: PlanTaskType
  pileNo: string | null
  machineNo: string | null
  planQty: number
  sourceKind: PlanSourceKind
  sourceName: string
  sourceUpdatedAt: string
  enteredBy: string | null
  remark: string | null
  createdAt: string
}

export interface WorkPlanCreate {
  planDate: string
  taskType: PlanTaskType
  planQty: number
  pileNo?: string | null
  machineNo?: string | null
  sourceKind: PlanSourceKind
  sourceName: string
  sourceUpdatedAt?: string | null
  enteredBy?: string | null
  remark?: string | null
}

/** 作业进度看板汇总（四类任务 + 近7日趋势 + 大机执行状态）。 */
export function getWorkProgressDashboard(statDate?: string) {
  return get<WorkProgressDashboard>('/work-progress/dashboard', { statDate })
}

/** 作业计划分页查询。 */
export function getWorkPlans(params: {
  taskType?: PlanTaskType
  from?: string
  to?: string
  page?: number
  pageSize?: number
}) {
  return get<PagedResult<WorkPlan>>('/work-progress/plans', params)
}

/** 新增作业计划（人工补录须填录入人）。 */
export function createWorkPlan(data: WorkPlanCreate) {
  return post<WorkPlan>('/work-progress/plans', data)
}
