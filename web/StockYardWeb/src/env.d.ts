/// <reference types="vite/client" />

/**
 * 全局环境变量类型声明
 */
interface ImportMetaEnv {
  /** 接口基础路径 */
  readonly VITE_API_BASE_URL: string
  /** SignalR 预警推送地址 */
  readonly VITE_WS_URL: string
  /** 应用标题 */
  readonly VITE_APP_TITLE: string
}

interface ImportMeta {
  readonly env: ImportMetaEnv
}
