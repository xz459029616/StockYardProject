/**
 * 作业参数预设模板（S2.6）模块类型与展示映射。
 *
 * 模板 DTO 以 src/types/business.ts 为单一来源（与后端
 * StockYard.Shared/ParamTemplateDto.cs 一一对应），此处只做转出，
 * 避免同一 DTO 在两处各写一份导致字段漂移。本文件补充该模块专用的
 * 查询入参、表单模型与作业类型展示映射。
 */
import { OrderType, type OrderTypeValue } from '@/types/business'

export type { ParamTemplateDto, ParamTemplateRequestDto } from '@/types/business'

/** 分页查询入参（对应 GET /api/paramtemplate 的 query 参数） */
export interface ListParamTemplateParams {
  /** 堆号筛选；为空表示不过滤 */
  pileNo?: string
  page?: number
  pageSize?: number
}

/**
 * 新增/编辑表单模型。
 * 后端可空字段（pileNo / paramsJson / createdBy）在界面上统一用字符串绑定，
 * 提交时再把空串收敛为 null。
 */
export interface ParamTemplateFormModel {
  templateName: string
  pileNo: string
  orderType: OrderTypeValue
  /** 参数 JSON 原文，提交前需校验合法性 */
  paramsJson: string
  createdBy: string
}

/** 作业类型下拉选项，数值与后端 OrderType 枚举一致 */
export const PARAM_TEMPLATE_ORDER_TYPE_OPTIONS: ReadonlyArray<{
  label: string
  value: OrderTypeValue
}> = [
  { label: '堆料', value: OrderType.Stocking },
  { label: '取料', value: OrderType.Reclaiming },
  { label: '扩堆', value: OrderType.Expanding },
  { label: '减堆', value: OrderType.Reducing }
]

/** 作业类型数值 → 中文文案 */
export function paramTemplateOrderTypeLabel(value: number): string {
  return PARAM_TEMPLATE_ORDER_TYPE_OPTIONS.find((o) => o.value === value)?.label ?? '未知'
}
