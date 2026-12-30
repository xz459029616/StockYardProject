<!--
  日报
  按日期查询当日料场作业汇总，含图表与明细，支持导出 CSV
-->
<template>
  <div class="sy-page report">
    <div class="sy-page__header">
      <div>
        <div class="sy-page__title">生产日报</div>
        <div class="sy-page__desc">当日作业量、料堆库存与偏差情况汇总</div>
      </div>
      <div class="report__actions">
        <el-date-picker
          v-model="reportDate"
          type="date"
          value-format="YYYY-MM-DD"
          placeholder="选择日期"
          :clearable="false"
          style="width: 160px"
        />
        <el-button type="primary" :loading="loading" @click="load">生成日报</el-button>
        <el-button :disabled="rows.length === 0" @click="exportCsv">导出 CSV</el-button>
      </div>
    </div>

    <!-- 日报汇总卡片 -->
    <div class="report__cards">
      <div class="report__card">
        <div class="report__card__value">{{ formatNumber(summary.totalTonnage, 1) }} t</div>
        <div class="report__card__label">当日作业总量</div>
      </div>
      <div class="report__card">
        <div class="report__card__value">{{ summary.workOrderCount }}</div>
        <div class="report__card__label">作业单数量</div>
      </div>
      <div class="report__card">
        <div class="report__card__value">{{ summary.pileCount }}</div>
        <div class="report__card__label">涉及料堆数</div>
      </div>
      <div class="report__card">
        <div class="report__card__value" :class="summary.deviationCount ? 'sy-text-danger' : 'sy-text-success'">
          {{ summary.deviationCount }}
        </div>
        <div class="report__card__label">偏差堆数</div>
      </div>
    </div>

    <el-row :gutter="12">
      <el-col :span="14">
        <el-card shadow="never" class="sy-card">
          <template #header>当日作业量分布</template>

          <div v-if="rows.length === 0 && !loading" class="sy-empty">
            <el-icon :size="28"><Document /></el-icon>
            <span>{{ loading ? '加载中…' : '当日暂无作业数据' }}</span>
          </div>

          <v-chart v-else class="report__chart" :option="barOption" autoresize />
        </el-card>
      </el-col>

      <el-col :span="10">
        <el-card shadow="never" class="sy-card">
          <template #header>库存趋势（近 7 日 · 按日汇总）</template>
          <div v-if="trendPoints.length === 0" class="sy-empty">
            <el-icon :size="28"><TrendCharts /></el-icon>
            <span>{{ trendLoading ? '加载中…' : '暂无趋势数据' }}</span>
          </div>
          <v-chart v-else class="report__chart" :option="trendOption" autoresize />
        </el-card>
      </el-col>
    </el-row>

    <!-- S4.3 报表硬规则校验：守恒 / 上下限 / 异常值，确定性规则而非大模型 -->
    <el-card shadow="never" class="sy-card">
      <template #header>
        <div class="report__validate-header">
          <span>报表硬规则校验（守恒 / 上下限 / 异常值）</span>
          <div class="report__validate-actions">
            <el-tag v-if="validation" :type="validation.passed ? 'success' : 'danger'" size="small" effect="dark">
              {{ validation.passed ? '校验通过' : '存在待处理项' }}
            </el-tag>
            <el-button link type="primary" :loading="validationLoading" @click="loadValidation">
              重新校验
            </el-button>
          </div>
        </div>
      </template>

      <div v-if="!validation && validationLoading" class="sy-empty">校验中…</div>
      <template v-else-if="validation">
        <div class="report__validate-summary">
          <span>规则 {{ validation.totalRules }} 条 / 通过 {{ validation.passedRules }} 条 / 命中 {{ validation.failedRules }} 条</span>
          <span>待处理项 {{ validation.totalIssues }} 条</span>
          <span class="sy-text-muted">
            容差 {{ validation.config.conservationTolerancePercent }}% ·
            吨位上限 {{ validation.config.maxTonnage }} t ·
            异常偏离 {{ validation.config.anomalyDeviationPercent }}% ·
            历史窗口 {{ validation.config.historyWindowDays }} 天
          </span>
        </div>

        <el-table v-if="validation.issues.length > 0" :data="validation.issues" border stripe size="small" max-height="280">
          <el-table-column label="级别" width="85" align="center">
            <template #default="{ row }">
              <el-tag size="small" :type="row.level === 3 ? 'danger' : row.level === 2 ? 'warning' : 'info'">
                {{ ReportIssueLevelLabel[row.level] ?? '提示' }}
              </el-tag>
            </template>
          </el-table-column>
          <el-table-column label="规则" min-width="110">
            <template #default="{ row }">{{ ReportRuleTypeLabel[row.ruleType] ?? row.ruleText }}</template>
          </el-table-column>
          <el-table-column prop="pileNo" label="堆号" min-width="100" />
          <el-table-column prop="calibVer" label="标定版本" min-width="130" />
          <el-table-column label="关联指令" min-width="140">
            <template #default="{ row }">
              <span v-if="row.relatedOrderNos">{{ row.relatedOrderNos }}</span>
              <span v-else class="sy-text-muted">—</span>
            </template>
          </el-table-column>
          <el-table-column prop="message" label="问题说明" min-width="260" show-overflow-tooltip />
          <el-table-column label="实际 / 阈值" min-width="150" align="right">
            <template #default="{ row }">
              {{ row.actualValue !== null && row.actualValue !== undefined ? formatNumber(row.actualValue, 2) : '—' }}
              /
              {{ row.threshold !== null && row.threshold !== undefined ? formatNumber(row.threshold, 2) : '—' }}
            </template>
          </el-table-column>
        </el-table>
        <div v-else class="sy-empty">三类规则全部通过，无待处理项</div>
      </template>
      <div v-else class="sy-empty">校验结果未生成</div>
    </el-card>

    <!-- 日报明细 -->
    <el-card shadow="never" class="sy-card">
      <template #header>作业明细</template>
      <div v-if="rows.length === 0 && !loading" class="sy-empty">
        <el-icon :size="28"><Document /></el-icon>
        <span>暂无明细数据</span>
      </div>
      <el-table v-else :data="rows" border stripe v-loading="loading" row-key="pileNo">
        <el-table-column prop="pileNo" label="堆号" min-width="110" fixed="left" />
        <el-table-column prop="pileType" label="物料" min-width="100" />
        <el-table-column label="体积（m³）" min-width="110" align="right">
          <template #default="{ row }">{{ formatNumber(row.volume, 1) }}</template>
        </el-table-column>
        <el-table-column label="吨位（t）" min-width="110" align="right">
          <template #default="{ row }">{{ formatNumber(row.tonnage, 1) }}</template>
        </el-table-column>
        <el-table-column label="标定版本" min-width="130">
          <template #default="{ row }">
            <el-tag size="small" effect="plain">{{ row.calibVer || '—' }}</el-tag>
          </template>
        </el-table-column>
        <el-table-column label="作业单" min-width="90" align="right">
          <template #default="{ row }">{{ row.workOrderCount }} 条</template>
        </el-table-column>
        <el-table-column label="计划量（t）" min-width="110" align="right">
          <template #default="{ row }">{{ formatNumber(row.planQty, 1) }}</template>
        </el-table-column>
        <el-table-column label="实际量（t）" min-width="110" align="right">
          <template #default="{ row }">{{ formatNumber(row.actualQty, 1) }}</template>
        </el-table-column>
        <el-table-column label="完成率" min-width="100" align="right">
          <template #default="{ row }">{{ calcRate(row.planQty, row.actualQty) }}%</template>
        </el-table-column>
        <el-table-column label="偏差率" min-width="100" align="right">
          <template #default="{ row }">
            <span v-if="row.diffRate !== null && row.diffRate !== undefined"
                  :class="row.isDeviation ? 'sy-text-danger sy-text-strong' : ''">
              {{ formatNumber(row.diffRate, 2) }}%
            </span>
            <span v-else class="sy-text-muted">—</span>
          </template>
        </el-table-column>
        <el-table-column label="关联指令" min-width="150">
          <template #default="{ row }">
            <span v-if="row.relatedOrderNos" class="sy-text-muted">{{ row.relatedOrderNos }}</span>
            <span v-else class="sy-text-muted">—</span>
          </template>
        </el-table-column>
      </el-table>

      <!-- 偏差清单（需求 A12-02：偏差项标红并给可能原因） -->
      <div v-if="deviations.length > 0" class="report__deviations">
        <h3 class="report__deviations-title">偏差清单</h3>
        <el-table :data="deviations" border stripe size="small">
          <el-table-column prop="pileNo" label="堆号" min-width="100" />
          <el-table-column label="级别" width="90" align="center">
            <template #default="{ row }">
              <el-tag size="small" :type="row.level === 2 ? 'danger' : 'warning'">{{ row.levelText }}</el-tag>
            </template>
          </el-table-column>
          <el-table-column label="扫描库（t）" min-width="110" align="right">
            <template #default="{ row }">{{ formatNumber(row.scanQty, 2) }}</template>
          </el-table-column>
          <el-table-column label="计量库（t）" min-width="110" align="right">
            <template #default="{ row }">{{ formatNumber(row.meterQty, 2) }}</template>
          </el-table-column>
          <el-table-column label="偏差率" min-width="100" align="right">
            <template #default="{ row }">{{ formatNumber(row.diffRate, 2) }}%</template>
          </el-table-column>
          <el-table-column label="可能原因" min-width="260">
            <template #default="{ row }">
              <span v-if="row.causeNote">{{ row.causeNote }}</span>
              <span v-else class="sy-text-muted">{{ row.possibleCause || '待归因' }}</span>
            </template>
          </el-table-column>
          <el-table-column prop="handledBy" label="处理人" min-width="90" />
        </el-table>
      </div>
    </el-card>
  </div>
