import { describe, expect, it } from 'vitest'
import { getVisibleGroups, isRoleAllowed, menuGroups } from '../config/menu'
import {
  hasOperatorPermission,
  isSystemAdmin,
  buildPasswordChangeConfirm,
  PASSWORD_CHANGE_CONFIRM_BUTTONS,
  OPERATOR_PERMISSION_NAME,
  OPERATOR_PERMISSION_ROLES
} from '../utils/auth'

/** 页面从 16 个增长到 26 个时，改这里和 menu.ts 两处，测试会保证两边同步 */
const ALL_PATHS = [
  '/dashboard', '/workbench', '/intelligence', '/handover',
  '/pile', '/calibration', '/compare', '/pile-advice',
  '/workorder', '/smart-operation', '/work-progress', '/mixcheck', '/param-template',
  '/anomaly', '/tuning', '/residue-report', '/report'
]

describe('左侧菜单业务分组', () => {
  it('5 个主分组覆盖全部页面，且不重复、不遗漏', () => {
    expect(menuGroups).toHaveLength(5)
    const paths = menuGroups.flatMap((group) => group.items.map((item) => item.path))
    expect(paths).toHaveLength(ALL_PATHS.length)
    expect(new Set(paths).size).toBe(paths.length)
    expect([...paths].sort()).toEqual([...ALL_PATHS].sort())
  })

  it('单组不超过 6 项，避免顶层重新变长', () => {
    for (const group of menuGroups) {
      expect(group.items.length).toBeLessThanOrEqual(6)
    }
  })

  it('未分配角色时全部可见', () => {
    const groups = getVisibleGroups([])
    expect(groups.flatMap((group) => group.visibleItems)).toHaveLength(ALL_PATHS.length)
  })

  it('操作工只看到自己岗位的入口，空组自动隐藏', () => {
    const groups = getVisibleGroups(['Operator'])
    const paths = groups.flatMap((group) => group.visibleItems.map((item) => item.path))
    expect(paths).toContain('/calibration')
    expect(paths).toContain('/workorder')
    expect(paths).toContain('/mixcheck')
    expect(paths).not.toContain('/compare')
    expect(paths).not.toContain('/pile-advice')
    expect(paths).not.toContain('/report')
    expect(groups.some((group) => group.title === '统计报表')).toBe(false)
  })

  it('报表角色只剩日报，可被提升为单子项顶级菜单', () => {
    const groups = getVisibleGroups(['Reporter'])
    const report = groups.find((group) => group.title === '统计报表')
    expect(report?.visibleItems).toHaveLength(1)
    expect(report?.visibleItems[0].path).toBe('/report')
    expect(groups.find((group) => group.title === '作业执行')).toBeUndefined()
  })

  it('未知角色角色仍能看到不限角色的入口', () => {
    const groups = getVisibleGroups(['ThirdParty'])
    const paths = groups.flatMap((group) => group.visibleItems.map((item) => item.path))
    expect(paths).toEqual(['/dashboard', '/workbench', '/intelligence', '/handover', '/pile'])
  })
})

describe('路由与菜单共用的角色判定 isRoleAllowed', () => {
  it('不限角色的页面任何人都可进', () => {
    expect(isRoleAllowed([], ['Operator'])).toBe(true)
    expect(isRoleAllowed(undefined, [])).toBe(true)
  })

  it('用户角色未知时放行，避免缓存未就绪把人锁在外面', () => {
    expect(isRoleAllowed(['Operator', 'Administrator'], [])).toBe(true)
    expect(isRoleAllowed(['Operator'], undefined)).toBe(true)
  })

  it('命中任一允许角色即放行，否则拒绝（供路由守卫拦手动输入的网址）', () => {
    expect(isRoleAllowed(['Operator', 'Administrator'], ['Operator'])).toBe(true)
    expect(isRoleAllowed(['Administrator', 'Inventory'], ['Operator'])).toBe(false)
    expect(isRoleAllowed(['Administrator', 'Inventory', 'Scheduler'], ['Scheduler'])).toBe(true)
    expect(isRoleAllowed(['Administrator', 'Inventory'], ['Scheduler'])).toBe(false)
  })

  it('路由 meta.roles 与菜单 roles 口径一致：报表角色进不了双库对比', () => {
    const compareRoles = menuGroups.flatMap((g) => g.items).find((i) => i.path === '/compare')?.roles
    expect(isRoleAllowed(compareRoles, ['Reporter'])).toBe(false)
    expect(isRoleAllowed(compareRoles, ['Inventory'])).toBe(true)
  })
})

describe('默认「操作员」权限（仅改本人密码）', () => {
  it('权限名称与岗位范围固定', () => {
    expect(OPERATOR_PERMISSION_NAME).toBe('操作员')
    expect([...OPERATOR_PERMISSION_ROLES]).toEqual(['Scheduler', 'Inventory', 'Operator', 'Reporter'])
  })

  it('岗位 1~4 具备操作员权限', () => {
    for (const role of OPERATOR_PERMISSION_ROLES) {
      expect(hasOperatorPermission([role])).toBe(true)
    }
  })

  it('管理员、第三方账号与空角色均不具备操作员权限', () => {
    expect(hasOperatorPermission(['Administrator'])).toBe(false)
    expect(hasOperatorPermission(['ThirdParty'])).toBe(false)
    expect(hasOperatorPermission(['ThirdPartyReadOnly'])).toBe(false)
    expect(hasOperatorPermission([])).toBe(false)
    expect(hasOperatorPermission(undefined)).toBe(false)
  })

  it('创建账号与账号密码管理仅管理员可用，与操作员权限互斥', () => {
    expect(isSystemAdmin(['Administrator'])).toBe(true)
    expect(hasOperatorPermission(['Administrator'])).toBe(false)
    for (const role of OPERATOR_PERMISSION_ROLES) {
      expect(isSystemAdmin([role])).toBe(false)
      expect(hasOperatorPermission([role])).toBe(true)
    }
    expect(isSystemAdmin(['ThirdParty'])).toBe(false)
    expect(isSystemAdmin([])).toBe(false)
  })

  it('改他人密码的确认文案带出目标账号并提示旧密码立即失效', () => {
    const text = buildPasswordChangeConfirm('u1001', '调度员张三', '调度员', false)
    expect(text).toContain('u1001')
    expect(text).toContain('调度员张三')
    expect(text).toContain('无需原密码')
    expect(text).toContain('旧密码立即失效')
  })

  it('改自己密码的确认文案提示需重新登录', () => {
    const text = buildPasswordChangeConfirm('admin', '系统管理员', '系统管理员', true)
    expect(text).toContain('当前登录')
    expect(text).toContain('admin')
    expect(text).toContain('重新登录')
  })

  it('改自己与改他人的确认框都提供「撤回」按钮', () => {
    expect(PASSWORD_CHANGE_CONFIRM_BUTTONS.confirmText).toBe('确认变更')
    expect(PASSWORD_CHANGE_CONFIRM_BUTTONS.cancelText).toBe('撤回')
  })
})
