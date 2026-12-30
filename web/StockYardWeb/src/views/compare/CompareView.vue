<!--
  双库对比与偏差归因
  表格：堆号、扫描库存、计量库存、偏差量、偏差率、分级标签、归因类型
  归因录入：causeType 下拉 + 备注，提交到 POST /api/compare/cause
  有偏差的行高亮
-->
<template>
  <div class="sy-page compare">
    <div class="sy-page__header">
      <div>
        <div class="sy-page__title">双库对比与偏差归因</div>
        <div class="sy-page__desc">扫描库与计量库库存差异分析，支持偏差归因登记</div>
      </div>
      <div class="compare__header-actions">
        <el-button :loading="runSubmitting" @click="openRunDialog">手动补算</el-button>
        <el-button :loading="analyticsLoading" @click="loadAnalytics">刷新分析</el-button>
        <el-button :loading="loading" @click="load">刷新列表</el-button>
      </div>
    </div>

    <!-- 偏差分级汇总 -->
    <div class="compare__summary">
      <div v-for="item in summaryCards" :key="item.key" class="compare__summary-card">
        <div class="compare__summary-card__value" :style="{ color: item.color }">{{ item.value }}</div>
        <div class="compare__summary-card__label">{{ item.label }}</div>
      </div>
    </div>

    <!-- 标定（存量：体积/密度/吨位）× 皮带秤（增量：增减料）双源核对 -->
    <el-card shadow="never" class="sy-card compare__dual">
      <template #header>
        <div class="compare__analytics-header">
          <span>标定 × 皮带秤 双源核对（基线存量 + 区间增量）</span>
          <div class="compare__dual-actions">
            <el-select v-model="dualHours" style="width: 118px" @change="loadInsight">
              <el-option label="近 6 小时" :value="6" />
              <el-option label="近 12 小时" :value="12" />
              <el-option label="近 24 小时" :value="24" />
              <el-option label="近 72 小时" :value="72" />
            </el-select>
            <el-button :loading="dualLoading" @click="loadInsight">刷新核对</el-button>
          </div>
        </div>
      </template>

      <el-alert
        :type="dualHealthType"
        :closable="false"
        show-icon
        :title="dualInsight?.health.message || '尚未加载双源核对数据'"
        class="compare__dual-alert"
      >
        <template #default>
          <div v-if="dualInsight">
            <div>
              皮带秤 {{ dualInsight.health.beltIntervalMinutes }} 分钟/条 · 标定
              {{ dualInsight.health.calibrationIntervalMinutes }} 分钟/轮 · 结果延迟
              {{ dualInsight.health.calibrationResultDelayMinutes }} 分钟 ·
              读数 {{ dualInsight.health.meterReadingCount }} 条 · 上次标定
              {{ formatDateTime(dualInsight.health.lastCalibrationAtLocal, 'MM-DD HH:mm') }}
            </div>
            <div class="compare__hint">{{ dualInsight.health.timingNote }}</div>
            <div v-if="dualInsight.health.recentCalibTaskErrors.length" class="compare__dual-error">
              标定任务最近失败：{{ dualInsight.health.recentCalibTaskErrors[0] }}
            </div>
          </div>
        </template>
      </el-alert>

      <el-table
        :data="dualRows"
        size="small"
        border
        max-height="260"
        highlight-current-row
        @row-click="onDualRowClick"
      >
        <el-table-column label="堆号" min-width="110">
          <template #default="{ row }">
            <span>{{ row.pileNo }}</span>
            <el-tag v-if="!row.isKnownPile" type="danger" size="small" effect="plain" class="compare__dual-tag">未匹配台账</el-tag>
          </template>
        </el-table-column>
        <el-table-column label="基线标定（吨/m³/密度）" min-width="220">
          <template #default="{ row }">
            <span v-if="row.baseline">
              {{ formatNumber(row.baseline.tonnage, 1) }} t /
              {{ formatNumber(row.baseline.volume, 1) }} m³ /
              ρ {{ formatNumber(row.baseline.density, 3) }}
            </span>
            <span v-else class="sy-text-muted">无基线</span>
          </template>
        </el-table-column>
        <el-table-column label="皮带增量（t）" min-width="120" align="right">
          <template #default="{ row }">
            <span :class="row.cumulativeDelta > 0 ? 'sy-text-danger' : 'sy-text-warning'">
              {{ formatNumber(row.cumulativeDelta, 2) }}
            </span>
          </template>
        </el-table-column>
        <el-table-column label="推算库存（t）" min-width="130" align="right">
          <template #default="{ row }">{{ formatNumber(row.predictedQty, 2) }}</template>
        </el-table-column>
        <el-table-column label="核对库存（t）" min-width="130" align="right">
          <template #default="{ row }">
            <el-tooltip :content="row.actualSource" placement="top">
              <span>{{ formatNumber(row.actualQty, 2) }}</span>
            </el-tooltip>
          </template>
        </el-table-column>
        <el-table-column label="偏差率" min-width="100" align="right">
          <template #default="{ row }">
            <span :class="deviationRateClass(row.diffRate ?? 0)">{{ formatPercent(row.diffRate) }}</span>
          </template>
        </el-table-column>
        <el-table-column label="读数 / 异常" min-width="100" align="right">
          <template #default="{ row }">{{ row.readingCount }} / {{ row.abnormalReadingCount }}</template>
        </el-table-column>
        <el-table-column label="状态" min-width="120">
          <template #default="{ row }">
            <el-tag :type="dualStatusTag(row.status)" size="small" effect="plain">{{ row.status }}</el-tag>
          </template>
        </el-table-column>
      </el-table>

      <div v-if="selectedDualPile && selectedDualPile.checks.length > 0" class="compare__dual-checks">
        <div class="compare__block-title">
          {{ selectedDualPile.pileNo }} 逐轮标定核对（每来一次标定核一次，最新在上）
        </div>
        <el-table :data="dualChecks" size="small" border max-height="280">
          <el-table-column label="采样时刻 / 入库" min-width="180">
            <template #default="{ row }">
              {{ formatDateTime(row.calibrationAt, 'MM-DD HH:mm') }}
              <span class="sy-text-muted"> / {{ formatDateTime(row.resultAt, 'MM-DD HH:mm') }}</span>
              <el-tooltip v-if="!row.scanAtTrusted" content="人工标定无批次号，采样时刻按入库回退 10 分钟估算" placement="top">
                <span class="compare__dual-error"> ?</span>
              </el-tooltip>
            </template>
          </el-table-column>
          <el-table-column label="版本" prop="versionNo" min-width="110" />
          <el-table-column label="体积(m³)" min-width="100" align="right">
            <template #default="{ row }">{{ formatNumber(row.volume, 1) }}</template>
          </el-table-column>
          <el-table-column label="密度(t/m³)" min-width="105" align="right">
            <template #default="{ row }">{{ formatNumber(row.density, 3) }}</template>
          </el-table-column>
          <el-table-column label="上轮吨位(t)" min-width="110" align="right">
            <template #default="{ row }">{{ formatNumber(row.baselineTonnage, 2) }}</template>
          </el-table-column>
          <el-table-column label="区间增量(t)" min-width="110" align="right">
            <template #default="{ row }">{{ formatNumber(row.deltaQty, 2) }}</template>
          </el-table-column>
          <el-table-column label="推算(t)" min-width="100" align="right">
            <template #default="{ row }">{{ formatNumber(row.predictedQty, 2) }}</template>
          </el-table-column>
          <el-table-column label="本轮标定(t)" min-width="110" align="right">
            <template #default="{ row }">{{ formatNumber(row.actualQty, 2) }}</template>
          </el-table-column>
          <el-table-column label="偏差率" min-width="95" align="right">
            <template #default="{ row }">
              <span :class="deviationRateClass(row.diffRate ?? 0)">{{ formatPercent(row.diffRate) }}</span>
            </template>
          </el-table-column>
          <el-table-column label="读数 / 异常" min-width="110" align="right">
            <template #default="{ row }">
              {{ row.readingCount }} / {{ row.expectedReadingCount }} / {{ row.abnormalReadingCount }}
            </template>
          </el-table-column>
        </el-table>
        <div class="compare__hint">
          公式：推算 = 上轮扫描时刻的标定吨位 +（上轮扫描时刻至本轮扫描时刻之间的皮带秤增量之和）；
          偏差率 =（本轮标定 − 推算）/ 推算 × 100%。读数三列 = 实际 / 应有（5 分钟一条，1 小时 12 条）/ 异常剔除。
        </div>
      </div>

      <div v-if="selectedDualPile && selectedDualPile.points.length > 0" class="compare__dual-chart">
        <div class="compare__block-title">
          {{ selectedDualPile.pileNo }} 时间轴：标定吨位 vs 皮带秤推算库存（点开表格行切换）
        </div>
        <v-chart class="compare__chart" :option="dualChartOption" autoresize />
      </div>
      <div v-else class="sy-empty">暂无可展示的双源时间轴</div>
    </el-card>

    <!-- S1.5 归因趋势统计：全部来自 MySQL 已有对比记录，不依赖现场设备 -->
    <el-card shadow="never" class="sy-card">
      <template #header>
        <div class="compare__analytics-header">
          <span>归因趋势分析（近 {{ analyticsWindow }} 天）</span>
          <el-select v-model="analyticsWindow" style="width: 120px" @change="loadAnalytics">
            <el-option label="近 7 天" :value="7" />
            <el-option label="近 30 天" :value="30" />
            <el-option label="近 90 天" :value="90" />
          </el-select>
        </div>
      </template>

      <div v-if="!analytics && analyticsLoading" class="sy-empty">分析中…</div>
      <template v-else-if="analytics">
        <div class="compare__analytics-kpis">
          <div><b>{{ analytics.totalCompared }}</b><span>对比记录</span></div>
          <div><b>{{ analytics.totalDeviated }}</b><span>偏差项</span></div>
          <div><b class="sy-text-danger">{{ analytics.unassignedCount }}</b><span>待归因</span></div>
          <div><b class="sy-text-warning">{{ analytics.suspectedDeviceIssues.length }}</b><span>疑似设备问题</span></div>
          <div><b>{{ analytics.missingTodayPileNos.length }}</b><span>今日对比缺口</span></div>
        </div>

        <el-row :gutter="12">
          <el-col :span="8">
            <div class="compare__block-title">归因分布</div>
            <el-table :data="analytics.causeStats" size="small" border max-height="220">
              <el-table-column prop="causeText" label="类型" min-width="110" />
              <el-table-column prop="count" label="条数" width="70" align="right" />
              <el-table-column label="占比" width="85" align="right">
                <template #default="{ row }">{{ (row.share * 100).toFixed(1) }}%</template>
              </el-table-column>
              <el-table-column label="平均偏差率" width="105" align="right">
                <template #default="{ row }">{{ formatNumber(row.avgAbsDiffRate, 2) }}%</template>
              </el-table-column>
            </el-table>
          </el-col>
          <el-col :span="8">
            <div class="compare__block-title">待归因挂账（久的在前）</div>
            <el-table :data="analytics.pendingCauses" size="small" border max-height="220">
              <el-table-column prop="pileNo" label="堆号" min-width="100" />
              <el-table-column prop="pendingDays" label="挂账天数" width="95" align="right" />
              <el-table-column label="偏差率" width="95" align="right">
                <template #default="{ row }">{{ formatNumber(row.diffRate, 2) }}%</template>
              </el-table-column>
              <el-table-column label="操作" width="80" align="center">
                <template #default="{ row }">
                  <el-button link type="primary" size="small" @click="locatePile(row.pileNo)">定位</el-button>
                </template>
              </el-table-column>
            </el-table>
          </el-col>
          <el-col :span="8">
            <div class="compare__block-title">疑似设备问题（连续同向偏移）</div>
            <el-table :data="analytics.suspectedDeviceIssues" size="small" border max-height="220">
              <el-table-column prop="pileNo" label="堆号" min-width="100" />
              <el-table-column prop="direction" label="方向" width="75" />
              <el-table-column prop="consecutiveDays" label="连续天数" width="95" align="right" />
              <el-table-column prop="hint" label="处置提示" min-width="180" show-overflow-tooltip />
            </el-table>
          </el-col>
        </el-row>

        <div class="compare__block-title">每日偏差走势</div>
        <v-chart v-if="analytics.dailyPoints.length > 0" class="compare__chart" :option="analyticsChartOption" autoresize />
        <div v-else class="sy-empty">窗口内暂无对比记录</div>

        <el-alert
          v-if="analytics.missingTodayPileNos.length > 0"
          class="compare__missing"
          type="warning"
          :closable="false"
          show-icon
          title="今日尚无对比记录"
          :description="analytics.missingTodayPileNos.join('、')"
        />
      </template>
      <div v-else class="sy-empty">暂无分析数据</div>
    </el-card>

    <el-card shadow="never" class="sy-card">
      <el-form :inline="true" class="compare__filter">
        <el-form-item label="关键字">
          <el-input
            v-model="query.pileNo"
            placeholder="堆号 / 物料"
            clearable
            style="width: 200px"
            @keyup.enter="handleSearch"
            @clear="handleSearch"
          />
        </el-form-item>
        <el-form-item label="分级">
          <el-select v-model="query.level" placeholder="全部" clearable style="width: 140px" @change="handleSearch">
            <el-option label="正常" :value="CompareLevel.Normal" />
            <el-option label="警告" :value="CompareLevel.Warning" />
            <el-option label="严重" :value="CompareLevel.Severe" />
          </el-select>
        </el-form-item>
        <el-form-item>
          <el-checkbox v-model="query.onlyDeviation" @change="handleSearch">仅看有偏差</el-checkbox>
        </el-form-item>
        <el-form-item>
          <el-button type="primary" @click="handleSearch">查询</el-button>
          <el-button @click="handleReset">重置</el-button>
        </el-form-item>
      </el-form>

      <div v-if="rows.length === 0 && !loading" class="sy-empty">
        <el-icon :size="28"><DataAnalysis /></el-icon>
        <span>暂无对比数据</span>
      </div>

      <el-table
        v-else
        :data="rows"
        border
        stripe
        v-loading="loading"
        :row-class-name="rowClassName"
      >
        <el-table-column prop="pileNo" label="堆号" min-width="120" fixed />
        <el-table-column prop="pileType" label="物料" min-width="110" />
        <el-table-column label="扫描库存（t）" min-width="130" align="right">
          <template #default="{ row }">{{ formatNumber(row.scanQty, 3) }}</template>
        </el-table-column>
        <el-table-column label="计量库存（t）" min-width="130" align="right">
          <template #default="{ row }">{{ formatNumber(row.meterQty, 3) }}</template>
        </el-table-column>
        <el-table-column label="偏差量（t）" min-width="120" align="right">
          <template #default="{ row }">
            <span :class="deviationClass(row.diffQty)">{{ formatNumber(row.diffQty, 3) }}</span>
          </template>
        </el-table-column>
        <el-table-column label="偏差率" min-width="110" align="right">
          <template #default="{ row }">
            <span :class="deviationRateClass(row.diffRate)">{{ formatPercent(row.diffRate) }}</span>
          </template>
        </el-table-column>
        <el-table-column label="分级" width="100" align="center">
          <template #default="{ row }">
            <el-tag :type="levelTagType(row.level)" size="small" effect="dark">
              {{ levelLabel(row.level) }}
            </el-tag>
          </template>
        </el-table-column>
        <el-table-column label="归因类型" min-width="130">
          <template #default="{ row }">
            <!--
              causeType 的合法值包含 0（计量秤漂移），用 v-if="row.causeType"
              会把 0 当假值，已归因的行会显示成"未归因"，归因成果被抹掉。
              必须用 !== null && !== undefined 判断。
            -->
            <span v-if="row.causeType !== null && row.causeType !== undefined">
              {{ causeLabel(row.causeType) }}
            </span>
            <el-tag v-else type="info" size="small" effect="plain">未归因</el-tag>
          </template>
        </el-table-column>
        <el-table-column label="归因备注" min-width="160" show-overflow-tooltip>
          <template #default="{ row }">{{ orDash(row.causeNote) }}</template>
        </el-table-column>
        <el-table-column label="操作" width="100" align="center" fixed="right">
          <template #default="{ row }">
            <el-button link type="primary" size="small" @click="openCauseDialog(row)">
              {{ row.causeType ? '修改归因' : '登记归因' }}
            </el-button>
          </template>
        </el-table-column>
      </el-table>

      <el-pagination
        v-if="total > 0"
        class="compare__pager"
        layout="total, sizes, prev, pager, next, jumper"
        :total="total"
        :page-size="query.pageSize"
        :current-page="query.page"
        :page-sizes="[10, 20, 50]"
        @current-change="handlePageChange"
        @size-change="handleSizeChange"
      />
    </el-card>

    <!-- 归因录入弹窗 -->
    <el-dialog v-model="causeVisible" title="偏差归因登记" width="520px" destroy-on-close>
      <el-form ref="causeFormRef" :model="causeForm" :rules="causeRules" label-width="100px">
        <el-form-item label="堆号">
          <el-input :model-value="current?.pileNo" disabled />
        </el-form-item>
        <el-form-item label="偏差量">
          <el-input :model-value="`${formatNumber(current?.diffQty, 3)} t / ${formatPercent(current?.diffRate)}`" disabled />
        </el-form-item>
        <el-form-item label="归因类型" prop="causeType">
          <el-select v-model="causeForm.causeType" placeholder="请选择归因类型" class="compare__full">
            <el-option
              v-for="opt in causeTypeOptions"
              :key="opt.value"
              :label="opt.label"
              :value="opt.value"
            />
          </el-select>
        </el-form-item>
        <el-form-item label="备注" prop="causeNote">
          <el-input
            v-model="causeForm.causeNote"
            type="textarea"
            :rows="4"
            placeholder="请描述偏差产生的原因与处理措施"
          />
        </el-form-item>
      </el-form>
      <template #footer>
        <el-button @click="causeVisible = false">取消</el-button>
        <el-button type="primary" :loading="causeSubmitting" @click="submitCause">提交归因</el-button>
      </template>
    </el-dialog>

    <!-- 手动补算：定时任务只做缺口巡检，不再伪造空对比请求；人工补算需明确给出两侧数量 -->
    <el-dialog v-model="runVisible" title="手动补算双库对比" width="500px" destroy-on-close>
      <el-form :model="runForm" label-width="120px">
        <el-form-item label="料堆" required>
          <el-select
            v-model="runForm.pileNo"
            filterable
            placeholder="选择堆号"
            style="width: 100%"
            @change="onRunPileChange"
          >
            <el-option
              v-for="p in pileOptions"
              :key="p.pileNo"
              :label="`${p.pileNo} · ${p.pileType}`"
              :value="p.pileNo"
            />
          </el-select>
        </el-form-item>
        <el-form-item label="扫描库（t）" required>
          <el-input-number v-model="runForm.scanQty" :min="0" :precision="3" :step="1" style="width: 100%" />
          <div class="compare__hint">选择堆号后自动带出该堆当前标定吨位，可人工修正</div>
        </el-form-item>
        <el-form-item label="计量秤（t）" required>
          <el-input-number v-model="runForm.meterQty" :min="0" :precision="3" :step="1" style="width: 100%" />
          <div class="compare__hint">计量量必须现场录入；为 0 且扫描量不为 0 会被服务端判为数据异常并拒绝</div>
        </el-form-item>
        <el-form-item label="统计日期">
          <el-date-picker
            v-model="runForm.statDate"
            type="date"
            value-format="YYYY-MM-DD"
            placeholder="默认今天"
            style="width: 100%"
          />
        </el-form-item>
      </el-form>
      <template #footer>
        <el-button @click="runVisible = false">取消</el-button>
        <el-button type="primary" :loading="runSubmitting" @click="submitRun">执行补算</el-button>
      </template>
    </el-dialog>
  </div>
