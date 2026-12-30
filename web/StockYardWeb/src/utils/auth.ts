/**
 * 认证工具：token 的读写清除与角色判断
 * token key 与后端约定一致：stockyard_token
 */
import type { UserInfo } from '@/stores/user'

/** 本地存储 key */
export const TOKEN_KEY = 'stockyard_token'
/** 用户信息本地存储 key */
export const USER_KEY = 'stockyard_user'

/** 读取本地 token */
export function getToken(): string {
  return localStorage.getItem(TOKEN_KEY) ?? ''
}

/** 写入本地 token */
export function setToken(token: string): void {
  localStorage.setItem(TOKEN_KEY, token)
}

/** 清除本地 token 与用户信息 */
export function clearToken(): void {
  localStorage.removeItem(TOKEN_KEY)
  localStorage.removeItem(USER_KEY)
}

/** 是否已登录 */
export function isAuthenticated(): boolean {
  return !!getToken()
}

/** 读取缓存的用户信息 */
export function getCachedUser(): UserInfo | null {
  const raw = localStorage.getItem(USER_KEY)
  if (!raw) return null
  try {
    return JSON.parse(raw) as UserInfo
  } catch {
    return null
  }
}

/** 缓存用户信息 */
export function cacheUser(user: UserInfo): void {
  localStorage.setItem(USER_KEY, JSON.stringify(user))
}

/**
 * 判断用户是否具备指定角色
 * 预留：后端角色体系稳定后可直接改为从 JWT claims 解析
 */
export function hasRole(roles: string[] | undefined, allowed: string[]): boolean {
  if (!allowed || allowed.length === 0) return true
  if (!roles || roles.length === 0) return false
  return allowed.some((r) => roles.includes(r))
}

/**
 * 默认「操作员」权限对应的岗位角色：1 调度 / 2 库存 / 3 标定操作 / 4 报表。
 * 仅用于修改本人密码，与后端 ApiRoles.OperatorPermission 一一对应；
 * 创建账号仅限管理员，管理员(9)与第三方(10/11)不包含在本权限内。
 */
export const OPERATOR_PERMISSION_NAME = '操作员'
export const OPERATOR_PERMISSION_ROLES = ['Scheduler', 'Inventory', 'Operator', 'Reporter'] as const

export function hasOperatorPermission(roles: string[] | undefined | null): boolean {
  if (!roles || roles.length === 0) return false
  return OPERATOR_PERMISSION_ROLES.some((r) => roles.includes(r))
}

/** 是否系统管理员（role=9）：唯一可强制重置其他内部用户密码的角色 */
export function isSystemAdmin(roles: string[] | undefined | null): boolean {
  return !!roles && roles.includes('Administrator')
}

/** 管理员变更密码确认框的按钮文案：确认变更 / 撤回（撤回即不提交、保留输入） */
export const PASSWORD_CHANGE_CONFIRM_BUTTONS = {
  confirmText: '确认变更',
  cancelText: '撤回'
} as const

/**
 * 管理员变更密码的二次确认文案。
 * 改别人时重点强调"无需原密码、旧密码立即失效、请已通知本人"，避免误操作。
 */
export function buildPasswordChangeConfirm(
  userName: string,
  realName: string,
  roleName: string,
  isSelf: boolean
): string {
  const who = `账号 ${userName}（${realName} · ${roleName}）`
  return isSelf
    ? `确认将当前登录的${who}密码变更为新密码？变更后需使用新密码重新登录。`
    : `确认将${who}的密码变更为新密码？此操作无需原密码，变更后该账号旧密码立即失效，请确认已通知本人。`
}
