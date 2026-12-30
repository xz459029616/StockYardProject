<!--
  作业进度看板（任务 S2.4 + CR-010）。
  计划侧：翻车机来料计划/汽车矿/挖机任务量/大机作业计划（work_plan，带来源与更新时间）；
  执行侧：work_order 真实指令。计划 vs 实际由服务端自动配对，每块标注数据来源与更新时间。
-->
<template>
  <div class="sy-page work-progress">
    <div class="sy-page__header">
      <div>
        <div class="sy-page__title">作业进度看板</div>
        <div class="sy-page__desc">S2.4 · 计划 vs 实际自动对比 · 四类任务同屏 · 近 7 日趋势（CR-010）</div>
      </div>
      <div class="head-actions">
        <el-date-picker v-model="statDate" type="date" placeholder="统计日期" value-format="YYYY-MM-DD" style="width: 150px" @change="load" />
        <el-button :loading="loading" @click="load">刷新</el-button>
        <el-button type="primary" @click="openPlanDialog">补录计划</el-button>
      </div>
    </div>

    <div class="stat-row">
      <el-card shadow="never" class="stat-card" v-for="c in cards" :key="c.label">
        <div class="stat-card__value" :style="{ color: c.color }">{{ c.value }}</div>
        <div class="stat-card__label">{{ c.label }}</div>
      </el-card>
    </div>

    <el-alert type="info" :closable="false" class="tip">
      <template #title>实际完成量取自作业指令台账（work_order），由服务端按设备自动配对；计划量来自 APS 或纸面台账补录，每块均标注来源与更新时间。人工补录项不可信度更高，请以"是否自动"标识为准。</template>
    </el-alert>

    <!-- 四类任务计划 vs 实际 -->
    <el-card shadow="never" class="sy-card">
      <template #header>
        <div class="card-header">
          <span>四类任务计划 vs 实际</span>
          <span class="card-header__sub">{{ dashboard?.statDate }} · 生成于 {{ formatTime(dashboard?.generatedAt) }}</span>
        </div>
      </template>
      <el-table :data="dashboard?.blocks ?? []" v-loading="loading" border stripe size="small">
        <el-table-column label="任务类别" min-width="130">
          <template #default="{ row }"><strong>{{ row.taskTypeName }}</strong></template>
        </el-table-column>
        <el-table-column label="计划/实际(t)" min-width="180" align="right">
          <template #default="{ row }">{{ fmt(row.planQty) }} / {{ fmt(row.actualQty) }}</template>
        </el-table-column>
        <el-table-column label="剩余(t)" width="100" align="right">
          <template #default="{ row }">{{ fmt(row.remainingQty) }}</template>
        </el-table-column>
        <el-table-column label="完成率" width="100" align="right">
          <template #default="{ row }">{{ fmt(row.completionRate, 1) }}%</template>
        </el-table-column>
        <el-table-column label="判定" width="100" align="center">
          <template #default="{ row }"><el-tag :type="stateType(row.state)" size="small">{{ row.stateLabel }}</el-tag></template>
        </el-table-column>
        <el-table-column label="执行中/完成" width="110" align="center">
          <template #default="{ row }">{{ row.runningOrderCount }} / {{ row.completedOrderCount }}</template>
        </el-table-column>
        <el-table-column label="数据来源（是否自动）" min-width="220">
          <template #default="{ row }">
            <div>{{ row.sourceLabel }}</div>
            <div class="cell-sub">更新：{{ formatTime(row.sourceUpdatedAt) }}</div>
          </template>
        </el-table-column>
      </el-table>
    </el-card>

    <!-- CR-010：近 7 日计划 vs 实际趋势 -->
    <el-card shadow="never" class="sy-card">
      <template #header>
        <div class="card-header">
          <span>近 7 日计划 vs 实际趋势</span>
          <span class="card-header__sub">CR-010 · 折线图</span>
        </div>
      </template>
      <div v-if="trendOption" class="chart-wrap">
        <v-chart :option="trendOption" autoresize style="height: 300px" />
      </div>
      <el-empty v-else description="暂无趋势数据" :image-size="60" />
    </el-card>

    <!-- 大机执行状态 -->
    <el-card shadow="never" class="sy-card">
      <template #header>
        <div class="card-header">
          <span>大机执行状态</span>
          <span class="card-header__sub">执行侧 · {{ dashboard?.runningMachineOrderCount ?? 0 }} 条进行中/待执行</span>
        </div>
      </template>
      <el-table :data="dashboard?.runningMachineOrders ?? []" v-loading="loading" border stripe size="small">
        <el-table-column prop="orderNo" label="指令号" min-width="170" />
        <el-table-column prop="machineNo" label="设备" width="100" />
        <el-table-column prop="pileNo" label="堆号" width="90" />
        <el-table-column prop="orderTypeName" label="类型" width="80" />
        <el-table-column label="计划/实际(t)" min-width="150" align="right">
          <template #default="{ row }">{{ fmt(row.planQty) }} / {{ fmt(row.actualQty) }}</template>
        </el-table-column>
        <el-table-column prop="statusLabel" label="状态" width="90" align="center" />
        <el-table-column label="下发时间" min-width="150">
          <template #default="{ row }">{{ formatTime(row.issuedAt) }}</template>
        </el-table-column>
        <el-table-column prop="issuedBy" label="下发人" width="100" />
      </el-table>
      <el-empty v-if="!dashboard?.runningMachineOrders?.length && !loading" description="当前无执行中指令" :image-size="50" />
    </el-card>

    <!-- 计划记录 -->
    <el-card shadow="never" class="sy-card">
      <template #header>
        <div class="card-header">
          <span>作业计划记录</span>
          <span class="card-header__sub">可追溯来源与录入人</span>
        </div>
      </template>
      <el-table :data="plans" v-loading="planLoading" border stripe size="small">
        <el-table-column label="计划日期" width="110"><template #default="{ row }">{{ row.planDate }}</template></el-table-column>
        <el-table-column label="类别" width="130"><template #default="{ row }">{{ planTypeName(row.taskType) }}</template></el-table-column>
        <el-table-column prop="pileNo" label="堆号" width="85" />
        <el-table-column prop="machineNo" label="设备" width="95" />
        <el-table-column label="计划量(t)" width="110" align="right"><template #default="{ row }">{{ fmt(row.planQty) }}</template></el-table-column>
        <el-table-column label="来源" min-width="150">
          <template #default="{ row }">
            {{ row.sourceName }}
            <el-tag :type="row.sourceKind === 1 ? 'warning' : 'success'" size="small" effect="plain">
              {{ row.sourceKind === 1 ? '人工补录' : '自动' }}
            </el-tag>
          </template>
        </el-table-column>
        <el-table-column label="来源更新" min-width="150"><template #default="{ row }">{{ formatTime(row.sourceUpdatedAt) }}</template></el-table-column>
        <el-table-column prop="enteredBy" label="录入人" width="95" />
      </el-table>
      <div class="pager">
        <el-pagination v-model:current-page="query.page" v-model:page-size="query.pageSize" :total="planTotal" layout="total, sizes, prev, pager, next" :page-sizes="[10, 20, 50]" @change="loadPlans" />
      </div>
    </el-card>

    <!-- 补录计划弹窗 -->
    <el-dialog v-model="planDialog" title="补录作业计划" width="520px" destroy-on-close>
      <el-alert type="warning" :closable="false" class="dialog-tip">
        <template #title>人工补录必须填写来源与录入人，系统会在看板标注"人工补录"，与 APS 自动数据明确区分。</template>
      </el-alert>
      <el-form :model="planForm" label-width="100px">
        <el-form-item label="计划日期" required><el-date-picker v-model="planForm.planDate" type="date" value-format="YYYY-MM-DD" style="width: 100%" /></el-form-item>
        <el-form-item label="任务类别" required>
          <el-select v-model="planForm.taskType" style="width: 100%">
            <el-option label="翻车机来料计划" :value="0" />
            <el-option label="汽车矿任务" :value="1" />
            <el-option label="挖机任务量" :value="2" />
            <el-option label="大机作业计划" :value="3" />
          </el-select>
        </el-form-item>
        <el-form-item label="计划量(t)" required><el-input-number v-model="planForm.planQty" :min="0.001" :precision="3" style="width: 100%" /></el-form-item>
        <el-form-item label="堆号"><el-input v-model="planForm.pileNo" placeholder="如 A-01" /></el-form-item>
        <el-form-item label="设备编号"><el-input v-model="planForm.machineNo" placeholder="如 EXC-01" /></el-form-item>
        <el-form-item label="来源" required><el-input v-model="planForm.sourceName" placeholder="如 作业区纸面台账" /></el-form-item>
        <el-form-item label="录入人" required><el-input v-model="planForm.enteredBy" placeholder="如 u1001" /></el-form-item>
        <el-form-item label="备注"><el-input v-model="planForm.remark" type="textarea" :rows="2" /></el-form-item>
      </el-form>
      <template #footer>
        <el-button @click="planDialog = false">取消</el-button>
        <el-button type="primary" :loading="saving" @click="submitPlan">保存</el-button>
      </template>
    </el-dialog>
  </div>
