#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""补齐前端框架骨架：通用组件、组合式函数、自定义指令"""
import io, os

SRC = r'C:\Users\StevenXu\WorkBuddy\2026-10-12-14-44\outputs\StockYardPlatform\web\StockYardWeb\src'

FILES = {}

# ============ 通用组件 ============

FILES['components/SyCard.vue'] = '''<script setup lang="ts">
/**
 * 业务卡片：统一标题、加载态、空状态与操作区插槽。
 *
 * <para>工业后台页面大量重复同样的卡片结构（标题 + 操作按钮 + 内容 + 空状态），
 * 抽成组件后各页面只需关心内容本身。</para>
 */
import { computed } from 'vue'

interface Props {
  /** 卡片标题 */
  title?: string
  /** 是否处于加载状态 */
  loading?: boolean
  /** 数据为空时的提示文案；为空则不显示空状态 */
  emptyText?: string
}

const props = withDefaults(defineProps<Props>(), {
  title: '',
  loading: false,
  emptyText: ''
})

/** 是否显示空状态 */
const showEmpty = computed(() => !!props.emptyText)
</script>

<template>
  <el-card shadow="never" class="sy-card">
    <template v-if="title || $slots.extra" #header>
      <div class="sy-card__header">
        <span class="sy-card__title">{{ title }}</span>
        <div class="sy-card__extra">
          <slot name="extra" />
        </div>
      </div>
    </template>

    <div v-loading="loading" class="sy-card__body">
      <slot />
      <el-empty v-if="showEmpty && !loading" :description="emptyText" />
    </div>
  </el-card>
</template>

<style scoped lang="scss">
.sy-card__header {
  display: flex;
  align-items: center;
  justify-content: space-between;
}
.sy-card__title {
  font-weight: 500;
}
.sy-card__extra {
  display: flex;
  gap: 8px;
  align-items: center;
}
</style>
'''

FILES['components/SyPageHeader.vue'] = '''<script setup lang="ts">
/**
 * 页面标题栏：标题 + 描述 + 右侧操作区。
 */
interface Props {
  /** 页面标题 */
  title: string
  /** 副标题说明 */
  description?: string
}

withDefaults(defineProps<Props>(), {
  description: ''
})
</script>

<template>
  <div class="sy-page-header">
    <div class="sy-page-header__text">
      <h2 class="sy-page-header__title">{{ title }}</h2>
      <p v-if="description" class="sy-page-header__desc">{{ description }}</p>
    </div>
    <div class="sy-page-header__actions">
      <slot name="actions" />
    </div>
  </div>
</template>

<style scoped lang="scss">
.sy-page-header {
  display: flex;
  align-items: flex-start;
  justify-content: space-between;
  gap: 16px;
  margin-bottom: 12px;
}
.sy-page-header__title {
  font-size: 18px;
  font-weight: 500;
  margin: 0;
}
.sy-page-header__desc {
  font-size: 13px;
  color: var(--color-text-secondary);
  margin: 4px 0 0;
}
.sy-page-header__actions {
  display: flex;
  gap: 8px;
  flex-shrink: 0;
}
</style>
'''

