<!--
  智能建议中心
  Tab1 建议中心：把设备健康、补料风险、数据质量汇总为一条按优先级排序的清单（SignalR 实时 + 轮询兜底）
  Tab2 设备健康：M2 评分明细与扣分依据
  Tab3 补料预测：M3 未来 1~2 班缺料风险与补料建议

  重要边界：本页所有内容都是"建议 + 依据"，只读、不下发指令、不改台账。
  每条建议都展示置信度、数据时间与规则版本，做到可追溯、可复算。
-->
<template>
  <div class="sy-page intelligence">
    <div class="sy-page__header">
      <div>
        <div class="sy-page__title">智能建议中心</div>
        <div class="sy-page__desc">
          设备健康 · 补料预判 · 数据质量，按风险优先级排序
          <el-tag v-if="realtimeConnected" type="success" size="small" effect="plain">实时推送已连接</el-tag>
          <el-tag v-else type="info" size="small" effect="plain">轮询模式</el-tag>
        </div>
      </div>
      <div class="head-actions">
        <el-button :loading="loading" @click="loadAll">刷新</el-button>
      </div>
    </div>

    <el-alert type="info" :closable="false" class="intel-tip">
      <template #title>
        本页只提供建议，不自动改数据、不下发指令。每条建议的置信度、数据时间与规则版本均可见；
        预测类建议置信度低于确定性规则，请以现场核实为准。
      </template>
    </el-alert>

    <div class="stat-row">
      <el-card shadow="never" class="stat-card">
        <div class="stat-card__value" style="color: #d03050">{{ center?.criticalCount ?? 0 }}</div>
        <div class="stat-card__label">需处置（预警）</div>
      </el-card>
      <el-card shadow="never" class="stat-card">
        <div class="stat-card__value" style="color: #e6a23c">{{ center?.warningCount ?? 0 }}</div>
        <div class="stat-card__label">需关注</div>
      </el-card>
      <el-card shadow="never" class="stat-card">
        <div class="stat-card__value">{{ center?.totalCount ?? 0 }}</div>
        <div class="stat-card__label">建议总数</div>
      </el-card>
      <el-card shadow="never" class="stat-card">
        <div class="stat-card__value" style="font-size: 18px">{{ center?.codeVersion ?? '-' }}</div>
        <div class="stat-card__label">规则版本 {{ center?.ruleVersion ?? '' }}</div>
      </el-card>
    </div>

    <el-tabs v-model="activeTab" class="intel-tabs">
      <!-- ============ Tab1：建议中心 ============ -->
      <el-tab-pane label="建议中心" name="advices">
        <div v-if="!center || center.items.length === 0" class="sy-empty">
          <el-icon :size="28"><CircleCheck /></el-icon>
          <span>{{ loading ? '加载中…' : '当前没有需要处理的建议，数据状态良好' }}</span>
        </div>
        <div v-else class="advice-list">
          <el-card
            v-for="a in center.items"
            :key="a.id"
            shadow="never"
            class="advice-card"
            :class="`advice-card--${adviceLevelClass(a.level)}`"
          >
            <div class="advice-card__head">
              <el-tag :type="adviceTagType(a.level)" size="small" effect="dark">
                {{ adviceLevelText(a.level) }}
              </el-tag>
              <el-tag type="info" size="small" effect="plain">{{ a.categoryText }}</el-tag>
              <span class="advice-card__title">{{ a.title }}</span>
              <span class="advice-card__time">{{ formatFromNow(a.dataAt) }}</span>
            </div>
            <div class="advice-card__body">
              <div class="advice-card__detail">{{ a.detail }}</div>
              <div class="advice-card__suggestion">
                <span class="advice-card__label">建议动作</span>{{ a.suggestion }}
              </div>
              <el-collapse class="advice-card__evidence">
                <el-collapse-item :title="`判定依据（${a.evidence.length}）· 置信度 ${(a.confidence * 100).toFixed(0)}% · 规则 ${a.ruleVersion}`">
                  <ul>
                    <li v-for="(e, i) in a.evidence" :key="i">{{ e }}</li>
                  </ul>
                </el-collapse-item>
              </el-collapse>
            </div>
            <div v-if="a.route" class="advice-card__foot">
              <el-button link type="primary" size="small" @click="router.push(a.route!)">前往处理 →</el-button>
            </div>
          </el-card>
        </div>
      </el-tab-pane>

      <!-- ============ Tab2：设备健康 ============ -->
      <el-tab-pane label="设备健康" name="device">
        <div v-if="deviceHealth.length === 0" class="sy-empty">
          <span>{{ loading ? '加载中…' : '暂无设备健康数据' }}</span>
        </div>
        <el-table v-else :data="deviceHealth" border stripe size="small" v-loading="loading">
          <el-table-column prop="pileNo" label="堆号" width="100" />
          <el-table-column prop="pileType" label="物料" width="110" />
          <el-table-column label="健康分" width="100" align="center">
            <template #default="{ row }">
              <span :style="{ color: scoreColor(row.score), fontWeight: 600 }">{{ row.score }}</span>
            </template>
          </el-table-column>
          <el-table-column label="等级" width="90" align="center">
            <template #default="{ row }">
              <el-tag :type="levelTagType(row.level)" size="small">{{ levelText(row.level) }}</el-tag>
            </template>
          </el-table-column>
          <el-table-column prop="compareCount" label="对比次数" width="90" align="right" />
          <el-table-column prop="deviatedCount" label="偏差次数" width="90" align="right" />
          <el-table-column prop="consecutiveDays" label="连续同向(天)" width="110" align="right" />
          <el-table-column label="最大偏差率" width="110" align="right">
            <template #default="{ row }">{{ row.maxAbsDiffRate.toFixed(2) }}%</template>
          </el-table-column>
          <el-table-column prop="pendingAnomalyCount" label="异常待复核" width="100" align="right" />
          <el-table-column label="扣分依据" min-width="280">
            <template #default="{ row }">
              <span v-if="row.deductions.length === 0" class="sy-text-muted">无扣分</span>
              <span v-else>{{ row.deductions.join('；') }}</span>
            </template>
          </el-table-column>
        </el-table>
      </el-tab-pane>

      <!-- ============ Tab3：补料预测 ============ -->
      <el-tab-pane label="补料预测" name="forecast">
        <div class="forecast-head">
          <span>预测窗口：{{ forecast?.shiftCount ?? 2 }} 班 × {{ forecast?.hoursPerShift ?? 8 }} 小时</span>
          <span>消耗回溯：{{ forecast?.windowDays ?? 7 }} 天</span>
          <span class="sy-text-muted">规则 {{ forecast?.ruleVersion ?? '' }}</span>
        </div>
        <div v-if="forecastItems.length === 0" class="sy-empty">
          <span>{{ loading ? '加载中…' : '暂无补料预测数据' }}</span>
        </div>
        <el-table v-else :data="forecastItems" border stripe size="small" v-loading="loading">
          <el-table-column prop="pileNo" label="堆号" width="100" />
          <el-table-column prop="pileType" label="物料" width="110" />
          <el-table-column label="当前库存(t)" width="115" align="right">
            <template #default="{ row }">{{ fmt(row.currentTonnage) }}</template>
          </el-table-column>
          <el-table-column label="日均消耗(t/d)" width="120" align="right">
            <template #default="{ row }">{{ fmt(row.dailyConsumption) }}</template>
          </el-table-column>
          <el-table-column label="可支撑(天)" width="100" align="right">
            <template #default="{ row }">{{ row.availableDays === null ? '-' : row.availableDays.toFixed(1) }}</template>
          </el-table-column>
          <el-table-column label="预测消耗(t)" width="115" align="right">
            <template #default="{ row }">{{ fmt(row.forecastConsumption) }}</template>
          </el-table-column>
          <el-table-column label="计划来料(t)" width="115" align="right">
            <template #default="{ row }">{{ fmt(row.plannedInbound) }}</template>
          </el-table-column>
          <el-table-column label="期末预计(t)" width="115" align="right">
            <template #default="{ row }">
              <span :style="{ color: row.projectedTonnage < 0 ? '#d03050' : '' }">{{ fmt(row.projectedTonnage) }}</span>
            </template>
          </el-table-column>
          <el-table-column label="建议补料(t)" width="115" align="right">
            <template #default="{ row }">
              <span :style="{ color: row.suggestedRefillQty > 0 ? '#e6a23c' : '', fontWeight: 600 }">
                {{ row.suggestedRefillQty > 0 ? fmt(row.suggestedRefillQty) : '-' }}
              </span>
            </template>
          </el-table-column>
          <el-table-column label="等级" width="90" align="center">
            <template #default="{ row }">
              <el-tag :type="levelTagType(row.level)" size="small">{{ levelText(row.level) }}</el-tag>
            </template>
          </el-table-column>
          <el-table-column label="置信度" width="90" align="center">
            <template #default="{ row }">{{ (row.confidence * 100).toFixed(0) }}%</template>
          </el-table-column>
          <el-table-column label="依据" min-width="260">
            <template #default="{ row }">
              <el-popover placement="top" :width="380" trigger="click">
                <template #reference><el-button link type="primary" size="small">查看</el-button></template>
                <ul class="forecast-evidence"><li v-for="(e, i) in row.evidence" :key="i">{{ e }}</li></ul>
              </el-popover>
            </template>
          </el-table-column>
        </el-table>
      </el-tab-pane>
    </el-tabs>
  </div>
