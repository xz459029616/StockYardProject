#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""重写前端 API 层，使其严格对齐后端控制器路由"""
import io, os

API = r'C:\Users\StevenXu\WorkBuddy\2026-10-12-14-44\outputs\StockYardPlatform\web\StockYardWeb\src\api'

FILES = {
'auth.ts': '''/**
 * 认证 API
 * 对应后端 StockYard.Api.Controllers.AuthController
 */
import { get, post } from './request'
import type { UserInfoDto, LoginResponseDto } from '@/types/auth'

/** 登录 */
export function login(payload: { userName: string; password: string }): Promise<LoginResponseDto> {
  return post<LoginResponseDto>('/auth/login', payload, { silent: true })
}

/** 获取当前登录用户信息 */
export function getCurrentUser(): Promise<UserInfoDto> {
  return get<UserInfoDto>('/auth/me', undefined, { silent: true })
}

/** 修改密码 */
export function changePassword(payload: {
  oldPassword: string
  newPassword: string
}): Promise<boolean> {
  return post<boolean>('/auth/change-password', payload, { silent: true })
}
''',

'pile.ts': '''/**
 * 料堆台账 API
 * 对应后端 CalibrationController 的 GET /api/stockpile
 */
import { get } from './request'
import type { PileDto } from '@/types/business'

/**
 * 查询料堆当前状态。
 * 返回值不带分页包装——台账数据量小（料堆数量有限），一次取全量更简单。
 */
export function listStockpile(params?: {
  pileNo?: string
  pileType?: string
}): Promise<PileDto[]> {
  return get<PileDto[]>('/stockpile', params as Record<string, unknown>, { silent: true })
}
''',

'calibration.ts': '''/**
 * 标定 API
 * 对应后端 CalibrationController 的 POST/GET /api/calibration
 */
import { get, post } from './request'
import type {
  CalibrationRequestDto,
  CalibrationResponseDto,
  CalibrationHistoryDto
} from '@/types/business'
import type { PagedResult } from '@/types/api'

/**
 * 标定上报。
 *
 * 关键约定：上报失败不得中断现场作业，由前端负责本地暂存与重传。
 * 调用方需区分"标定完成"与"入库完成"两个状态。
 */
export function submitCalibration(
  payload: CalibrationRequestDto
): Promise<CalibrationResponseDto> {
  return post<CalibrationResponseDto>('/calibration', payload, { silent: true })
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
''',

'mixcheck.ts': '''/**
 * 防混料 API
 * 对应后端 MixCheckController 的 POST /api/mixcheck/switch 与 /api/mixcheck/waive
 */
import { post } from './request'
import type {
  MixSwitchRequestDto,
  MixSwitchResponseDto,
  MixWaiveRequestDto
} from '@/types/business'

/**
 * 批次切换校验（服务端裁决）。
 *
 * 返回 allowed=false 时前端应置灰切换按钮并展示 residueQty 与 reason，
 * 不得由前端自行判断余料是否可接受。
 */
export function checkBatchSwitch(payload: MixSwitchRequestDto): Promise<MixSwitchResponseDto> {
  return post<MixSwitchResponseDto>('/mixcheck/switch', payload, { silent: true })
}

/**
 * 余料豁免申请。
 * waivedReason 与 waivedBy 均必填——豁免不可由操作员自行放行，须上级确认。
 */
export function waiveResidue(payload: MixWaiveRequestDto): Promise<boolean> {
  return post<boolean>('/mixcheck/waive', payload, { silent: true })
}
''',

'workorder.ts': '''/**
 * 作业指令与交接班 API
 * 对应后端 WorkOrderController 与 HandoverController
 */
import { get, post } from './request'
import type {
  WorkOrderDto,
  CreateWorkOrderRequestDto,
  CompleteWorkOrderRequestDto,
  ShiftHandoverDto,
  ShiftHandoverRequestDto
} from '@/types/business'
import type { PagedResult } from '@/types/api'

/** 作业指令分页查询 */
export function listWorkOrder(params?: {
  machineNo?: string
  status?: number
  page?: number
  pageSize?: number
}): Promise<PagedResult<WorkOrderDto>> {
  return get<PagedResult<WorkOrderDto>>('/workorder', params as Record<string, unknown>, {
    silent: true
  })
}

/** 下发作业指令（指令编号由服务端生成） */
export function issueWorkOrder(payload: CreateWorkOrderRequestDto): Promise<WorkOrderDto> {
  return post<WorkOrderDto>('/workorder', payload, { silent: true })
}

/** 完成作业指令并回填实际量 */
export function completeWorkOrder(
  payload: CompleteWorkOrderRequestDto
): Promise<WorkOrderDto> {
  return post<WorkOrderDto>('/workorder/complete', payload, { silent: true })
}

/** 提交交接班确认（双方身份与时间落库） */
export function submitHandover(
  payload: ShiftHandoverRequestDto
): Promise<ShiftHandoverDto> {
  return post<ShiftHandoverDto>('/handover', payload, { silent: true })
}
''',

'compare.ts': '''/**
 * 双库对比与偏差归因 API
 * 对应后端 CompareController
 */
import { get, post } from './request'
import type { CompareResultDto, AssignCauseRequestDto } from '@/types/business'
import type { PagedResult } from '@/types/api'

/** 对比台账分页查询（严重偏差项置顶） */
export function listCompare(params?: {
  pileNo?: string
  level?: number
  page?: number
  pageSize?: number
}): Promise<PagedResult<CompareResultDto>> {
  return get<PagedResult<CompareResultDto>>('/compare', params as Record<string, unknown>, {
    silent: true
  })
}

/**
 * 提交偏差归因。
 * causeType 必填——归因字段与对比同时上线，不允许留空。
 */
export function assignCause(payload: AssignCauseRequestDto): Promise<CompareResultDto> {
  return post<CompareResultDto>('/compare/cause', payload, { silent: true })
}
''',

'alert.ts': '''/**
 * 物料预警 API
 * 对应后端 MaterialAlertController 的 GET /api/alert/material
 */
import { get } from './request'
import type { MaterialAlertDto } from '@/types/business'

/**
 * 查询物料充足性预警列表。
 * 服务端按可支撑天数升序返回，红色预警在前。
 * 实时推送通过 SignalR 订阅 AlertHub，本接口用于首次加载与手动刷新。
 */
export function listMaterialAlerts(): Promise<MaterialAlertDto[]> {
  return get<MaterialAlertDto[]>('/alert/material', undefined, { silent: true })
}
''',
}

for name, content in FILES.items():
    path = os.path.join(API, name)
    io.open(path, 'w', encoding='utf-8').write(content)
    print(f'✓ {name} ({len(content)} 字节)')

# 删除旧的类型文件（字段已并入 business.ts）
for old in ['alert.ts']:
    p = os.path.join(r'C:\Users\StevenXu\WorkBuddy\2026-10-12-14-44\outputs\StockYardPlatform\web\StockYardWeb\src\types', old)
    if os.path.exists(p):
        os.remove(p)
        print(f'✓ 已删除旧类型文件 types/{old}')
