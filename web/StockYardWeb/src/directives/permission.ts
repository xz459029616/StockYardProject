import type { App, Directive } from 'vue'
import { useUserStore } from '@/stores/user'

/**
 * 权限指令：按岗位控制元素显示。
 *
 * <para>用法：<code>v-permission="'Operator,Admin'"</code></para>
 * <para><b>与路由权限的分工</b>：路由权限控制"能不能进这个页面"，
 * 本指令控制"页面里能不能看到这个操作"。两者都要做——
 * 只做其一就会出现"进了页面但看到不该看的按钮"或"按钮藏了但页面还在"。</para>
 */
const PERMISSION_KEY = 'permission'

/** 从元素上读取允许的角色列表 */
function getAllowedRoles(el: HTMLElement): string[] {
  const raw = el.getAttribute(PERMISSION_KEY)
  if (!raw) return []
  return raw.split(',').map((s) => s.trim()).filter(Boolean)
}

export const permissionDirective: Directive<HTMLElement, string> = {
  mounted(el) {
    const store = useUserStore()
    const allowed = getAllowedRoles(el)
    // 未配置角色时不做限制
    if (allowed.length === 0) return
    if (!store.checkRole(allowed)) {
      el.parentNode?.removeChild(el)
    }
  }
}

export function setupPermission(app: App): void {
  app.directive('permission', permissionDirective)
}
