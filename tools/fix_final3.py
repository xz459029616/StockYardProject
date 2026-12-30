#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""最后一轮：补齐视图模型字段 + 修正枚举用法"""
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


# ============ business.ts: 补状态标签映射与台账视图字段 ============
p = SRC + r'\types\business.ts'
s = io.open(p, encoding='utf-8').read()
if 'WorkOrderStatusLabel' not in s:
    s = s.rstrip() + '''

/** 作业指令状态 → 中文文案 */
export const WorkOrderStatusLabel: Record<number, string> = {
  [WorkOrderStatus.Pending]: '待执行',
  [WorkOrderStatus.InProgress]: '执行中',
  [WorkOrderStatus.Completed]: '已完成',
  [WorkOrderStatus.Cancelled]: '已取消'
}
'''
    io.open(p, 'w', encoding='utf-8').write(s)
    print('  ✓ business.ts: 补 WorkOrderStatusLabel')

# PileDto 补页面需要的展示字段（服务端暂未提供，给空值占位）
s = io.open(p, encoding='utf-8').read()
if 'postStatus?: string' not in s:
    s = s.replace('''  /** 点云文件路径引用 */
  cloudPath: string | null
  updatedAt: string
}''', '''  /** 点云文件路径引用 */
  cloudPath: string | null
  updatedAt: string
  /** 所属料场（服务端暂未提供，保留占位） */
  yard?: string
  /** 标定状态（服务端暂未提供，保留占位） */
  postStatus?: string
  /** 备注（服务端暂未提供，保留占位） */
  remark?: string
}''')
    io.open(p, 'w', encoding='utf-8').write(s)
    print('  ✓ business.ts: PileDto 补展示字段')

# WorkOrderViewDto 补 team / status 数值
p2 = SRC + r'\api\workorder.ts'
s = io.open(p2, encoding='utf-8').read()
if 'team?: string' not in s:
    s = s.replace('''  /** 状态文案 */
  statusText?: string
  issuedAt?: string
  remark?: string
}''', '''  /** 状态文案 */
  statusText?: string
  /** 状态数值（用于与后端枚举比较） */
  status?: number
  /** 班组（服务端暂未提供，保留占位） */
  team?: string
  issuedAt?: string
  remark?: string
}''')
    s = s.replace('''    statusText: STATUS_TEXT[d.status] ?? '',
    issuedAt: d.issuedAt''', '''    statusText: STATUS_TEXT[d.status] ?? '',
    status: d.status,
    issuedAt: d.issuedAt''')
    io.open(p2, 'w', encoding='utf-8').write(s)
    print('  ✓ workorder.ts: 视图模型补 status/team')


# ============ DashboardView ============
edit('views/dashboard/DashboardView.vue', [
    ("import { WorkOrderStatus, WorkOrderStatusLabel } from '@/types/business'",
     "import { WorkOrderStatus, WorkOrderStatusLabel } from '@/types/business'"),
], 'DashboardView')

# ============ HandoverView: pendingItems 需转 JSON 字符串 ============
edit('views/handover/HandoverView.vue', [
    ('pendingItemsJson: form.pendingItemsText',
     "pendingItemsJson: JSON.stringify(form.pendingItemsText ? [form.pendingItemsText] : [])"),
], 'HandoverView')

# ============ MixCheckView: 第二处 beltAccumulation ============
edit('views/mixcheck/MixCheckView.vue', [
    ("""      hopperWeight: form.hopperWeight,
      beltAccumulation: form.beltAccumulation
    })""",
     """      hopperWeight: form.hopperWeight,
      beltQty: form.beltAccumulation
    })"""),
], 'MixCheckView')

# ============ DailyReportView: 状态比较用数值 ============
edit('views/report/DailyReportView.vue', [
    ("item.status === 'Completed'", 'item.status === 2'),
    ("item.status === 'Pending'", 'item.status === 0'),
], 'DailyReportView')