</template>

<script setup lang="ts">
/**
 * 双库对比与偏差归因页
 */
import { computed, onMounted, reactive, ref } from 'vue'
import { use } from 'echarts/core'
import { CanvasRenderer } from 'echarts/renderers'
import { LineChart } from 'echarts/charts'
import { GridComponent, LegendComponent, TooltipComponent } from 'echarts/components'
import VChart from 'vue-echarts'
import { ElMessage } from 'element-plus/es/components/message/index'
import type { FormInstance, FormRules } from 'element-plus'
import {
  fetchCompareResults,
  submitCause as submitCauseApi,
  runCompare,
  fetchCompareAnalytics,
  fetchDualSourceInsight
} from '@/api/compare'
import { listStockpile } from '@/api/pile'
import { ApiError } from '@/api/request'
import {
  CompareLevel,
  CauseType,
  CauseTypeLabel,
  type CauseTypeValue,
  type CompareLevelValue,
  type PileDto
} from '@/types/business'
import type { CompareAnalytics } from '@/types/analytics'
import type { LooseRow } from '@/types/api'
import type { CompareResultDto } from '@/types/business'
import type { DualSourceInsight, DualSourcePile } from '@/types/dualSource'
import { useUserStore } from '@/stores/user'
import { formatDateTime, formatNumber, formatPercent, orDash } from '@/utils/format'

