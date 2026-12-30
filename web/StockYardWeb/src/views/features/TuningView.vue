<template>
  <div class="sy-page">
    <div class="sy-page__header">
      <div>
        <div class="sy-page__title">参数调优台账</div>
        <div class="sy-page__desc">S3.3 · 调参记录完整可查、同类场景可检索复用、效果统计支撑工艺模型优化</div>
      </div>
      <div class="head-actions">
        <el-button :loading="loading" @click="loadAll">刷新</el-button>
        <el-button type="primary" @click="openCreate">新增调参</el-button>
      </div>
    </div>

    <div class="stat-row">
      <el-card shadow="never" class="stat-card" v-for="c in cards" :key="c.label">
        <div class="stat-card__value">{{ c.value }}</div>
        <div class="stat-card__label">{{ c.label }}</div>
      </el-card>
    </div>

    <el-card shadow="never" class="sy-card">
      <div class="block-title">按场景效果统计</div>
      <el-table :data="stats?.scenes ?? []" border size="small">
        <el-table-column prop="scene" label="场景" min-width="120" />
        <el-table-column prop="total" label="调参次数" width="100" align="right" />
        <el-table-column prop="effective" label="有效" width="80" align="right" />
        <el-table-column prop="ineffective" label="无效" width="80" align="right" />
        <el-table-column prop="pending" label="待观察" width="90" align="right" />
        <el-table-column label="有效率" width="100" align="right">
          <template #default="{ row }">{{ row.effectiveRate.toFixed(1) }}%</template>
        </el-table-column>
      </el-table>
      <div v-if="!stats || stats.scenes.length === 0" class="sy-empty">暂无统计数据</div>
    </el-card>

    <el-card shadow="never" class="sy-card">
      <el-form :inline="true" class="filter">
        <el-form-item label="场景"><el-input v-model="query.scene" placeholder="如：切入/取放料" clearable style="width: 150px" @keyup.enter="load" /></el-form-item>
        <el-form-item label="堆号"><el-input v-model="query.pileNo" placeholder="堆号" clearable style="width: 120px" @keyup.enter="load" /></el-form-item>
        <el-form-item><el-button type="primary" @click="load">查询</el-button></el-form-item>
      </el-form>

      <el-table :data="rows" v-loading="loading" border stripe size="small">
        <el-table-column label="场景" prop="scene" width="110" />
        <el-table-column label="堆号" prop="pileNo" width="90"><template #default="{ row }">{{ row.pileNo || '-' }}</template></el-table-column>
        <el-table-column label="调整前参数" min-width="200" show-overflow-tooltip>
          <template #default="{ row }"><code>{{ compact(row.oldParamsJson) }}</code></template>
        </el-table-column>
        <el-table-column label="调整后参数" min-width="200" show-overflow-tooltip>
          <template #default="{ row }"><code>{{ compact(row.newParamsJson) }}</code></template>
        </el-table-column>
        <el-table-column label="调整依据" min-width="200" show-overflow-tooltip prop="reason" />
        <el-table-column label="调整人" prop="adjustedBy" width="90" />
        <el-table-column label="结论" width="90" align="center">
          <template #default="{ row }"><el-tag :type="conclusionType(row.conclusion)" size="small">{{ row.conclusion || '待观察' }}</el-tag></template>
        </el-table-column>
        <el-table-column label="关联指令" prop="relatedOrderNo" width="130">
          <template #default="{ row }">{{ row.relatedOrderNo || '-' }}</template>
        </el-table-column>
        <el-table-column label="时间" width="140">
          <template #default="{ row }">{{ formatDateTime(row.createdAt, 'MM-DD HH:mm') }}</template>
        </el-table-column>
        <el-table-column label="操作" width="90" align="center" fixed="right">
          <template #default="{ row }"><el-button link type="primary" size="small" @click="openEffect(row as TuningRecord)">复盘</el-button></template>
        </el-table-column>
      </el-table>
      <el-pagination v-if="total > 0" class="pager" layout="total, prev, pager, next"
        :total="total" :page-size="query.pageSize" :current-page="query.page" @current-change="onPage" />
    </el-card>

    <el-dialog v-model="createVisible" title="新增调参记录" width="560px" destroy-on-close>
      <el-form :model="createForm" label-width="95px">
        <el-form-item label="工艺场景"><el-input v-model="createForm.scene" placeholder="切入 / 取放料 / 堆料" /></el-form-item>
        <el-form-item label="堆号"><el-input v-model="createForm.pileNo" placeholder="可为空" /></el-form-item>
        <el-form-item label="原参数 JSON"><el-input v-model="createForm.oldParamsJson" type="textarea" :rows="2" placeholder='{"speed":1.0}' /></el-form-item>
        <el-form-item label="新参数 JSON"><el-input v-model="createForm.newParamsJson" type="textarea" :rows="2" placeholder='{"speed":1.2}' /></el-form-item>
        <el-form-item label="调整依据"><el-input v-model="createForm.reason" type="textarea" :rows="2" /></el-form-item>
        <el-form-item label="调整人"><el-input v-model="createForm.adjustedBy" /></el-form-item>
        <el-form-item label="关联指令"><el-input v-model="createForm.relatedOrderNo" placeholder="可为空" /></el-form-item>
      </el-form>
      <template #footer>
        <el-button @click="createVisible = false">取消</el-button>
        <el-button type="primary" :loading="submitting" @click="submitCreate">保存</el-button>
      </template>
    </el-dialog>

    <el-dialog v-model="effectVisible" title="调参效果复盘" width="520px" destroy-on-close>
      <el-form :model="effectForm" label-width="95px">
        <el-form-item label="实际效果 JSON"><el-input v-model="effectForm.effectJson" type="textarea" :rows="3" placeholder='{"beforeRate":4.1,"afterRate":1.6}' /></el-form-item>
        <el-form-item label="结论">
          <el-radio-group v-model="effectForm.conclusion">
            <el-radio value="有效">有效</el-radio><el-radio value="无效">无效</el-radio><el-radio value="待观察">待观察</el-radio>
          </el-radio-group>
        </el-form-item>
      </el-form>
      <template #footer>
        <el-button @click="effectVisible = false">取消</el-button>
        <el-button type="primary" :loading="submitting" @click="submitEffect">保存复盘</el-button>
      </template>
    </el-dialog>
  </div>
