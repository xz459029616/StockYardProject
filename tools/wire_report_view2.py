#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""日报页脚本段改用后端日报接口（A12）"""
import io

P = r'C:\Users\StevenXu\WorkBuddy\2026-10-12-14-44\outputs\StockYardPlatform\web\StockYardWeb\src\views\report\DailyReportView.vue'
s = io.open(P, encoding='utf-8').read()

# ---------- 1) 导入 ----------
old_imp = """import { fetchWorkOrders } from '@/api/workorder'
import { fetchPileTrend } from '@/api/pile'
import { fetchCompareResults } from '@/api/compare'
import type { WorkOrderViewDto } from '@/api/workorder'
import type { PileTrendPoint } from '@/api/pile'
import { formatNumber } from '@/utils/format'"""
new_imp = """import { fetchDailyReport } from '@/api/report'
import type { DailyReport, DailyReportRow, DailyReportDeviation } from '@/api/report'
import { formatNumber } from '@/utils/format'"""
assert old_imp in s
s = s.replace(old_imp, new_imp)

# ---------- 2) 状态 ----------
old_state = """/** 报表日期 */
const reportDate = ref<string>(new Date().toISOString().slice(0, 10))
/** 加载中 */
const loading = ref(false)
/** 作业明细 */
const rows = ref<WorkOrderViewDto[]>([])
/** 库存趋势 */
const trend = ref<PileTrendPoint[]>([])

/** 偏差堆数（单独用 ref，统计接口异步回填） */
const deviationCount = ref(0)"""
new_state = """/** 报表日期 */
const reportDate = ref<string>(new Date().toISOString().slice(0, 10))
/** 加载中 */
const loading = ref(false)
/** 日报数据（后端统一汇总，前端不自行拼装） */
const report = ref<DailyReport | null>(null)
/** 日报行 */
const rows = ref<DailyReportRow[]>([])
/** 偏差清单 */
const deviations = ref<DailyReportDeviation[]>([])
/** 偏差堆数 */
const deviationCount = ref(0)"""
assert old_state in s
s = s.replace(old_state, new_state)

# ---------- 3) 汇总 ----------
old_sum = """/** 汇总数据 */
const summary = computed(() => {
  const totalTonnage = rows.value.reduce((sum, r) => sum + (r.actualTonnage || 0), 0)
  const pileSet = new Set(rows.value.map((r) => r.pileNo))
  return {
    totalTonnage,
    workOrderCount: rows.value.length,
    pileCount: pileSet.size,
    deviationCount: deviationCount.value
  }
})"""
new_sum = """/** 汇总数据（全部取自后端日报，保证与看板口径一致） */
const summary = computed(() => {
  const r = report.value
  return {
    totalTonnage: r?.totalActualQty ?? 0,
    workOrderCount: r?.totalWorkOrders ?? 0,
    pileCount: rows.value.length,
    deviationCount: deviationCount.value,
    // 配对成功率是闭环质量的核心指标（需求 W10 闭环指标周报）
    pairingSuccessRate: r?.pairingSuccessRate ?? 0,
    overallDeviationRate: r?.overallDeviationRate ?? null,
    dataCutoffAt: r?.dataCutoffAt ?? ''
  }
})"""
assert old_sum in s
s = s.replace(old_sum, new_sum)

io.open(P, 'w', encoding='utf-8').write(s)
print('✓ 日报页导入与状态已改')
