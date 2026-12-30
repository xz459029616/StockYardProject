/**
 * 403 无权限页面
 */
<template>
  <el-result icon="warning" title="403" sub-title="抱歉，您没有访问该页面的权限">
    <template #extra>
      <el-button type="primary" @click="router.push('/dashboard')">返回首页</el-button>
    </template>
  </el-result>
</template>

<script setup lang="ts">
/** 403 页面：引导用户返回首页 */
import { useRouter } from 'vue-router'

const router = useRouter()
</script>

<style scoped lang="scss">
</style>
