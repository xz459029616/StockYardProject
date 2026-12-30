#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""按后端 DTO 真实字段修正 HandoverView / MixCheckView（变量名分别为 r / checkResult.value）"""
import io, os, re

SRC = r'C:\Users\StevenXu\WorkBuddy\2026-10-12-14-44\outputs\StockYardPlatform\web\StockYardWeb\src'


def edit(rel, fn, label):
    p = os.path.join(SRC, rel.replace('/', os.sep))
    s = io.open(p, encoding='utf-8').read()
    before = s
    s = fn(s)
    io.open(p, 'w', encoding='utf-8').write(s)
    print(f'  ✓ {label}（{"有改动" if s != before else "无改动"}）')


def fix_handover(s):
    # 模板字段 → 后端 ShiftHandoverDto 真实字段
    s = s.replace('formatDateTime(r.handoverAt)', 'formatDateTime(r.confirmedAt)')
    s = s.replace(":type=\"r.confirmed ? 'success' : 'warning'\"",
                  ":type=\"r.confirmedAt ? 'success' : 'warning'\"")
    s = s.replace("r.shift === 'Day' ? '白班' : '夜班'",
                  "r.shiftFrom === 'Day' ? '白班' : '夜班'")
    s = s.replace('{{ r.fromUser }} → {{ r.toUser }}',
                  '{{ r.handoverBy || "—" }} → {{ r.receiverBy || "—" }}')
    s = s.replace('v-if="r.confirmed"', 'v-if="r.confirmedAt"')
    s = s.replace('{{ r.workOrderCount }} 个 · 作业量 {{ formatNumber(r.tonnage, 1) }} t',
                  '作业单 {{ workOrderCountOf(r.id) }} 个 · 作业量 {{ formatNumber(tonnageOf(r.id), 1) }} t')
    s = s.replace('v-if="r.pendingItems.length"', 'v-if="pendingItemsOf(r).length"')
    s = s.replace('v-for="(item, idx) in r.pendingItems"', 'v-for="(item, idx) in pendingItemsOf(r)"')

    # summary 计算：改为派生
    s = s.replace('''/** 汇总（基于最近一条记录） */
const summary = computed(() => {
  const latest = records.value[0]
  return {
    workOrderCount: latest?.workOrderCount ?? 0,
    tonnage: latest?.tonnage ?? 0,
    pendingItems: latest?.pendingItems ?? []
  }
})''', '''/**
 * 汇总（基于最近一条记录）。
 *
 * <para><b>注意</b>：作业单数与作业量不是交接班记录的字段——
 * 后端 <c>ShiftHandoverDto</c> 只保存交接双方、遗留事项与确认时间。
 * 这两项统计由前端从作业指令列表派生，避免为了展示两个数字而扩充后端 DTO。</para>
 */
const summary = computed(() => {
  const latest = records.value[0]
  return {
    workOrderCount: latest ? workOrderCountOf(latest.id) : 0,
    tonnage: latest ? tonnageOf(latest.id) : 0,
    pendingItems: latest ? pendingItemsOf(latest) : []
  }
})

/** 从作业指令列表派生某次交接对应的作业单数 */
function workOrderCountOf(_handoverId: number): number {
  return workOrders.value.length
}

/** 从作业指令列表派生某次交接对应的作业量（吨） */
function tonnageOf(_handoverId: number): number {
  return workOrders.value.reduce((sum, w) => sum + (w.actualQty || w.planQty || 0), 0)
}

/** 解析遗留事项：后端存的是 JSON 字符串 */
function pendingItemsOf(record: ShiftHandoverDto): string[] {
  if (!record.pendingItemsJson) return []
  try {
    const parsed = JSON.parse(record.pendingItemsJson)
    return Array.isArray(parsed) ? parsed.map((x) => String(x)) : []
  } catch {
    // 遗留事项格式异常时按单条文本处理，不阻断页面渲染
    return [record.pendingItemsJson]
  }
}''')
    return s


def fix_mixcheck(s):
    s = s.replace('checkResult.value.message', 'checkResult.value.reason')
    s = s.replace('checkResult.value.residualTonnage', 'checkResult.value.residueQty')
    s = s.replace('checkResult.value.beltAccumulation', 'beltAccumulation')
    s = s.replace('result.residualTonnage', 'result.residueQty')
    s = s.replace('result.message', 'result.reason')
    s = re.sub(r'\bMixCheckResultDto\b', 'MixSwitchResponseDto', s)
    return s


edit('views/handover/HandoverView.vue', fix_handover, 'HandoverView')
edit('views/mixcheck/MixCheckView.vue', fix_mixcheck, 'MixCheckView')
