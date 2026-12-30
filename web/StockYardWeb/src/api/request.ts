/**
 * Axios 统一封装
 * - 统一响应体 { code, message, data, success, traceId } 解包
 * - 请求拦截器注入 JWT
 * - 响应拦截器按错误码分级处理：
 *     · 可重试（网络错误 / 500 / 503）：提示 + 提供「重试」按钮
 *     · 不可重试（400 / 422 校验失败）：表单级错误提示
 *     · 401：清除 token 并跳转登录
 * - 标定上报接口单独 10 秒超时
 */
import axios, {
  type AxiosError,
  type AxiosInstance,
  type AxiosRequestConfig,
  type InternalAxiosRequestConfig
} from 'axios'
import { h } from 'vue'
// 按需引入 Element Plus 的编程式组件，避免整库被打入
import { ElMessage } from 'element-plus/es/components/message/index'
import { ElMessageBox } from 'element-plus/es/components/message-box/index'
import { ElNotification } from 'element-plus/es/components/notification/index'
import 'element-plus/es/components/message/style/css'
import 'element-plus/es/components/message-box/style/css'
import 'element-plus/es/components/notification/style/css'
import { getToken, clearToken } from '@/utils/auth'
import { ErrorCode, RETRYABLE_CODES, VALIDATION_CODES } from '@/types/api'
import type { ApiResponse } from '@/types/api'

/** 默认超时时间：30 秒 */
export const DEFAULT_TIMEOUT = 30_000
/** 标定上报专用超时：10 秒（现场作业不能等太久） */
export const CALIBRATION_TIMEOUT = 10_000

/** axios 实例 */
const service: AxiosInstance = axios.create({
  baseURL: import.meta.env.VITE_API_BASE_URL || '/api',
  timeout: DEFAULT_TIMEOUT,
  headers: {
    'Content-Type': 'application/json;charset=UTF-8'
  }
})

/** 请求扩展配置 */
export interface RequestExtraConfig {
  /** 是否禁用全局错误提示（页面自行处理） */
  silent?: boolean
  /** 自定义超时（毫秒） */
  timeout?: number
  /** 提交类请求：避免重复提交 */
  preventDuplicate?: boolean
}

/** 扩展后的请求配置 */
export type RequestConfig = AxiosRequestConfig & RequestExtraConfig

/** 业务异常对象：携带后端错误码，便于页面做差异化处理 */
export class ApiError extends Error {
  /** 业务错误码 */
  code: number
  /** 链路追踪 ID */
  traceId: string
  /** 是否可重试 */
  retryable: boolean
  /** 原始错误 */
  raw?: unknown

  constructor(message: string, code: number, traceId = '', retryable = false, raw?: unknown) {
    super(message)
    this.name = 'ApiError'
    this.code = code
    this.traceId = traceId
    this.retryable = retryable
    this.raw = raw
  }
}

/** 已在飞行中的重复提交请求（key -> Promise） */
const pendingSubmits = new Map<string, Promise<unknown>>()

/** 生成请求唯一键 */
function buildRequestKey(config: RequestConfig): string {
  return `${config.method ?? 'get'}::${config.url ?? ''}::${JSON.stringify(config.data ?? '')}`
}

/** 是否为网络层错误（无响应） */
function isNetworkError(error: AxiosError): boolean {
  return !error.response
}

/** 判断错误码是否可重试 */
export function isRetryableCode(code: number): boolean {
  return RETRYABLE_CODES.includes(code)
}

/** 判断错误码是否为校验类（表单级提示） */
export function isValidationCode(code: number): boolean {
  return VALIDATION_CODES.includes(code)
}

/**
 * 触发跳转登录。
 * 通过动态引入 router 避免与 router/index.ts 形成循环依赖。
 */
