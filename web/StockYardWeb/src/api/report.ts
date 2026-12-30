/**
 * 报表 API（A12）。
 *
 * <para>日报由<b>后端统一汇总</b>（台账 + 作业 + 对比三个数据源），
 * 前端不自行拼装——否则会出现"看板显示的吨位与日报对不上"的口径不一致问题
 * （需求 A2-03 明确禁止各页面自建查询口径）。</para>
 */
import { get } from './request'
import type { ReportValidation, DailyTrend } from '@/types/analytics'

/** 日报行 */
export interface DailyReportRow {
  pileNo: string
  pileType: string
  /** 当日体积 m³ */
  volume: number
  /** 当日吨位 t */
  tonnage: number
  /** 标定版本号（必带，可追溯） */
  calibVer: string
  calibAt?: string | null
  /** 当日作业单数 */
  workOrderCount: number
  /** 当日计划作业量 t */
  planQty: number
  /** 当日实际作业量 t */
  actualQty: number
  /** 关联指令号（逗号分隔） */
  relatedOrderNos?: string | null
  /** 偏差率 % */
  diffRate?: number | null
  /** 偏差级别：0 正常 / 1 警告 / 2 严重 */
  diffLevel: number
  /** 是否偏差项 */
  isDeviation: boolean
  /** 可能原因提示 */
  possibleCause?: string | null
}

/** 日报偏差项 */
export interface DailyReportDeviation {
  pileNo: string
  statDate: string
  scanQty: number
  meterQty: number
  diffQty: number
  diffRate: number
  level: number
  levelText: string
  causeType?: string | null
  causeNote?: string | null
  handledBy?: string | null
  possibleCause?: string | null
}

/** 生产日报 */
export interface DailyReport {
  statDate: string
  generatedAt: string
  /** 数据截止时间（三个数据源对齐后的口径） */
  dataCutoffAt: string
  rows: DailyReportRow[]
  deviations: DailyReportDeviation[]
  totalWorkOrders: number
  completedWorkOrders: number
  totalPlanQty: number
  totalActualQty: number
  /** 整体偏差率 % */
  overallDeviationRate?: number | null
  /** 指令配对成功率 0~1 */
  pairingSuccessRate: number
  success: boolean
  message?: string | null
}

/**
 * 生成生产日报。
 *
 * @param date 报表日期 yyyy-MM-dd；不传取当天
 */
export function fetchDailyReport(date?: string): Promise<DailyReport> {
  const query = date ? `?date=${encodeURIComponent(date)}` : ''
  return get<DailyReport>(`/report/daily${query}`, undefined, { silent: true })
}

/**
 * 日报硬规则校验（S4.3）：守恒 / 上下限 / 异常值三类确定性规则。
 *
 * 计划表 Sheet5 明确要求用规则引擎而非大模型，准确率 100%；
 * 返回的每条待处理项都带 pileNo / calibVer / relatedOrderNos，可追溯到具体报表行。
 */
export function validateDailyReport(date?: string): Promise<ReportValidation> {
  return get<ReportValidation>(
    '/report/validate',
    date ? { date } : undefined,
    { silent: true }
  )
}

/** 近 N 日真实库存趋势（S2.5），逐日汇总各堆最新标定值 */
export function fetchReportTrend(days = 7): Promise<DailyTrend> {
  return get<DailyTrend>('/report/trend', { days }, { silent: true })
}
