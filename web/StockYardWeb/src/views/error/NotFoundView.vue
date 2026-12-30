/**
 * 404 页面不存在
 */
<template>
  <el-result icon="info" title="404" sub-title="抱歉，您访问的页面不存在">
    <template #extra>
      <el-button type="primary" @click="router.push('/dashboard')">返回首页</el-button>
    </template>
  </el-result>
</template>

<script setup lang="ts">
/** 404 页面：引导用户返回首页 */
import { useRouter } from 'vue-router'

const router = useRouter()
</script>

<style scoped lang="scss">
</style>
