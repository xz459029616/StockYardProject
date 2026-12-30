<template>
  <div class="sy-page">
    <div class="sy-page__header">
      <div>
        <div class="sy-page__title">扩堆减堆协同</div>
        <div class="sy-page__desc">S2.7 · 按预警阈值生成建议，仅建议不下发，人工确认后统计采纳率</div>
      </div>
      <div class="head-actions">
        <el-button :loading="loading" @click="loadAll">刷新</el-button>
        <el-button type="primary" :loading="generating" @click="generate">生成建议</el-button>
      </div>
    </div>

    <div class="stat-row">
      <el-card shadow="never" class="stat-card" v-for="c in cards" :key="c.label">
        <div class="stat-card__value" :style="{ color: c.color }">{{ c.value }}</div>
        <div class="stat-card__label">{{ c.label }}</div>
      </el-card>
    </div>

    <el-alert type="info" :closable="false" class="rule-tip">
      <template #title>采纳率 = 已采纳 ÷（已采纳 + 已忽略），S2.7 验收目标 &gt; 70%。待确认不计入分母；生成建议不会自动下发作业指令。</template>
    </el-alert>

    <el-card shadow="never" class="sy-card">
      <el-form :inline="true" class="filter">
        <el-form-item label="堆号"><el-input v-model="query.pileNo" placeholder="堆号" clearable style="width: 130px" @keyup.enter="load" /></el-form-item>
        <el-form-item label="状态">
          <el-select v-model="query.status" clearable placeholder="全部" style="width: 120px" @change="load">
            <el-option label="待确认" :value="0" /><el-option label="已采纳" :value="1" /><el-option label="已忽略" :value="2" />
          </el-select>
        </el-form-item>
        <el-form-item><el-button type="primary" @click="load">查询</el-button></el-form-item>
      </el-form>

      <el-table :data="rows" v-loading="loading" border stripe size="small">
        <el-table-column prop="pileNo" label="堆号" width="90" />
        <el-table-column label="建议" width="90" align="center">
          <template #default="{ row }"><el-tag :type="row.adviceType === 0 ? 'success' : 'warning'" size="small">{{ row.adviceType === 0 ? '扩堆' : '减堆' }}</el-tag></template>
        </el-table-column>
        <el-table-column label="当前库存(t)" width="120" align="right">
          <template #default="{ row }">{{ fmt(row.currentTonnage) }}</template>
        </el-table-column>
        <el-table-column label="建议量(t)" width="110" align="right">
          <template #default="{ row }">{{ fmt(row.suggestedQty) }}</template>
        </el-table-column>
        <el-table-column label="可支撑天数" width="110" align="right">
          <template #default="{ row }">{{ row.availableDays === null ? '-' : row.availableDays.toFixed(1) }}</template>
        </el-table-column>
        <el-table-column label="依据" min-width="260" show-overflow-tooltip prop="reason" />
        <el-table-column label="状态" width="90" align="center">
          <template #default="{ row }"><el-tag :type="statusType(row.status)" size="small">{{ statusLabel(row.status) }}</el-tag></template>
        </el-table-column>
        <el-table-column label="决策人" prop="decidedBy" width="90"><template #default="{ row }">{{ row.decidedBy || '-' }}</template></el-table-column>
        <el-table-column label="生成时间" width="140">
          <template #default="{ row }">{{ formatDateTime(row.createdAt, 'MM-DD HH:mm') }}</template>
        </el-table-column>
        <el-table-column label="操作" width="140" align="center" fixed="right">
          <template #default="{ row }">
            <template v-if="row.status === 0">
              <el-button link type="success" size="small" @click="decide(row as PileAdvice, true)">采纳</el-button>
              <el-button link type="info" size="small" @click="decide(row as PileAdvice, false)">忽略</el-button>
            </template>
            <span v-else class="sy-text-muted">已确认</span>
          </template>
        </el-table-column>
      </el-table>
      <el-pagination v-if="total > 0" class="pager" layout="total, prev, pager, next"
        :total="total" :page-size="query.pageSize" :current-page="query.page" @current-change="onPage" />
    </el-card>

    <el-dialog v-model="generateVisible" title="生成扩堆减堆建议" width="560px" destroy-on-close>
      <el-alert type="warning" :closable="false" class="gen-tip">
        <template #title>前期可手工填写各堆日均消耗量模拟；现场接通排程数据后由接口自动提供。</template>
      </el-alert>
      <el-form :model="genForm" label-width="110px">
        <el-form-item label="生成人"><el-input v-model="genForm.decidedBy" placeholder="工号或姓名" /></el-form-item>
        <el-form-item label="指定堆号"><el-input v-model="genForm.pileNo" placeholder="留空则生成全部料堆" /></el-form-item>
        <el-form-item label="日均消耗(t/天)">
          <div v-for="p in piles" :key="p.pileNo" class="use-row">
            <span class="use-row__name">{{ p.pileNo }} · {{ p.pileType }}</span>
            <el-input-number v-model="genForm.dailyUse[p.pileNo]" :min="0" :precision="1" size="small" style="width: 150px" />
          </div>
        </el-form-item>
      </el-form>
      <template #footer>
        <el-button @click="generateVisible = false">取消</el-button>
        <el-button type="primary" :loading="generating" @click="submitGenerate">生成</el-button>
      </template>
    </el-dialog>
  </div>
