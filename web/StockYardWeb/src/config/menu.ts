/**
 * 左侧菜单分组配置（v1.4.0）
 *
 * 业务流：先看状态 → 核库存 → 做作业 → 处异常 → 看报表。
 *
 * 维护规则（页面从 16 个增长到 26 个时同样适用）：
 * 1. 新页面只加到对应分组的 items 里，不允许在顶层继续平铺；
 * 2. roles 与 router 中 meta.roles 保持一致，空数组表示不限角色；
 * 3. 单组超过 6 项时再拆子分组，而不是把顶层重新拉长；
 * 4. 修改本文件后运行 `npm run test`，menu-groups.spec.ts 会校验总数、重复与角色过滤。
 */

export interface MenuItem {
  path: string
  title: string
  icon: string
  roles: string[]
}

export interface MenuGroup {
  title: string
  icon: string
  items: MenuItem[]
}

export interface VisibleMenuGroup extends MenuGroup {
  visibleItems: MenuItem[]
}

export const menuGroups: MenuGroup[] = [
  {
    title: '工作总览',
    icon: 'Odometer',
    items: [
      { path: '/dashboard', title: '看板', icon: 'Odometer', roles: [] },
      { path: '/workbench', title: '岗位工作台', icon: 'User', roles: [] },
      { path: '/intelligence', title: '智能建议中心', icon: 'MagicStick', roles: [] },
      { path: '/handover', title: '交接班', icon: 'Sunny', roles: [] }
    ]
  },
  {
    title: '库存核对',
    icon: 'Files',
    items: [
      { path: '/pile', title: '料堆台账', icon: 'Files', roles: [] },
      { path: '/calibration', title: '标定', icon: 'Aim', roles: ['Operator', 'Administrator', 'Inventory'] },
      { path: '/compare', title: '双库对比', icon: 'DataAnalysis', roles: ['Administrator', 'Inventory', 'Scheduler'] },
      { path: '/pile-advice', title: '扩堆减堆协同', icon: 'TrendCharts', roles: ['Administrator', 'Inventory', 'Scheduler'] }
    ]
  },
  {
    title: '作业执行',
    icon: 'Tickets',
    items: [
      { path: '/workorder', title: '作业下发', icon: 'Tickets', roles: ['Operator', 'Administrator', 'Scheduler'] },
      { path: '/smart-operation', title: '智能作业', icon: 'Monitor', roles: ['Operator', 'Administrator', 'Scheduler'] },
      { path: '/work-progress', title: '作业进度看板', icon: 'DataLine', roles: ['Administrator', 'Scheduler', 'Inventory', 'Operator'] },
      { path: '/mixcheck', title: '防混料', icon: 'Switch', roles: ['Operator', 'Administrator'] },
      { path: '/param-template', title: '参数模板', icon: 'SetUp', roles: ['Operator', 'Administrator', 'Scheduler'] }
    ]
  },
  {
    title: '异常与调优',
    icon: 'Warning',
    items: [
      { path: '/anomaly', title: '异常波动拦截', icon: 'Warning', roles: ['Operator', 'Administrator', 'Inventory'] },
      { path: '/tuning', title: '参数调优台账', icon: 'Tools', roles: ['Operator', 'Administrator', 'Scheduler'] },
      { path: '/residue-report', title: '余料分布与阈值校准', icon: 'TrendCharts', roles: ['Administrator', 'Operator'] }
    ]
  },
  {
    title: '统计报表',
    icon: 'Document',
    items: [
      { path: '/report', title: '日报', icon: 'Document', roles: ['Administrator', 'Reporter', 'Scheduler'] }
    ]
  }
]

/**
 * 角色是否允许访问某个页面。菜单可见性与路由守卫共用同一份判定，避免两处口径分叉：
 * 菜单里藏起来的页面，手动输网址也进不去；反之不会出现"菜单有、点进去 403"。
 *
 * <para>allowedRoles 为空 = 不限角色；用户角色为空/未知 = 放行（容错，避免缓存未就绪时
 * 把人锁在所有页面之外；真正的写权限仍由后端 [Authorize] 兜底）。</para>
 */
export function isRoleAllowed(
  allowedRoles: string[] | undefined | null,
  userRoles: string[] | undefined | null
): boolean {
  if (!allowedRoles || allowedRoles.length === 0) return true
  if (!userRoles || userRoles.length === 0) return true
  return allowedRoles.some((role) => userRoles.includes(role))
}

/**
 * 按角色过滤并隐藏空组。
 * 用户未分配角色时按"不限制"处理，避免菜单全空。
 */
export function getVisibleGroups(roles: string[] | undefined | null): VisibleMenuGroup[] {
  return menuGroups
    .map((group) => ({ ...group, visibleItems: group.items.filter((item) => isRoleAllowed(item.roles, roles)) }))
    .filter((group) => group.visibleItems.length > 0)
}
