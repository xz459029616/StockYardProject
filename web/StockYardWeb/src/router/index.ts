/**
 * 路由配置
 * 全部业务页面使用懒加载；meta.roles 用于菜单/路由可见性控制
 */
import { createRouter, createWebHistory, type RouteRecordRaw } from 'vue-router'
import { isAuthenticated, getCachedUser } from '@/utils/auth'
import { isRoleAllowed } from '@/config/menu'
import DefaultLayout from '@/layout/DefaultLayout.vue'

/** 路由 meta 扩展 */
declare module 'vue-router' {
  interface RouteMeta {
    /** 页面标题 */
    title?: string
    /** 图标名称（Element Plus Icons） */
    icon?: string
    /** 允许访问的角色；为空表示不限制 */
    roles?: string[]
    /** 是否在左侧菜单中隐藏 */
    hidden?: boolean
  }
}

const routes: RouteRecordRaw[] = [
  {
    path: '/login',
    name: 'Login',
    component: () => import('@/views/login/LoginView.vue'),
    meta: { title: '登录', hidden: true }
  },
  {
    path: '/',
    component: DefaultLayout,
    redirect: '/dashboard',
    children: [
      {
        path: 'dashboard',
        name: 'Dashboard',
        component: () => import('@/views/dashboard/DashboardView.vue'),
        meta: { title: '看板', icon: 'Odometer' }
      },
      {
        path: 'intelligence',
        name: 'Intelligence',
        component: () => import('@/views/intelligence/IntelligenceView.vue'),
        meta: { title: '智能建议中心', icon: 'MagicStick' }
      },
      {
        path: 'workbench',
        name: 'Workbench',
        component: () => import('@/views/workbench/WorkbenchView.vue'),
        meta: { title: '岗位工作台', icon: 'User' }
      },
      {
        path: 'calibration',
        name: 'Calibration',
        component: () => import('@/views/calibration/CalibrationView.vue'),
        meta: { title: '标定', icon: 'Aim', roles: ['Operator', 'Administrator', 'Inventory'] }
      },
      {
        path: 'pile',
        name: 'PileList',
        component: () => import('@/views/pile/PileListView.vue'),
        meta: { title: '料堆台账', icon: 'Files' }
      },
      {
        path: 'compare',
        name: 'Compare',
        component: () => import('@/views/compare/CompareView.vue'),
        meta: { title: '双库对比', icon: 'DataAnalysis', roles: ['Administrator', 'Inventory', 'Scheduler'] }
      },
      {
        path: 'mixcheck',
        name: 'MixCheck',
        component: () => import('@/views/mixcheck/MixCheckView.vue'),
        meta: { title: '防混料', icon: 'Switch', roles: ['Operator', 'Administrator'] }
      },
      {
        path: 'workorder',
        name: 'WorkOrder',
        component: () => import('@/views/workorder/WorkOrderView.vue'),
        meta: { title: '作业下发', icon: 'Tickets', roles: ['Operator', 'Administrator', 'Scheduler'] }
      },
      {
        path: 'smart-operation',
        name: 'SmartOperation',
        component: () => import('@/views/smartoperation/SmartOperationView.vue'),
        meta: { title: '智能作业', icon: 'Monitor', roles: ['Operator', 'Administrator', 'Scheduler'] }
      },
      {
        path: 'param-template',
        name: 'ParamTemplate',
        component: () => import('@/views/param/ParamTemplateView.vue'),
        meta: { title: '参数模板', icon: 'SetUp', roles: ['Operator', 'Administrator', 'Scheduler'] }
      },
      {
        path: 'handover',
        name: 'Handover',
        component: () => import('@/views/handover/HandoverView.vue'),
        meta: { title: '交接班', icon: 'Sunny' }
      },
      {
        path: 'report',
        name: 'DailyReport',
        component: () => import('@/views/report/DailyReportView.vue'),
        meta: { title: '日报', icon: 'Document', roles: ['Administrator', 'Reporter', 'Scheduler'] }
      },
      {
        path: 'anomaly',
        name: 'CalibrationAnomaly',
        component: () => import('@/views/features/AnomalyView.vue'),
        meta: { title: '异常波动拦截', icon: 'Warning', roles: ['Operator', 'Administrator', 'Inventory'] }
      },
      {
        path: 'tuning',
        name: 'TuningRecord',
        component: () => import('@/views/features/TuningView.vue'),
        meta: { title: '参数调优台账', icon: 'Tools', roles: ['Operator', 'Administrator', 'Scheduler'] }
      },
      {
        path: 'pile-advice',
        name: 'PileAdvice',
        component: () => import('@/views/features/PileAdviceView.vue'),
        meta: { title: '扩堆减堆协同', icon: 'TrendCharts', roles: ['Administrator', 'Inventory', 'Scheduler'] }
      },
      {
        path: 'work-progress',
        name: 'WorkProgress',
        component: () => import('@/views/workprogress/WorkProgressView.vue'),
        meta: { title: '作业进度看板', icon: 'DataLine', roles: ['Administrator', 'Scheduler', 'Inventory', 'Operator'] }
      },
      {
        path: 'residue-report',
        name: 'ResidueReport',
        component: () => import('@/views/mixcheck/ResidueReportView.vue'),
        meta: { title: '余料分布与阈值校准', icon: 'TrendCharts', roles: ['Administrator', 'Operator'] }
      },
    ]
  },
  {
    path: '/403',
    name: 'Forbidden',
    component: () => import('@/views/error/ForbiddenView.vue'),
    meta: { title: '无权限', hidden: true }
  },
  {
    path: '/:pathMatch(.*)*',
    name: 'NotFound',
    component: () => import('@/views/error/NotFoundView.vue'),
    meta: { title: '页面不存在', hidden: true }
  }
]

const router = createRouter({
  history: createWebHistory(),
  routes,
  scrollBehavior: () => ({ top: 0 })
})

/**
 * 免登录路径白名单。
 *
 * v1.4.1：开发期性能验证页 /performance 已从生产包移除，
 * 白名单只保留登录页，避免多一个免登录入口。
 */
const PUBLIC_PATHS = ['/login']

/** 全局前置守卫：未登录跳转登录页；角色不符跳转 403 */
router.beforeEach((to, _from, next) => {
  if (PUBLIC_PATHS.some((p) => to.path === p || to.path.startsWith(`${p}/`))) {
    next()
    return
  }
  if (!isAuthenticated()) {
    next({ path: '/login', query: { redirect: to.fullPath } })
    return
  }
  // 菜单按角色隐藏了入口，但手动输网址仍可进入——这里补上与菜单同一口径的校验，
  // 避免"看不到的页面却能打开"的错觉。判定与 config/menu.ts 共用 isRoleAllowed。
  if (!isRoleAllowed(to.meta.roles, getCachedUser()?.roles)) {
    next({ path: '/403' })
    return
  }
  next()
})

router.afterEach((to) => {
  const title = to.meta?.title
  document.title = title
    ? `${title} - ${import.meta.env.VITE_APP_TITLE || '智能料场管理系统'}`
    : import.meta.env.VITE_APP_TITLE || '智能料场管理系统'
})

export default router
