<!--
  智能作业（3D 可视化料场）
  页面布局、深色工业配色与控件结构对齐原 LglcThreeJSViewer.Home/Index：
  头部标题 + 左侧料条网格 + 右侧 3D 画布与操作按钮 + 底部料条信息/系统状态/系统日志。
  在此基础上集成 PLC 方案分析自动定位、模拟料位下发与坐标核对。
-->
<template>
  <div class="smart-op">
    <div class="smart-op__loading" v-if="modelLoading">
      <div class="smart-op__spinner"></div>
      <div class="smart-op__loading-text">正在加载 3D 模型…</div>
    </div>

    <!-- 主内容：移除原版大标题，将空间等比让给 3D 画布 -->
    <div class="smart-op__main">
      <!-- 左侧料条列表 -->
      <div class="smart-op__left">
        <div class="smart-op__panel">
          <h3>料条列表</h3>
          <div class="smart-op__material-grid">
            <div
              v-for="m in materials"
              :key="m.id"
              class="smart-op__material-item"
              :class="{ 'is-selected': selectedMaterialId === m.id }"
              @click="selectMaterial(m.id)"
            >
              <div class="smart-op__material-color" :style="{ backgroundColor: m.color }"></div>
              <div class="smart-op__material-name">{{ m.name }}</div>
              <div class="smart-op__material-volume">{{ m.volume.toFixed(0) }} m³</div>
            </div>
          </div>
        </div>

        <!-- PLC 方案分析与自动定位（放左栏，不遮挡 3D 画布；与原版放在画布外的做法一致） -->
        <div class="smart-op__panel smart-op__analysis-float">
          <div class="smart-op__analysis-title">
            <span>{{ isRealPlcTarget ? 'PLC 目标定位与方案分析' : 'PLC 目标定位与方案分析（按料堆解析）' }}</span>
            <span v-if="displayAnalysis.targetPile" class="smart-op__pile-tag">{{ displayAnalysis.targetPile.pileCode }}</span>
          </div>
          <div v-if="displayAnalysis.targetPile" class="smart-op__analysis-body">
            <div class="smart-op__analysis-row">
              <span>目标料堆</span>
              <strong>{{ displayAnalysis.targetPile.pileName }}（{{ displayAnalysis.targetPile.barCode }}跨）</strong>
            </div>
            <div class="smart-op__analysis-row">
              <span>机号 / 模式</span>
              <strong>{{ displayAnalysis.targetPile.currentMachine }}号机 · {{ displayAnalysis.operationType }}</strong>
            </div>
            <div class="smart-op__analysis-row">
              <span>PLC 料位 / 回转角</span>
              <strong>{{ displayAnalysis.position }} · {{ angleSignText }}</strong>
            </div>
            <div class="smart-op__analysis-text">{{ displayAnalysis.analysisResult }}</div>
            <div class="smart-op__analysis-recommend">{{ displayAnalysis.recommendation }}</div>
            <div class="smart-op__analysis-plc">{{ displayAnalysis.plcStatus }}</div>
            <div class="smart-op__analysis-actions">
              <button
                class="smart-op__btn smart-op__btn--green"
                :disabled="!isRealPlcTarget || !displayAnalysis.isNormalOperation || !displayAnalysis.historyRecord || submitting"
                @click="pushHistoryData"
              >
                采用历史数据下发
              </button>
              <button class="smart-op__btn" @click="locateTargetPile">重新定位</button>
            </div>
          </div>
          <div v-else class="smart-op__analysis-empty">{{ displayAnalysis.analysisResult || '等待 PLC 下发指定料位号' }}</div>
        </div>
      </div>

      <!-- 右侧 3D 展示与操作 -->
      <div class="smart-op__right">
        <div class="smart-op__canvas-container">
          <div ref="canvasRef" class="smart-op__canvas"></div>

          <!-- 精简运行状态条（替代原版大标题） -->
          <div class="smart-op__status-bar">
            <span class="smart-op__badge" :class="status.simulation ? 'is-warn' : 'is-ok'">
              {{ status.simulation ? '仿真模式' : 'PLC 联机' }}
            </span>
            <span class="smart-op__badge">{{ status.pileDataSource || '加载中' }}</span>
            <button class="smart-op__btn smart-op__btn--orange smart-op__btn--sm" :disabled="loading" @click="loadAll">
              刷新
            </button>
          </div>

          <!-- 点击数据浮层（原版 #clickDataDisplay） -->
          <div v-if="lastCoords" class="smart-op__click-data">
            <div class="smart-op__click-title">点击坐标</div>
            <div>料堆：{{ lastPileNumber }}</div>
            <div>走行：{{ lastCoords.position.toFixed(2) }} m</div>
            <div>回转：{{ lastCoords.rotationAngle.toFixed(2) }}°</div>
            <div>俯仰：{{ lastCoords.pitchAngle.toFixed(2) }}°</div>
          </div>

        </div>

        <!-- 3D 控制面板（保留原版五个按钮并集成智能作业操作） -->
        <div class="smart-op__control">
          <div class="smart-op__control-buttons">
            <button class="smart-op__btn" @click="viewer?.resetView()">重置视图</button>
            <button class="smart-op__btn" @click="viewer?.zoom(0.8)">放大</button>
            <button class="smart-op__btn" @click="viewer?.zoom(1.25)">缩小</button>
            <button class="smart-op__btn smart-op__btn--purple" @click="toggleGrid">切换网格</button>
            <button class="smart-op__btn smart-op__btn--orange" :disabled="loading" @click="loadAll">刷新</button>
          </div>
          <!-- 机号/作业/PLC料位仅按当前料条对应的 PLC 方案分析结果显示，不提供人工选择 -->
          <div class="smart-op__control-buttons smart-op__control-buttons--smart">
            <span class="smart-op__readonly">
              <label class="smart-op__label">机号</label>
              <strong>{{ displayAnalysis.success && analysisMachineNo ? `${analysisMachineNo}号机` : '--' }}</strong>
            </span>
            <span class="smart-op__readonly">
              <label class="smart-op__label">作业</label>
              <strong>{{ displayAnalysis.success && analysisOperationType ? analysisOperationType : '--' }}</strong>
            </span>
            <span class="smart-op__readonly">
              <label class="smart-op__label">PLC料位</label>
              <strong>{{ analysisPosition > 0 ? analysisPosition : '--' }}</strong>
            </span>
            <label class="smart-op__check">
              <input type="checkbox" v-model="showBoundaries" @change="toggleBoundaries" /> 边界线
            </label>
            <button class="smart-op__btn smart-op__btn--green" :disabled="submitting" @click="simulateSignal">
              模拟PLC下发并定位
            </button>
          </div>
        </div>
      </div>
    </div>

    <!-- 底部信息区域 -->
    <div class="smart-op__bottom">
      <div class="smart-op__panel smart-op__info">
        <h3>料条信息</h3>
        <div class="smart-op__pile-tabs">
          <button
            v-for="pile in currentMaterial?.piles || []"
            :key="pile.number"
            class="smart-op__pile-tab"
            :class="{ 'is-active': selectedPileNumber === pile.number }"
            @click="focusPile(pile.number)"
          >
            {{ pile.number }}
          </button>
        </div>
        <div class="smart-op__info-grid">
          <div class="smart-op__info-item">
            <span class="smart-op__info-label">当前料条</span>
            <span class="smart-op__info-value">{{ currentMaterial?.name || '--' }}</span>
          </div>
          <div class="smart-op__info-item">
            <span class="smart-op__info-label">料条编码</span>
            <span class="smart-op__info-value">{{ currentMaterial?.barCode || '--' }}</span>
          </div>
          <div class="smart-op__info-item">
            <span class="smart-op__info-label">总体积</span>
            <span class="smart-op__info-value">{{ (currentMaterial?.volume || 0).toFixed(0) }} m³</span>
          </div>
          <div class="smart-op__info-item">
            <span class="smart-op__info-label">总重量</span>
            <span class="smart-op__info-value">{{ (currentMaterial?.weight || 0).toFixed(0) }} 吨</span>
          </div>
        </div>
      </div>

      <div class="smart-op__panel smart-op__status">
        <h3>系统状态</h3>
        <div class="smart-op__status-grid">
          <div class="smart-op__status-item">
            <span class="smart-op__status-label">料条总数</span>
            <span class="smart-op__status-value">{{ materials.length }}</span>
          </div>
          <div class="smart-op__status-item">
            <span class="smart-op__status-label">总体积</span>
            <span class="smart-op__status-value">{{ totalVolume.toFixed(0) }} m³</span>
          </div>
          <div class="smart-op__status-item">
            <span class="smart-op__status-label">总重量</span>
            <span class="smart-op__status-value">{{ totalWeight.toFixed(0) }} 吨</span>
          </div>
          <div class="smart-op__status-item">
            <span class="smart-op__status-label">更新时间</span>
            <span class="smart-op__status-value">{{ updateTime }}</span>
          </div>
        </div>
      </div>

      <div class="smart-op__panel smart-op__log">
        <div class="smart-op__log-header">
          <h3>系统日志</h3>
          <button class="smart-op__clear" @click="logs = []">清空日志</button>
        </div>
        <div class="smart-op__log-container">
          <div v-for="(item, i) in logs" :key="i" class="smart-op__log-entry" :class="`is-${item.level}`">
            <span class="smart-op__log-time">{{ item.time }}</span>
            <span class="smart-op__log-content">{{ item.text }}</span>
          </div>
          <div v-if="!logs.length" class="smart-op__log-empty">暂无日志</div>
        </div>
      </div>
    </div>

    <!-- 双击料堆参数确认弹窗（深色，与原版 modal-box 风格一致） -->
    <div v-if="paramDialogVisible" class="smart-op__modal-overlay" @click.self="paramDialogVisible = false">
      <div class="smart-op__modal-box">
        <div class="smart-op__modal-header">
          <span class="smart-op__modal-icon">⚙️</span>
          <h3>堆料参数设置</h3>
          <button class="smart-op__modal-close" @click="paramDialogVisible = false">×</button>
        </div>
        <div class="smart-op__modal-body" v-if="pendingClick">
          <p>请确认料堆参数，如需调整请输入回转结束角度：</p>
          <div class="smart-op__modal-data">
            <div class="smart-op__data-row"><span>目标料堆</span><span>{{ pendingClick.pile.pileName }}（{{ pendingClick.pile.pileNumber }}）</span></div>
            <div class="smart-op__data-row"><span>大机 / 作业</span><span>{{ pendingClick.machineNo }}号机 · {{ activeOperationType }}</span></div>
            <div class="smart-op__data-row"><span>起始走行</span><span>{{ pendingClick.start.position.toFixed(2) }} m</span></div>
            <div class="smart-op__data-row"><span>起始回转</span><span>{{ pendingClick.start.rotationAngle.toFixed(2) }}°</span></div>
            <div class="smart-op__data-row"><span>起始俯仰</span><span>{{ pendingClick.start.pitchAngle.toFixed(2) }}°</span></div>
          </div>
          <div class="smart-op__modal-input">
            <label>输入回转结束角度（度）：</label>
            <input v-model.number="endAngle" type="number" step="0.1" @keyup.enter="confirmSendClick" />
            <span>（回车确认）</span>
          </div>
        </div>
        <div class="smart-op__modal-footer">
          <button class="smart-op__btn modal-btn--cancel" @click="paramDialogVisible = false">取消</button>
          <button class="smart-op__btn modal-btn--confirm" :disabled="submitting" @click="confirmSendClick">
            确定
          </button>
        </div>
      </div>
    </div>

    <!-- 发送数据确认弹窗（与原版 customConfirmModal 一致） -->
    <div v-if="confirmDialogVisible && pendingPayload" class="smart-op__modal-overlay" @click.self="confirmDialogVisible = false">
      <div class="smart-op__modal-box">
        <div class="smart-op__modal-header">
          <span class="smart-op__modal-icon">📤</span>
          <h3>发送数据确认</h3>
          <button class="smart-op__modal-close" @click="confirmDialogVisible = false">×</button>
        </div>
        <div class="smart-op__modal-body">
          <p>确定要将以下双点作业参数发送到后台吗？</p>
          <div class="smart-op__modal-data">
            <div class="smart-op__data-row"><span>目标料堆</span><span>{{ pendingPayload.pileName }}（{{ pendingPayload.pileCode }}）</span></div>
            <div class="smart-op__data-row"><span>大机 / 作业</span><span>{{ pendingPayload.machineNo }}号机 · {{ pendingPayload.operationType }}</span></div>
            <div class="smart-op__data-row"><span>起点 走行/回转/俯仰</span><span>{{ pendingPayload.x.toFixed(2) }}m / {{ pendingPayload.y.toFixed(2) }}° / {{ pendingPayload.z.toFixed(2) }}°</span></div>
            <div class="smart-op__data-row"><span>终点 走行/回转/俯仰</span><span>{{ (pendingPayload.point2X ?? 0).toFixed(2) }}m / {{ (pendingPayload.point2Y ?? 0).toFixed(2) }}° / {{ (pendingPayload.point2Z ?? 0).toFixed(2) }}°</span></div>
            <div class="smart-op__data-row"><span>实际位置</span><span>{{ pendingPayload.actualPosition.toFixed(2) }}m</span></div>
          </div>
        </div>
        <div class="smart-op__modal-footer">
          <button class="smart-op__btn modal-btn--cancel" @click="confirmDialogVisible = false">取消</button>
          <button class="smart-op__btn modal-btn--confirm" :disabled="submitting" @click="sendConfirmedPayload">
            确定发送
          </button>
        </div>
      </div>
    </div>
  </div>
