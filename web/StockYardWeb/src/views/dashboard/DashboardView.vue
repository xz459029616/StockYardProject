<!--
  看板首页
  顶部：物料预警卡片区（红色置顶）
  中部：作业进度表格（计划量 vs 实际量）
  下部：ECharts 折线图（近 7 日料堆库存趋势）
  预警数据：SignalR 实时订阅 + 60 秒轮询兜底
-->
<template>
  <div class="sy-page dashboard">
    <div class="sy-page__header">
      <div>
        <div class="sy-page__title">料场看板</div>
        <div class="sy-page__desc">
          实时物料预警、作业进度与库存趋势
          <el-tag v-if="alertStore.realtimeConnected" type="success" size="small" effect="plain">
            实时连接已建立
          </el-tag>
          <el-tag v-else type="info" size="small" effect="plain">轮询模式</el-tag>
        </div>
      </div>
      <el-button :loading="refreshing" @click="refreshAll">刷新</el-button>
    </div>

    <!-- 物料预警卡片区（红色置顶） -->
    <el-card shadow="never" class="sy-card">
      <template #header>
        <div class="dashboard__alert-header">
          <span>物料预警</span>
          <div class="dashboard__alert-actions">
            <!-- S1.6：把生效参数外显，现场能直接看到"为什么这堆报警" -->
            <el-tag v-if="alertConfig" type="info" size="small" effect="plain">
              红 ≤ {{ alertConfig.redDays }} 天 · 黄 ≤ {{ alertConfig.yellowDays }} 天 ·
              {{ alertConfig.overstockTonnage > 0 ? '料多 > ' + alertConfig.overstockTonnage + ' t' : '料多预警关闭' }}
            </el-tag>
            <el-tag v-if="alertStore.alertCount > 0" type="danger" size="small">
              共 {{ alertStore.alertCount }} 条预警
            </el-tag>
          </div>
        </div>
      </template>

      <!-- 空状态占位 -->
      <div v-if="filteredAlerts.length === 0" class="sy-empty">
        <el-icon :size="28"><CircleCheck /></el-icon>
        <span>{{ alertStore.loading ? '预警加载中…' : '暂无物料预警' }}</span>
      </div>

      <div v-else class="dashboard__alert-grid">
        <div
          v-for="alert in filteredAlerts"
          :key="alert.pileNo"
          class="dashboard__alert-card"
          :class="[`dashboard__alert-card--${levelClassName(alert.level)}`, ]"
        >
          <div class="dashboard__alert-card__head">
            <el-tag :type="levelTagType(alert.level)" size="small" effect="dark">
              {{ levelText(alert.level) }}
            </el-tag>
            <el-tag
              v-if="alert.alertType && alert.alertType !== 'normal'"
              size="small"
              effect="plain"
              type="warning"
            >
              {{ alert.alertType === 'overstock' ? '料多' : '缺料' }}
            </el-tag>
            <span class="dashboard__alert-card__time">{{ formatFromNow(alert.calculatedAt) }}</span>
          </div>
          <div class="dashboard__alert-card__title">{{ alert.pileNo }} · {{ alert.pileType }}</div>
          <div class="dashboard__alert-card__desc">{{ alert.reason }}</div>
          <div class="dashboard__alert-card__foot">
            <span>堆号：{{ alert.pileNo }}</span>
            <span>物料：{{ alert.pileType }}</span>
          </div>
        </div>
      </div>
    </el-card>

    <!-- 智能建议中心（M2/M3）：只展示最高优先级的前 3 条，点击卡片跳转完整页面 -->
    <el-card shadow="never" class="sy-card">
      <template #header>
        <div class="dashboard__alert-header">
          <span>智能建议中心</span>
          <div class="dashboard__alert-actions">
            <el-tag v-if="smartCriticalCount > 0" type="danger" size="small">
              {{ smartCriticalCount }} 条需处置
            </el-tag>
            <el-button link type="primary" @click="router.push('/intelligence')">
              查看全部建议 →
            </el-button>
          </div>
        </div>
      </template>

      <div v-if="topAdvices.length === 0" class="sy-empty">
        <el-icon :size="28"><MagicStick /></el-icon>
        <span>{{ refreshing ? '加载中…' : '暂无智能建议，数据状态良好' }}</span>
      </div>
      <div v-else class="dashboard__advice-grid">
        <div
          v-for="a in topAdvices"
          :key="a.id"
          class="dashboard__advice-card"
          :class="`dashboard__advice-card--${adviceLevelClass(a.level)}`"
          @click="router.push(a.route || '/intelligence')"
        >
          <div class="dashboard__advice-card__head">
            <el-tag :type="adviceTagType(a.level)" size="small" effect="dark">
              {{ adviceLevelText(a.level) }}
            </el-tag>
            <span class="dashboard__advice-card__cat">{{ a.categoryText }}</span>
          </div>
          <div class="dashboard__advice-card__title">{{ a.title }}</div>
          <div class="dashboard__advice-card__desc">{{ a.suggestion }}</div>
        </div>
      </div>
    </el-card>

    <!-- 作业进度表格 -->
    <el-card shadow="never" class="sy-card">
      <template #header>
        <div class="dashboard__alert-header">
          <span>作业进度</span>
          <el-button link type="primary" @click="router.push('/workorder')">查看全部</el-button>
        </div>
      </template>

      <div v-if="workOrders.length === 0" class="sy-empty">
        <el-icon :size="28"><Tickets /></el-icon>
        <span>{{ workOrderLoading ? '加载中…' : '暂无作业单' }}</span>
      </div>

      <el-table v-else :data="workOrders" border size="default" stripe>
        <el-table-column prop="orderNo" label="单号" min-width="140" />
        <el-table-column prop="workType" label="作业类型" min-width="100" />
        <el-table-column prop="pileNo" label="堆号" min-width="120" />
        <el-table-column prop="pileType" label="物料" min-width="110" />
        <el-table-column label="计划量 / 实际量" min-width="200">
          <template #default="{ row }">
            <div class="dashboard__progress">
              <el-progress
                :percentage="calcProgress(row.planTonnage, row.actualTonnage)"
                :stroke-width="14"
                :status="progressStatus(row.planTonnage, row.actualTonnage)"
                :format="(p: number) => `${p}%`"
              />
              <div class="dashboard__progress-text">
                {{ formatTonnage(row.actualTonnage) }} / {{ formatTonnage(row.planTonnage) }}
              </div>
            </div>
          </template>
        </el-table-column>
        <el-table-column label="状态" width="110" align="center">
          <template #default="{ row }">
            <el-tag :type="orderStatusType(row.status)" size="small">
              {{ orderStatusLabel(row.status) }}
            </el-tag>
          </template>
        </el-table-column>
      </el-table>
    </el-card>

    <!-- 近 7 日料堆库存趋势 -->
    <el-card shadow="never" class="sy-card">
      <template #header>
        <div class="dashboard__alert-header">
          <span>近 7 日料堆库存趋势</span>
        </div>
      </template>

      <div v-if="trendPoints.length === 0" class="sy-empty">
        <el-icon :size="28"><TrendCharts /></el-icon>
        <span>{{ trendLoading ? '加载中…' : '暂无库存趋势数据' }}</span>
      </div>

      <v-chart v-else class="dashboard__chart" :option="trendOption" autoresize />
    </el-card>
  </div>