use([CanvasRenderer, LineChart, GridComponent, TooltipComponent, LegendComponent])

const userStore = useUserStore()

/** 加载中 */
const loading = ref(false)
/** 表格数据 */
const rows = ref<CompareResultDto[]>([])
/** 总数 */
const total = ref(0)
/** 归因弹窗可见 */
const causeVisible = ref(false)
/** 归因弹窗表单引用 */
const causeFormRef = ref<FormInstance>()
/** 归因提交中 */
const causeSubmitting = ref(false)
/** 当前操作的对比记录 */
const current = ref<CompareResultDto | null>(null)

/* ---------- S1.5 归因趋势分析 ---------- */
/** 分析窗口天数 */
const analyticsWindow = ref(30)
/** 分析结果 */
const analytics = ref<CompareAnalytics | null>(null)
/** 分析加载中 */
const analyticsLoading = ref(false)

/* ---------- 标定 × 皮带秤 双源核对 ---------- */
/** 核对窗口（小时） */
const dualHours = ref(24)
/** 核对结果 */
const dualInsight = ref<DualSourceInsight | null>(null)
/** 加载中 */
const dualLoading = ref(false)
/** 当前选中的堆（用于时间轴） */
const selectedDualPileNo = ref('')
/** 表格行 */
const dualRows = computed<DualSourcePile[]>(() => dualInsight.value?.piles ?? [])
/** 当前展示时间轴的堆 */
const selectedDualPile = computed<DualSourcePile | null>(() =>
  dualRows.value.find((p) => p.pileNo === selectedDualPileNo.value) ?? dualRows.value[0] ?? null)