</template>

<script setup lang="ts">
import { onActivated, onBeforeUnmount, onDeactivated, onMounted, ref } from 'vue'
import { useRouter } from 'vue-router'
import { HubConnectionBuilder, HubConnection, type IHttpConnectionOptions } from '@microsoft/signalr'
import {
  fetchSmartAdvices,
  fetchDeviceHealth,
  fetchMaterialForecast
} from '@/api/intelligence'
import type {
  SmartAdviceCenter,
  DeviceHealthItem,
  RefillAdviceItem,
  MaterialForecast
} from '@/types/intelligence'
import { AdviceLevel, SIGNALR_ADVICE_METHOD } from '@/types/intelligence'
import { formatFromNow, formatTonnage as fmt } from '@/utils/format'

const router = useRouter()

const activeTab = ref('advices')
const loading = ref(false)
const center = ref<SmartAdviceCenter | null>(null)
const deviceHealth = ref<DeviceHealthItem[]>([])
const forecast = ref<MaterialForecast | null>(null)
const forecastItems = ref<RefillAdviceItem[]>([])
const realtimeConnected = ref(false)

let hubConnection: HubConnection | null = null
let pollTimer: number | null = null

/** 级别 → CSS 类 */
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

/** 设备/预测等级（字符串）展示 */
function levelTagType(level: string): 'danger' | 'warning' | 'success' | 'info' {
  if (level === 'critical') return 'danger'
  if (level === 'warning') return 'warning'
  if (level === 'healthy' || level === 'normal') return 'success'
  return 'info'
}