</template>

<script setup lang="ts">
/**
 * 生产日报页
 */
import { computed, onMounted, ref } from 'vue'
import { use } from 'echarts/core'
import { CanvasRenderer } from 'echarts/renderers'
import { BarChart, LineChart } from 'echarts/charts'
import { GridComponent, LegendComponent, TooltipComponent } from 'echarts/components'
import VChart from 'vue-echarts'
import { ElMessage } from 'element-plus/es/components/message/index'
import { fetchDailyReport, validateDailyReport, fetchReportTrend } from '@/api/report'
import { ApiError } from '@/api/request'
import type { DailyReport, DailyReportRow, DailyReportDeviation } from '@/api/report'
import {
  ReportIssueLevelLabel,
  ReportRuleTypeLabel,
  type ReportValidation,
  type DailyTrendPoint
} from '@/types/analytics'
import { formatNumber, todayLocalDate, csvCell } from '@/utils/format'

// ECharts 按需注册
use([CanvasRenderer, BarChart, LineChart, GridComponent, TooltipComponent, LegendComponent])

/** 报表日期 */
const reportDate = ref<string>(todayLocalDate())
/** 加载中 */
const loading = ref(false)
/** 日报数据（后端统一汇总，前端不自行拼装） */
const report = ref<DailyReport | null>(null)
/** 日报行 */
const rows = ref<DailyReportRow[]>([])
/** 偏差清单 */
const deviations = ref<DailyReportDeviation[]>([])
/** 偏差堆数 */
const deviationCount = ref(0)
/** 硬规则校验结果（S4.3） */
const validation = ref<ReportValidation | null>(null)
/** 校验中 */
const validationLoading = ref(false)
/** 近 7 日真实库存趋势点（S2.5） */
const trendPoints = ref<DailyTrendPoint[]>([])
/** 趋势加载中 */
const trendLoading = ref(false)