/** 健康度提示条颜色：有异常或数据缺口时用 warning，否则 success */
const dualHealthType = computed<'success' | 'warning'>(() => {
  const health = dualInsight.value?.health
  if (!health) return 'warning'
  const risky = health.abnormalReadingCount > 0
    || health.unmatchedPileNos.length > 0
    || health.recentCalibTaskErrors.length > 0
    || health.calibrationCountInWindow === 0
    || health.meterReadingCount === 0
  return risky ? 'warning' : 'success'
})

/** 当前选中堆的逐轮核对明细（最新在上） */
const dualChecks = computed(() =>
  [...(selectedDualPile.value?.checks ?? [])].reverse())

/** 双源核对时间轴 */
const dualChartOption = computed(() => {
  const points = selectedDualPile.value?.points ?? []
  return {
    tooltip: { trigger: 'axis' },
    legend: { data: ['标定吨位', '皮带秤推算库存'] },
    grid: { left: 60, right: 30, top: 36, bottom: 48 },
    xAxis: {
      type: 'category',
      data: points.map((p) => formatDateTime(p.at, 'MM-DD HH:mm')),
      axisLabel: { rotate: 25, fontSize: 10 }
    },
    yAxis: { type: 'value', name: 't', scale: true },
    series: [
      {
        name: '标定吨位',
        type: 'line',
        step: 'end',
        symbolSize: 7,
        data: points.map((p) => p.calibrationQty),
        itemStyle: { color: '#2ea043' }
      },
      {
        name: '皮带秤推算库存',
        type: 'line',
        smooth: false,
        lineStyle: { type: 'dashed' },
        data: points.map((p) => p.predictedQty),
        itemStyle: { color: '#1f6feb' }
      }
    ]
  }
})