function levelText(level: string): string {
  const map: Record<string, string> = {
    critical: '预警', warning: '关注', normal: '正常', healthy: '健康', info: '提示'
  }
  return map[level] ?? level
}

function scoreColor(score: number): string {
  if (score < 60) return '#d03050'
  if (score < 80) return '#e6a23c'
  return '#18a058'
}

/** 加载建议中心（SignalR 推送与轮询共用） */
async function loadCenter(): Promise<void> {
  try {
    center.value = await fetchSmartAdvices()
  } catch {
    // 静默失败：保留上一次数据，避免页面闪烁
  }
}

async function loadDeviceHealth(): Promise<void> {
  try {
    deviceHealth.value = (await fetchDeviceHealth()).items ?? []
  } catch {
    deviceHealth.value = []
  }
}

async function loadForecast(): Promise<void> {
  try {
    forecast.value = await fetchMaterialForecast()
    forecastItems.value = forecast.value.items ?? []
  } catch {
    forecast.value = null
    forecastItems.value = []
  }
}

async function loadAll(): Promise<void> {
  loading.value = true
  try {
    await Promise.all([loadCenter(), loadDeviceHealth(), loadForecast()])
  } finally {
    loading.value = false
  }
}

/** 建立 SignalR 连接，接收服务端主动推送的建议中心 */
async function connectSignalR(): Promise<void> {
  const url = import.meta.env.VITE_WS_URL
  if (!url) return
  try {
    const options: IHttpConnectionOptions = {
      accessTokenFactory: () => localStorage.getItem('stockyard_token') ?? ''
    }
    hubConnection = new HubConnectionBuilder().withUrl(url, options).withAutomaticReconnect().build()
    // 载荷是建议中心对象本体（见后端 LedgerJobService），不是包了一层的信封
    hubConnection.on(SIGNALR_ADVICE_METHOD, (payload: SmartAdviceCenter) => {
      if (payload && Array.isArray(payload.items)) {
        center.value = payload
      }
    })
    await hubConnection.start()
    realtimeConnected.value = true
  } catch {
    realtimeConnected.value = false
  }
}

