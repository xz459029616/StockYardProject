#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""重写标定 API，加入 DTO → 视图模型转换"""
import io

P = r'C:\Users\StevenXu\WorkBuddy\2026-10-12-14-44\outputs\StockYardPlatform\web\StockYardWeb\src\api\calibration.ts'

CONTENT = '''/**
 * 标定 API
 * 对应后端 CalibrationController 的 POST/GET /api/calibration
 *
 * 设计要点：后端 DTO 与页面视图模型不完全一致时，在 API 层做转换，
 * 而不是让页面到处做字段映射。页面只关心自己要展示的东西。
 */
import { get, post } from './request'
import type {
  CalibrationRequestDto,
  CalibrationResponseDto,
  CalibrationHistoryDto,
  CalibrationDto,
  CalibrationSubmitResult,
  CalibrationQueueItem,
  PileBriefDto,
  PileDto
} from '@/types/business'
import type { PagedResult } from '@/types/api'

/**
 * 标定上报。
 *
 * 关键约定：上报失败不得中断现场作业，由前端负责本地暂存与重传。
 * 返回结果区分"标定完成"与"入库完成"两个状态。
 */
export async function submitCalibration(
  payload: CalibrationRequestDto
): Promise<CalibrationSubmitResult> {
  try {
    const resp = await post<CalibrationResponseDto>('/calibration', payload, { silent: true })
    return {
      calibrated: true,
      posted: true,
      versionNo: resp.versionNo,
      calibVer: resp.versionNo,
      calibrationId: String(resp.recordId),
      message: `标定版本 ${resp.versionNo} 已入库`
    }
  } catch (e) {
    // 入库失败：标定本身已完成（界面已算出体积吨位），现场作业不中断。
    const message = e instanceof Error ? e.message : '入库失败'
    return {
      calibrated: true,
      posted: false,
      postError: message,
      message
    }
  }
}

/** 标定历史分页查询（只读，只增不改的流水） */
export function listCalibrationHistory(params?: {
  pileNo?: string
  page?: number
  pageSize?: number
}): Promise<PagedResult<CalibrationHistoryDto>> {
  return get<PagedResult<CalibrationHistoryDto>>(
    '/calibration',
    params as Record<string, unknown>,
    { silent: true }
  )
}

/** 料堆下拉选项（由台账列表转换而来） */
export async function fetchPileOptions(_keyword?: string): Promise<PileBriefDto[]> {
  const { listStockpile } = await import('./pile')
  const piles = await listStockpile()
  return piles.map(toPileBrief)
}

/** 料堆实体 → 简要视图 */
function toPileBrief(p: PileDto): PileBriefDto {
  return {
    pileNo: p.pileNo,
    pileType: p.pileType,
    volume: p.volume,
    tonnage: p.tonnage,
    calibVer: p.calibVer
  }
}

/**
 * 取指定料堆的最新一次标定记录。
 * 后端未提供"按堆号取最新标定"的专用接口，这里取历史第一页的第一条。
 */
export async function fetchLatestCalibration(
  pileNo: string
): Promise<CalibrationDto | null> {
  try {
    const page = await listCalibrationHistory({ pileNo, page: 1, pageSize: 1 })
    const item = page.items?.[0]
    if (!item) return null
    return {
      pileNo: item.pileNo,
      versionNo: item.versionNo,
      calibVer: item.versionNo,
      volume: item.volume,
      tonnage: item.tonnage,
      boundaryJson: item.boundaryJson ?? null,
      operatorId: item.operatorId ?? null,
      operator: item.operatorId ?? '',
      scanNo: item.scanNo ?? null,
      recheckFlag: item.recheckFlag,
      createdAt: item.createdAt,
      updatedAt: item.createdAt
    }
  } catch {
    return null
  }
}

/**
 * 重试入库（离线队列补传）。
 * 直接复用上报接口——服务端不区分"首次上报"与"补传"。
 */
export function retryPost(item: CalibrationQueueItem): Promise<CalibrationSubmitResult> {
  return submitCalibration(item.payload)
}

/* ---------- 兼容别名（供既有页面使用） ---------- */

/** @deprecated 请改用 listCalibrationHistory */
export const fetchCalibrationHistory = listCalibrationHistory
'''

io.open(P, 'w', encoding='utf-8').write(CONTENT)
print('✓ calibration.ts 已重写（含转换层）')
