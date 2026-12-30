<template>
  <div class="sy-page">
    <div class="sy-page__header">
      <div>
        <div class="sy-page__title">异常波动拦截</div>
        <div class="sy-page__desc">S1.4 · 标定体积变化阈值判定、趋势检测与复核留痕</div>
      </div>
      <el-button :loading="loading" @click="loadAll">刷新</el-button>
    </div>

    <div class="stat-row">
      <el-card shadow="never" v-for="c in cards" :key="c.label" class="stat-card">
        <div class="stat-card__value" :style="{ color: c.color }">{{ c.value }}</div>
        <div class="stat-card__label">{{ c.label }}</div>
      </el-card>
    </div>

    <el-alert type="info" :closable="false" class="rule-tip" v-if="summary">
      <template #title>
        判定阈值：单次变化 &gt; ±{{ summary.warningPercent }}% 提示，&gt; ±{{ summary.blockPercent }}% 拦截；
        连续 {{ summary.trendWindow }} 次同向累计 &gt; {{ summary.trendCumulativePercent }}% 标记趋势。
        复核记录只写检测表，不修改标定流水。
      </template>
    </el-alert>

    <el-card shadow="never" class="sy-card">
      <el-form :inline="true" class="filter">
        <el-form-item label="堆号"><el-input v-model="query.pileNo" placeholder="堆号" clearable style="width: 140px" @keyup.enter="load" /></el-form-item>
        <el-form-item label="等级">
          <el-select v-model="query.level" clearable placeholder="全部" style="width: 120px" @change="load">
            <el-option label="正常" :value="0" /><el-option label="提示" :value="1" /><el-option label="拦截" :value="2" />
          </el-select>
        </el-form-item>
        <el-form-item label="状态">
          <el-select v-model="query.status" clearable placeholder="全部" style="width: 120px" @change="load">
            <el-option label="待复核" :value="0" /><el-option label="已复核" :value="1" /><el-option label="已豁免" :value="2" />
          </el-select>
        </el-form-item>
        <el-form-item><el-button type="primary" @click="load">查询</el-button></el-form-item>
      </el-form>

      <el-table :data="rows" v-loading="loading" border stripe size="small">
        <el-table-column prop="pileNo" label="堆号" width="90" />
        <el-table-column prop="versionNo" label="标定版本" width="130" />
        <el-table-column label="体积变化" min-width="200">
          <template #default="{ row }">
            {{ fmt(row.prevVolume) }} → {{ fmt(row.currentVolume) }} m³
            <span :class="rateClass(row.changeRate)">{{ rate(row.changeRate) }}</span>
          </template>
        </el-table-column>
        <el-table-column label="等级" width="90" align="center">
          <template #default="{ row }">
            <el-tag :type="levelType(row.level)" size="small" effect="dark">{{ levelLabel(row.level) }}</el-tag>
          </template>
        </el-table-column>
        <el-table-column label="趋势" width="70" align="center">
          <template #default="{ row }"><el-tag v-if="row.trendFlag" type="warning" size="small">同向</el-tag><span v-else>-</span></template>
        </el-table-column>
        <el-table-column label="依据" min-width="240" show-overflow-tooltip prop="reason" />
        <el-table-column label="状态" width="90" align="center">
          <template #default="{ row }"><el-tag :type="statusType(row.recheckStatus)" size="small">{{ statusLabel(row.recheckStatus) }}</el-tag></template>
        </el-table-column>
        <el-table-column label="复核人/时间" min-width="150">
          <template #default="{ row }">{{ row.recheckBy || '-' }} {{ row.recheckAt ? formatDateTime(row.recheckAt, 'MM-DD HH:mm') : '' }}</template>
        </el-table-column>
        <el-table-column label="操作" width="100" align="center" fixed="right">
          <template #default="{ row }">
            <el-button link type="primary" size="small" :disabled="row.recheckStatus !== 0" @click="openDialog(row as CalibrationAnomaly)">复核</el-button>
          </template>
        </el-table-column>
      </el-table>
      <el-pagination v-if="total > 0" class="pager" layout="total, prev, pager, next"
        :total="total" :page-size="query.pageSize" :current-page="query.page" @current-change="onPage" />
    </el-card>

    <el-dialog v-model="dialogVisible" title="异常波动复核" width="480px" destroy-on-close>
      <el-form :model="form" label-width="90px">
        <el-form-item label="复核人"><el-input v-model="form.reviewer" placeholder="工号或姓名" /></el-form-item>
        <el-form-item label="处理">
          <el-radio-group v-model="form.waive">
            <el-radio :value="false">复核确认</el-radio>
            <el-radio :value="true">豁免放行（须上级确认）</el-radio>
          </el-radio-group>
        </el-form-item>
        <el-form-item label="说明"><el-input v-model="form.note" type="textarea" :rows="3" placeholder="复核依据或豁免原因，必填" /></el-form-item>
      </el-form>
      <template #footer>
        <el-button @click="dialogVisible = false">取消</el-button>
        <el-button type="primary" :loading="submitting" @click="submit">提交</el-button>
      </template>
    </el-dialog>
  </div>