</template>

<script setup lang="ts">
import { computed, onMounted, reactive, ref } from 'vue'
import { ElMessage } from 'element-plus/es/components/message/index'
import { fetchAdvice, fetchAdviceStats, generateAdvice, decideAdvice } from '@/api/features'
import type { PileAdvice, AdviceStats } from '@/api/features'
import { listStockpile } from '@/api/pile'
import type { PileDto } from '@/types/business'
import { formatDateTime } from '@/utils/format'

const loading = ref(false)
const generating = ref(false)
const rows = ref<PileAdvice[]>([])
const total = ref(0)
const stats = ref<AdviceStats | null>(null)
const piles = ref<PileDto[]>([])
const generateVisible = ref(false)
const query = reactive({ pileNo: '', status: undefined as number | undefined, page: 1, pageSize: 20 })
const genForm = reactive({ decidedBy: '', pileNo: '', dailyUse: {} as Record<string, number> })

const cards = computed(() => [
  { label: '建议总数', value: stats.value?.total ?? 0, color: '#1f2329' },
  { label: '待确认', value: stats.value?.pending ?? 0, color: '#d29922' },
  { label: '已采纳', value: stats.value?.accepted ?? 0, color: '#2ea043' },
  { label: '采纳率', value: `${(stats.value?.adoptionRate ?? 0).toFixed(1)}%`, color: '#1f6feb' }
])

const fmt = (v: number) => Number(v).toFixed(1)
const statusType = (s: number) => s === 0 ? 'warning' : s === 1 ? 'success' : 'info'
const statusLabel = (s: number) => s === 0 ? '待确认' : s === 1 ? '已采纳' : '已忽略'

async function load(): Promise<void> {
  loading.value = true
  try {
    const page = await fetchAdvice({ pileNo: query.pileNo || undefined, status: query.status, page: query.page, pageSize: query.pageSize })
    rows.value = page.items ?? []
    total.value = page.total ?? 0
  } finally { loading.value = false }
}

async function loadStats(): Promise<void> {
  try { stats.value = await fetchAdviceStats() } catch { stats.value = null }
}

function loadAll(): void { void load(); void loadStats() }
function onPage(p: number): void { query.page = p; void load() }

async function generate(): Promise<void> {
  try { piles.value = await listStockpile() } catch { piles.value = [] }
  genForm.dailyUse = {}
  piles.value.forEach(p => { genForm.dailyUse[p.pileNo] = 0 })
  generateVisible.value = true
}

async function submitGenerate(): Promise<void> {
  generating.value = true
  try {
    const result = await generateAdvice({
      dailyUseTons: genForm.dailyUse,
      pileNo: genForm.pileNo || undefined,
      decidedBy: genForm.decidedBy || undefined
    })
    ElMessage.success(`已生成 ${result.length} 条建议`)
    generateVisible.value = false
    loadAll()
  } finally { generating.value = false }
}

async function decide(row: PileAdvice, accepted: boolean): Promise<void> {
  const decidedBy = window.prompt('请输入决策人工号：', '')
  if (!decidedBy) return
  try {
    await decideAdvice({ id: row.id, decidedBy, accepted })
    ElMessage.success(accepted ? '已采纳，请人工下发作业指令' : '已忽略')
    loadAll()
  } catch { ElMessage.error('决策失败') }
}

onMounted(loadAll)
</script>

<style scoped lang="scss">
.head-actions { display: flex; gap: 8px; }
.stat-row { display: grid; grid-template-columns: repeat(4, 1fr); gap: 12px; margin-bottom: 12px; }
.stat-card { padding: 4px 10px; &__value { font-size: 22px; font-weight: 500; } &__label { font-size: 12px; color: #909399; } }
.rule-tip { margin-bottom: 12px; }
.gen-tip { margin-bottom: 12px; }
.filter { margin-bottom: 4px; }
.pager { margin-top: 14px; justify-content: flex-end; }
.use-row { display: flex; align-items: center; justify-content: space-between; width: 100%; padding: 3px 0; &__name { font-size: 13px; } }
</style>
