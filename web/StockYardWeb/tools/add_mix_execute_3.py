#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""前端接入批次切换执行接口"""
import io, os

ROOT = r'C:\Users\StevenXu\WorkBuddy\2026-10-12-14-44\outputs\StockYardPlatform\web\StockYardWeb\src'


def edit(rel, pairs, label):
    p = os.path.join(ROOT, rel.replace('/', os.sep))
    s = io.open(p, encoding='utf-8').read()
    hits = 0
    for a, b in pairs:
        if a in s:
            s = s.replace(a, b); hits += 1
        else:
            print(f'    ! 未匹配：{a[:70]}')
    io.open(p, 'w', encoding='utf-8').write(s)
    print(f'  ✓ {label}（{hits}/{len(pairs)}）')


# ══════════════ 1) api/mixcheck.ts：加执行接口 ══════════════
edit('api/mixcheck.ts', [
    ("""/**
 * 余料豁免申请。""",
     """/**
 * 批次切换执行请求。
 */
export interface MixExecuteRequest {
  /** 目标批次号 */
  batchNo: string
  /** 料仓称重值（千克 kg） */
  hopperWeight: number
  /** 皮带秤累计走量（千克 kg） */
  beltQty: number
  /** 残料阈值（千克 kg）；不传用服务端默认值 */
  threshold?: number
  /** 已批准的豁免记录主键 */
  waiveId?: number
}

/**
 * 批次切换执行结果。
 */
export interface MixExecuteResult {
  success: boolean
  batchNo: string
  residueQty: number
  threshold: number
  executedAt: string
  mixCheckId?: number | null
  message: string
}

/**
 * 执行批次切换。
 *
 * <para><b>与 <c>checkBatchSwitch</c> 的区别</b>：后者只是"看一眼能不能切"，
 * 不改变任何状态；本接口真正执行切换并落库记录。</para>
 *
 * <para>之前"确认切换批次"调的是校验接口——服务器上的批次状态从未改变，
 * 界面却提示"切换成功"并把重量清零。</para>
 */
export function executeBatchSwitch(payload: MixExecuteRequest): Promise<MixExecuteResult> {
  return post<MixExecuteResult>('/mixcheck/execute', payload, { silent: true })
}

/**
 * 余料豁免申请。"""),
], 'api/mixcheck.ts 加执行接口')

# ══════════════ 2) MixCheckView：onSwitch 改调执行接口 ══════════════
edit('views/mixcheck/MixCheckView.vue', [
    ("""    const result = await switchBatch({
      batchNo: form.batchNo,
      hopperWeight: form.hopperWeight,
      beltQty: form.beltAccumulation
    })
    checkResult.value = result
    if (result.allowed) {
      ElMessage.success('批次切换成功')
      // 批次切换成功后皮带累计归零（下一批从零开始计）
      form.beltAccumulation = 0
      form.hopperWeight = 0
    } else {
      ElMessage.warning('服务端判定不允许切换')
    }""",
     """    // 调执行接口而不是校验接口——校验不改状态，
    // 之前这里调校验接口，服务器上的批次状态从未改变，
    // 界面却提示"切换成功"并把重量清零。
    const result = await executeBatchSwitch({
      batchNo: form.batchNo,
      hopperWeight: form.hopperWeight,
      beltQty: form.beltAccumulation
    })

    if (result.success) {
      ElMessage.success(result.message || '批次切换成功')
      // 批次切换成功后皮带累计归零（下一批从零开始计）
      form.beltAccumulation = 0
      form.hopperWeight = 0
      // 重新校验一次，让界面显示切换后的状态
      await checkSwitch()
    } else {
      ElMessage.warning(result.message || '服务端判定不允许切换')
    }"""),
    ("import { applyExemption, switchBatch } from '@/api/mixcheck'",
     "import { applyExemption, executeBatchSwitch, switchBatch } from '@/api/mixcheck'"),
], 'MixCheckView 改调执行接口')