</template>

<script setup lang="ts">
import { computed, onMounted, reactive, ref } from 'vue'
import { ElMessage } from 'element-plus/es/components/message/index'
import { fetchAnomalies, fetchAnomalySummary, recheckAnomaly } from '@/api/features'
import type { CalibrationAnomaly, AnomalySummary } from '@/api/features'
import { formatDateTime, formatPercent } from '@/utils/format'

const loading = ref(false)
const rows = ref<CalibrationAnomaly[]>([])
const total = ref(0)
const summary = ref<AnomalySummary | null>(null)
const query = reactive({ pileNo: '', level: undefined as number | undefined, status: undefined as number | undefined, page: 1, pageSize: 20 })
const dialogVisible = ref(false)
const submitting = ref(false)
const current = ref<CalibrationAnomaly | null>(null)
const form = reactive({ reviewer: '', waive: false, note: '' })

const cards = computed(() => [
  { label: '检测总数', value: summary.value?.total ?? 0, color: '#1f2329' },
  { label: '提示', value: summary.value?.warningCount ?? 0, color: '#d29922' },
  { label: '拦截', value: summary.value?.blockCount ?? 0, color: '#d1242f' },
  { label: '待复核', value: summary.value?.pendingRecheckCount ?? 0, color: '#1f6feb' },
  { label: '趋势标记', value: summary.value?.trendCount ?? 0, color: '#7f77dd' }
])

const fmt = (v: number | null) => v === null ? '-' : Number(v).toFixed(1)
const rate = (v: number | null) => v === null ? '-' : formatPercent(v, 2)
const rateClass = (v: number | null) => v === null ? 'sy-text-muted' : Math.abs(v) > 15 ? 'sy-text-danger' : 'sy-text-warning'
const levelType = (l: number) => l === 2 ? 'danger' : l === 1 ? 'warning' : 'success'
const levelLabel = (l: number) => l === 2 ? '拦截' : l === 1 ? '提示' : '正常'
const statusType = (s: number) => s === 0 ? 'warning' : s === 1 ? 'success' : 'info'
const statusLabel = (s: number) => s === 0 ? '待复核' : s === 1 ? '已复核' : '已豁免'

async function load(): Promise<void> {
  loading.value = true
  try {
    const page = await fetchAnomalies({
      pileNo: query.pileNo || undefined, level: query.level, status: query.status,
      page: query.page, pageSize: query.pageSize
    })
    rows.value = page.items ?? []
    total.value = page.total ?? 0
  } finally {
    loading.value = false
  }
}

async function loadSummary(): Promise<void> {
  try { summary.value = await fetchAnomalySummary() } catch { summary.value = null }
}

function loadAll(): void { void load(); void loadSummary() }

function onPage(p: number): void { query.page = p; void load() }

function openDialog(row: CalibrationAnomaly): void {
  current.value = row
  form.reviewer = ''
  form.waive = false
  form.note = ''
  dialogVisible.value = true
}

async function submit(): Promise<void> {
  if (!current.value) return
  if (!form.reviewer || !form.note) {
    ElMessage.warning('复核人和说明必须填写')
    return
  }
  submitting.value = true
  try {
    await recheckAnomaly({ id: current.value.id, reviewer: form.reviewer, note: form.note, waive: form.waive })
    ElMessage.success('复核已提交')
    dialogVisible.value = false
    loadAll()
  } finally {
    submitting.value = false
  }
}

onMounted(loadAll)
</script>

<style scoped lang="scss">
.stat-row { display: grid; grid-template-columns: repeat(5, 1fr); gap: 12px; margin-bottom: 12px; }
.stat-card { padding: 4px 8px; &__value { font-size: 22px; font-weight: 500; } &__label { font-size: 12px; color: #909399; margin-top: 4px; } }
.rule-tip { margin-bottom: 12px; }
.filter { margin-bottom: 4px; }
.pager { margin-top: 14px; justify-content: flex-end; }
</style>