</template>

<script setup lang="ts">
import { computed, nextTick, onActivated, onBeforeUnmount, onDeactivated, onMounted, reactive, ref } from 'vue'
import { ElMessage } from 'element-plus/es/components/message/index'
import {
  fetchSmartAnalysisResult,
  fetchSmartLatestTargetPile,
  fetchSmartMachineConfig,
  fetchSmartMaterials,
  fetchSmartOperationStatus,
  fetchSmartPileAnalysis,
  submitSmartPileClick,
  submitSmartPilePlcSignal
} from '@/api/smartOperation'
import { SmartStockyardViewer, type SmartPickEvent } from '@/three/SmartStockyardViewer'
import {
  SMART_MACHINE_PARAMS,
  calcActualPosition,
  calcOperationCoords,
  getDefaultEndAngle,
  getMachineCenter3D,
  getRotationSign,
  resolveMachineForStrip,
  verifyClickPosition,
  type BoundsLike
} from '@/three/smartOperationGeometry'
import type {
  SmartMachineConfig,
  SmartMaterial,
  SmartOperationAnalysis,
  SmartOperationCoords,
  SmartOperationStatus,
  SmartPileClickPayload,
  SmartPilePosition
} from '@/types/smartOperation'

interface PendingClick {
  pile: SmartPilePosition
  point: { x: number; y: number; z: number }
  start: SmartOperationCoords
  config: SmartMachineConfig | null
  machineNo: string
  angleSign: number
}