</template>

<script setup lang="ts">
/**
 * 看板首页
 */
import { computed, onActivated, onBeforeUnmount, onDeactivated, onMounted, ref } from 'vue'
import { useRouter } from 'vue-router'
import { use } from 'echarts/core'
import { CanvasRenderer } from 'echarts/renderers'
import { LineChart } from 'echarts/charts'
import {
  GridComponent,
  LegendComponent,
  TitleComponent,
  TooltipComponent
} from 'echarts/components'
import VChart from 'vue-echarts'
import { ElMessage } from 'element-plus/es/components/message/index'
import { HubConnectionBuilder, HubConnection, type IHttpConnectionOptions } from '@microsoft/signalr'
import { useAlertStore } from '@/stores/alert'
import { fetchPileTrend } from '@/api/pile'
import { fetchAlertConfig } from '@/api/alert'
import { fetchSmartAdvices } from '@/api/intelligence'
import type { SmartAdvice } from '@/types/intelligence'
import { AdviceLevel } from '@/types/intelligence'
import { fetchWorkOrders } from '@/api/workorder'
import type { PileTrendPoint } from '@/api/pile'
import type { MaterialAlertConfig } from '@/types/analytics'
import type { WorkOrderViewDto } from '@/api/workorder'
import { WorkOrderStatusLabel } from '@/types/business'
import {
  AlertLevel,
  SIGNALR_ALERT_METHOD,
  type AlertLevelValue,
  type MaterialAlertDto
} from '@/types/business'
import { formatFromNow, formatTonnage } from '@/utils/format'

