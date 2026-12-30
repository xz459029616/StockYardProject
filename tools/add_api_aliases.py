#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
为新 API 层补上与旧页面兼容的别名导出。
背景：页面层沿用旧 API 层的函数命名（fetchAlerts / fetchPiles / submitCause ...），
      而重写后的 API 层改用了更贴合语义的新命名（listMaterialAlerts / listStockpile ...）。
      这里补别名导出，既保证路径与后端严格对齐，又不必大面积改动页面代码。
"""
import io, os

API = r'C:\Users\StevenXu\WorkBuddy\2026-10-12-14-44\outputs\StockYardPlatform\web\StockYardWeb\src\api'

# 文件 -> 需要追加的别名代码
ALIASES = {
'alert.ts': '''
/* ---------- 兼容别名（供既有页面使用） ---------- */

/** @deprecated 请改用 listMaterialAlerts */
export const fetchAlerts = listMaterialAlerts

/** @deprecated 已读标记功能服务端暂未提供，保留空实现以免页面报错 */
export async function markAlertRead(_id: string): Promise<void> {
  /* 服务端未提供已读标记接口，此处不做实际请求 */
}

/** @deprecated 同上 */
export async function markAllAlertsRead(): Promise<void> {
  /* 服务端未提供批量已读接口 */
}
''',

'pile.ts': '''
/* ---------- 兼容别名（供既有页面使用） ---------- */

/** @deprecated 请改用 listStockpile */
export const fetchPiles = listStockpile

/** @deprecated 料种列表可由 listStockpile 的结果推导，此处返回去重后的料种 */
export async function fetchPileTypes(): Promise<string[]> {
  const piles = await listStockpile()
  return Array.from(new Set(piles.map((p) => p.pileType)))
}
''',

'calibration.ts': '''
/* ---------- 兼容别名（供既有页面使用） ---------- */

/**
 * @deprecated 请改用 listStockpile。
 * 原"料堆下拉选项"接口后端未单独提供，直接用台账列表代替。
 */
export async function fetchPileOptions(_keyword?: string) {
  const { listStockpile } = await import('./pile')
  return listStockpile()
}

/** @deprecated 请改用 listCalibrationHistory */
export const fetchCalibrationHistory = listCalibrationHistory
''',

'compare.ts': '''
/* ---------- 兼容别名（供既有页面使用） ---------- */

/** @deprecated 请改用 listCompare */
export const fetchCompareResults = listCompare

/** @deprecated 请改用 assignCause */
export const submitCause = assignCause
''',

'workorder.ts': '''
/* ---------- 兼容别名（供既有页面使用） ---------- */

/** @deprecated 请改用 listWorkOrder */
export const fetchWorkOrders = listWorkOrder

/** @deprecated 服务端未提供交接班列表查询，此处返回空数组 */
export async function fetchHandovers(_params?: Record<string, unknown>): Promise<never[]> {
  return []
}
''',

'mixcheck.ts': '''
/* ---------- 兼容别名（供既有页面使用） ---------- */

/** @deprecated 请改用 waiveResidue */
export const submitExemption = waiveResidue
''',
}

for name, alias in ALIASES.items():
    path = os.path.join(API, name)
    s = io.open(path, encoding='utf-8').read()
    if '兼容别名' in s:
        print(f'· {name} 已有别名，跳过')
        continue
    io.open(path, 'a', encoding='utf-8').write(alias)
    print(f'✓ {name} 已追加兼容别名')