interface LogItem {
  time: string
  text: string
  level: 'info' | 'success' | 'warning' | 'error'
}

const canvasRef = ref<HTMLDivElement>()
const viewer = ref<SmartStockyardViewer | null>(null)
const loading = ref(false)
const modelLoading = ref(false)
const submitting = ref(false)
const materials = ref<SmartMaterial[]>([])
const selectedMaterialId = ref(2)
const showBoundaries = ref(true)
const showGrid = ref(true)
const selectedPileNumber = ref('')
const pendingFocusPile = ref('')
const lastPileNumber = ref('')
const stockyardLength = ref(500)
const lastCoords = ref<SmartOperationCoords | null>(null)
const paramDialogVisible = ref(false)
const confirmDialogVisible = ref(false)
const pendingClick = ref<PendingClick | null>(null)
const pendingPayload = ref<SmartPileClickPayload | null>(null)
const endAngle = ref(20)
const modelBounds = ref<BoundsLike>({ min: { x: 0, y: 0, z: 0 }, max: { x: 1, y: 1, z: 1 } })
const logs = ref<LogItem[]>([])
const updateTime = ref('--:--:--')
const status = reactive<SmartOperationStatus>({
  simulation: true,
  redisAvailable: false,
  plcConfigured: false,
  thirdPartyAvailable: false,
  pileDataSource: '',
  timestamp: ''
})
const analysis = ref<SmartOperationAnalysis>({
  success: false,
  analysisResult: '等待 PLC 下发指定料位号',
  recommendation: '',
  isNormalOperation: false,
  machineNo: '',
  operationType: '',
  position: 0,
  targetPile: null,
  historyRecord: null,
  plcStatus: '',
  updatedAt: ''
})
const pileAnalysis = ref<SmartOperationAnalysis | null>(null)
let pileAnalysisSeq = 0

const currentMaterial = computed(() => materials.value.find((m) => m.id === selectedMaterialId.value))
const isRealPlcTarget = computed(() => {
  const plc = analysis.value
  const resolved = pileAnalysis.value
  const barCode = currentMaterial.value?.barCode
  return Boolean(
    plc.success && plc.targetPile && barCode &&
    plc.targetPile.barCode === barCode &&
    resolved && resolved.machineNo === plc.machineNo && resolved.position === plc.position
  )
})
const displayAnalysis = computed<SmartOperationAnalysis>(() =>
  isRealPlcTarget.value ? analysis.value : (pileAnalysis.value ?? analysis.value)
)

