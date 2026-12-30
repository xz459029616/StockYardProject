#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""最后的 11 处修复"""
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


# ============ DashboardView: WorkOrderStatus 是值不是类型 ============
edit('views/dashboard/DashboardView.vue', [
    ("""import { WorkOrderStatus, WorkOrderStatusLabel } from '@/types/business'""",
     """import { WorkOrderStatusLabel } from '@/types/business'"""),
    ("""function orderStatusType(status: WorkOrderStatus): 'info' | 'warning' | 'primary' | 'success' | 'danger' {
  const map: Record<WorkOrderStatus, 'info' | 'warning' | 'primary' | 'success' | 'danger'> = {
    Draft: 'info',
    Pending: 'warning',
    InProgress: 'primary',
    Completed: 'success',
    Cancelled: 'danger'
  }
  return map[status] ?? 'info'
}""",
     """function orderStatusType(status: number): 'info' | 'warning' | 'primary' | 'success' | 'danger' {
  const map: Record<number, 'info' | 'warning' | 'primary' | 'success' | 'danger'> = {
    0: 'warning',
    1: 'primary',
    2: 'success',
    3: 'danger'
  }
  return map[status] ?? 'info'
}"""),
    ("""function orderStatusLabel(status: WorkOrderStatus): string {
  return WorkOrderStatusLabel[status] ?? status
}""",
     """function orderStatusLabel(status: number): string {
  return WorkOrderStatusLabel[status] ?? '未知'
}"""),
], 'DashboardView')


# ============ WorkOrderView ============
edit('views/workorder/WorkOrderView.vue', [
    # 类型引入统一
    ("""import { fetchWorkOrders, issueWorkOrder, updateWorkOrderStatus } from '@/api/workorder'""",
     """import { fetchWorkOrders, issueWorkOrder } from '@/api/workorder'"""),
    ("""import { WorkOrderStatusLabel } from '@/types/workorder'
import type { WorkOrderDto, WorkOrderStatus } from '@/types/workorder'""",
     """import { WorkOrderStatusLabel } from '@/types/business'
import type { WorkOrderViewDto } from '@/api/workorder'"""),
    # rows 类型
    ('const rows = ref<WorkOrderDto[]>([])', 'const rows = ref<WorkOrderViewDto[]>([])'),
    ('WorkOrderDto[]', 'WorkOrderViewDto[]'),
    # 状态查询参数：数值
    ('status: query.status || undefined', 'status: query.status || undefined'),
    # 下发请求体字段对齐后端
    ("""    await issueWorkOrder({
      workType: form.workType,
      pileNo: form.pileNo,
      pileType: form.pileType,
      planTonnage: form.planTonnage,""",
     """    await issueWorkOrder({
      orderType: form.workType,
      pileNo: form.pileNo,
      machineNo: form.pileType,
      planQty: form.planTonnage,"""),
], 'WorkOrderView')


# ============ DailyReportView: 级别比较用数值 ============
edit('views/report/DailyReportView.vue', [
    ("c.level !== 'Normal'", 'c.level !== 0'),
], 'DailyReportView')


# ============ MixCheckView: 第二处切换请求 ============
edit('views/mixcheck/MixCheckView.vue', [
    ("""    const result = await switchBatch({
      batchNo: form.batchNo,
      hopperWeight: form.hopperWeight,
      beltAccumulation: form.beltAccumulation,
      operator: form.operator
    })""",
     """    const result = await switchBatch({
      batchNo: form.batchNo,
      hopperWeight: form.hopperWeight,
      beltQty: form.beltAccumulation
    })"""),
], 'MixCheckView')


# ============ HandoverView: pendingItemsJson 类型是 string ============
edit('views/handover/HandoverView.vue', [
    ("""      pendingItemsJson: JSON.stringify(form.pendingItemsText ? [form.pendingItemsText] : [])""",
     """      pendingItemsJson: JSON.stringify(form.pendingItemsText ? [form.pendingItemsText] : []),"""),
], 'HandoverView')