/** 加载双源核对 */
async function loadInsight(): Promise<void> {
  dualLoading.value = true
  try {
    dualInsight.value = await fetchDualSourceInsight({ hours: dualHours.value })
  } catch {
    dualInsight.value = null
  } finally {
    dualLoading.value = false
  }
}

/** 点表格行切换时间轴 */
function onDualRowClick(row: DualSourcePile): void {
  selectedDualPileNo.value = row.pileNo
}

/** 核对状态标签色 */
function dualStatusTag(status: string): 'success' | 'warning' | 'danger' | 'info' {
  if (status === '已核对') return 'success'
  if (status === '含异常剔除') return 'warning'
  if (status === '未匹配台账') return 'danger'
  return 'info'
}

/* ---------- A4 手动补算 ---------- */
/** 补算弹窗可见 */
const runVisible = ref(false)
/** 补算提交中 */
const runSubmitting = ref(false)
/** 可选料堆 */
const pileOptions = ref<PileDto[]>([])
/** 补算表单 */
const runForm = reactive({
  pileNo: '',
  scanQty: 0,
  meterQty: 0,
  statDate: ''
})

/** 查询条件 */
const query = reactive({
  page: 1,
  pageSize: 20,
  pileNo: '',
  level: '' as CompareLevelValue | '',
  onlyDeviation: false
})