const analysisMachineNo = computed(() => {
  const current = displayAnalysis.value
  return current.success ? (current.targetPile?.currentMachine || current.machineNo || '') : ''
})
const analysisOperationType = computed(() => {
  const raw = displayAnalysis.value.operationType || displayAnalysis.value.targetPile?.operationType || ''
  if (raw.includes('取料')) return '取料'
  if (raw.includes('堆料')) return '堆料'
  return ''
})
const analysisPosition = computed(() => (displayAnalysis.value.success ? displayAnalysis.value.position || 0 : 0))
const angleSignText = computed(() => {
  const barCode = displayAnalysis.value.targetPile?.barCode
  if (!analysisMachineNo.value || !barCode) return '--'
  return getRotationSign(analysisMachineNo.value, barCode) > 0 ? '正角（+）' : '负角（-）'
})
const activeMachineNo = computed(() =>
  analysisMachineNo.value || resolveMachineForStrip(currentMaterial.value?.barCode || '')
)
const activeOperationType = computed<'堆料' | '取料'>(() =>
  analysisOperationType.value === '取料' ? '取料' : '堆料'
)

const totalVolume = computed(() => materials.value.reduce((sum, m) => sum + m.volume, 0))
const totalWeight = computed(() => materials.value.reduce((sum, m) => sum + m.weight, 0))

function pileBarCode(pile: SmartPilePosition): string {
  return pile.materialName.replace('跨料条', '')
}

function addLog(text: string, level: LogItem['level'] = 'info'): void {
  logs.value.unshift({ time: new Date().toLocaleTimeString('zh-CN', { hour12: false }), text, level })
  if (logs.value.length > 100) logs.value.length = 100
}

async function loadAll(): Promise<void> {
  loading.value = true
  try {
    const [materialResult, statusResult, analysisResult] = await Promise.all([
      fetchSmartMaterials(),
      fetchSmartOperationStatus(),
      fetchSmartLatestTargetPile()
    ])
    materials.value = materialResult.materials
    stockyardLength.value = materialResult.stockyardLength || 500
    Object.assign(status, statusResult)
    analysis.value = analysisResult
    updateTime.value = new Date().toLocaleTimeString('zh-CN', { hour12: false })

    if (analysisResult.targetPile?.materialId) {
      selectedMaterialId.value = analysisResult.targetPile.materialId
    } else if (!selectedMaterialId.value) {
      selectedMaterialId.value = materials.value[0]?.id ?? 1
    }
    selectedPileNumber.value = analysisResult.targetPile?.pileCode ||
      materials.value.find((m) => m.id === selectedMaterialId.value)?.piles[0]?.number || ''
    await refreshPileAnalysis(selectedPileNumber.value)

    await nextTick()
    const material = currentMaterial.value
    if (!material) {
      throw new Error('料条数据为空，无法加载默认模型')
    }
    modelLoading.value = true
    try {
      await viewer.value?.loadMaterial(material, stockyardLength.value)
    } finally {
      modelLoading.value = false
    }
    if (analysisResult.targetPile?.pileCode) {
      locateTargetPile()
    }
    addLog(`已加载 ${materials.value.length} 条料条与 ${material.modelFile} 模型，数据来源：${status.pileDataSource}`, 'success')
  } catch (error) {
    addLog(`初始化智能作业失败：${String(error)}`, 'error')
    ElMessage.error('智能作业数据加载失败')
  } finally {
    loading.value = false
  }
}

async function refreshPileAnalysis(pileCode: string): Promise<SmartOperationAnalysis | null> {
  if (!pileCode) return null
  const seq = ++pileAnalysisSeq
  try {
    const result = await fetchSmartPileAnalysis(pileCode)
    // 快速切换料堆/料条时丢弃过期响应，避免旧料堆分析覆盖当前选择
    if (seq !== pileAnalysisSeq) return null
    pileAnalysis.value = result
    return result
  } catch (error) {
    if (seq === pileAnalysisSeq) {
      addLog(`料堆 ${pileCode} 方案分析加载失败：${String(error)}`, 'warning')
    }
    return null
  }
}

async function selectMaterial(id: number): Promise<void> {
  if (id === selectedMaterialId.value && viewer.value) return
  selectedMaterialId.value = id
  const material = currentMaterial.value
  if (!material || !viewer.value) return
  modelLoading.value = true
  pendingFocusPile.value = ''
  lastCoords.value = null
  // 切换料条后保留同序号料堆；否则默认该料条首个料堆，保证按料堆分析始终有对应目标
  const targetPileNumber = material.piles.some((p) => p.number === selectedPileNumber.value)
    ? selectedPileNumber.value
    : (material.piles[0]?.number ?? '')
  selectedPileNumber.value = targetPileNumber
  try {
    const [, resolved] = await Promise.all([
      viewer.value.loadMaterial(material, stockyardLength.value),
      refreshPileAnalysis(targetPileNumber)
    ])
    // 模型加载期间用户可能已点选了其他料堆，加载完成后补做 3D 聚焦
    const pending = pendingFocusPile.value
    pendingFocusPile.value = ''
    if (pending && material.piles.some((p) => p.number === pending)) {
      viewer.value.focusOnPile(pending)
    }
    addLog(
      `已切换到 ${material.name}（${material.modelFile}）` +
      (resolved?.success ? `，料堆 ${resolved.targetPile?.pileCode} · ${resolved.targetPile?.currentMachine}号机 · 料位 ${resolved.position} · ${angleSignText.value}` : ''),
      'info'
    )
  } finally {
    modelLoading.value = false
  }
}

function toggleBoundaries(): void {
  viewer.value?.setBoundaryVisible(showBoundaries.value)
}

function toggleGrid(): void {
  showGrid.value = !showGrid.value
  viewer.value?.setGridVisible(showGrid.value)
}

function focusPile(pileNumber: string): void {
  const found = viewer.value?.focusOnPile(pileNumber)
  selectedPileNumber.value = pileNumber
  if (!found) {
    if (modelLoading.value) {
      // 料堆标签由当前料条数据立即渲染，但 3D 料堆位置需等模型加载完成
      pendingFocusPile.value = pileNumber
      void refreshPileAnalysis(pileNumber)
      addLog(`已选择料堆 ${pileNumber}，3D 模型加载完成后将自动聚焦`, 'info')
    } else {
      ElMessage.warning(`未找到料堆 ${pileNumber}`)
    }
    return
  }
  void refreshPileAnalysis(found.pileId)
  addLog(`已聚焦料堆 ${found.pileName}，正在加载该料堆方案分析`, 'info')
}

