<!--
  岗位工作台（任务 S3.5 / REQ-028、REQ-029）。
  四岗位登录后各看到自己的岗位视图，底层统一读同一份台账；
  顶部展示当前登录人身份（工号/姓名/班组），最近操作记录可追溯操作人。
-->
<template>
  <div class="sy-page workbench">
    <div class="sy-page__header">
      <div>
        <div class="sy-page__title">岗位工作台</div>
        <div class="sy-page__desc">S3.5 · {{ workbench?.roleName ?? '加载中' }} · 按岗位展示，底层同源台账</div>
      </div>
      <div class="head-actions">
        <el-button :loading="loading" @click="load">刷新</el-button>
      </div>
    </div>

    <!-- 身份贯通：操作人身份展示在页面顶部 -->
    <el-card shadow="never" class="identity-card">
      <div class="identity">
        <el-avatar :size="56" class="identity__avatar">{{ (workbench?.realName || '?').charAt(0) }}</el-avatar>
        <div class="identity__info">
          <div class="identity__name">{{ workbench?.realName || '—' }}</div>
          <div class="identity__meta">
            <span>工号：{{ workbench?.userName || '—' }}</span>
            <el-divider direction="vertical" />
            <span>岗位：{{ workbench?.roleName || '—' }}</span>
            <el-divider direction="vertical" />
            <span>班组：{{ workbench?.shift || '未分配' }}</span>
          </div>
        </div>
        <div class="identity__hint">操作人身份自动贯通到标定 / 指令 / 豁免记录</div>
      </div>
    </el-card>

    <el-alert type="info" :closable="false" class="tip">
      <template #title>四岗位各看各的页面，但读的是同一份台账。下方指标与最近操作均来自 stockpile / calib_record / work_order / inventory_compare 等台账，不是独立数据源。</template>
    </el-alert>

    <!-- 同源台账指标 -->
    <div class="stat-row">
      <el-card shadow="never" class="stat-card"><div class="stat-card__value">{{ workbench?.metrics?.pileCount ?? 0 }}</div><div class="stat-card__label">料堆数</div></el-card>
      <el-card shadow="never" class="stat-card"><div class="stat-card__value" style="color:#409eff">{{ fmt(workbench?.metrics?.totalTonnage, 0) }}</div><div class="stat-card__label">台账总吨位(t)</div></el-card>
      <el-card shadow="never" class="stat-card"><div class="stat-card__value" style="color:#67c23a">{{ workbench?.metrics?.calibrationCount ?? 0 }}</div><div class="stat-card__label">近30日标定</div></el-card>
      <el-card shadow="never" class="stat-card"><div class="stat-card__value" style="color:#e6a23c">{{ workbench?.metrics?.runningOrderCount ?? 0 }}</div><div class="stat-card__label">执行中指令</div></el-card>
      <el-card shadow="never" class="stat-card"><div class="stat-card__value" style="color:#f56c6c">{{ workbench?.metrics?.deviationCount ?? 0 }}</div><div class="stat-card__label">偏差项</div></el-card>
      <el-card shadow="never" class="stat-card"><div class="stat-card__value" style="color:#909399">{{ workbench?.metrics?.pendingCauseCount ?? 0 }}</div><div class="stat-card__label">待归因</div></el-card>
    </div>

    <!-- 岗位模块 -->
    <el-card shadow="never" class="sy-card">
      <template #header>
        <div class="card-header">
          <span>本岗位可用模块</span>
          <span class="card-header__sub">{{ workbench?.modules?.length ?? 0 }} 个</span>
        </div>
      </template>
      <div class="module-grid">
        <el-card v-for="m in workbench?.modules ?? []" :key="m.key" shadow="hover" class="module-card" @click="go(m.route)">
          <div class="module-card__icon"><el-icon :size="22"><component :is="m.icon" /></el-icon></div>
          <div class="module-card__title">{{ m.title }}</div>
          <div class="module-card__desc">{{ m.description }}</div>
        </el-card>
      </div>
      <el-empty v-if="!workbench?.modules?.length && !loading" description="当前岗位无可用模块" :image-size="60" />
    </el-card>

    <!-- 最近操作（身份可追溯） -->
    <el-card shadow="never" class="sy-card">
      <template #header>
        <div class="card-header">
          <span>最近操作记录</span>
          <span class="card-header__sub">谁在何时做了什么 · 来自同源台账</span>
        </div>
      </template>
      <el-table :data="workbench?.recentActivities ?? []" v-loading="loading" border stripe size="small">
        <el-table-column prop="kind" label="类型" width="100" />
        <el-table-column prop="title" label="事项" min-width="180" />
        <el-table-column prop="detail" label="明细" min-width="260" />
        <el-table-column prop="operator" label="操作人" width="120" />
        <el-table-column label="时间" min-width="150">
          <template #default="{ row }">{{ formatTime(row.at) }}</template>
        </el-table-column>
      </el-table>
      <el-empty v-if="!workbench?.recentActivities?.length && !loading" description="暂无操作记录" :image-size="50" />
    </el-card>
  </div>
</template>

<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { useRouter } from 'vue-router'
import { ElMessage } from 'element-plus'
import dayjs from 'dayjs'
import { getMyWorkbench, type Workbench } from '@/api/workbench'

const router = useRouter()
const loading = ref(false)
const workbench = ref<Workbench | null>(null)

async function load(): Promise<void> {
  loading.value = true
  try {
    workbench.value = await getMyWorkbench()
  } catch (error) {
    ElMessage.error('加载岗位工作台失败')
    console.error(error)
  } finally {
    loading.value = false
  }
}

function go(route: string): void {
  void router.push(route)
}
function fmt(v: number | null | undefined, digits = 2): string {
  return v === null || v === undefined ? '—' : Number(v).toLocaleString('zh-CN', { minimumFractionDigits: digits, maximumFractionDigits: digits })
}
function formatTime(v: string | null | undefined): string {
  return v ? dayjs(v).format('YYYY-MM-DD HH:mm') : '—'
}
onMounted(load)
</script>

<style scoped lang="scss">
.workbench { padding: 16px; }
.head-actions { display: flex; gap: 8px; }
.identity-card { margin-bottom: 12px; }
.identity { display: flex; align-items: center; gap: 16px; }
.identity__avatar { background: #409eff; color: #fff; }
.identity__name { font-size: 18px; font-weight: 600; }
.identity__meta { font-size: 13px; color: #606266; margin-top: 4px; }
.identity__hint { margin-left: auto; font-size: 12px; color: #909399; }
.tip { margin-bottom: 12px; }
.stat-row { display: grid; grid-template-columns: repeat(6, 1fr); gap: 10px; margin-bottom: 12px; }
.stat-card { text-align: center; }
.stat-card__value { font-size: 22px; font-weight: 600; }
.stat-card__label { font-size: 12px; color: #909399; margin-top: 4px; }
.sy-card { margin-bottom: 12px; }
.card-header { display: flex; justify-content: space-between; align-items: center; }
.card-header__sub { font-size: 12px; color: #909399; font-weight: normal; }
.module-grid { display: grid; grid-template-columns: repeat(4, 1fr); gap: 12px; }
.module-card { cursor: pointer; transition: transform .15s; }
.module-card:hover { transform: translateY(-2px); }
.module-card__icon { color: #409eff; margin-bottom: 8px; }
.module-card__title { font-weight: 600; font-size: 14px; }
.module-card__desc { font-size: 12px; color: #909399; margin-top: 4px; line-height: 1.5; }
</style>
