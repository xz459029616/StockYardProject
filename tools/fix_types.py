#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""补齐前端类型定义，使页面视图模型与 API 层契约一致"""
import io

P = r'C:\Users\StevenXu\WorkBuddy\2026-10-12-14-44\outputs\StockYardPlatform\web\StockYardWeb\src\types\business.ts'

EXTRA = '''
/* ============================================================
 * 标定页视图模型
 * 这些类型是页面内部使用的形状，与后端 DTO 的差异由 API 层转换。
 * ============================================================ */

/** 标定页用的标定记录视图模型 */
export interface CalibrationDto {
  pileNo: string
  versionNo: string
  /** 与 versionNo 同值，页面多处按"标定版本"语义引用 */
  calibVer: string
  volume: number
  tonnage: number
  boundaryJson?: string | null
  operatorId?: string | null
  /** 与 operatorId 同值，页面用"操作人"语义引用 */
  operator: string
  scanNo?: string | null
  recheckFlag: boolean
  createdAt: string
  /** 与 createdAt 同值 */
  updatedAt: string
}

/** 标定页的离线队列条目 */
export interface CalibrationQueueItem {
  /** 队列唯一标识 */
  id: string
  /** 待上报的标定数据 */
  payload: CalibrationRequestDto
  /** 入队时间 */
  queuedAt: string
  /** 已重试次数 */
  retryCount: number
  /** 最后一次失败原因 */
  lastError?: string
}

/**
 * 标定上报后的界面状态。
 *
 * 核心语义：<b>标定完成 ≠ 入库完成</b>。
 * 标定完成表示界面已算出体积吨位（操作员的活干完了）；
 * 入库完成表示数据已进入台账（其他人能看到）。
 * 入库失败时现场作业不得中断——由前端入队重传。
 */
export interface CalibrationSubmitResult {
  /** 标定是否完成 */
  calibrated: boolean
  /** 是否已入库 */
  posted: boolean
  /** 服务端返回的版本号 */
  versionNo?: string
  /** 标定版本号（与 versionNo 同值，兼容旧引用） */
  calibVer?: string
  /** 流水主键（与 versionNo 同源，兼容旧引用） */
  calibrationId?: string
  /** 入库失败原因 */
  postError?: string
  /** 提示信息 */
  message?: string
}

/** 料堆简要信息（标定页下拉用） */
export interface PileBriefDto {
  pileNo: string
  pileType: string
  volume: number
  tonnage: number
  calibVer: string
}
'''

s = io.open(P, encoding='utf-8').read()

# 删除此前追加的简化版本，避免重复定义
marker = "\n/* ============================================================\n * 标定页视图模型"
if marker in s:
    s = s[:s.index(marker)].rstrip() + '\n'

s = s.rstrip() + '\n' + EXTRA
io.open(P, 'w', encoding='utf-8').write(s)
print('✓ business.ts 视图模型类型已补齐')
