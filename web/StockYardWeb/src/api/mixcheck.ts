/**
 * 防混料 API
 * 对应后端 MixCheckController 的 POST /api/mixcheck/switch 与 /api/mixcheck/waive
 */
import { get, post } from './request'
import type {
  MixSwitchRequestDto,
  MixSwitchResponseDto,
  MixWaiveRequestDto,
  MixCheckDto
} from '@/types/business'

/**
 * 批次切换校验（服务端裁决）。
 *
 * 返回 allowed=false 时前端应<b>置灰切换按钮</b>并展示 residueQty 与 reason，
 * 不得由前端自行判断余料是否可接受——服务端裁决是防混料的唯一权威。
 *
 * <para><b>直接返回后端 DTO</b>，不做二次字段映射。
 * 此前 API 层存在一套旧命名的视图模型（residualTonnage / message），
 * 与后端字段（residueQty / reason）不一致，是前后端类型错配的根源之一，已移除。</para>
 */
export function checkBatchSwitch(
  payload: MixSwitchRequestDto
): Promise<MixSwitchResponseDto> {
  return post<MixSwitchResponseDto>('/mixcheck/switch', payload, { silent: true })
}

/**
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
 * 余料豁免申请。
 *
 * waivedReason 与 waivedBy 均必填——豁免不可由操作员自行放行，须上级确认。
 * 返回新建的豁免记录（含主键 id），调用方须保存该 id 并在执行切换时作为
 * waiveId 传入，否则后端会因缺少已批准的豁免而拒绝切换。
 */
export function waiveResidue(payload: MixWaiveRequestDto): Promise<MixCheckDto> {
  return post<MixCheckDto>('/mixcheck/waive', payload, { silent: true })
}

/* ---------- 兼容别名（供既有页面使用） ---------- */

/** @deprecated 请改用 checkBatchSwitch */
export const switchBatch = checkBatchSwitch

/** @deprecated 请改用 waiveResidue */
export const applyExemption = waiveResidue

/** @deprecated 请改用 waiveResidue */
export const submitExemption = waiveResidue

/** 余料分布报告（S2.1 / S2.2 阈值校准依据）。 */
export interface ResidueDistribution {
  sampleCount: number
  p50: number
  p90: number
  max: number
  min: number
  average: number
  volatility: number
  currentThresholdKg: number
  overThresholdCount: number
  overThresholdRate: number
  suggestedThresholdKg: number
  suggestion: string
  from: string
  to: string
}

export interface WaiveByOperator {
  operator: string
  count: number
}

export interface WaiveRecord {
  id: number
  batchNo: string
  residueQty: number
  waivedBy: string
  waivedReason: string
  createdAt: string
}

export interface WaiveStats {
  totalWaives: number
  distinctBatches: number
  distinctOperators: number
  byOperator: WaiveByOperator[]
  recentRecords: WaiveRecord[]
  from: string
  to: string
}

export interface MixCheckReport {
  distribution: ResidueDistribution
  waives: WaiveStats
  generatedAt: string
}

/** 获取防混料阈值校准报告。 */
export function getMixCheckReport(days = 14) {
  return get<MixCheckReport>('/mixcheck/report', { days })
}
