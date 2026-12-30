#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
在 API 层补齐视图模型转换：
- mixcheck: 后端 hopperWeight/beltQty/residueQty ↔ 页面 slotWeight/beltAccumulation/residualTonnage
- pile: 趋势点补 volume 字段
- workorder: 页面用 workType/planTonnage/actualTonnage/equipment ↔ 后端 orderType/planQty/actualQty/machineNo
"""
import io

SRC = r'C:\Users\StevenXu\WorkBuddy\2026-10-12-14-44\outputs\StockYardPlatform\web\StockYardWeb\src'

# ---------------- mixcheck.ts ----------------
p = SRC + r'\api\mixcheck.ts'
s = io.open(p, encoding='utf-8').read()

if 'MixCheckResultDto' not in s:
    s = s.replace(
        "import type {\n  MixSwitchRequestDto,\n  MixSwitchResponseDto,\n  MixWaiveRequestDto\n} from '@/types/business'",
        """import type {
  MixSwitchRequestDto,
  MixSwitchResponseDto,
  MixWaiveRequestDto
} from '@/types/business'

/** 页面使用的防混料视图模型 */
export interface MixCheckResultDto {
  batchNo: string
  /** 是否允许切换 */
  allowed: boolean
  /** 余料量（千克 kg） */
  residualTonnage: number
  /** 皮带累计（千克 kg） */
  beltAccumulation: number
  /** 提示信息 */
  message?: string
  /** 是否需要申请豁免 */
  requireExemption?: boolean
  /** 切换后的皮带累计 */
  beltAccumulationAfter?: number
}""")

    # checkBatchSwitch 改为返回页面视图模型
    s = s.replace('''export function checkBatchSwitch(payload: MixSwitchRequestDto): Promise<MixSwitchResponseDto> {
  return post<MixSwitchResponseDto>('/mixcheck/switch', payload, { silent: true })
}''', '''export async function checkBatchSwitch(
  payload: MixSwitchRequestDto
): Promise<MixCheckResultDto> {
  const resp = await post<MixSwitchResponseDto>('/mixcheck/switch', payload, { silent: true })
  return {
    batchNo: payload.batchNo,
    allowed: resp.allowed,
    residualTonnage: resp.residueQty,
    beltAccumulation: payload.beltQty,
    message: resp.reason,
    requireExemption: resp.needClear,
    beltAccumulationAfter: payload.beltQty
  }
}''')
    io.open(p, 'w', encoding='utf-8').write(s)
    print('✓ mixcheck.ts 已加视图模型转换')

# ---------------- pile.ts ----------------
p = SRC + r'\api\pile.ts'
s = io.open(p, encoding='utf-8').read()
s = s.replace('''export interface PileTrendPoint {
  /** 日期（yyyy-MM-dd） */
  date: string
  /** 当日总吨位 */
  tonnage: number
}''', '''export interface PileTrendPoint {
  /** 日期（yyyy-MM-dd） */
  date: string
  /** 当日总吨位 */
  tonnage: number
  /** 当日总体积 m³ */
  volume: number
}''')
s = s.replace('''  const today = new Date().toISOString().slice(0, 10)
  return [{ date: today, tonnage: piles.reduce((sum, p) => sum + p.tonnage, 0) }]''',
'''  const today = new Date().toISOString().slice(0, 10)
  return [
    {
      date: today,
      tonnage: piles.reduce((sum, p) => sum + p.tonnage, 0),
      volume: piles.reduce((sum, p) => sum + p.volume, 0)
    }
  ]''')
io.open(p, 'w', encoding='utf-8').write(s)
print('✓ pile.ts 趋势点已补 volume')

# ---------------- workorder.ts ----------------
p = SRC + r'\api\workorder.ts'
s = io.open(p, encoding='utf-8').read()
if 'WorkOrderViewDto' not in s:
    s = s.replace("import type { PagedResult } from '@/types/api'",
        """import type { PagedResult } from '@/types/api'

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
  issuedAt?: string
  remark?: string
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
    issuedAt: d.issuedAt
  }
}""")

    # listWorkOrder 返回视图模型
    s = s.replace('''}): Promise<PagedResult<WorkOrderDto>> {
  return get<PagedResult<WorkOrderDto>>('/workorder', params as Record<string, unknown>, {
    silent: true
  })
}''', '''}): Promise<PagedResult<WorkOrderViewDto>> {
  return get<PagedResult<WorkOrderDto>>('/workorder', params as Record<string, unknown>, {
    silent: true
  }).then((r) => ({
    ...r,
    items: (r.items ?? []).map(toView)
  }))
}''')
    io.open(p, 'w', encoding='utf-8').write(s)
    print('✓ workorder.ts 已加视图模型转换')
