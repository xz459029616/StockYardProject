<script setup lang="ts">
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
