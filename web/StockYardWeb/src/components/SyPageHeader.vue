<script setup lang="ts">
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