/** 轮询兜底（每 60 秒）：只刷新建议中心，明细页切换时手动刷新 */
function startPolling(): void {
  if (pollTimer !== null) window.clearInterval(pollTimer)
  pollTimer = window.setInterval(() => { void loadCenter() }, 60_000)
}

async function stopBackgroundWork(): Promise<void> {
  if (pollTimer !== null) {
    window.clearInterval(pollTimer)
    pollTimer = null
  }
  if (hubConnection) {
    try { await hubConnection.stop() } catch { /* 忽略关闭异常 */ }
    hubConnection = null
  }
  realtimeConnected.value = false
}

onMounted(async () => {
  await loadAll()
  await connectSignalR()
  startPolling()
})

onDeactivated(async () => { await stopBackgroundWork() })

onActivated(async () => {
  if (pollTimer !== null || hubConnection !== null) return
  await loadAll()
  await connectSignalR()
  startPolling()
})

onBeforeUnmount(async () => { await stopBackgroundWork() })
</script>

<style scoped>
.intel-tip { margin-bottom: 12px; }
.stat-row { display: flex; gap: 12px; margin-bottom: 12px; }
.stat-card { flex: 1; text-align: center; }
.stat-card__value { font-size: 26px; font-weight: 600; }
.stat-card__label { color: var(--el-text-color-secondary); font-size: 13px; margin-top: 4px; }
.intel-tabs { margin-top: 4px; }
.head-actions { display: flex; gap: 8px; }
.advice-list { display: flex; flex-direction: column; gap: 10px; }
.advice-card { border-left-width: 4px; }
.advice-card--critical { border-left-color: #d03050; }
.advice-card--warning { border-left-color: #e6a23c; }
.advice-card--info { border-left-color: #409eff; }
.advice-card__head { display: flex; align-items: center; gap: 8px; flex-wrap: wrap; }
.advice-card__title { font-weight: 600; font-size: 15px; }
.advice-card__time { margin-left: auto; color: var(--el-text-color-secondary); font-size: 12px; }
.advice-card__body { margin-top: 8px; }
.advice-card__detail { color: var(--el-text-color-regular); }
.advice-card__suggestion { margin-top: 6px; }
.advice-card__label { color: var(--el-text-color-secondary); margin-right: 8px; }
.advice-card__evidence { margin-top: 6px; }
.advice-card__evidence ul, .forecast-evidence ul { margin: 0; padding-left: 20px; }
.advice-card__evidence li, .forecast-evidence li { margin: 3px 0; font-size: 12px; }
.advice-card__foot { margin-top: 8px; text-align: right; }
.forecast-head { display: flex; gap: 20px; margin-bottom: 10px; font-size: 13px; color: var(--el-text-color-regular); }
</style>
