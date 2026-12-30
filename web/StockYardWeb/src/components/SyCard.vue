<script setup lang="ts">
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