/** 归因表单 */
const causeForm = reactive({
  causeType: '' as CauseTypeValue | '',
  causeNote: ''
})

/** 归因表单校验规则 */
const causeRules: FormRules = {
  causeType: [{ required: true, message: '请选择归因类型', trigger: 'change' }],
  causeNote: [
    { required: true, message: '请填写归因备注', trigger: 'blur' },
    { min: 2, max: 500, message: '备注长度为 2 ~ 500 个字符', trigger: 'blur' }
  ]
}

/** 归因类型字典（暴露给模板） */
/**
 * 归因类型下拉选项。
 *
 * <para><b>必须是数组而不是函数</b>：模板里 <c>v-for="(label, value) in causeTypeOptions"</c>
 * 是按对象遍历的，直接把函数赋给它会渲染出 0 个选项——
 * 归因下拉永远是空的，必填校验过不了，归因功能 100% 不可用。</para>
 */
const causeTypeOptions = computed(() =>
  (Object.keys(CauseTypeLabel) as string[]).map((key) => {
    const value = Number(key) as CauseTypeValue
    return { value, label: CauseTypeLabel[value] }
  })
)

/** 分级汇总卡片 */
const summaryCards = computed(() => {
  // 键必须是<b>数字</b>：后端 level 是数值枚举（0/1/2），
  // 用字符串键会让 counts[r.level] 恒为 undefined，三张汇总卡永远显示 0。
  const counts: Record<number, number> = { 0: 0, 1: 0, 2: 0 }
  rows.value.forEach((r) => {
    if (r.level in counts) counts[r.level] += 1
  })
  return [
    { key: 'Normal', label: '正常', value: counts[CompareLevel.Normal], color: '#2ea043' },
    { key: 'Warning', label: '警告', value: counts[CompareLevel.Warning], color: '#d29922' },
    { key: 'Severe', label: '严重', value: counts[CompareLevel.Severe], color: '#d1242f' }
  ]
})

/** 每日偏差走势（S1.5） */
const analyticsChartOption = computed(() => {
  const points = analytics.value?.dailyPoints ?? []
  return {
    tooltip: { trigger: 'axis' },
    legend: { data: ['平均偏差率', '严重项'] },
    grid: { left: 55, right: 45, top: 40, bottom: 45 },
    xAxis: {
      type: 'category',
      data: points.map((p) => String(p.date).slice(0, 10)),
      boundaryGap: false,
      axisLabel: { rotate: 30, fontSize: 10 }
    },
    yAxis: [
      { type: 'value', name: '%' },
      { type: 'value', name: '条', splitLine: { show: false } }
    ],
    series: [
      {
        name: '平均偏差率',
        type: 'line',
        smooth: true,
        data: points.map((p) => p.avgAbsDiffRate),
        areaStyle: { opacity: 0.12 },
        itemStyle: { color: '#1f6feb' }
      },
      {
        name: '严重项',
        type: 'line',
        yAxisIndex: 1,
        data: points.map((p) => p.severeCount),
        itemStyle: { color: '#d1242f' }
      }
    ]
  }
})