function locateTargetPile(): void {
  const code = displayAnalysis.value.targetPile?.pileCode
  if (!code) return
  const found = viewer.value?.focusOnPile(code)
  if (found) {
    selectedPileNumber.value = found.pileNumber
    addLog(`已自动定位到 PLC 下发目标料堆 ${found.pileName}`, 'success')
  } else {
    addLog(`当前料条未找到目标料堆 ${code}，请切换到对应料条`, 'warning')
  }
}

function pitchLimitsOf(config: SmartMachineConfig | null): { min: number; max: number } | undefined {
  if (!config) return undefined
  return { min: config.mixPitchAngle, max: config.maxPitchAngle }
}

/** 按大机配置俯仰限位钳制计算结果，避免定点堆配置上限较窄时误拦截正常选点 */
function clampPitch(
  coords: SmartOperationCoords,
  limits?: { min: number; max: number }
): SmartOperationCoords {
  if (!limits) return coords
  const low = Math.min(limits.min, limits.max)
  const high = Math.max(limits.min, limits.max)
  return { ...coords, pitchAngle: Number(Math.max(low, Math.min(high, coords.pitchAngle)).toFixed(2)) }
}

async function handlePick(event: SmartPickEvent): Promise<void> {
  const barCode = pileBarCode(event.pile)
  const machineNo = resolveMachineForStrip(barCode, activeMachineNo.value)
  const machine = SMART_MACHINE_PARAMS[machineNo]
  if (!machine) return

  // 回转角正负严格按「机号 + 料条上下区」规则，结束角与中心点始终同侧
  const angleSign = getRotationSign(machineNo, barCode)
  const isStacking = activeOperationType.value === '堆料'
  const config = await loadMachineConfig(event.pile, machineNo)
  const rawEndAngle = config
    ? (isStacking ? config.stackingEndAngle : config.reclaimingEndAngle)
    : getDefaultEndAngle(machineNo, barCode, isStacking)
  endAngle.value = angleSign * Math.abs(rawEndAngle)
  const effectiveEndAngle = endAngle.value

  const actual = calcActualPosition(event.point, event.pile)
  const centerActual = actual + machine.armLength + machine.offset
  const center = getMachineCenter3D(centerActual, event.pile, machine, effectiveEndAngle, angleSign)
  const coords = clampPitch(
    calcOperationCoords(event.point, event.pile, effectiveEndAngle, center, isStacking, machine, modelBounds.value, angleSign),
    pitchLimitsOf(config)
  )
  const error = verifyClickPosition(
    event.pile, coords, actual, effectiveEndAngle, machine, pitchLimitsOf(config), angleSign
  )

  lastCoords.value = coords
  lastPileNumber.value = event.pile.pileNumber
  selectedPileNumber.value = event.pile.pileNumber
  void refreshPileAnalysis(event.pile.pileNumber)
  viewer.value?.setClickMarker(event.point)
  viewer.value?.setMachineCenterMarker(center, coords)

  if (!event.isDoubleClick) {
    if (error) {
      addLog(`单击坐标提示：${error}`, 'warning')
    } else {
      addLog(`单击 ${event.pile.pileNumber}：机号 ${machineNo}，走行 ${coords.position.toFixed(2)}m，回转 ${coords.rotationAngle.toFixed(2)}°，俯仰 ${coords.pitchAngle.toFixed(2)}°`, 'info')
    }
    return
  }

  if (error) {
    addLog(`坐标核对未通过：${error}`, 'error')
    ElMessage.warning(error)
    return
  }

  pendingClick.value = { pile: event.pile, point: event.point, start: coords, config, machineNo, angleSign }
  paramDialogVisible.value = true
}

async function loadMachineConfig(pile: SmartPilePosition, machineNo: string): Promise<SmartMachineConfig | null> {
  try {
    return await fetchSmartMachineConfig(machineNo, pileBarCode(pile), pile.materialType)
  } catch {
    return null
  }
}

async function confirmSendClick(): Promise<void> {
  const pending = pendingClick.value
  if (!pending) return

  const machine = SMART_MACHINE_PARAMS[pending.machineNo]
  if (!machine) return
  const isStacking = activeOperationType.value === '堆料'
  const effectiveEndAngle = pending.angleSign * Math.abs(endAngle.value)
  endAngle.value = effectiveEndAngle
  const actual = calcActualPosition(pending.point, pending.pile)
  const centerActual = actual + machine.armLength + machine.offset
  const center = getMachineCenter3D(centerActual, pending.pile, machine, effectiveEndAngle, pending.angleSign)
  const start = clampPitch(
    calcOperationCoords(
      pending.point, pending.pile, effectiveEndAngle, center, isStacking, machine, modelBounds.value, pending.angleSign
    ),
    pitchLimitsOf(pending.config)
  )
  const verifyError = verifyClickPosition(
    pending.pile, start, actual, effectiveEndAngle, machine, pitchLimitsOf(pending.config), pending.angleSign
  )
  if (verifyError) {
    addLog(`坐标核对未通过：${verifyError}`, 'error')
    ElMessage.warning(verifyError)
    return
  }

  // 与sendTwoPointsData一致：第二点为「同走行位置 + 结束回转角 + 同俯仰角」
  const payload: SmartPileClickPayload = {
    materialId: pending.pile.materialId,
    materialName: pending.pile.materialName,
    pileCode: pending.pile.pileNumber,
    pileName: pending.pile.pileName,
    machineNo: pending.machineNo,
    operationType: activeOperationType.value,
    start: pending.pile.start,
    end: pending.pile.end,
    x: start.position,
    y: start.rotationAngle,
    z: start.pitchAngle,
    actualPosition: actual,
    point2X: start.position,
    point2Y: effectiveEndAngle,
    point2Z: start.pitchAngle,
    clickTime: new Date().toISOString(),
    useHistoryData: false
  }

  pendingPayload.value = payload
  paramDialogVisible.value = false
  confirmDialogVisible.value = true
}

