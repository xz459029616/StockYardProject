/**
 * 认证 API
 * 对应后端 StockYard.Api.Controllers.AuthController
 */
import { get, post } from './request'
import type { UserInfoDto, LoginResponseDto, CreateAccountPayload } from '@/types/auth'

/** 登录 */
export function login(payload: { userName: string; password: string }): Promise<LoginResponseDto> {
  return post<LoginResponseDto>('/auth/login', payload, { silent: true })
}

/** 获取当前登录用户信息 */
export function getCurrentUser(): Promise<UserInfoDto> {
  return get<UserInfoDto>('/auth/me', undefined, { silent: true })
}

/** 修改密码（需校验原密码） */
export function changePassword(payload: {
  oldPassword: string
  newPassword: string
}): Promise<boolean> {
  return post<boolean>('/auth/change-password', payload, { silent: true })
}

/** 创建岗位账号（角色仅允许 1、2、3、4） */
export function createAccount(payload: CreateAccountPayload): Promise<UserInfoDto> {
  return post<UserInfoDto>('/auth/create-account', payload, { silent: true })
}

/** 管理员可强制改密的用户列表（排除 api_partner 与第三方账号） */
export function getManageableUsers(): Promise<UserInfoDto[]> {
  return get<UserInfoDto[]>('/auth/manageable-users', undefined, { silent: true })
}

/** 管理员强制重置其他用户密码 */
export function adminResetPassword(payload: {
  userId: number
  newPassword: string
}): Promise<boolean> {
  return post<boolean>('/auth/admin-reset-password', payload, { silent: true })
}