/** 加载归因趋势分析 */
async function loadAnalytics(): Promise<void> {
  analyticsLoading.value = true
  try {
    analytics.value = await fetchCompareAnalytics(analyticsWindow.value)
  } catch {
    analytics.value = null
  } finally {
    analyticsLoading.value = false
  }
}

/** 加载可选料堆（补算弹窗用） */
async function loadPileOptions(): Promise<void> {
  try {
    pileOptions.value = await listStockpile()
  } catch {
    pileOptions.value = []
  }
}

/** 打开手动补算弹窗 */
async function openRunDialog(): Promise<void> {
  runForm.pileNo = ''
  runForm.scanQty = 0
  runForm.meterQty = 0
  runForm.statDate = ''
  await loadPileOptions()
  runVisible.value = true
}

/** 选定堆号后带出该堆当前标定吨位作为扫描库默认值 */
function onRunPileChange(pileNo: string): void {
  const pile = pileOptions.value.find((p) => p.pileNo === pileNo)
  if (pile) runForm.scanQty = Number(pile.tonnage)
}

/** 执行补算 */
async function submitRun(): Promise<void> {
  if (!runForm.pileNo) {
    ElMessage.warning('请选择料堆')
    return
  }
  if (runForm.meterQty <= 0 && runForm.scanQty > 0) {
    ElMessage.warning('计量量为 0 而扫描量不为 0，服务端会判为数据异常，请核实后重填')
    return
  }
  runSubmitting.value = true
  try {
    const res = await runCompare({
      pileNo: runForm.pileNo,
      scanQty: runForm.scanQty,
      meterQty: runForm.meterQty,
      statDate: runForm.statDate || undefined
    })
    ElMessage.success(`补算完成：${res.pileNo} 偏差率 ${formatNumber(res.diffRate, 2)}%`)
    runVisible.value = false
    await Promise.all([load(), loadAnalytics()])
  } catch (e) {
    ElMessage.error(e instanceof ApiError ? e.message : '补算失败，请检查两侧数量')
  } finally {
    runSubmitting.value = false
  }
}

/** 从待归因挂账清单定位到该堆的对比记录 */
function locatePile(pileNo: string): void {
  query.pileNo = pileNo
  query.page = 1
  void load()
}

/** 加载列表 */
async function load(): Promise<void> {
  loading.value = true
  try {
    const page = await fetchCompareResults({
      page: query.page,
      pageSize: query.pageSize,
      pileNo: query.pileNo || undefined,
      level: query.level || undefined,
      onlyDeviation: query.onlyDeviation
    })
    rows.value = page.items ?? []
    total.value = page.total ?? 0
  } catch {
    rows.value = []
    total.value = 0
  } finally {
    loading.value = false
  }
}

/** 查询 */
function handleSearch(): void {
  query.page = 1
  void load()
}

/** 重置 */
function handleReset(): void {
  query.pileNo = ''
  query.level = ''
  query.onlyDeviation = false
  query.page = 1
  void load()
}

/** 翻页 */
function handlePageChange(page: number): void {
  query.page = page
  void load()
}

/** 每页条数变化 */
function handleSizeChange(size: number): void {
  query.pageSize = size
  query.page = 1
  void load()
}

/** 有偏差的行高亮 */
function rowClassName({ row }: { row: LooseRow }): string {
  const item = row as unknown as CompareResultDto
  if (item.level === CompareLevel.Severe) return 'compare-row--critical'
  if (item.level === CompareLevel.Warning) return 'compare-row--minor'
  return ''
}

/** 偏差值样式类 */
function deviationClass(value: number): string {
  if (Math.abs(value) < 0.001) return 'sy-text-muted'
  return value > 0 ? 'sy-text-danger' : 'sy-text-warning'
}

/**
 * 偏差率分级着色，口径与后端 DiffGrader 一致（取绝对值，单位 %）：
 * <2% 普通、2%~5%(含) 警告、>5% 严重。
 * 之前只按正负号着色，-26% 和 -0.7% 同色，看不出严重程度。
 */
function deviationRateClass(value: number): string {
  const rate = Math.abs(value ?? 0)
  if (rate > 5) return 'compare__deviation--severe'
  if (rate >= 2) return 'compare__deviation--warning'
  if (rate < 0.001) return 'sy-text-muted'
  return 'compare__deviation--normal'
}

