<!--
  余料分布与阈值校准（S2.1 验收标准② / S2.2 工作内容⑤ / REQ-013）。
  先用两周真实余料样本统计 P50/P90/最大值/出现频次/传感器波动幅度，
  再给出强制拦截阈值建议；只做统计与建议，不改配置、不放行切换。
-->
<template>
  <div class="sy-page residue-report">
    <div class="sy-page__header">
      <div>
        <div class="sy-page__title">余料分布与阈值校准</div>
        <div class="sy-page__desc">S2.1 / S2.2 · 用两周真实余料分布校准强制拦截阈值，并统计豁免次数</div>
      </div>
      <div class="head-actions">
        <el-select v-model="days" style="width: 130px" @change="load">
          <el-option label="近 7 天" :value="7" />
          <el-option label="近 14 天" :value="14" />
          <el-option label="近 30 天" :value="30" />
        </el-select>
        <el-button :loading="loading" @click="load">刷新</el-button>
      </div>
    </div>

    <el-alert type="warning" :closable="false" class="tip">
      <template #title>REQ-013：强制拦截阈值必须来自真实余料分布，先只提示两周收集样本。本报告只给建议，不自动修改 MixCheck 阈值、不放行任何切换。</template>
    </el-alert>

    <div class="stat-row">
      <el-card shadow="never" class="stat-card"><div class="stat-card__value">{{ dist?.sampleCount ?? 0 }}</div><div class="stat-card__label">余料样本数</div></el-card>
      <el-card shadow="never" class="stat-card"><div class="stat-card__value" style="color:#409eff">{{ fmt(dist?.p50) }}</div><div class="stat-card__label">P50 (kg)</div></el-card>
      <el-card shadow="never" class="stat-card"><div class="stat-card__value" style="color:#e6a23c">{{ fmt(dist?.p90) }}</div><div class="stat-card__label">P90 (kg)</div></el-card>
      <el-card shadow="never" class="stat-card"><div class="stat-card__value" style="color:#f56c6c">{{ fmt(dist?.max) }}</div><div class="stat-card__label">最大值 (kg)</div></el-card>
      <el-card shadow="never" class="stat-card"><div class="stat-card__value" style="color:#909399">{{ fmt(dist?.volatility) }}</div><div class="stat-card__label">传感器波动幅度 (kg)</div></el-card>
      <el-card shadow="never" class="stat-card"><div class="stat-card__value" style="color:#67c23a">{{ waives?.totalWaives ?? 0 }}</div><div class="stat-card__label">豁免次数</div></el-card>
    </div>

    <el-card shadow="never" class="sy-card">
      <template #header>阈值校准建议</template>
      <el-descriptions :column="2" border size="small">
        <el-descriptions-item label="当前强制拦截阈值">{{ fmt(dist?.currentThresholdKg) }} kg</el-descriptions-item>
        <el-descriptions-item label="建议阈值">{{ fmt(dist?.suggestedThresholdKg) }} kg</el-descriptions-item>
        <el-descriptions-item label="超阈样本">{{ dist?.overThresholdCount ?? 0 }} / {{ dist?.sampleCount ?? 0 }}</el-descriptions-item>
        <el-descriptions-item label="超阈占比">{{ fmt(dist?.overThresholdRate, 1) }}%</el-descriptions-item>
        <el-descriptions-item label="平均值 / 最小值">{{ fmt(dist?.average) }} / {{ fmt(dist?.min) }} kg</el-descriptions-item>
        <el-descriptions-item label="统计窗口">{{ formatTime(dist?.from) }} ~ {{ formatTime(dist?.to) }}</el-descriptions-item>
      </el-descriptions>
      <el-alert type="info" :closable="false" class="suggestion">
        <template #title>{{ dist?.suggestion || '加载中…' }}</template>
      </el-alert>
    </el-card>

    <el-card shadow="never" class="sy-card">
      <template #header>
        <div class="card-header">
          <span>豁免次数统计（S2.2）</span>
          <span class="card-header__sub">{{ waives?.distinctBatches ?? 0 }} 个批次 · {{ waives?.distinctOperators ?? 0 }} 名批准人</span>
        </div>
      </template>
      <el-table :data="waives?.byOperator ?? []" v-loading="loading" border stripe size="small">
        <el-table-column prop="operator" label="批准人" min-width="150" />
        <el-table-column prop="count" label="豁免次数" width="120" align="right" />
      </el-table>
      <el-empty v-if="!waives?.byOperator?.length && !loading" description="窗口内无豁免记录" :image-size="50" />
    </el-card>

    <el-card shadow="never" class="sy-card">
      <template #header>最近豁免记录（谁在何时、依据什么放行）</template>
      <el-table :data="waives?.recentRecords ?? []" v-loading="loading" border stripe size="small">
        <el-table-column prop="batchNo" label="批次号" width="150" />
        <el-table-column label="余料(kg)" width="110" align="right"><template #default="{ row }">{{ fmt(row.residueQty) }}</template></el-table-column>
        <el-table-column prop="waivedBy" label="批准人" width="120" />
        <el-table-column prop="waivedReason" label="豁免原因" min-width="220" />
        <el-table-column label="时间" min-width="150"><template #default="{ row }">{{ formatTime(row.createdAt) }}</template></el-table-column>
      </el-table>
      <el-empty v-if="!waives?.recentRecords?.length && !loading" description="窗口内无豁免记录" :image-size="50" />
    </el-card>
  </div>
</template>

<script setup lang="ts">
import { onMounted, ref } from 'vue'
import { ElMessage } from 'element-plus'
import dayjs from 'dayjs'
import {
  getMixCheckReport,
  type ResidueDistribution, type WaiveStats
} from '@/api/mixcheck'

const loading = ref(false)
const days = ref(14)
const dist = ref<ResidueDistribution | null>(null)
const waives = ref<WaiveStats | null>(null)

async function load(): Promise<void> {
  loading.value = true
  try {
    const report = await getMixCheckReport(days.value)
    dist.value = report.distribution
    waives.value = report.waives
  } catch (error) {
    ElMessage.error('加载余料分布报告失败')
    console.error(error)
  } finally {
    loading.value = false
  }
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
.residue-report { padding: 16px; }
.head-actions { display: flex; gap: 8px; }
.tip { margin-bottom: 12px; }
.stat-row { display: grid; grid-template-columns: repeat(6, 1fr); gap: 10px; margin-bottom: 12px; }
.stat-card { text-align: center; }
.stat-card__value { font-size: 22px; font-weight: 600; }
.stat-card__label { font-size: 12px; color: #909399; margin-top: 4px; }
.sy-card { margin-bottom: 12px; }
.card-header { display: flex; justify-content: space-between; align-items: center; }
.card-header__sub { font-size: 12px; color: #909399; font-weight: normal; }
.suggestion { margin-top: 12px; }
</style>
