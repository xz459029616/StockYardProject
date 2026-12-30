<script setup lang="ts">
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