FILES['components/SyStatCard.vue'] = '''<script setup lang="ts">
/**
 * 指标卡：单个统计数值 + 标签 + 可选趋势与单位。
 */
interface Props {
  /** 指标标签 */
  label: string
  /** 指标数值 */
  value: number | string
  /** 单位 */
  unit?: string
  /** 趋势方向 */
  trend?: 'up' | 'down' | 'none'
  /** 主题色 */
  tone?: 'default' | 'primary' | 'success' | 'warning' | 'danger'
}

withDefaults(defineProps<Props>(), {
  unit: '',
  trend: 'none',
  tone: 'default'
})
</script>

<template>
  <div class="sy-stat" :class="`sy-stat--${tone}`">
    <div class="sy-stat__label">{{ label }}</div>
    <div class="sy-stat__value">
      {{ value }}
      <span v-if="unit" class="sy-stat__unit">{{ unit }}</span>
    </div>
    <div v-if="$slots.footer" class="sy-stat__footer">
      <slot name="footer" />
    </div>
  </div>
</template>

<style scoped lang="scss">
.sy-stat {
  background: var(--color-background-primary);
  border: 0.5px solid var(--color-border-tertiary);
  border-radius: var(--border-radius-lg);
  padding: 14px 16px;
}
.sy-stat__label {
  font-size: 12.5px;
  color: var(--color-text-secondary);
}
.sy-stat__value {
  font-size: 24px;
  font-weight: 500;
  margin-top: 6px;
  font-variant-numeric: tabular-nums;
}
.sy-stat__unit {
  font-size: 13px;
  font-weight: 400;
  color: var(--color-text-secondary);
  margin-left: 4px;
}
.sy-stat__footer {
  margin-top: 6px;
  font-size: 12px;
  color: var(--color-text-secondary);
}
.sy-stat--primary .sy-stat__value { color: var(--color-text-info); }
.sy-stat--success .sy-stat__value { color: var(--color-text-success); }
.sy-stat--warning .sy-stat__value { color: var(--color-text-warning); }
.sy-stat--danger .sy-stat__value { color: var(--color-text-danger); }
</style>
'''

FILES['components/SyLevelTag.vue'] = '''<script setup lang="ts">
/**
 * 偏差/预警级别标签。
 *
 * <para>级别在后端与前端统一使用<b>数值枚举</b>，此处是唯一负责把数值翻译成
 * 颜色与文案的组件——避免各页面各写一套映射导致颜色不一致。</para>
 */
import { computed } from 'vue'
import { CompareLevel, AlertLevel } from '@/types/business'

interface Props {
  /** 级别数值 */
  level: number
  /** 级别体系 */
  kind?: 'compare' | 'alert'
}

const props = withDefaults(defineProps<Props>(), {
  kind: 'compare'
})

/** 级别 → 文案 */
const label = computed(() => {
  if (props.kind === 'alert') {
    if (props.level === AlertLevel.Red) return '红色预警'
    if (props.level === AlertLevel.Yellow) return '黄色预警'
    return '正常'
  }
  if (props.level === CompareLevel.Severe) return '严重'
  if (props.level === CompareLevel.Warning) return '警告'
  return '正常'
})

/** 级别 → Element Plus 标签类型 */
const tagType = computed<'danger' | 'warning' | 'success' | 'info'>(() => {
  if (props.kind === 'alert') {
    if (props.level === AlertLevel.Red) return 'danger'
    if (props.level === AlertLevel.Yellow) return 'warning'
    return 'success'
  }
  if (props.level === CompareLevel.Severe) return 'danger'
  if (props.level === CompareLevel.Warning) return 'warning'
  return 'success'
})
</script>

<template>
  <el-tag :type="tagType" size="small" effect="light">{{ label }}</el-tag>
</template>
'''

FILES['components/index.ts'] = '''/**
 * 通用组件统一出口。
 */
export { default as SyCard } from './SyCard.vue'
export { default as SyPageHeader } from './SyPageHeader.vue'
export { default as SyStatCard } from './SyStatCard.vue'
export { default as SyLevelTag } from './SyLevelTag.vue'
'''

# ============ 组合式函数 ============