let redirectingToLogin = false
async function redirectToLogin(): Promise<void> {
  if (redirectingToLogin) return
  redirectingToLogin = true
  clearToken()
  try {
    const routerModule = await import('@/router')
    const current = routerModule.default.currentRoute.value
    if (current.path !== '/login') {
      await routerModule.default.replace({
        path: '/login',
        query: { redirect: current.fullPath }
      })
    }
  } catch {
    window.location.href = '/login'
  } finally {
    // 下一轮 401 时允许再次跳转
    setTimeout(() => {
      redirectingToLogin = false
    }, 1500)
  }
}

/**
 * 可重试错误：弹出通知并提供「重试」按钮
 * @param message 错误提示
 * @param retry  重试回调
 * @param traceId 链路追踪 ID
 */
function notifyRetryable(message: string, retry: () => void, traceId = ''): void {
  const notification = ElNotification({
    title: '请求失败（可重试）',
    type: 'error',
    duration: 0,
    message: h('div', { class: 'sy-request-error' }, [
      h('div', { class: 'sy-request-error__text' }, `${message}${traceId ? `（traceId: ${traceId}）` : ''}`),
      h(
        'button',
        {
          class: 'el-button el-button--small el-button--primary sy-request-error__retry',
          type: 'button',
          onClick: () => {
            notification.close()
            retry()
          }
        },
        '重试'
      )
    ])
  })
}

/**
 * 校验类错误：表单级提示
 */
function notifyValidation(message: string, traceId = ''): void {
  ElMessage({
    type: 'warning',
    message: `${message}${traceId ? `（traceId: ${traceId}）` : ''}`,
    duration: 5000,
    showClose: true
  })
}

/** 请求拦截器：注入 JWT Token */
service.interceptors.request.use(
  (config: InternalAxiosRequestConfig) => {
    const token = getToken()
    if (token) {
      config.headers.set('Authorization', `Bearer ${token}`)
    }
    config.headers.set('X-Requested-With', 'XMLHttpRequest')
    return config
  },
  (error: Error) => Promise.reject(error)
)

/** 响应拦截器：解包 + 错误分级 */
service.interceptors.response.use(
  (response) => {
    // 文件流等非统一响应体直接返回
    const ct = response.headers['content-type'] as string | undefined
    if (ct && (ct.includes('application/octet-stream') || ct.includes('application/pdf'))) {
      return response.data
    }

    const body = response.data as ApiResponse<unknown>
    if (body && typeof body === 'object' && 'code' in body) {
      const ok = body.code === ErrorCode.Success && body.success !== false
      if (ok) {
        return body.data
      }
      // 业务失败：401 优先处理
      if (body.code === ErrorCode.Unauthorized) {
        void redirectToLogin()
        return Promise.reject(
          new ApiError(body.message || '登录已失效，请重新登录', body.code, body.traceId, false, body)
        )
      }
      // 可重试
      if (isRetryableCode(body.code)) {
        if (!(response.config as RequestConfig).silent) {
          notifyRetryable(body.message || '服务暂时不可用', () => {
            void service.request(response.config)
          }, body.traceId)
        }
        return Promise.reject(
          new ApiError(body.message || '服务暂时不可用', body.code, body.traceId, true, body)
        )
      }
      // 校验类 / 其它业务错误：表单级提示
      if (isValidationCode(body.code)) {
        if (!(response.config as RequestConfig).silent) {
          notifyValidation(body.message || '数据校验未通过', body.traceId)
        }
      } else if (!(response.config as RequestConfig).silent) {
        ElMessage.error(body.message || '操作失败')
      }
      return Promise.reject(
        new ApiError(body.message || '操作失败', body.code, body.traceId, false, body)
      )
    }
    return response.data
  },
  (error: AxiosError) => {
    const config = (error.config ?? {}) as RequestConfig
    const silent = config.silent === true
    const status = error.response?.status
    const traceId = (error.response?.data as ApiResponse<unknown> | undefined)?.traceId ?? ''
    let message = error.message || '网络异常'
    let code: number = ErrorCode.Failed
    let retryable = false

    if (isNetworkError(error)) {
      message = '网络连接失败，请检查网络后重试'
      code = ErrorCode.ServiceUnavailable
      retryable = true
    } else if (status === 401) {
      message = '登录已失效，请重新登录'
      code = ErrorCode.Unauthorized
      void redirectToLogin()
    } else if (status === 403) {
      message = '没有访问权限'
      code = ErrorCode.Forbidden
    } else if (status === 404) {
      message = '请求的资源不存在'
      code = ErrorCode.NotFound
    } else if (status === 409) {
      message = '数据冲突，请刷新后重试'
      code = ErrorCode.Conflict
    } else if (status === 400 || status === 422) {
      message = (error.response?.data as ApiResponse<unknown> | undefined)?.message || '数据校验未通过'
      code = ErrorCode.ValidationFailed
      if (!silent) notifyValidation(message, traceId)
      return Promise.reject(new ApiError(message, code, traceId, false, error))
    } else if (status === 500 || status === 502 || status === 504 || status === 503) {
      message = '服务暂时不可用，请稍后重试'
      code = status === 503 ? ErrorCode.ServiceUnavailable : ErrorCode.InternalError
      retryable = true
    } else if (error.code === 'ECONNABORTED' || error.code === 'ETIMEDOUT') {
      message = '请求超时，请重试'
      code = ErrorCode.ServiceUnavailable
      retryable = true
    }

    if (retryable) {
      if (!silent) {
        notifyRetryable(message, () => {
          void service.request(config)
        }, traceId)
      }
    } else if (!silent && code !== ErrorCode.Unauthorized) {
      ElMessage.error(message)
    }

    return Promise.reject(new ApiError(message, code, traceId, retryable, error))
  }
)