async function sendConfirmedPayload(): Promise<void> {
  const payload = pendingPayload.value
  if (!payload) return

  submitting.value = true
  try {
    const result = await submitSmartPileClick(payload)
    addLog(result.message, 'success')
    ElMessage.success(result.message)
    confirmDialogVisible.value = false
    pendingPayload.value = null
    pendingClick.value = null
    analysis.value = await fetchSmartAnalysisResult()
  } catch (error) {
    const message = error instanceof Error ? error.message : '下发失败'
    addLog(`3D 点击下发失败：${message}`, 'error')
    ElMessage.error(message)
  } finally {
    submitting.value = false
  }
}

async function pushHistoryData(): Promise<void> {
  const target = analysis.value.targetPile
  if (!target) return
  const record = analysis.value.historyRecord
  const payload: SmartPileClickPayload = {
    materialId: target.materialId,
    materialName: '',
    pileCode: target.pileCode,
    pileName: target.pileName,
    machineNo: target.currentMachine,
    operationType: activeOperationType.value,
    start: target.startStation,
    end: target.endStation,
    x: record?.xPosition ?? 0,
    y: record?.startAngle ?? 0,
    z: record?.zPosition ?? 0,
    actualPosition: record?.xPosition ?? 0,
    point2Y: record?.endAngle ?? 0,
    clickTime: new Date().toISOString(),
    useHistoryData: true
  }
  submitting.value = true
  try {
    const result = await submitSmartPileClick(payload)
    addLog(result.message, 'success')
    ElMessage.success(result.message)
    analysis.value = await fetchSmartAnalysisResult()
  } catch (error) {
    addLog(`历史数据下发失败：${String(error)}`, 'error')
    ElMessage.error('历史数据下发失败')
  } finally {
    submitting.value = false
  }
}

async function simulateSignal(): Promise<void> {
  const pileCode = selectedPileNumber.value || currentMaterial.value?.piles[0]?.number || ''
  if (!pileCode) {
    ElMessage.warning('请先选择料堆')
    return
  }
  submitting.value = true
  try {
    const result = await submitSmartPilePlcSignal(pileCode)
    analysis.value = result
    selectedPileNumber.value = result.targetPile?.pileCode || pileCode
    addLog(
      `模拟 PLC 下发：${result.machineNo}号机 料位 ${result.position}（${result.operationType}）→ ${result.targetPile?.pileName || ''}：${result.analysisResult}`,
      'success'
    )

    if (result.targetPile?.materialId && result.targetPile.materialId !== selectedMaterialId.value) {
      await selectMaterial(result.targetPile.materialId)
    } else {
      await refreshPileAnalysis(selectedPileNumber.value)
    }
    if (result.targetPile?.pileCode) {
      locateTargetPile()
    }
  } catch (error) {
    addLog(`模拟 PLC 下发失败：${String(error)}`, 'error')
    ElMessage.error('模拟下发失败，请检查机号与料位号')
  } finally {
    submitting.value = false
  }
}

onMounted(async () => {
  if (!canvasRef.value) return
  viewer.value = new SmartStockyardViewer(canvasRef.value, {
    onPick: (event) => { void handlePick(event) },
    onLoaded: (_positions, bounds) => {
      // 俯仰角映射依赖真实模型高度，必须用归一化后的包围盒更新，而非保留默认 1m 占位值
      modelBounds.value = bounds
      addLog(
        `3D 模型加载完成，场景尺寸 ${(bounds.max.x - bounds.min.x).toFixed(1)} × ${(bounds.max.y - bounds.min.y).toFixed(1)} × ${(bounds.max.z - bounds.min.z).toFixed(1)} m`,
        'success'
      )
    },
    onError: (message) => {
      modelLoading.value = false
      addLog(message, 'error')
      ElMessage.error(message)
    }
  })
  await loadAll()
})

onActivated(() => viewer.value?.resume())
onDeactivated(() => viewer.value?.pause())
onBeforeUnmount(() => {
  viewer.value?.dispose()
  viewer.value = null
})
</script>