/** 汇总数据（全部取自后端日报，保证与看板口径一致） */
const summary = computed(() => {
  const r = report.value
  return {
    totalTonnage: r?.totalActualQty ?? 0,
    workOrderCount: r?.totalWorkOrders ?? 0,
    pileCount: rows.value.length,
    deviationCount: deviationCount.value,
    // 配对成功率是闭环质量的核心指标（需求 W10 闭环指标周报）
    pairingSuccessRate: r?.pairingSuccessRate ?? 0,
    overallDeviationRate: r?.overallDeviationRate ?? null,
    dataCutoffAt: r?.dataCutoffAt ?? ''
  }
})

/** 作业量分布柱状图 */
const barOption = computed(() => ({
  tooltip: { trigger: 'axis' },
  legend: { data: ['计划量', '实际量'] },
  grid: { left: 50, right: 20, top: 40, bottom: 60 },
  xAxis: {
    type: 'category',
    data: rows.value.map((r) => r.pileNo),
    axisLabel: { rotate: 30, fontSize: 10 }
  },
  yAxis: { type: 'value', name: '吨' },
  series: [
    {
      name: '计划量',
      type: 'bar',
      data: rows.value.map((r) => r.planQty),
      itemStyle: { color: '#a5b4fc' }
    },
    {
      name: '实际量',
      type: 'bar',
      data: rows.value.map((r) => r.actualQty),
      itemStyle: { color: '#1f6feb' }
    }
  ]
}))

/**
 * 近 7 日真实库存趋势（S2.5 / REQ-017）。
 *
 * <para>旧实现把「日报各堆吨位」按堆号画成折线，横轴是堆号不是日期，
 * 却标着「近 7 日趋势」——属于假趋势。现在改用 GET /api/report/trend：
 * 横轴是连续自然日，每个点取当日各堆最新标定值汇总，无数据日期补 0。</para>
 */
const trendOption = computed(() => ({
  tooltip: { trigger: 'axis' },
  legend: { data: ['库存吨位', '库存体积'] },
  grid: { left: 55, right: 45, top: 40, bottom: 45 },
  xAxis: {
    type: 'category',
    data: trendPoints.value.map((p) => String(p.date).slice(0, 10)),
    boundaryGap: false,
    axisLabel: { rotate: 30, fontSize: 10 }
  },
  yAxis: [
    { type: 'value', name: '吨' },
    { type: 'value', name: 'm³', splitLine: { show: false } }
  ],
  series: [
    {
      name: '库存吨位',
      type: 'line',
      smooth: true,
      data: trendPoints.value.map((p) => p.totalTonnage),
      areaStyle: { opacity: 0.12 },
      itemStyle: { color: '#1f6feb' }
    },
    {
      name: '库存体积',
      type: 'line',
      smooth: true,
      yAxisIndex: 1,
      data: trendPoints.value.map((p) => p.totalVolume),
      itemStyle: { color: '#2ea043' }
    }
  ]
}))

