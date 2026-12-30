/**
 * 分析类接口类型 —— 与后端 StockYard.Shared 新增 DTO 一一对应。
 *
 * 对应计划表：S1.5 归因趋势统计、S2.5 真实趋势、S4.3 报表硬规则校验、
 * S1.6 预警参数化。全部只读，数据源为本地 MySQL 已有业务表。
 */

/** 按归因类型汇总的统计项（S1.5） */
export interface CompareCauseStat {
  /** 归因类型数值；-1 表示尚未归因 */
  causeType: number
  causeText: string
  count: number
  /** 平均绝对偏差率 % */
  avgAbsDiffRate: number
  /** 最大绝对偏差率 % */
  maxAbsDiffRate: number
  /** 占比 0~1 */
  share: number
}

/** 待归因 / 待定挂账项（S1.5） */
export interface ComparePending {
  /** 对比记录主键，可直接用于归因提交 */
  id: number
  pileNo: string
  statDate: string
  diffRate: number
  /** 0 正常 / 1 警告 / 2 严重 */
  level: number
  /** 已挂账天数 */
  pendingDays: number
  reason: string
}

/** 疑似设备问题：连续同向偏移（S1.5 验收标准④） */
export interface CompareSuspicion {
  pileNo: string
  consecutiveDays: number
  /** 偏高 / 偏低 */
  direction: string
  maxAbsDiffRate: number
  hint: string
}

/** 每日偏差走势点 */
export interface CompareDailyPoint {
  date: string
  count: number
  avgAbsDiffRate: number
  severeCount: number
}

/** 双库对比分析总览（GET /api/compare/trend） */
export interface CompareAnalytics {
  windowDays: number
  generatedAt: string
  totalCompared: number
  totalDeviated: number
  unassignedCount: number
  causeStats: CompareCauseStat[]
  pendingCauses: ComparePending[]
  suspectedDeviceIssues: CompareSuspicion[]
  /** 今日尚无对比记录的料堆编号 */
  missingTodayPileNos: string[]
  dailyPoints: CompareDailyPoint[]
}

/** 报表硬校验待处理项（S4.3） */
export interface ReportValidationIssue {
  /** conservation / bounds / anomaly */
  ruleType: string
  ruleText: string
  /** 1 提示 / 2 警告 / 3 严重 */
  level: number
  pileNo: string
  /** 报表行对应的标定版本，可追溯 */
  calibVer: string
  relatedOrderNos?: string | null
  message: string
  actualValue?: number | null
  threshold?: number | null
}

/** 硬校验使用的参数（返回给前端，避免黑盒判定） */
export interface ReportValidationConfig {
  conservationTolerancePercent: number
  maxTonnage: number
  maxVolume: number
  maxDiffRatePercent: number
  anomalyDeviationPercent: number
  historyWindowDays: number
}

/** 日报硬规则校验结果（GET /api/report/validate） */
export interface ReportValidation {
  statDate: string
  generatedAt: string
  passed: boolean
  totalRules: number
  passedRules: number
  failedRules: number
  totalIssues: number
  issues: ReportValidationIssue[]
  config: ReportValidationConfig
}

/**
 * 单日库存与作业趋势点（S2.5 / REQ-017）。
 * 每个点按当日各堆最新标定值汇总，不是当日快照的重复。
 */
export interface DailyTrendPoint {
  /** yyyy-MM-dd */
  date: string
  totalTonnage: number
  totalVolume: number
  pileCount: number
  calibrationCount: number
  workOrderCount: number
}

/** 近 N 日真实库存趋势（GET /api/report/trend） */
export interface DailyTrend {
  days: number
  generatedAt: string
  /** 按日期升序的连续序列，无数据日期补 0 */
  points: DailyTrendPoint[]
}

/** 当前生效的物料预警参数（S1.6，GET /api/alert/config） */
export interface MaterialAlertConfig {
  /** 可支撑天数 ≤ 该值触发红色预警 */
  redDays: number
  /** 可支撑天数 ≤ 该值触发黄色预警 */
  yellowDays: number
  /** 日均消耗回溯窗口天数 */
  consumptionWindowDays: number
  /** 料多预警吨位上限 t；0 表示关闭 */
  overstockTonnage: number
  description: string
}

/** 手动触发一次双库对比的请求体（POST /api/compare/run） */
export interface CompareRunRequest {
  pileNo: string
  /** 不传取当天 */
  statDate?: string
  /** 扫描库数量 t（可从料堆台账带出） */
  scanQty: number
  /** 计量秤数量 t（现场录入） */
  meterQty: number
}

/** 规则类别 → 中文文案 */
export const ReportRuleTypeLabel: Record<string, string> = {
  conservation: '守恒校验',
  bounds: '上下限校验',
  anomaly: '异常值校验'
}

/** 校验问题级别 → 中文文案 */
export const ReportIssueLevelLabel: Record<number, string> = {
  1: '提示',
  2: '警告',
  3: '严重'
}