<style scoped lang="scss">
/* 深色工业风：完整还原原版 Index.cshtml 的配色与区块结构 */
.smart-op {
  display: flex;
  flex-direction: column;
  height: calc(100vh - 56px);
  min-height: 0;
  width: 100%;
  padding: 8px;
  gap: 8px;
  overflow: hidden;
  font-family: 'Microsoft YaHei', 'Segoe UI', sans-serif;
  background: linear-gradient(135deg, #0a0a0f 0%, #1a1a2e 100%);
  color: #e0e0e0;

  ::-webkit-scrollbar {
    width: 8px;
    height: 8px;
  }
  ::-webkit-scrollbar-track {
    background: rgba(30, 30, 50, 0.5);
    border-radius: 4px;
  }
  ::-webkit-scrollbar-thumb {
    background: #4dabf7;
    border-radius: 4px;
  }

  &__loading {
    position: fixed;
    inset: 0;
    z-index: 9999;
    background: rgba(10, 10, 15, 0.9);
    display: flex;
    flex-direction: column;
    align-items: center;
    justify-content: center;
    backdrop-filter: blur(5px);
  }
  &__spinner {
    width: 60px;
    height: 60px;
    border: 4px solid rgba(77, 171, 247, 0.3);
    border-top-color: #4dabf7;
    border-radius: 50%;
    animation: smart-spin 1s linear infinite;
    margin-bottom: 20px;
  }
  &__loading-text {
    color: #4dabf7;
    font-size: 18px;
  }

  &__status-bar {
    position: absolute;
    top: 10px;
    right: 10px;
    display: flex;
    align-items: center;
    gap: 8px;
    z-index: 12;
  }
  &__badge {
    padding: 4px 10px;
    border-radius: 4px;
    font-size: 12px;
    color: #90caf9;
    background: rgba(77, 171, 247, 0.12);
    border: 1px solid rgba(77, 171, 247, 0.25);

    &.is-warn {
      color: #ffb74d;
      background: rgba(255, 152, 0, 0.12);
      border-color: rgba(255, 152, 0, 0.3);
    }
    &.is-ok {
      color: #81c784;
      background: rgba(76, 175, 80, 0.12);
      border-color: rgba(76, 175, 80, 0.3);
    }
  }

  &__main {
    display: flex;
    flex: 1;
    gap: 10px;
    min-height: 0;
  }
  &__left {
    flex: 0 0 320px;
    display: flex;
    flex-direction: column;
    gap: 10px;
    min-height: 0;

    > .smart-op__panel:first-child {
      height: auto;
      flex: 0 1 auto;
      max-height: 50%;
      overflow-y: auto;
    }
  }
  &__right {
    flex: 1;
    display: flex;
    flex-direction: column;
    gap: 10px;
    min-width: 0;
    min-height: 0;
  }
  &__panel {
    background: #141423;
    border-radius: 12px;
    padding: 15px;
    box-shadow: 0 8px 32px rgba(0, 0, 0, 0.3);
    border: 1px solid rgba(77, 171, 247, 0.2);
    height: 100%;
    overflow-y: auto;

    h3 {
      color: #4dabf7;
      margin-bottom: 12px;
      padding-bottom: 8px;
      border-bottom: 2px solid rgba(77, 171, 247, 0.3);
      font-size: 18px;
    }
  }
  &__material-grid {
    display: grid;
    grid-template-columns: repeat(auto-fill, minmax(130px, 1fr));
    gap: 8px;
  }
  &__material-item {
    background: rgba(30, 30, 50, 0.8);
    border-radius: 8px;
    padding: 8px;
    cursor: pointer;
    border: 2px solid transparent;
    transition: all 0.3s ease;

    &:hover {
      transform: translateY(-2px);
      border-color: #4dabf7;
    }
    &.is-selected {
      border-color: #ff9800;
      background: rgba(255, 152, 0, 0.1);
    }
  }
  &__material-color {
    width: 100%;
    height: 44px;
    border-radius: 6px;
    margin-bottom: 6px;
  }
  &__material-name {
    font-weight: bold;
    font-size: 14px;
    margin-bottom: 4px;
    color: #fff;
  }
  &__material-volume {
    font-size: 12px;
    color: #90caf9;
  }

  &__canvas-container {
    flex: 1;
    position: relative;
    background: rgba(10, 10, 15, 0.95);
    border-radius: 12px;
    overflow: hidden;
    box-shadow: 0 8px 32px rgba(0, 0, 0, 0.4);
    border: 1px solid rgba(77, 171, 247, 0.3);
    min-height: 0;
  }
  &__canvas {
    width: 100%;
    height: 100%;
  }
  &__click-data {
    position: absolute;
    top: 50px;
    right: 10px;
    background: rgba(0, 0, 0, 0.85);
    border: 2px solid #4caf50;
    border-radius: 8px;
    padding: 12px 15px;
    font-size: 13px;
    line-height: 1.7;
    z-index: 10;
    pointer-events: none;
  }
  &__click-title {
    font-weight: bold;
    color: #4caf50;
    margin-bottom: 4px;
  }
  &__analysis-float {
    flex: 1 1 0;
    min-height: 110px;
    overflow-y: auto;
    background: #141423;
    border: 1px solid rgba(77, 171, 247, 0.2);
    border-left: 4px solid #4caf50;
    border-radius: 12px;
    padding: 12px 14px;
    font-size: 13px;
    box-shadow: 0 8px 32px rgba(0, 0, 0, 0.3);
  }
  &__analysis-title {
    display: flex;
    flex-wrap: wrap;
    align-items: center;
    justify-content: space-between;
    gap: 6px;
    font-weight: bold;
    font-size: 13px;
    color: #4dabf7;
    padding-bottom: 8px;
    margin-bottom: 8px;
    border-bottom: 1px solid rgba(77, 171, 247, 0.25);
  }
  &__pile-tag {
    color: #ffb74d;
    font-size: 12px;
  }
  &__analysis-body {
    display: flex;
    flex-direction: column;
    gap: 7px;
  }
  &__analysis-row {
    display: flex;
    justify-content: space-between;
    gap: 6px;
    color: #90caf9;

    strong {
      color: #fff;
      font-weight: 500;
      text-align: right;
    }
  }
  &__analysis-text {
    color: #e0e0e0;
    line-height: 1.6;
  }
  &__analysis-recommend {
    padding: 6px 8px;
    border-radius: 4px;
    background: rgba(255, 152, 0, 0.12);
    color: #ffb74d;
    line-height: 1.5;
  }
  &__analysis-plc {
    padding: 6px 8px;
    border-radius: 4px;
    background: rgba(76, 175, 80, 0.12);
    color: #81c784;
    line-height: 1.5;
  }
  &__analysis-empty {
    color: #90caf9;
    line-height: 1.5;
  }
  &__analysis-actions {
    display: flex;
    gap: 8px;
  }

  &__control {
    background: rgba(20, 20, 35, 0.95);
    border-radius: 12px;
    padding: 8px 12px;
    box-shadow: 0 8px 32px rgba(0, 0, 0, 0.3);
    border: 1px solid rgba(77, 171, 247, 0.2);
    flex-shrink: 0;
    display: flex;
    flex-direction: column;
    gap: 6px;
  }
  &__control-buttons {
    display: flex;
    gap: 8px;
    justify-content: center;
    align-items: center;
    flex-wrap: wrap;
  }
  &__control-buttons--smart {
    padding-top: 6px;
    border-top: 1px solid rgba(77, 171, 247, 0.15);
  }
  &__btn {
    background: linear-gradient(135deg, #4dabf7 0%, #2196f3 100%);
    color: #fff;
    border: none;
    padding: 6px 13px;
    border-radius: 8px;
    cursor: pointer;
    font-size: 13px;
    font-weight: 500;
    transition: all 0.3s ease;

    &:hover:not(:disabled) {
      transform: translateY(-2px);
      box-shadow: 0 5px 15px rgba(77, 171, 247, 0.4);
    }
    &:disabled {
      opacity: 0.45;
      cursor: not-allowed;
    }
    &--orange {
      background: linear-gradient(135deg, #ff9800 0%, #f57c00 100%);
    }
    &--purple {
      background: linear-gradient(135deg, #9c27b0 0%, #7b1fa2 100%);
    }
    &--green {
      background: linear-gradient(135deg, #4caf50 0%, #388e3c 100%);
    }
    &--sm {
      padding: 4px 10px;
      font-size: 12px;
    }
  }
  &__label,
  &__check {
    color: #90caf9;
    font-size: 13px;
  }
  &__check {
    display: inline-flex;
    align-items: center;
    gap: 4px;
    cursor: pointer;
  }
  &__readonly {
    display: inline-flex;
    align-items: center;
    gap: 6px;
    padding: 5px 10px;
    border-radius: 6px;
    background: rgba(77, 171, 247, 0.08);
    border: 1px solid rgba(77, 171, 247, 0.2);

    strong {
      color: #fff;
      font-size: 13px;
      font-weight: 600;
    }
  }

  &__bottom {
    display: flex;
    gap: 10px;
    height: 250px;
    flex-shrink: 0;

    > .smart-op__panel {
      flex: 1 1 0;
      min-width: 0;
      padding: 12px 15px;
      overflow: hidden;
      display: flex;
      flex-direction: column;

      h3 {
        margin-bottom: 8px;
        padding-bottom: 6px;
        font-size: 16px;
      }
    }
  }
  &__pile-tabs {
    display: flex;
    flex-wrap: wrap;
    gap: 5px;
    margin-bottom: 8px;
  }
  &__pile-tab {
    background: rgba(30, 30, 50, 0.8);
    color: #90caf9;
    border: 1px solid rgba(77, 171, 247, 0.25);
    border-radius: 4px;
    padding: 3px 8px;
    font-size: 12px;
    cursor: pointer;

    &.is-active {
      background: rgba(255, 152, 0, 0.2);
      border-color: #ff9800;
      color: #ffb74d;
    }
  }
  &__info-grid,
  &__status-grid {
    display: grid;
    grid-template-columns: repeat(2, 1fr);
    gap: 10px;
  }
  &__info-item,
  &__status-item {
    display: flex;
    flex-direction: column;
    gap: 4px;
  }
  &__info-label,
  &__status-label {
    font-size: 12px;
    color: #90caf9;
  }
  &__info-value,
  &__status-value {
    font-size: 16px;
    font-weight: bold;
    color: #fff;
  }
  &__log-header {
    display: flex;
    justify-content: space-between;
    align-items: center;
    margin-bottom: 8px;
    padding-bottom: 6px;
    border-bottom: 2px solid rgba(77, 171, 247, 0.3);
    flex-shrink: 0;

    h3 {
      margin: 0;
      padding: 0;
      border: none;
      font-size: 16px;
    }
  }
  &__clear {
    background: none;
    border: 1px solid #4dabf7;
    color: #4dabf7;
    padding: 5px 10px;
    border-radius: 4px;
    cursor: pointer;
    font-size: 12px;
  }
  &__log-container {
    flex: 1;
    min-height: 0;
    overflow-y: auto;
    font-family: 'Consolas', 'Monaco', monospace;
    font-size: 12px;
    background: rgba(10, 10, 15, 0.5);
    border-radius: 6px;
    padding: 8px;
  }
  &__log-entry {
    padding: 5px 8px;
    margin-bottom: 4px;
    border-radius: 4px;
    border-left: 3px solid #4dabf7;
    background: rgba(30, 30, 50, 0.5);
    word-break: break-all;

    &.is-success { border-left-color: #4caf50; background: rgba(76, 175, 80, 0.1); }
    &.is-warning { border-left-color: #ff9800; background: rgba(255, 152, 0, 0.1); }
    &.is-error { border-left-color: #f44336; background: rgba(244, 67, 54, 0.1); }
  }
  &__log-time {
    color: #90caf9;
    font-size: 10px;
    margin-right: 8px;
  }
  &__log-empty {
    color: #6e7781;
    text-align: center;
    padding-top: 20px;
  }

  &__modal-overlay {
    position: fixed;
    inset: 0;
    background: rgba(0, 0, 0, 0.6);
    backdrop-filter: blur(4px);
    z-index: 9998;
  }
  &__modal-box {
    position: fixed;
    top: 50%;
    left: 50%;
    transform: translate(-50%, -50%);
    background: #1e1e2f;
    border: 1px solid #4dabf7;
    border-radius: 16px;
    box-shadow: 0 20px 60px rgba(0, 0, 0, 0.8);
    width: 520px;
    max-width: 95vw;
    z-index: 9999;
  }
  &__modal-header {
    display: flex;
    align-items: center;
    padding: 16px 20px;
    border-bottom: 1px solid #2a2a3e;
    background: rgba(77, 171, 247, 0.08);
    border-radius: 16px 16px 0 0;

    h3 {
      flex: 1;
      margin: 0;
      font-size: 18px;
      color: #4dabf7;
    }
  }
  &__modal-icon {
    font-size: 24px;
    margin-right: 12px;
  }
  &__modal-close {
    background: none;
    border: none;
    color: #888;
    font-size: 28px;
    cursor: pointer;
  }
  &__modal-body {
    padding: 20px;
    font-size: 14px;
    line-height: 1.7;
  }
  &__modal-data {
    background: rgba(0, 0, 0, 0.3);
    border-radius: 8px;
    padding: 12px;
    border-left: 3px solid #4caf50;
  }
  &__data-row {
    display: flex;
    justify-content: space-between;
    color: #b0bec5;
  }
  &__modal-input {
    margin-top: 14px;
    color: #90caf9;

    input {
      background: #2a2a3e;
      border: 1px solid #4dabf7;
      color: #fff;
      padding: 5px;
      border-radius: 4px;
      width: 100px;
      margin: 0 6px;
    }
    span {
      color: #aaa;
    }
  }
  &__modal-footer {
    display: flex;
    justify-content: flex-end;
    gap: 10px;
    padding: 14px 20px;
    border-top: 1px solid #2a2a3e;
  }
}

@keyframes smart-spin {
  to { transform: rotate(360deg); }
}
</style>