// ECharts 按需注册
use([CanvasRenderer, LineChart, GridComponent, TooltipComponent, LegendComponent, TitleComponent])

const router = useRouter()
const alertStore = useAlertStore()

/** 是否只看未读预警 */
/** 刷新中 */
const refreshing = ref(false)
/** 库存趋势数据 */
const trendPoints = ref<PileTrendPoint[]>([])
/** 趋势加载中 */
const trendLoading = ref(false)
/** 作业单列表 */
const workOrders = ref<WorkOrderViewDto[]>([])
/** 作业单加载中 */
const workOrderLoading = ref(false)
/** 当前生效的预警参数（S1.6，参数外显，避免黑盒判定） */
const alertConfig = ref<MaterialAlertConfig | null>(null)
/** 智能建议中心（M2/M3）前 3 条最高优先级建议 */
const topAdvices = ref<SmartAdvice[]>([])
/** 需处置建议条数 */
const smartCriticalCount = ref(0)

/** SignalR 连接实例 */
let hubConnection: HubConnection | null = null
/** 轮询定时器 */
let pollTimer: number | null = null

/** 过滤后的预警（红色置顶由 store 的 sortedAlerts 保证） */
const filteredAlerts = computed(() => alertStore.sortedAlerts)

/** 趋势折线图配置 */
const trendOption = computed(() => ({
  tooltip: { trigger: 'axis' },
  legend: { data: ['库存吨位', '库存体积'] },
  grid: { left: 50, right: 30, top: 40, bottom: 40 },
  xAxis: {
    type: 'category',
    data: trendPoints.value.map((p) => p.date),
    boundaryGap: false
  },
  yAxis: [
    { type: 'value', name: '吨', splitLine: { lineStyle: { type: 'dashed' } } },
    { type: 'value', name: 'm³', splitLine: { show: false } }
  ],
  series: [
    {
      name: '库存吨位',
      type: 'line',
      smooth: true,
      data: trendPoints.value.map((p) => p.tonnage),
      areaStyle: { opacity: 0.12 },
      itemStyle: { color: '#1f6feb' }
    },
    {
      name: '库存体积',
      type: 'line',
      smooth: true,
      yAxisIndex: 1,
      data: trendPoints.value.map((p) => p.volume),
      itemStyle: { color: '#2ea043' }
    }
  ]
}))

/** 预警级别对应的标签色 */
/** 级别 → CSS 类名 */
function levelClassName(level: AlertLevelValue): string {
  if (level === AlertLevel.Red) return 'red'
  if (level === AlertLevel.Yellow) return 'yellow'
  return 'normal'
}

/** 级别 → 中文文案 */
function levelText(level: AlertLevelValue): string {
  if (level === AlertLevel.Red) return '红色预警'
  if (level === AlertLevel.Yellow) return '黄色预警'
  return '库存充足'
}

function levelTagType(level: AlertLevelValue): 'danger' | 'warning' | 'info' {
  if (level === AlertLevel.Red) return 'danger'
  if (level === AlertLevel.Yellow) return 'warning'
  return 'info'
}

/** 智能建议级别展示（与建议中心一致） */
function adviceLevelClass(level: number): string {
  if (level === AdviceLevel.Critical) return 'critical'
  if (level === AdviceLevel.Warning) return 'warning'
  return 'info'
}
function adviceLevelText(level: number): string {
  if (level === AdviceLevel.Critical) return '预警'
  if (level === AdviceLevel.Warning) return '关注'
  return '提示'
}
function adviceTagType(level: number): 'danger' | 'warning' | 'info' {
  if (level === AdviceLevel.Critical) return 'danger'
  if (level === AdviceLevel.Warning) return 'warning'
  return 'info'
}

/** 作业进度百分比（最大 100） */
function calcProgress(plan: number, actual: number): number {
  if (!plan || plan <= 0) return 0
  return Math.min(100, Math.round((actual / plan) * 100))
}

/** 进度条状态：超额完成视为成功 */
function progressStatus(plan: number, actual: number): 'success' | 'exception' | undefined {
  if (!plan || plan <= 0) return undefined
  const rate = actual / plan
  if (rate >= 1) return 'success'
  return undefined
}