/**
 * 核心请求方法
 * @param config 请求配置
 * @returns 解包后的业务数据
 */
export async function request<T = unknown>(config: RequestConfig): Promise<T> {
  const key = config.preventDuplicate ? buildRequestKey(config) : ''

  // 重复提交拦截：同一请求正在飞行中时直接复用其结果，避免现场重复点击造成脏数据
  if (key && pendingSubmits.has(key)) {
    return pendingSubmits.get(key) as Promise<T>
  }

  const promise = service
    .request({
      timeout: DEFAULT_TIMEOUT,
      ...config
    })
    .then((res) => res as unknown as T)
    .finally(() => {
      if (key) pendingSubmits.delete(key)
    })

  if (key) pendingSubmits.set(key, promise as Promise<unknown>)
  return promise
}

/** GET 请求 */
export function get<T = unknown>(
  url: string,
  params?: Record<string, unknown>,
  config: RequestExtraConfig = {}
): Promise<T> {
  return request<T>({ ...config, method: 'GET', url, params })
}

/** POST 请求 */
export function post<T = unknown>(
  url: string,
  data?: unknown,
  config: RequestExtraConfig = {}
): Promise<T> {
  return request<T>({ ...config, method: 'POST', url, data })
}

/** PUT 请求 */
export function put<T = unknown>(
  url: string,
  data?: unknown,
  config: RequestExtraConfig = {}
): Promise<T> {
  return request<T>({ ...config, method: 'PUT', url, data })
}

/** DELETE 请求 */
export function del<T = unknown>(
  url: string,
  params?: Record<string, unknown>,
  config: RequestExtraConfig = {}
): Promise<T> {
  return request<T>({ ...config, method: 'DELETE', url, params })
}

/**
 * 确认对话框（用于危险操作，如豁免、取消作业单）
 */
export async function confirmDanger(
  message: string,
  title = '操作确认',
  confirmText = '确定'
): Promise<boolean> {
  try {
    await ElMessageBox.confirm(message, title, {
      confirmButtonText: confirmText,
      cancelButtonText: '取消',
      type: 'warning'
    })
    return true
  } catch {
    return false
  }
}

export default service
