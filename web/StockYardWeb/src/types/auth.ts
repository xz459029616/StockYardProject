/**
 * 认证相关类型 —— 与后端 StockYard.Shared.AuthDto 对应
 */

/** 岗位角色（对应后端 JobRole 枚举） */
export const JobRole = {
  /** 人员1：BS 网页调机作业（调度） */
  Scheduler: 1,
  /** 人员2：库存与产能分析 */
  Inventory: 2,
  /** 人员3：标定操作 */
  Operator: 3,
  /** 人员4：报表与交接班 */
  Reporter: 4,
  /** 系统管理员 */
  Administrator: 9
} as const
export type JobRoleValue = (typeof JobRole)[keyof typeof JobRole]

/** 用户信息 */
export interface UserInfoDto {
  id: number
  userName: string
  realName: string
  /** 岗位角色 */
  role: JobRoleValue
  /** 岗位中文名称，用于菜单显示 */
  roleName: string
  /** 所属班组 */
  shift: string | null
  /** 角色编码列表，供前端做角色判断 */
  roles: string[]
}

/** 登录响应 */
export interface LoginResponseDto {
  /** JWT 访问令牌 */
  token: string
  /** 令牌有效期（秒），前端据此提前刷新 */
  expiresIn: number
  user: UserInfoDto
}

/** 创建账号请求（岗位角色仅允许 1、2、3、4） */
export interface CreateAccountPayload {
  userName: string
  realName: string
  password: string
  role: JobRoleValue
  shift?: string | null
}