/** 作业单状态标签色 */
function orderStatusType(status: number): 'info' | 'warning' | 'primary' | 'success' | 'danger' {
  const map: Record<number, 'info' | 'warning' | 'primary' | 'success' | 'danger'> = {
    0: 'warning',
    1: 'primary',
    2: 'success',
    3: 'danger'
  }
  return map[status] ?? 'info'
}

/** 作业单状态文案 */
function orderStatusLabel(status: number): string {
  return WorkOrderStatusLabel[status] ?? '未知'
}

/** 标记预警已读 */
/** 加载库存趋势 */
async function loadTrend(): Promise<void> {
  trendLoading.value = true
  try {
    trendPoints.value = await fetchPileTrend(7)
  } catch {
    trendPoints.value = []
  } finally {
    trendLoading.value = false
  }
}

/** 加载作业单（只取作业中与待下发的少量数据） */
async function loadWorkOrders(): Promise<void> {
  workOrderLoading.value = true
  try {
    const page = await fetchWorkOrders({ page: 1, pageSize: 10 })
    workOrders.value = page.items ?? []
  } catch {
    workOrders.value = []
  } finally {
    workOrderLoading.value = false
  }
}

/** 加载当前生效的预警参数（S1.6） */
async function loadAlertConfig(): Promise<void> {
  try {
    alertConfig.value = await fetchAlertConfig()
  } catch {
    alertConfig.value = null
  }
}

/** 加载智能建议中心前 3 条（M2/M3） */
async function loadSmartAdvices(): Promise<void> {
  try {
    const center = await fetchSmartAdvices()
    topAdvices.value = (center.items ?? []).slice(0, 3)
    smartCriticalCount.value = center.criticalCount ?? 0
  } catch {
    topAdvices.value = []
    smartCriticalCount.value = 0
  }
}

/** 刷新全部数据 */
async function refreshAll(): Promise<void> {
  refreshing.value = true
  try {
    await Promise.all([
      alertStore.fetchAlerts(),
      loadAlertConfig(),
      loadSmartAdvices(),
      loadTrend(),
      loadWorkOrders()
    ])
    ElMessage.success('数据已刷新')
  } finally {
    refreshing.value = false
  }
}

/**
 * 建立 SignalR 连接订阅物料预警
 * 连接失败不阻塞页面，轮询兜底继续工作
 */
async function connectSignalR(): Promise<void> {
  const url = import.meta.env.VITE_WS_URL
  if (!url) return
  try {
    const options: IHttpConnectionOptions = {
      accessTokenFactory: () => localStorage.getItem('stockyard_token') ?? ''
    }
    hubConnection = new HubConnectionBuilder().withUrl(url, options).withAutomaticReconnect().build()
    // 方法名与载荷结构都必须与后端一致：
    // 后端推的是「预警数组本体」，不是包了一层 { alerts: [...] } 的对象。
    // 之前这里监听 'ReceiveAlert' 并按对象解构，两处都不匹配，
    // 结果是推送从未被接收过，页面却显示"实时连接已建立"。
    hubConnection.on(SIGNALR_ALERT_METHOD, (payload: unknown) => {
      const list = payload as MaterialAlertDto[]
      // 后端推的是整份预警列表：预警全部消除时会推空数组。
      // 旧写法要求 length > 0，导致最后一条预警清掉后，页面仍挂着过期的红色卡片，
      // 要等 60 秒轮询才刷新——实时通道等于失效。空数组必须同样接收以清空列表。
      if (Array.isArray(list)) {
        alertStore.pushFromSignalR(list)
      }
    })
    await hubConnection.start()
    alertStore.realtimeConnected = true
  } catch {
    alertStore.realtimeConnected = false
  }
}

/** 启动轮询兜底（每 60 秒） */
function startPolling(): void {
  if (pollTimer !== null) window.clearInterval(pollTimer)
  pollTimer = window.setInterval(() => {
    void alertStore.fetchAlerts()
    void loadSmartAdvices()
  }, 60_000)
}

/** 停止轮询与实时连接 */
async function stopBackgroundWork(): Promise<void> {
  if (pollTimer !== null) {
    window.clearInterval(pollTimer)
    pollTimer = null
  }
  if (hubConnection) {
    try {
      await hubConnection.stop()
    } catch {
      // 忽略关闭异常
    }
    hubConnection = null
  }
  alertStore.realtimeConnected = false
}

