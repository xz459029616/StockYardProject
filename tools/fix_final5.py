#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""WorkOrderView 与 HandoverView 最终修复"""
import io

SRC = r'C:\Users\StevenXu\WorkBuddy\2026-10-12-14-44\outputs\StockYardPlatform\web\StockYardWeb\src'


def edit(rel, pairs, name):
    p = SRC + '\\' + rel.replace('/', '\\')
    s = io.open(p, encoding='utf-8').read()
    n = 0
    for a, b in pairs:
        if a in s:
            s = s.replace(a, b); n += 1
    io.open(p, 'w', encoding='utf-8').write(s)
    print(f'  ✓ {name}: {n} 处')


# ---- api/workorder.ts: 补 updateWorkOrderStatus 别名 + OrderType 导出 ----
p = SRC + r'\api\workorder.ts'
s = io.open(p, encoding='utf-8').read()
if 'updateWorkOrderStatus' not in s:
    s = s.rstrip() + '''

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
    ApiErrorCodes.BusinessRuleViolation
  )
}
'''
    # 补依赖
    if "import { WorkOrderStatus } from '@/types/business'" not in s:
        s = s.replace("import type { PagedResult } from '@/types/api'",
            "import type { PagedResult } from '@/types/api'\nimport { WorkOrderStatus } from '@/types/business'\nimport { ApiError, ApiErrorCodes } from './request'")
    io.open(p, 'w', encoding='utf-8').write(s)
    print('  ✓ api/workorder.ts: 补 updateWorkOrderStatus')

# ---- WorkOrderView ----
edit('views/workorder/WorkOrderView.vue', [
    ("import { WorkOrderStatusLabel } from '@/types/business'",
     "import { WorkOrderStatus, WorkOrderStatusLabel, OrderType } from '@/types/business'"),
    # query.status 类型
    ("  status: '' as WorkOrderStatus | ''", "  status: '' as number | ''"),
    # 下发表单 workType 初始值
    ("  workType: 'Loading',", "  workType: OrderType.Loading,"),
    # 请求体 orderType 需为数值
    ("      orderType: form.workType,", "      orderType: Number(form.workType),"),
    # 状态流转参数类型
    ("""async function changeStatus(row: LooseRow, status: WorkOrderStatus): Promise<void> {
  const item = row as unknown as WorkOrderDto
  try {
    await updateWorkOrderStatus(item.id, status)""",
     """async function changeStatus(row: LooseRow, status: number): Promise<void> {
  const item = row as unknown as WorkOrderViewDto
  try {
    await updateWorkOrderStatus(item.id, status)"""),
    # 状态标签色
    ("""function statusType(status: WorkOrderStatus): 'info' | 'warning' | 'primary' | 'success' | 'danger' {
  const map: Record<WorkOrderStatus, 'info' | 'warning' | 'primary' | 'success' | 'danger'> = {
    Draft: 'info',
    Pending: 'warning',
    InProgress: 'primary',
    Completed: 'success',
    Cancelled: 'danger'
  }
  return map[status] ?? 'info'
}""",
     """function statusType(status: number): 'info' | 'warning' | 'primary' | 'success' | 'danger' {
  const map: Record<number, 'info' | 'warning' | 'primary' | 'success' | 'danger'> = {
    0: 'warning',
    1: 'primary',
    2: 'success',
    3: 'danger'
  }
  return map[status] ?? 'info'
}"""),
    ("""function statusLabel(status: WorkOrderStatus): string {
  return WorkOrderStatusLabel[status] ?? status
}""",
     """function statusLabel(status: number): string {
  return WorkOrderStatusLabel[status] ?? '未知'
}"""),
], 'WorkOrderView')

# ---- HandoverView: 补 shiftTo ----
edit('views/handover/HandoverView.vue', [
    ("""      shiftFrom: form.shiftFrom,
      receiverBy: form.toUser,""",
     """      shiftFrom: form.shiftFrom,
      shiftTo: form.shiftFrom === 'Day' ? 'Night' : 'Day',
      receiverBy: form.toUser,"""),
], 'HandoverView')