</template>

<script setup lang="ts">
import { computed, onMounted, reactive, ref } from 'vue'
import { ElMessage } from 'element-plus'
import VChart from 'vue-echarts'
import { use } from 'echarts/core'
import { LineChart } from 'echarts/charts'
import { GridComponent, TooltipComponent, LegendComponent, TitleComponent } from 'echarts/components'
import { CanvasRenderer } from 'echarts/renderers'
import dayjs from 'dayjs'
import {
  createWorkPlan, getWorkPlans, getWorkProgressDashboard,
  type WorkProgressDashboard, type WorkPlan, type WorkPlanCreate
} from '@/api/workProgress'

use([LineChart, GridComponent, TooltipComponent, LegendComponent, TitleComponent, CanvasRenderer])

const loading = ref(false)
const planLoading = ref(false)
const saving = ref(false)
const dashboard = ref<WorkProgressDashboard | null>(null)
const plans = ref<WorkPlan[]>([])
const planTotal = ref(0)
const statDate = ref(dayjs().format('YYYY-MM-DD'))
const planDialog = ref(false)
const query = reactive({ page: 1, pageSize: 20 })

const planForm = reactive<WorkPlanCreate>({
  planDate: dayjs().format('YYYY-MM-DD'),
  taskType: 0,
  planQty: 0,
  pileNo: '',
  machineNo: '',
  sourceKind: 1,
  sourceName: '',
  enteredBy: '',
  remark: ''
})