FILES['composables/usePagination.ts'] = '''import { reactive, computed, ref, watch } from 'vue'

/**
 * 分页列表的通用状态与加载逻辑。
 *
 * <para>料场系统里台账、对比、作业、交接班等多个页面都是"查询条件 + 分页表格"的结构，
 * 抽成组合式函数后，各页面只需提供一个取数函数。</para>
 *
 * @param fetcher 取数函数，接收页码与每页条数
 * @param defaultPageSize 默认每页条数
 */
export function usePagination<T>(
  fetcher: (params: { page: number; pageSize: number }) => Promise<{ items: T[]; total: number }>,
  defaultPageSize = 20
) {
  /** 当前页码（从 1 开始） */
  const page = ref(1)
  /** 每页条数 */
  const pageSize = ref(defaultPageSize)
  /** 总条数 */
  const total = ref(0)
  /** 当前页数据 */
  const items = ref<T[]>([]) as { value: T[] }
  /** 加载中 */
  const loading = ref(false)
  /** 加载错误 */
  const error = ref('')

  /** 加载当前页 */
  async function load(): Promise<void> {
    loading.value = true
    error.value = ''
    try {
      const result = await fetcher({ page: page.value, pageSize: pageSize.value })
      items.value = result.items ?? []
      total.value = result.total ?? 0
    } catch (e) {
      error.value = e instanceof Error ? e.message : '加载失败'
      items.value = []
      total.value = 0
    } finally {
      loading.value = false
    }
  }

  /** 页码或每页条数变化时自动重载 */
  watch([page, pageSize], () => {
    void load()
  })

  /** 查询条件变化后回到第一页 */
  function reset(): void {
    page.value = 1
  }

  /** 总页数 */
  const totalPages = computed(() =>
    pageSize.value > 0 ? Math.ceil(total.value / pageSize.value) : 0
  )

  return { page, pageSize, total, items, loading, error, load, reset, totalPages }
}
'''

FILES['composables/useTableSelection.ts'] = '''import { ref, computed } from 'vue'

/**
 * 表格勾选状态管理。
 *
 * @param rowsRef 数据源（ref 数组）
 */
export function useTableSelection<T extends { id: number | string }>(rowsRef: { value: T[] }) {
  /** 已勾选行的 id 集合 */
  const selectedIds = ref<Set<number | string>>(new Set())

  /** 是否全选 */
  const allSelected = computed(
    () => rowsRef.value.length > 0 && selectedIds.value.size === rowsRef.value.length
  )

  /** 是否部分选中（用于 indeterminate 状态） */
  const indeterminate = computed(
    () => selectedIds.value.size > 0 && !allSelected.value
  )

  /** 已勾选的行对象 */
  const selectedRows = computed(() =>
    rowsRef.value.filter((r) => selectedIds.value.has(r.id))
  )

  /** 切换单行勾选 */
  function toggleRow(row: T): void {
    const next = new Set(selectedIds.value)
    if (next.has(row.id)) {
      next.delete(row.id)
    } else {
      next.add(row.id)
    }
    selectedIds.value = next
  }

  /** 切换全选 */
  function toggleAll(): void {
    selectedIds.value = allSelected.value
      ? new Set()
      : new Set(rowsRef.value.map((r) => r.id))
  }

  /** 清空选择 */
  function clear(): void {
    selectedIds.value = new Set()
  }

  return { selectedIds, selectedRows, allSelected, indeterminate, toggleRow, toggleAll, clear }
}
'''

FILES['composables/index.ts'] = '''/**
 * 组合式函数统一出口。
 */
export { usePagination } from './usePagination'
export { useTableSelection } from './useTableSelection'
'''

# ============ 自定义指令 ============

FILES['directives/permission.ts'] = '''import type { App, Directive } from 'vue'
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
  mounted(el, binding) {
    const store = useUserStore()
    const allowed = getAllowedRoles(el)
    // 未配置角色时不做限制
    if (allowed.length === 0) return
    if (!store.hasAnyRole(allowed)) {
      el.parentNode?.removeChild(el)
    }
  }
}

export function setupPermission(app: App): void {
  app.directive('permission', permissionDirective)
}
'''

FILES['directives/index.ts'] = '''export { permissionDirective, setupPermission } from './permission'
'''

for rel, content in FILES.items():
    path = os.path.join(SRC, rel.replace('/', os.sep))
    os.makedirs(os.path.dirname(path), exist_ok=True)
    io.open(path, 'w', encoding='utf-8').write(content)
    print(f'  ✓ {rel}')