</template>

<script setup lang="ts">
import { computed, onMounted, reactive, ref } from 'vue'
import { ElMessage } from 'element-plus/es/components/message/index'
import { fetchTunings, fetchTuningStats, createTuning, applyTuningEffect } from '@/api/features'
import type { TuningRecord, TuningStats } from '@/api/features'
import { formatDateTime } from '@/utils/format'

const loading = ref(false)
const rows = ref<TuningRecord[]>([])
const total = ref(0)
const stats = ref<TuningStats | null>(null)
const query = reactive({ scene: '', pileNo: '', page: 1, pageSize: 20 })
const createVisible = ref(false)
const effectVisible = ref(false)
const submitting = ref(false)
const current = ref<TuningRecord | null>(null)

const createForm = reactive({ scene: '', pileNo: '', oldParamsJson: '', newParamsJson: '', reason: '', adjustedBy: '', relatedOrderNo: '' })
const effectForm = reactive({ effectJson: '', conclusion: '待观察' })

const cards = computed(() => [
  { label: '调参记录', value: stats.value?.total ?? 0 },
  { label: '场景数', value: stats.value?.scenes.length ?? 0 },
  { label: '有效条目', value: stats.value?.scenes.reduce((s, x) => s + x.effective, 0) ?? 0 },
  { label: '待观察', value: stats.value?.scenes.reduce((s, x) => s + x.pending, 0) ?? 0 }
])

const compact = (json: string) => { try { return JSON.stringify(JSON.parse(json)) } catch { return json } }
const conclusionType = (c: string | null) => c === '有效' ? 'success' : c === '无效' ? 'danger' : 'info'

async function load(): Promise<void> {
  loading.value = true
  try {
    const page = await fetchTunings({ scene: query.scene || undefined, pileNo: query.pileNo || undefined, page: query.page, pageSize: query.pageSize })
    rows.value = page.items ?? []
    total.value = page.total ?? 0
  } finally { loading.value = false }
}

async function loadStats(): Promise<void> {
  try { stats.value = await fetchTuningStats() } catch { stats.value = null }
}

function loadAll(): void { void load(); void loadStats() }
function onPage(p: number): void { query.page = p; void load() }

function openCreate(): void {
  Object.assign(createForm, { scene: '', pileNo: '', oldParamsJson: '', newParamsJson: '', reason: '', adjustedBy: '', relatedOrderNo: '' })
  createVisible.value = true
}

async function submitCreate(): Promise<void> {
  if (!createForm.scene || !createForm.oldParamsJson || !createForm.newParamsJson || !createForm.reason || !createForm.adjustedBy) {
    ElMessage.warning('场景、前后参数、依据、调整人必填'); return
  }
  try { JSON.parse(createForm.oldParamsJson); JSON.parse(createForm.newParamsJson) } catch {
    ElMessage.warning('参数必须是合法 JSON'); return
  }
  submitting.value = true
  try {
    await createTuning({ ...createForm })
    ElMessage.success('调参记录已保存')
    createVisible.value = false
    loadAll()
  } finally { submitting.value = false }
}

function openEffect(row: TuningRecord): void {
  current.value = row
  effectForm.effectJson = row.actualEffectJson ?? ''
  effectForm.conclusion = row.conclusion ?? '待观察'
  effectVisible.value = true
}

async function submitEffect(): Promise<void> {
  if (!current.value) return
  try { JSON.parse(effectForm.effectJson) } catch { ElMessage.warning('实际效果必须是合法 JSON'); return }
  submitting.value = true
  try {
    await applyTuningEffect({ id: current.value.id, effectJson: effectForm.effectJson, conclusion: effectForm.conclusion })
    ElMessage.success('复盘已保存')
    effectVisible.value = false
    loadAll()
  } finally { submitting.value = false }
}

onMounted(loadAll)
</script>

<style scoped lang="scss">
.head-actions { display: flex; gap: 8px; }
.stat-row { display: grid; grid-template-columns: repeat(4, 1fr); gap: 12px; margin-bottom: 12px; }
.stat-card { padding: 4px 10px; &__value { font-size: 22px; font-weight: 500; } &__label { font-size: 12px; color: #909399; } }
.block-title { font-size: 13px; font-weight: 500; margin-bottom: 8px; }
.filter { margin-bottom: 4px; }
.pager { margin-top: 14px; justify-content: flex-end; }
code { font-family: var(--font-mono); font-size: 12px; }
</style>