/** 完成率 */
function calcRate(plan: number, actual: number): number {
  if (!plan || plan <= 0) return 0
  return Math.min(100, Math.round((actual / plan) * 100))
}

/**
 * 加载日报数据。
 *
 * <para>只调一个接口——日报由后端汇总台账、作业、对比三个数据源。
 * 需求 A12-02 要求"跨源对齐时间口径"，在前端拼装做不到这一点。</para>
 */
async function load(): Promise<void> {
  loading.value = true
  // 硬规则校验与趋势是独立数据源，与日报并行加载；
  // 日报生成失败时这两块仍应正常展示，不跟着一起清空。
  void loadValidation()
  void loadTrend()
  try {
    const data = await fetchDailyReport(reportDate.value)
    report.value = data
    rows.value = data.rows ?? []
    deviations.value = data.deviations ?? []
    deviationCount.value = deviations.value.length
  } catch (e) {
    // 需求 A12-03：生成失败展示"日报未生成"并给出重试入口，
    // 不展示旧数据冒充今日数据。
    rows.value = []
    deviations.value = []
    deviationCount.value = 0
    ElMessage.error(e instanceof ApiError ? e.message : '日报未生成，请稍后重试')
  } finally {
    loading.value = false
  }
}

/** 加载报表硬规则校验结果（S4.3） */
async function loadValidation(): Promise<void> {
  validationLoading.value = true
  try {
    validation.value = await validateDailyReport(reportDate.value)
  } catch {
    validation.value = null
  } finally {
    validationLoading.value = false
  }
}

/** 加载近 7 日真实库存趋势（S2.5） */
async function loadTrend(): Promise<void> {
  trendLoading.value = true
  try {
    const trend = await fetchReportTrend(7)
    trendPoints.value = trend.points ?? []
  } catch {
    trendPoints.value = []
  } finally {
    trendLoading.value = false
  }
}

/** 导出 CSV（字段与日报行一致，含标定版本以便追溯） */
function exportCsv(): void {
  if (rows.value.length === 0) return
  const header = ['堆号', '物料', '体积(m³)', '吨位(t)', '标定版本', '作业单数', '计划量(t)', '实际量(t)', '偏差率(%)', '关联指令']
  // relatedOrderNos 后端用 ", " 连接多个单号，必须逐格转义，否则一列会被拆成多列导致 CSV 错位。
  const lines = rows.value.map((r) =>
    [
      r.pileNo,
      r.pileType,
      r.volume,
      r.tonnage,
      r.calibVer,
      r.workOrderCount,
      r.planQty,
      r.actualQty,
      r.diffRate ?? '',
      r.relatedOrderNos ?? ''
    ].map(csvCell).join(',')
  )
  const csv = `\uFEFF${[header.map(csvCell).join(','), ...lines].join('\n')}`
  const blob = new Blob([csv], { type: 'text/csv;charset=utf-8' })
  const url = URL.createObjectURL(blob)
  const a = document.createElement('a')
  a.href = url
  a.download = `生产日报_${reportDate.value}.csv`
  a.click()
  URL.revokeObjectURL(url)
  ElMessage.success('日报已导出')
}

onMounted(() => {
  void load()
})
</script>

<style scoped lang="scss">
.report {
  &__actions {
    display: flex;
    align-items: center;
    gap: 10px;
  }

  &__cards {
    display: grid;
    grid-template-columns: repeat(4, 1fr);
    gap: 12px;
    margin-bottom: 16px;
  }

  &__card {
    background: #fff;
    border-radius: 6px;
    padding: 14px 16px;
    box-shadow: 0 1px 4px rgba(0, 0, 0, 0.06);

    &__value {
      font-size: 22px;
      font-weight: 700;
      line-height: 1.2;
      color: #1f2329;
    }

    &__label {
      margin-top: 4px;
      font-size: 12px;
      color: #909399;
    }
  }

  &__validate-header {
    display: flex;
    align-items: center;
    justify-content: space-between;
  }

  &__validate-actions {
    display: flex;
    align-items: center;
    gap: 12px;
  }

  &__validate-summary {
    display: flex;
    align-items: center;
    flex-wrap: wrap;
    gap: 18px;
    margin-bottom: 12px;
    font-size: 13px;
    color: #1f2329;
  }

  &__chart {
    height: 300px;
    width: 100%;
  }
}
</style>
