#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""最终收尾：逐文件精确修复"""
import io

SRC = r'C:\Users\StevenXu\WorkBuddy\2026-10-12-14-44\outputs\StockYardPlatform\web\StockYardWeb\src'


def edit(rel, pairs, name):
    p = SRC + '\\' + rel.replace('/', '\\')
    s = io.open(p, encoding='utf-8').read()
    hits = []
    for a, b in pairs:
        if a in s:
            s = s.replace(a, b)
            hits.append(a.split('\n')[0][:44])
    io.open(p, 'w', encoding='utf-8').write(s)
    print(f'  ✓ {name}: {len(hits)} 处')
    for h in hits:
        print(f'      {h}')


# ============ DashboardView ============
edit('views/dashboard/DashboardView.vue', [
    # 类型引入：WorkOrderDto 来自旧的 types/workorder，改为 api/workorder 的视图模型
    ("""import type { WorkOrderDto, WorkOrderStatus } from '@/types/workorder'
import { WorkOrderStatusLabel } from '@/types/workorder'""",
     """import type { WorkOrderViewDto } from '@/api/workorder'
import { WorkOrderStatus, WorkOrderStatusLabel } from '@/types/business'"""),
    # 趋势点类型来自 types/pile，改为 api/pile
    ("import type { PileTrendPoint } from '@/types/pile'",
     "import type { PileTrendPoint } from '@/api/pile'"),
    # 级别比较：字符串 → 数值
    ("""  if (level === 'Red') return 'danger'
  if (level === 'Yellow') return 'warning'""",
     """  if (level === AlertLevel.Red) return 'danger'
  if (level === AlertLevel.Yellow) return 'warning'"""),
], 'DashboardView')


# ============ HandoverView ============
edit('views/handover/HandoverView.vue', [
    ('pendingItems: form.pendingItemsText',
     'pendingItemsJson: form.pendingItemsText'),
], 'HandoverView')


# ============ MixCheckView ============
edit('views/mixcheck/MixCheckView.vue', [
    # 切换校验请求：后端字段是 hopperWeight / beltQty
    ("""    checkResult.value = await switchBatch({
      batchNo: form.batchNo,
      hopperWeight: form.hopperWeight,
      beltAccumulation: form.beltAccumulation,
      operator: form.operator
    })""",
     """    checkResult.value = await switchBatch({
      batchNo: form.batchNo,
      hopperWeight: form.hopperWeight,
      beltQty: form.beltAccumulation
    })"""),
    # 豁免请求：后端字段 waivedReason / waivedBy
    ("""    await applyExemption({
      batchNo: form.batchNo,
      reason: exemptionForm.reason,
      approver: exemptionForm.approver,
      operator: form.operator,
      residualTonnage: checkResult.value?.residualTonnage ?? form.hopperWeight""",
     """    await applyExemption({
      batchNo: form.batchNo,
      hopperWeight: form.hopperWeight,
      beltQty: form.beltAccumulation,
      waivedReason: exemptionForm.reason,
      waivedBy: exemptionForm.approver"""),
], 'MixCheckView')


# ============ PileListView ============
edit('views/pile/PileListView.vue', [
    # 后端返回数组，不是分页对象
    ("""    const page: PileDto[] = await fetchPiles({ ...query })
    rows.value = page.items ?? []
    total.value = page.total ?? 0""",
     """    const list: PileDto[] = await fetchPiles({ ...query })
    rows.value = list ?? []
    total.value = list?.length ?? 0"""),
    # 类型引入统一到 types/business
    ("import type { PileDto } from '@/types/pile'",
     "import type { PileDto } from '@/types/business'"),
], 'PileListView')


# ============ DailyReportView ============
edit('views/report/DailyReportView.vue', [
    ("import type { WorkOrderDto } from '@/types/workorder'",
     "import type { WorkOrderViewDto } from '@/api/workorder'"),
    ('WorkOrderDto[]', 'WorkOrderViewDto[]'),
], 'DailyReportView')