onMounted(async () => {
  await Promise.all([
    alertStore.fetchAlerts(),
    loadAlertConfig(),
    loadSmartAdvices(),
    loadTrend(),
    loadWorkOrders()
  ])
  await connectSignalR()
  startPolling()
})

/**
 * keep-alive 下切走时触发。
 *
 * <para>主布局用了 <keep-alive>，被缓存的组件切走时 <b>onBeforeUnmount 不会触发</b>，
 * 只有真正销毁时才触发。不用 onDeactivated 的话，离开看板后
 * 60 秒轮询与 SignalR 连接仍在后台空转。</para>
 */
onDeactivated(async () => {
  await stopBackgroundWork()
})

/** 从缓存恢复时重新拉数据并重连 */
onActivated(async () => {
  // 首次挂载时 onMounted 已经处理过，这里只在"从缓存恢复"时执行
  if (pollTimer !== null || hubConnection !== null) {
    return
  }
  await alertStore.fetchAlerts()
  await loadSmartAdvices()
  await connectSignalR()
  startPolling()
})

/** 组件真正销毁时兜底清理（onDeactivated 已处理大部分情况） */
onBeforeUnmount(async () => {
  await stopBackgroundWork()
})
</script>

<style scoped lang="scss">
@use '@/styles/variables' as *;

.dashboard {
  &__alert-header {
    display: flex;
    align-items: center;
    justify-content: space-between;
  }

  &__alert-actions {
    display: flex;
    align-items: center;
    gap: 12px;
  }

  &__alert-grid {
    display: grid;
    grid-template-columns: repeat(auto-fill, minmax(280px, 1fr));
    gap: 12px;
  }

  &__alert-card {
    border: 1px solid #ebeef5;
    border-left-width: 4px;
    border-radius: 6px;
    padding: 12px;
    background: #fff;
    transition: box-shadow 0.2s;

    &:hover {
      box-shadow: 0 2px 10px rgba(0, 0, 0, 0.08);
    }

    &--red {
      border-left-color: $sy-danger;
      background: #fff6f6;
    }

    &--yellow {
      border-left-color: $sy-warning;
      background: #fffdf3;
    }

    &--blue {
      border-left-color: $sy-info;
    }

    &.is-read {
      opacity: 0.62;
    }

    &__head {
      display: flex;
      align-items: center;
      justify-content: space-between;
      margin-bottom: 6px;
    }

    &__time {
      font-size: 12px;
      color: #909399;
    }

    &__title {
      font-size: 14px;
      font-weight: 600;
      color: #1f2329;
      margin-bottom: 4px;
    }

    &__desc {
      font-size: 12px;
      color: #606266;
      line-height: 1.5;
      min-height: 36px;
    }

    &__foot {
      display: flex;
      align-items: center;
      gap: 12px;
      margin-top: 8px;
      font-size: 12px;
      color: #909399;
    }
  }

  &__progress {
    &-text {
      font-size: 12px;
      color: #909399;
      margin-top: 4px;
    }
  }

  &__chart {
    height: 320px;
    width: 100%;
  }

  // 智能建议中心前 3 条
  &__advice-grid {
    display: grid;
    grid-template-columns: repeat(auto-fill, minmax(280px, 1fr));
    gap: 12px;
  }

  &__advice-card {
    border: 1px solid #ebeef5;
    border-left-width: 4px;
    border-radius: 6px;
    padding: 12px;
    background: #fff;
    cursor: pointer;
    transition: box-shadow 0.2s;

    &:hover { box-shadow: 0 2px 10px rgba(0, 0, 0, 0.08); }

    &--critical { border-left-color: $sy-danger; background: #fff6f6; }
    &--warning { border-left-color: $sy-warning; background: #fffdf3; }
    &--info { border-left-color: $sy-info; }

    &__head {
      display: flex;
      align-items: center;
      gap: 6px;
      margin-bottom: 6px;
    }

    &__cat {
      font-size: 12px;
      color: #909399;
    }

    &__title {
      font-weight: 600;
      font-size: 14px;
      margin-bottom: 4px;
    }

    &__desc {
      font-size: 12px;
      color: #606266;
      display: -webkit-box;
      -webkit-line-clamp: 2;
      -webkit-box-orient: vertical;
      overflow: hidden;
    }
  }
}
</style>