/** 分级标签色 */
function levelTagType(level: CompareLevelValue): 'success' | 'warning' | 'danger' | 'info' {
  switch (level) {
    case CompareLevel.Normal:
      return 'success'
    case CompareLevel.Warning:
      return 'warning'
    case CompareLevel.Severe:
      return 'danger'
    default:
      return 'info'
  }
}

/** 分级文案 */
function levelLabel(level: CompareLevelValue): string {
  if (level === CompareLevel.Severe) return '严重'
  if (level === CompareLevel.Warning) return '警告'
  return '正常'
}

/** 归因类型文案（取自 types 层，保证与下拉选项同源） */
function causeLabel(type: CauseTypeValue): string {
  return CauseTypeLabel[type] ?? CauseTypeLabel[CauseType.Undetermined]
}

/** 打开归因弹窗（表格行类型为宽松的 Record，此处收窄） */
function openCauseDialog(row: LooseRow): void {
  const item = row as unknown as CompareResultDto
  current.value = item
  causeForm.causeType = item.causeType ?? ''
  causeForm.causeNote = item.causeNote ?? ''
  causeVisible.value = true
}

/** 提交归因 */
async function submitCause(): Promise<void> {
  if (!causeFormRef.value || !current.value) return
  const valid = await causeFormRef.value.validate().catch(() => false)
  if (!valid) return

  causeSubmitting.value = true
  try {
    await submitCauseApi({
      id: current.value.id,
      causeType: causeForm.causeType as CauseTypeValue,
      causeNote: causeForm.causeNote,
      // 处理人必须是真实操作人；原来硬编码「当前用户」，归因记录无法追责。
      handledBy: userStore.displayName
    })
    ElMessage.success('归因提交成功')
    causeVisible.value = false
    await load()
  } catch (e) {
    ElMessage.error(e instanceof ApiError ? e.message : '归因提交失败')
  } finally {
    causeSubmitting.value = false
  }
}

onMounted(() => {
  void load()
  void loadAnalytics()
  void loadInsight()
})
</script>

<style scoped lang="scss">
.compare {
  &__summary {
    display: grid;
    grid-template-columns: repeat(4, 1fr);
    gap: 12px;
    margin-bottom: 16px;
  }

  &__summary-card {
    background: #fff;
    border-radius: 6px;
    padding: 14px 16px;
    box-shadow: 0 1px 4px rgba(0, 0, 0, 0.06);

    &__value {
      font-size: 24px;
      font-weight: 700;
      line-height: 1.2;
    }

    &__label {
      margin-top: 4px;
      font-size: 12px;
      color: #909399;
    }
  }

  &__header-actions {
    display: flex;
    align-items: center;
    gap: 8px;
  }

  &__analytics-header {
    display: flex;
    align-items: center;
    justify-content: space-between;
  }

  &__analytics-kpis {
    display: grid;
    grid-template-columns: repeat(5, 1fr);
    gap: 12px;
    margin-bottom: 12px;

    > div {
      background: #f7f8fa;
      border-radius: 6px;
      padding: 10px 14px;
      display: flex;
      flex-direction: column;
    }

    b {
      font-size: 20px;
      line-height: 1.2;
      color: #1f2329;
    }

    span {
      font-size: 12px;
      color: #909399;
      margin-top: 2px;
    }
  }

  &__block-title {
    font-size: 13px;
    font-weight: 600;
    color: #1f2329;
    margin: 12px 0 8px;
  }

  &__chart {
    height: 260px;
    width: 100%;
  }

  &__dual {
    margin-bottom: 16px;
  }

  &__dual-actions {
    display: flex;
    align-items: center;
    gap: 8px;
  }

  &__dual-alert {
    margin-bottom: 12px;
  }

  &__dual-error {
    color: #d1242f;
  }

  &__dual-tag {
    margin-left: 6px;
  }

  &__dual-chart {
    margin-top: 8px;
  }

  &__dual-checks {
    margin-top: 12px;
  }

  &__missing {
    margin-top: 12px;
  }

  &__hint {
    font-size: 12px;
    color: #909399;
    line-height: 1.4;
    margin-top: 4px;
  }

  &__filter {
    margin-bottom: 4px;
  }

  &__pager {
    margin-top: 16px;
    justify-content: flex-end;
  }

  &__full {
    width: 100%;
  }
}

:deep(.compare-row--critical) {
  background-color: #fff1f0 !important;
}

:deep(.compare-row--major) {
  background-color: #fff7e6 !important;
}

:deep(.compare-row--minor) {
  background-color: #f4f4f5 !important;
}

.compare__deviation {
  &--severe {
    color: #d1242f;
    font-weight: 700;
  }

  &--warning {
    color: #d29922;
    font-weight: 600;
  }

  &--normal {
    color: #2ea043;
  }
}
</style>
