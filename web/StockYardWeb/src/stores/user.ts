/**
 * 用户状态管理（Pinia）
 * 保存 token、用户信息与角色，角色用于菜单可见性控制
 */
import { defineStore } from 'pinia'
import { ref, computed } from 'vue'
import { getToken, setToken, clearToken, cacheUser, getCachedUser, hasRole } from '@/utils/auth'
import { post } from '@/api/request'

/**
 * 用户信息。
 *
 * <para>字段名与后端 <c>UserInfoDto</c> 严格一致（camelCase 序列化）：
 * <c>id</c> / <c>userName</c> / <c>realName</c> / <c>role</c> / <c>roleName</c> / <c>roles</c>。</para>
 *
 * <para>此前这里写的是 <c>userId: string</c>，而后端返回的是 <c>id: number</c>——
 * 字段名对不上，前端拿到的 userId 一直是 undefined。</para>
 */
export interface UserInfo {
  /** 用户主键（后端为数字型） */
  id: number
  /** 登录账号 */
  userName: string
  /** 姓名 */
  realName?: string
  /** 岗位角色数值 */
  role?: number
  /** 岗位角色中文名 */
  roleName?: string
  /** 角色编码列表 */
  roles: string[]
  /** 所属班组 */
  team?: string
}

/** 登录入参 */
export interface LoginPayload {
  userName: string
  password: string
}

/** 登录响应 */
interface LoginResult {
  token: string
  user: UserInfo
}

export const useUserStore = defineStore('user', () => {
  /** JWT token */
  const token = ref<string>(getToken())
  /** 用户信息（刷新页面后从 localStorage 恢复） */
  const user = ref<UserInfo | null>(getCachedUser())
  /** 角色列表 */
  const roles = computed<string[]>(() => user.value?.roles ?? [])

  /** 是否已登录 */
  const isLoggedIn = computed<boolean>(() => !!token.value)

  /** 显示名 */
  const displayName = computed<string>(() => user.value?.realName || user.value?.userName || '未登录')

  /** 登录 */
  async function login(payload: LoginPayload): Promise<void> {
    const result = await post<LoginResult>('/auth/login', payload, { silent: true })
    token.value = result.token
    user.value = result.user
    setToken(result.token)
    cacheUser(result.user)
  }

  /** 退出登录 */
  function logout(): void {
    token.value = ''
    user.value = null
    clearToken()
  }

  /** 判断是否具备指定角色（菜单可见性用） */
  function checkRole(allowed: string[]): boolean {
    return hasRole(roles.value, allowed)
  }

  return { token, user, roles, isLoggedIn, displayName, login, logout, checkRole }
})
