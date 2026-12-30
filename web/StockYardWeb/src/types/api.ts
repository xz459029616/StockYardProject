/**
 * 通用 API 契约类型
 * 与后端 Shared 层保持一致：统一响应体 { code, message, data, success, traceId }
 */

/** 统一响应体包装 */
export interface ApiResponse<T> {
  /** 业务状态码，0 表示成功 */
  code: number
  /** 提示信息 */
  message: string
  /** 业务数据 */
  data: T
  /** 是否成功（与 code === 0 语义一致，双保险） */
  success: boolean
  /** 链路追踪 ID，便于后端排障 */
  traceId: string
}

/** 分页结果包装 */
export interface PagedResult<T> {
  items: T[]
  total: number
  page: number
  pageSize: number
}

/** 分页查询入参 */
export interface PagedQuery {
  page?: number
  pageSize?: number
  keyword?: string
}

/**
 * 表格行宽松类型
 * Element Plus 的 el-table 插槽 row 类型为 Record<PropertyKey, any>，
 * 页面中统一用此类型接收后再收窄为具体 DTO。
 */
export type LooseRow = Record<PropertyKey, any>

/**
 * 后端统一错误码。
 *
 * 本段由脚本从 StockYard.Shared/ApiErrorCodes.cs 自动生成，请勿手工修改。
 * 手抄常量极易出错：一旦前后端码值不一致，所有错误都会落到「不可重试」分支，
 * 现场数据库临时不可用时，操作员将拿不到「重试」按钮，只能反复提交失败请求。
 * 生成命令：python tools/sync_error_codes.py
 */
export const ErrorCode = {
  /** 成功 */
  Success: 0,
  /** 通用失败兜底（前端默认值） */
  Failed: 1000,
  /** 参数校验失败（不可重试） */
  ValidationFailed: 10001,
  /** 请求参数错误（不可重试） */
  BadRequest: 10002,
  /** 数据冲突（不可重试，需刷新后重试） */
  Conflict: 10007,
  /** 缺少必填字段（不可重试） */
  MissingRequiredField: 10003,
  /** 缺少必填请求头（不可重试） */
  MissingRequiredHeader: 10004,
  /** 未授权 */
  Unauthorized: 10005,
  /** 无权限 */
  Forbidden: 10006,
  /** 业务规则不允许（如余料不允许切换批次） */
  BusinessRuleViolation: 20001,
  /** 版本冲突 */
  VersionConflict: 20002,
  /** 豁免信息缺失（原因与批准人必填） */
  WaiveInfoMissing: 20003,
  /** 违反只增不改约束 */
  ImmutableRecordViolation: 20004,
  /** 非法状态流转 */
  InvalidStateTransition: 20005,
  /** 数量超出合理范围 */
  QuantityOutOfRange: 20006,
  /** 网络超时（可重试） */
  NetworkTimeout: 30001,
  /** 网关错误（可重试） */
  BadGateway: 30002,
  /** 服务不可用（可重试） */
  ServiceUnavailable: 30003,
  /** 请求过于频繁（可重试） */
  TooManyRequests: 30004,
  /** 依赖不可用（可重试） */
  DependencyUnavailable: 30005,
  /** 资源不存在 */
  NotFound: 40001,
  /** 料堆不存在 */
  PileNotFound: 40002,
  /** 作业指令不存在 */
  WorkOrderNotFound: 40003,
  /** OPC 点位不存在 */
  OpcNodeNotFound: 40004,
  /** 服务器内部错误（可重试） */
  InternalError: 50001,
  /** 数据持久化失败（可重试） */
  PersistenceFailure: 50002,
  /** 并发冲突（可重试） */
  ConcurrencyConflict: 50003,
  /** 未知错误（可重试） */
  UnknownError: 50099,
} as const

export type ErrorCodeValue = (typeof ErrorCode)[keyof typeof ErrorCode]

/** 可重试错误码集合：网络错误 + 500 + 503 */
export const RETRYABLE_CODES: number[] = [
  // 5xxxx：服务端内部错误
  ErrorCode.InternalError,
  ErrorCode.PersistenceFailure,
  ErrorCode.ConcurrencyConflict,
  ErrorCode.UnknownError,
  // 3xxxx：瞬时故障，重试有意义
  ErrorCode.NetworkTimeout,
  ErrorCode.BadGateway,
  ErrorCode.ServiceUnavailable,
  ErrorCode.TooManyRequests,
  ErrorCode.DependencyUnavailable
]

/** 不可重试的校验类错误码：400 / 422 */
export const VALIDATION_CODES: number[] = [
  ErrorCode.ValidationFailed,
  ErrorCode.BusinessRuleViolation
]

/** 归因类型 */
/*
 * ---------------------------------------------------------------------------
 * 说明：业务枚举（CauseType / AlertLevel / CompareLevel / OrderType / WorkOrderStatus /
 *        MixAction）一律定义在 ./business.ts，且统一使用<b>数值枚举</b>，
 *        与后端 C# 枚举的整数值一一对应。
 *
 * 这里曾定义过一套字符串枚举（'Red' / 'Critical' / 'Minor' ...），
 * 与后端契约完全对不上，是此前前后端反复出现类型不匹配的根源，已移除。
 * -----------------------------------------------------------------------
 */