const cards = computed(() => {
  const d = dashboard.value
  const blocks = d?.blocks ?? []
  const totalPlan = blocks.reduce((s, b) => s + b.planQty, 0)
  const totalActual = blocks.reduce((s, b) => s + b.actualQty, 0)
  return [
    { label: '计划总量(t)', value: fmt(totalPlan), color: '#409eff' },
    { label: '实际完成(t)', value: fmt(totalActual), color: '#67c23a' },
    { label: '执行中指令', value: String(d?.runningMachineOrderCount ?? 0), color: '#e6a23c' },
    { label: '达量任务块', value: String(blocks.filter(b => b.state === 4).length), color: '#909399' }
  ]
})

const trendOption = computed(() => {
  const trend = dashboard.value?.trend ?? []
  if (!trend.length) return null
  return {
    tooltip: { trigger: 'axis' },
    legend: { data: ['计划量', '实际完成量'], bottom: 0 },
    grid: { left: 60, right: 30, top: 30, bottom: 50 },
    xAxis: { type: 'category', data: trend.map(t => dayjs(t.statDate).format('MM-DD')) },
    yAxis: { type: 'value', name: 't' },
    series: [
      { name: '计划量', type: 'line', smooth: true, data: trend.map(t => t.planQty), itemStyle: { color: '#409eff' } },
      { name: '实际完成量', type: 'line', smooth: true, data: trend.map(t => t.actualQty), itemStyle: { color: '#67c23a' } }
    ]
  }
})

async function load(): Promise<void> {
  loading.value = true
  try {
    dashboard.value = await getWorkProgressDashboard(statDate.value || undefined)
  } catch (error) {
    ElMessage.error('加载作业进度看板失败')
    console.error(error)
  } finally {
    loading.value = false
  }
}

async function loadPlans(): Promise<void> {
  planLoading.value = true
  try {
    const res = await getWorkPlans({ page: query.page, pageSize: query.pageSize })
    plans.value = res.items
    planTotal.value = res.total
  } catch (error) {
    ElMessage.error('加载作业计划失败')
    console.error(error)
  } finally {
    planLoading.value = false
  }
}

function openPlanDialog(): void {
  planForm.planDate = statDate.value || dayjs().format('YYYY-MM-DD')
  planDialog.value = true
}

async function submitPlan(): Promise<void> {
  if (!planForm.planDate || !planForm.sourceName || !planForm.enteredBy || planForm.planQty <= 0) {
    ElMessage.warning('请填写计划日期、来源、录入人与计划量')
    return
  }
  saving.value = true
  try {
    await createWorkPlan({ ...planForm })
    ElMessage.success('计划已补录')
    planDialog.value = false
    await Promise.all([load(), loadPlans()])
  } catch (error) {
    ElMessage.error('补录失败')
    console.error(error)
  } finally {
    saving.value = false
  }
}

function fmt(value: number | null | undefined, digits = 2): string {
  return value === null || value === undefined ? '—' : Number(value).toLocaleString('zh-CN', { minimumFractionDigits: digits, maximumFractionDigits: digits })
}

function formatTime(value: string | null | undefined): string {
  return value ? dayjs(value).format('YYYY-MM-DD HH:mm') : '—'
}

function stateType(state: number): 'success' | 'danger' | 'warning' | 'info' {
  return state === 4 ? 'success' : state === 3 ? 'danger' : state === 2 ? 'warning' : 'info'
}

function planTypeName(type: number): string {
  return ['翻车机来料计划', '汽车矿任务', '挖机任务量', '大机作业计划'][type] ?? '未知'
}

onMounted(() => { load(); loadPlans() })
</script>

<style scoped lang="scss">
.work-progress { padding: 16px; }
.head-actions { display: flex; gap: 8px; align-items: center; }
.stat-row { display: grid; grid-template-columns: repeat(4, 1fr); gap: 12px; margin-bottom: 12px; }
.stat-card { text-align: center; }
.stat-card__value { font-size: 24px; font-weight: 600; }
.stat-card__label { font-size: 12px; color: #909399; margin-top: 4px; }
.tip { margin-bottom: 12px; }
.sy-card { margin-bottom: 12px; }
.card-header { display: flex; justify-content: space-between; align-items: center; }
.card-header__sub { font-size: 12px; color: #909399; font-weight: normal; }
.cell-sub { font-size: 12px; color: #909399; margin-top: 2px; }
.chart-wrap { width: 100%; }
.pager { display: flex; justify-content: flex-end; margin-top: 12px; }
.dialog-tip { margin-bottom: 12px; }
</style>
