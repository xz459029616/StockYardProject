/**
 * 岗位工作台 API（S3.5 / REQ-028、REQ-029）。
 * 四岗位各看各的模块，底层统一读同一份台账；工号从 JWT 解析，前端无法伪造。
 */
import { get } from './request'
import type { JobRoleValue } from '@/types/auth'

export interface WorkbenchModule {
  key: string
  title: string
  description: string
  route: string
  icon: string
}

export interface WorkbenchMetrics {
  pileCount: number
  totalTonnage: number
  calibrationCount: number
  runningOrderCount: number
  deviationCount: number
  pendingCauseCount: number
  pendingAnomalyCount: number
  pendingAdviceCount: number
}

export interface WorkbenchActivity {
  kind: string
  title: string
  detail: string
  operator: string
  at: string
}

export interface Workbench {
  role: JobRoleValue
  roleName: string
  userName: string
  realName: string
  shift: string | null
  modules: WorkbenchModule[]
  metrics: WorkbenchMetrics
  recentActivities: WorkbenchActivity[]
  generatedAt: string
}

/** 获取当前登录人的岗位工作台。 */
export function getMyWorkbench() {
  return get<Workbench>('/workbench/me')
}
