<!--
  标定页面骨架（替代原 WPF 标定页）
  左：料堆选择  中：标定画布占位（三维点云渲染区）  右：标定结果表单
  业务硬约束：提交后必须区分显示「标定完成」与「入库完成」两个状态
  开发调试：断网模拟开关，失败时进入本地队列并提示"标定已保存，入库待重试"
-->
<template>
  <div class="sy-page calibration">
    <div class="sy-page__header">
      <div>
        <div class="sy-page__title">料堆标定</div>
        <div class="sy-page__desc">选择料堆 → 三维点云渲染标定 → 提交标定结果</div>
      </div>
      <div class="calibration__header-actions">
        <!-- 断网模拟开关（仅开发调试用） -->
        <el-tooltip content="开发调试用：模拟网络中断，提交失败时进入本地队列" placement="bottom">
          <el-switch v-model="offlineSimulate" active-text="断网模拟" />
        </el-tooltip>
        <el-switch
          v-model="pickMode"
          active-text="边界拾取"
          @change="onPickModeChange"
        />
        <el-button size="small" plain @click="loadSampleCloud">载入样例点云</el-button>
        <el-button size="small" plain @click="fillMockBoundary">模拟边界</el-button>
        <el-button size="small" plain @click="openBatchDialog">批量上传</el-button>
        <el-button :loading="submitting" @click="onSubmit">提交标定</el-button>
      </div>
    </div>

    <div class="calibration__body">
      <!-- 左侧：料堆选择 -->
      <el-card shadow="never" class="sy-card calibration__panel calibration__panel--left">
        <template #header>料堆选择</template>
        <el-form label-position="top">
          <el-form-item label="关键字">
            <el-input
              v-model="pileKeyword"
              placeholder="堆号 / 物料"
              clearable
              @keyup.enter="loadPiles"
              @clear="loadPiles"
            />
          </el-form-item>
          <el-form-item label="料堆">
            <el-select
              v-model="form.pileNo"
              placeholder="请选择料堆"
              filterable
              :loading="pileLoading"
              class="calibration__select"
              @change="onPileChange"
            >
              <el-option
                v-for="p in piles"
                :key="p.pileNo"
                :label="`${p.pileNo}（${p.pileType}）`"
                :value="p.pileNo"
              >
                <div class="calibration__option">
                  <span>{{ p.pileNo }}</span>
                  <span class="sy-text-muted">{{ p.pileType }}</span>
                </div>
              </el-option>
            </el-select>
            <div v-if="piles.length === 0 && !pileLoading" class="sy-text-muted calibration__tip">
              暂无可标定料堆
            </div>
          </el-form-item>
          <el-form-item label="料堆类型">
            <el-input v-model="form.pileType" placeholder="随料堆带出，可修改" />
          </el-form-item>
        </el-form>

        <!-- 最近一次标定信息 -->
        <el-descriptions v-if="latestCalibration" :column="1" size="small" border>
          <el-descriptions-item label="标定版本">{{ latestCalibration.calibVer }}</el-descriptions-item>
          <el-descriptions-item label="体积">
            {{ formatNumber(latestCalibration.volume) }} m³
          </el-descriptions-item>
          <el-descriptions-item label="吨位">
            {{ formatNumber(latestCalibration.tonnage, 3) }} t
          </el-descriptions-item>
          <el-descriptions-item label="标定人">{{ latestCalibration.operator }}</el-descriptions-item>
          <el-descriptions-item label="更新时间">
            {{ formatDateTime(latestCalibration.updatedAt) }}
          </el-descriptions-item>
        </el-descriptions>
      </el-card>

      <!-- 中间：标定画布占位区 -->
      <el-card shadow="never" class="sy-card calibration__panel calibration__panel--center">
        <template #header>
          <div class="calibration__canvas-header">
            <span>标定画布</span>
            <el-tag type="info" size="small" effect="plain">Three.js 集成预留</el-tag>
          </div>
        </template>

        <!-- 三维点云渲染区：边界拾取模式下的操作提示 -->
        <div ref="canvasRef" class="calibration__canvas">
          <div v-if="cloudLoading" class="calibration__canvas-overlay">
            <el-progress :percentage="cloudProgress" :stroke-width="3" style="width: 60%" />
            <p class="sy-text-muted">{{ cloudProgressText }}</p>
          </div>
          <div v-else-if="!cloudLoaded" class="calibration__canvas-overlay">
            <el-empty description="尚未载入点云">
              <template #default>
                <div class="calibration__canvas-hint">
                  <p class="sy-text-muted">选择料堆后载入其点云文件，或使用样例点云联调。</p>
                  <el-button size="small" type="primary" plain @click="loadSampleCloud">
                    载入样例点云（20 万点）
                  </el-button>
                </div>
              </template>
            </el-empty>
          </div>
          <div v-else-if="pickMode" class="calibration__canvas-tip">
            边界拾取模式：依次点击料堆边缘的地面点，已拾取 {{ pickedPoints.length }} 个点
            <el-button link type="primary" size="small" @click="clearPicked">清除</el-button>
          </div>
        </div>

        <!-- 本地离线队列 -->
        <el-alert
          v-if="queue.length > 0"
          class="calibration__queue"
          type="warning"
          :closable="false"
          show-icon
        >
          <template #title>
            本地待重试队列：{{ queue.length }} 条
          </template>
          <div class="calibration__queue-list">
            <div v-for="item in queue" :key="item.id" class="calibration__queue-item">
              <span>{{ item.payload.pileNo }}</span>
              <span class="sy-text-muted">{{ formatDateTime(item.queuedAt) }}</span>
              <el-button link type="primary" size="small" @click="retryQueueItem(item.id)">重试</el-button>
              <el-button link type="danger" size="small" @click="removeQueueItem(item.id)">移除</el-button>
            </div>
          </div>
        </el-alert>
      </el-card>

      <!-- 右侧：标定结果表单 -->
      <el-card shadow="never" class="sy-card calibration__panel calibration__panel--right">
        <template #header>标定结果</template>

        <el-form ref="formRef" :model="form" :rules="rules" label-position="top">
          <el-form-item label="体积（m³）" prop="volume">
            <el-input-number
              v-model="form.volume"
              :min="0"
              :precision="2"
              :step="1"
              controls-position="right"
              class="calibration__full"
            />
          </el-form-item>

          <el-form-item label="吨位（t）" prop="tonnage">
            <el-input-number
              v-model="form.tonnage"
              :min="0"
              :precision="3"
              :step="1"
              controls-position="right"
              class="calibration__full"
            />
          </el-form-item>

          <el-form-item label="边界参数（JSON）" prop="boundaryParamsJson">
            <el-input
              v-model="form.boundaryParamsJson"
              type="textarea"
              :rows="5"
              placeholder='{"points":[[x,y,z], ...]}'
            />
            <div class="sy-text-muted calibration__tip">边界拾取结果将以 JSON 形式提交</div>
          </el-form-item>

          <el-form-item label="点云路径" prop="cloudPath">
            <el-input v-model="form.cloudPath" placeholder="点云文件存储路径 / key" />
          </el-form-item>

          <el-form-item label="标定版本" prop="calibVer">
            <el-input v-model="form.calibVer" placeholder="如 V1.0.0" />
          </el-form-item>

          <el-form-item label="操作人" prop="operator">
            <el-input v-model="form.operator" placeholder="现场作业人员" />
          </el-form-item>
        </el-form>

        <!-- 提交结果状态：区分「标定完成」与「入库完成」 -->
        <el-alert
          v-if="submitState"
          class="calibration__result"
          :type="submitState.type"
          :title="submitState.title"
          :description="submitState.description"
          show-icon
          :closable="false"
        />

        <!-- 状态标签展示 -->
        <div v-if="submitState" class="calibration__status-tags">
          <el-tag :type="submitState.calibrated ? 'success' : 'danger'" effect="dark">
            标定{{ submitState.calibrated ? '完成' : '失败' }}
          </el-tag>
          <el-tag :type="submitState.posted ? 'success' : 'warning'" effect="dark">
            入库{{ submitState.posted ? '完成' : '未完成' }}
          </el-tag>
        </div>

        <el-button
          v-if="submitState && submitState.calibrated && !submitState.posted"
          class="calibration__retry-post"
          type="warning"
          :loading="retryingPost"
          @click="onRetryPost"
        >
          入库重试
        </el-button>
      </el-card>
    </div>

    <!-- 批量上传：第三方一次提交多条标定记录 -->
    <el-dialog
      v-model="batchDialogVisible"
      class="batch__dialog"
      width="1040px"
      top="4vh"
      destroy-on-close
    >
      <template #header>
        <div class="batch__title">
          <div class="batch__title-main">标定批量上传</div>
          <div class="batch__title-sub">一次提交多条，逐条入库并保留服务端版本号</div>
        </div>
      </template>

      <el-alert
        class="batch__notice"
        type="info"
        :closable="false"
        show-icon
        title="同堆同 ScanNo 视为重传，会自动跳过；不同料堆可以共用同一 ScanNo。"
      >
        <template #default>
          后端逐条入库并保留版本号生成、台账更新、指令配对和异常检测；单条失败不影响整批。
        </template>
      </el-alert>

      <div class="batch__toolbar">
        <div class="batch__toolbar-left">
          <el-button size="small" type="primary" plain @click="addBatchRow">新增一行</el-button>
          <el-button size="small" plain @click="resetBatchRows">重置</el-button>
        </div>
        <div class="batch__toolbar-right">
          <span class="batch__count-label">当前批次</span>
          <span class="batch__count-value">{{ batchRows.length }}</span>
          <span class="batch__count-total">/ 500 条</span>
        </div>
      </div>

      <el-table :data="batchRows" size="small" border stripe max-height="360" class="batch__table">
        <el-table-column type="index" label="#" width="50" align="center" />
        <el-table-column label="料堆" width="180">
          <template #default="{ row }">
            <el-select v-model="row.pileNo" filterable placeholder="选择料堆" class="batch__cell">
              <el-option
                v-for="p in piles"
                :key="p.pileNo"
                :label="`${p.pileNo}（${p.pileType}）`"
                :value="p.pileNo"
              />
            </el-select>
          </template>
        </el-table-column>
        <el-table-column label="ScanNo" width="150">
          <template #default="{ row }">
            <el-input v-model="row.scanNo" placeholder="扫描单号" class="batch__cell" />
          </template>
        </el-table-column>
        <el-table-column label="体积 m³" width="130">
          <template #default="{ row }">
            <el-input-number
              v-model="row.volume"
              :min="0"
              :precision="2"
              :controls="false"
              class="batch__cell"
            />
          </template>
        </el-table-column>
        <el-table-column label="吨位 t" width="130">
          <template #default="{ row }">
            <el-input-number
              v-model="row.tonnage"
              :min="0"
              :precision="3"
              :controls="false"
              class="batch__cell"
            />
          </template>
        </el-table-column>
        <el-table-column label="操作人" width="130">
          <template #default="{ row }">
            <el-input v-model="row.operatorId" placeholder="工号" class="batch__cell" />
          </template>
        </el-table-column>
        <el-table-column label="点云路径" min-width="180">
          <template #default="{ row }">
            <el-input v-model="row.cloudPath" placeholder="可选" class="batch__cell" />
          </template>
        </el-table-column>
        <el-table-column label="操作" width="70" fixed="right" align="center">
          <template #default="{ $index }">
            <el-button
              link
              type="danger"
              size="small"
              :disabled="batchRows.length === 1"
              @click="removeBatchRow($index)"
            >
              删除
            </el-button>
          </template>
        </el-table-column>
      </el-table>

      <div class="batch__hint">
        <span class="batch__hint-dot"></span>
        边界参数沿用当前单条表单；需要不同边界时请先逐条标定。
      </div>

      <div v-if="batchResult" class="batch__result">
        <div class="batch__stats">
          <div class="batch__stat batch__stat--total">
            <span class="batch__stat-label">提交</span>
            <strong class="batch__stat-value">{{ batchResult.submitted }}</strong>
          </div>
          <div class="batch__stat batch__stat--ok">
            <span class="batch__stat-label">成功</span>
            <strong class="batch__stat-value">{{ batchResult.accepted }}</strong>
          </div>
          <div class="batch__stat batch__stat--dup">
            <span class="batch__stat-label">重复</span>
            <strong class="batch__stat-value">{{ batchResult.duplicated }}</strong>
          </div>
          <div class="batch__stat batch__stat--bad">
            <span class="batch__stat-label">失败</span>
            <strong class="batch__stat-value">{{ batchResult.rejected }}</strong>
          </div>
        </div>

        <el-alert
          class="batch__result-alert"
          :type="batchResult.rejected > 0 ? 'warning' : 'success'"
          :closable="false"
          show-icon
          title="批量上报已处理完成，请核对上方计数与下方明细。"
        />

        <el-table
          v-if="batchResult.items.length > 0"
          :data="batchResult.items"
          size="small"
          border
          stripe
          max-height="200"
          class="batch__result-table"
        >
          <el-table-column prop="index" label="#" width="50" align="center" />
          <el-table-column prop="pileNo" label="料堆" width="120" />
          <el-table-column prop="scanNo" label="ScanNo" width="140" />
          <el-table-column label="服务端版本号" width="160">
            <template #default="{ row }">
              <el-tag type="success" effect="plain" size="small">{{ row.versionNo }}</el-tag>
            </template>
          </el-table-column>
          <el-table-column prop="recordId" label="流水ID" width="100" />
          <el-table-column prop="pairedOrderNo" label="配对指令" min-width="120" />
        </el-table>
        <div v-if="batchResult.errors.length > 0" class="batch__errors">
          <div class="batch__errors-title">失败 / 重复明细</div>
          <div class="batch__errors-body">
            <div v-for="(error, i) in batchResult.errors" :key="i">{{ error }}</div>
          </div>
        </div>
      </div>

      <template #footer>
        <div class="batch__footer">
          <el-button @click="batchDialogVisible = false">关闭</el-button>
          <el-button type="primary" :loading="batchSubmitting" @click="submitBatch">
            提交批量上报
          </el-button>
        </div>
      </template>
    </el-dialog>
  </div>
</template>

<script setup lang="ts">
/**
 * 标定页面
 */
import { computed, onActivated, onBeforeUnmount, onDeactivated, onMounted, reactive, ref } from 'vue'
import { ElMessage } from 'element-plus/es/components/message/index'
import type { FormInstance, FormRules } from 'element-plus'
import {
  fetchPileOptions,
  fetchLatestCalibration,
  submitCalibration,
  submitCalibrationBatch,
  retryPost
} from '@/api/calibration'
import { PointCloudViewer } from '@/three/PointCloudViewer'
import { parsePointCloud } from '@/three/PointCloudParser'
import { ApiError } from '@/api/request'
import { useUserStore } from '@/stores/user'
import type {
  CalibrationBatchResultDto,
  CalibrationDto,
  CalibrationQueueItem,
  CalibrationRequestDto,
  CalibrationSubmitResult,
  PileBriefDto
} from '@/types/business'
import { formatDateTime, formatNumber } from '@/utils/format'

const userStore = useUserStore()

/** 表单引用 */
const formRef = ref<FormInstance>()
/** 料堆下拉数据 */
const piles = ref<PileBriefDto[]>([])
/** 料堆加载中 */
const pileLoading = ref(false)
/** 料堆搜索关键字 */
const pileKeyword = ref('')
/** 最近一次标定记录 */
const latestCalibration = ref<CalibrationDto | null>(null)
/** 提交中 */
const submitting = ref(false)
/** 入库重试中 */
const retryingPost = ref(false)
/** 断网模拟开关（开发调试） */
const offlineSimulate = ref(false)
/** 画布容器 */
const canvasRef = ref<HTMLElement | null>(null)
/** 点云渲染器实例 */
let cloudViewer: PointCloudViewer | null = null
/** 是否处于边界拾取模式 */
const pickMode = ref(false)
/** 已拾取的边界点 */
const pickedPoints = ref<{ x: number; y: number; z: number }[]>([])
/** 点云载入中 */
const cloudLoading = ref(false)
/** 点云载入进度 */
const cloudProgress = ref(0)
/** 点云载入提示 */
const cloudProgressText = ref('')
/** 点云是否已载入 */
const cloudLoaded = ref(false)
/** 本地离线队列（localStorage 持久化） */
const queue = ref<CalibrationQueueItem[]>(loadQueue())

/** 提交状态结果 */
const submitState = ref<{
  type: 'success' | 'warning' | 'error'
  title: string
  description: string
  calibrated: boolean
  posted: boolean
  calibrationId?: string
  updatedAt?: string
} | null>(null)

/** 表单数据 */
const form = reactive({
  pileNo: '',
  pileType: '',
  volume: 0,
  tonnage: 0,
  boundaryParamsJson: '',
  cloudPath: '',
  calibVer: '',
  operator: ''
})

/** 批量上传表格行 */
interface BatchRow {
  pileNo: string
  scanNo: string
  pileType: string
  volume: number
  tonnage: number
  boundaryJson: string
  cloudPath: string
  operatorId: string
}

/** 批量上传弹窗 */
const batchDialogVisible = ref(false)
/** 批量提交中 */
const batchSubmitting = ref(false)
/** 批量上传记录 */
const batchRows = ref<BatchRow[]>([])
/** 批量上报结果 */
const batchResult = ref<CalibrationBatchResultDto | null>(null)

/** 按当前单条表单生成一行批量数据 */
function makeBatchRow(): BatchRow {
  return {
    pileNo: form.pileNo,
    scanNo: '',
    pileType: form.pileType || currentPile.value?.pileType || '',
    volume: form.volume,
    tonnage: form.tonnage,
    boundaryJson: form.boundaryParamsJson,
    cloudPath: form.cloudPath,
    operatorId: form.operator || userStore.displayName
  }
}

/** 校验规则 */
const rules: FormRules = {
  pileNo: [{ required: true, message: '请选择料堆', trigger: 'change' }],
  volume: [{ required: true, message: '请输入体积', trigger: 'blur' }],
  tonnage: [{ required: true, message: '请输入吨位', trigger: 'blur' }],
  boundaryParamsJson: [
    { required: true, message: '请输入边界参数', trigger: 'blur' },
    {
      validator: (_rule: unknown, value: string, callback: (error?: Error) => void) => {
        try {
          JSON.parse(value)
          callback()
        } catch {
          callback(new Error('边界参数必须是合法 JSON'))
        }
      },
      trigger: 'blur'
    }
  ],
  cloudPath: [{ required: true, message: '请输入点云路径', trigger: 'blur' }],
  calibVer: [{ required: true, message: '请输入标定版本', trigger: 'blur' }],
  operator: [{ required: true, message: '请输入操作人', trigger: 'blur' }]
}

/** 当前选中料堆 */
const currentPile = computed<PileBriefDto | undefined>(() =>
  piles.value.find((p) => p.pileNo === form.pileNo)
)

/** 读取本地队列 */
function loadQueue(): CalibrationQueueItem[] {
  try {
    const raw = localStorage.getItem('stockyard_calibration_queue')
    return raw ? (JSON.parse(raw) as CalibrationQueueItem[]) : []
  } catch {
    return []
  }
}

/** 保存本地队列 */
function saveQueue(items: CalibrationQueueItem[]): void {
  localStorage.setItem('stockyard_calibration_queue', JSON.stringify(items))
  queue.value = items
}

/** 加载料堆下拉 */
async function loadPiles(): Promise<void> {
  pileLoading.value = true
  try {
    piles.value = await fetchPileOptions(pileKeyword.value || undefined)
  } catch {
    piles.value = []
  } finally {
    pileLoading.value = false
  }
}

/** 切换料堆时带出类型与最近标定 */
async function onPileChange(pileNo: string): Promise<void> {
  const pile = piles.value.find((p) => p.pileNo === pileNo)
  if (pile) form.pileType = pile.pileType
  latestCalibration.value = null
  try {
    latestCalibration.value = await fetchLatestCalibration(pileNo)
  } catch {
    latestCalibration.value = null
  }
  submitState.value = null

  // 切换料堆必须清空已拾取的边界与边界参数：
  // 留着的话，为 A 堆拾取的坐标会被原样提交到 B 堆的标定记录里。
  pickedPoints.value = []
  form.boundaryParamsJson = ''
}

/**
 * 载入点云文件。
 * @param url 点云地址
 */
async function loadCloud(url: string): Promise<void> {
  if (!cloudViewer) return

  cloudLoading.value = true
  cloudProgress.value = 0
  cloudProgressText.value = '正在下载点云…'

  try {
    const resp = await fetch(url)
    if (!resp.ok) throw new Error(`HTTP ${resp.status}`)

    const blob = await resp.blob()
    cloudProgressText.value = '正在解析点云…'

    const t0 = performance.now()
    const data = await parsePointCloud(blob, url.split('/').pop() ?? 'cloud.pcd', {
      onProgress: ({ loaded, total }) => {
        cloudProgress.value = total > 0 ? Math.round((loaded / total) * 100) : 0
        cloudProgressText.value = `解析中 ${cloudProgress.value}%（${loaded.toLocaleString()} / ${total.toLocaleString()} 点）`
      }
    })
    const parseMs = performance.now() - t0

    cloudViewer.setPointCloud(data, parseMs)
    cloudLoaded.value = true
    cloudProgressText.value = `点云已载入：${data.count.toLocaleString()} 点，解析 ${parseMs.toFixed(0)}ms`
    ElMessage.success(`点云已载入：${data.count.toLocaleString()} 点`)
  } catch (e) {
    const msg = e instanceof Error ? e.message : String(e)
    cloudProgressText.value = `点云载入失败：${msg}`
    ElMessage.error(`点云载入失败：${msg}`)
  } finally {
    cloudLoading.value = false
  }
}

/** 切换边界拾取模式 */
function onPickModeChange(val: string | number | boolean): void {
  const on = Boolean(val)
  cloudViewer?.setPickMode(on)
  if (!on) {
    clearPicked()
  }
}

/** 载入样例点云（联调用） */
function loadSampleCloud(): void {
  void loadCloud('/samples/pile_200k.pcd')
}

/** 清除已拾取的边界点 */
function clearPicked(): void {
  pickedPoints.value = []
  cloudViewer?.clearBoundary()
}

/**
 * 把已拾取的边界点转成边界参数 JSON。
 *
 * 点云坐标系是 (x, y, z)，业务侧关心的是料堆的平面轮廓，
 * 因此取 XY 平面投影，z 取所有点的最小值作为堆底高程。
 */
function buildBoundaryJson(): string {
  if (!pickedPoints.value.length) return ''
  const zs = pickedPoints.value.map((p) => p.z)
  return JSON.stringify({
    points: pickedPoints.value.map((p) => [p.x, p.y]),
    baseZ: Math.min(...zs),
    count: pickedPoints.value.length
  })
}

/** 生成模拟边界参数（联调用） */
function fillMockBoundary(): void {
  form.boundaryParamsJson = JSON.stringify({
    points: [
      [0, 0, 0],
      [12.5, 0, 0],
      [12.5, 0, 8.4],
      [0, 0, 8.4]
    ],
    source: 'mock'
  })
  ElMessage.info('已生成模拟边界参数，仅用于接口联调')
}

/** 卸载时释放渲染器资源 */
/**
 * keep-alive 切走时暂停渲染循环。
 *
 * <para>主布局用了 <keep-alive>，被缓存的组件切走时 <b>onBeforeUnmount 不触发</b>，
 * WebGL 渲染循环会继续在隐藏的画布上跑。暂停而不是销毁，
 * 是为了保留已加载的点云——切回来不用重新解析几十 MB 的文件。</para>
 */
onDeactivated(() => {
  cloudViewer?.pause()
})

/** 从缓存恢复时继续渲染 */
onActivated(() => {
  cloudViewer?.resume()
})

/** 组件真正销毁时才释放全部资源 */
onBeforeUnmount(() => {
  cloudViewer?.dispose()
  cloudViewer = null
})

/**
 * 根据后端返回结果构建状态提示
 * 关键：标定完成 ≠ 入库完成，入库失败时现场作业不得中断
 */
function applyResult(result: CalibrationSubmitResult, queued = false): void {
  if (queued) {
    submitState.value = {
      type: 'warning',
      title: '标定已保存，入库待重试',
      description: '网络异常导致入库请求未完成，标定数据已保存在本地队列，可在恢复网络后重试入库。现场作业可继续。',
      calibrated: true,
      posted: false,
      // 保留队列项 id，"入库重试"按钮据此定位待补传记录
      calibrationId: result.calibrationId
    }
    return
  }
  if (result.calibrated && result.posted) {
    submitState.value = {
      type: 'success',
      title: '标定完成，入库完成',
      // S3.2：把服务端返回的指令-反馈配对结果一并展示，
      // 让操作员当场知道这版标定算出的实际量落到哪张指令、干得准不准。
      description: `标定版本 ${result.calibVer} 已写入并完成库存入库。${
        result.pairingText ?? '本次标定未配对到待执行指令。'
      }`,
      calibrated: true,
      posted: true,
      calibrationId: result.calibrationId,
      updatedAt: result.updatedAt
    }
    return
  }
  if (result.calibrated && !result.posted) {
    submitState.value = {
      type: 'warning',
      title: '标定完成，入库未完成',
      description: `${result.postError || '入库失败'}。标定结果已保存，可点击「入库重试」补录，现场作业无需中断。`,
      calibrated: true,
      posted: false,
      calibrationId: result.calibrationId,
      updatedAt: result.updatedAt
    }
    return
  }
  submitState.value = {
    type: 'error',
    title: '标定失败，入库未完成',
    description: result.postError || '标定写入失败，请检查数据后重新提交。',
    calibrated: false,
    posted: false,
    calibrationId: result.calibrationId,
      updatedAt: result.updatedAt
  }
}

/** 提交标定 */
async function onSubmit(): Promise<void> {
  if (!formRef.value) return
  const valid = await formRef.value.validate().catch(() => false)
  if (!valid) return

  submitting.value = true
  // 字段名必须与后端 CalibrationRequestDto 严格一致：
  //   boundaryJson（不是 boundaryParamsJson）、operatorId（不是 operator）。
  // System.Text.Json 默认忽略未知成员，字段名写错时数据会被<b>静默丢弃</b>——
  // 操作员辛苦拾取的边界坐标与操作人工号会全部丢失。
  // 另外 calibVer 是<b>服务端生成</b>的，请求里没有这个字段，传了也会被忽略。
  const payload = {
    pileNo: form.pileNo,
    pileType: form.pileType || currentPile.value?.pileType || '',
    volume: form.volume,
    tonnage: form.tonnage,
    boundaryJson: form.boundaryParamsJson,
    cloudPath: form.cloudPath,
    operatorId: form.operator || userStore.displayName
  }

  try {
    if (offlineSimulate.value) {
      // 断网模拟：直接进入本地队列
      throw new ApiError('网络连接失败（断网模拟）', 1503, '', true)
    }
    const result = await submitCalibration(payload)
    applyResult(result)
    ElMessage.success('标定提交成功')
    await loadPiles()
    latestCalibration.value = await fetchLatestCalibration(form.pileNo).catch(() => null)
  } catch (e) {
    const err = e instanceof ApiError ? e : null
    // 可重试错误（网络/5xx）→ 本地队列兜底；其余为校验类错误 → 表单级提示
    if (err && err.retryable) {
      const item: CalibrationQueueItem = {
        id: `${Date.now()}-${form.pileNo}`,
        payload,
        queuedAt: new Date().toISOString(),
        retryCount: 0,
        lastError: err.message
      }
      saveQueue([...queue.value, item])
      applyResult(
        {
          // 记下队列项 id，"入库重试"按钮据此找回这条待补传的记录。
          // 之前这里传的是空串，而 onRetryPost 又拿服务端 recordId 去匹配
          // 本地队列的 id（两套 ID 空间永不相等），按钮点了等于没反应。
          calibrationId: item.id,
          calibrated: true,
          posted: false,
          calibVer: form.calibVer,
          updatedAt: new Date().toISOString(),
          postError: err.message
        },
        true
      )
      ElMessage.warning('网络异常：标定已保存，入库待重试')
    } else {
      submitState.value = {
        type: 'error',
        title: '标定失败，入库未完成',
        description: err?.message || '提交失败，请稍后重试',
        calibrated: false,
        posted: false
      }
      ElMessage.error(err?.message || '标定提交失败')
    }
  } finally {
    submitting.value = false
  }
}

/** 打开批量上传弹窗，默认带一行当前表单数据 */
function openBatchDialog(): void {
  batchRows.value = [makeBatchRow()]
  batchResult.value = null
  batchDialogVisible.value = true
}

/** 增加一条批量记录 */
function addBatchRow(): void {
  if (batchRows.value.length >= 500) {
    ElMessage.warning('单次最多上传 500 条')
    return
  }
  batchRows.value.push(makeBatchRow())
}

/** 删除一条批量记录 */
function removeBatchRow(index: number): void {
  if (batchRows.value.length <= 1) {
    ElMessage.warning('至少保留一条记录')
    return
  }
  batchRows.value.splice(index, 1)
}

/** 重置批量记录（保留当前单条表单作为首行） */
function resetBatchRows(): void {
  batchRows.value = [makeBatchRow()]
  batchResult.value = null
  ElMessage.info('已重置为当前单条表单内容')
}

/** 提交批量标定上报 */
async function submitBatch(): Promise<void> {
  const invalidIndex = batchRows.value.findIndex(
    (row) => !row.pileNo || row.volume < 0 || row.tonnage < 0
  )
  if (invalidIndex >= 0) {
    ElMessage.error(`第 ${invalidIndex + 1} 行料堆不能为空，体积与吨位不能为负数`)
    return
  }

  const payload: CalibrationRequestDto[] = batchRows.value.map((row) => ({
    pileNo: row.pileNo,
    pileType: row.pileType || undefined,
    volume: row.volume,
    tonnage: row.tonnage,
    boundaryJson: row.boundaryJson || undefined,
    cloudPath: row.cloudPath || undefined,
    operatorId: row.operatorId || undefined,
    scanNo: row.scanNo.trim() || undefined
  }))

  batchSubmitting.value = true
  batchResult.value = null
  try {
    const result = await submitCalibrationBatch(payload)
    batchResult.value = result
    if (result.rejected > 0 || result.duplicated > 0) {
      ElMessage.warning(
        `批量完成：成功 ${result.accepted}，重复 ${result.duplicated}，失败 ${result.rejected}`
      )
    } else {
      ElMessage.success(`批量上传成功：${result.accepted} 条`)
    }
    await loadPiles()
  } catch (e) {
    ElMessage.error(e instanceof ApiError ? e.message : '批量上传失败，请稍后重试')
  } finally {
    batchSubmitting.value = false
  }
}

/**
 * 入库重试（标定完成但入库失败）。
 *
 * <para>按<b>本地队列项 id</b>定位待补传记录——队列项的 id 是本地生成的
 * （<c>${Date.now()}-${pileNo}</c>），与服务端 recordId 是两套 ID 空间，
 * 拿服务端 id 去队列里找永远找不到。</para>
 */
async function onRetryPost(): Promise<void> {
  const id = submitState.value?.calibrationId
  if (!id) {
    ElMessage.warning('没有待补传的标定记录')
    return
  }
  const queued = queue.value.find((q) => q.id === id)
  if (!queued) {
    ElMessage.warning('本地队列中未找到待补传的记录')
    return
  }
  retryingPost.value = true
  try {
    const result = await retryPost(queued)
    applyResult(result)
    if (result.posted) ElMessage.success('入库已完成')
    else ElMessage.warning('入库仍未完成，请稍后再试')
  } catch (e) {
    ElMessage.error(e instanceof ApiError ? e.message : '入库重试失败')
  } finally {
    retryingPost.value = false
  }
}

/** 重试队列中的某条 */
async function retryQueueItem(id: string): Promise<void> {
  const item = queue.value.find((q) => q.id === id)
  if (!item) return
  submitting.value = true
  try {
    const result = await submitCalibration(item.payload)
    applyResult(result)
    saveQueue(queue.value.filter((q) => q.id !== id))
    ElMessage.success('重试成功')
  } catch (e) {
    const err = e instanceof ApiError ? e : null
    item.retryCount += 1
    item.lastError = err?.message ?? '重试失败'
    saveQueue([...queue.value])
    if (err?.retryable) {
      ElMessage.warning('网络仍不可用，条目保留在队列中')
    } else {
      ElMessage.error(err?.message ?? '重试失败')
    }
  } finally {
    submitting.value = false
  }
}

/** 移除队列条目 */
function removeQueueItem(id: string): void {
  saveQueue(queue.value.filter((q) => q.id !== id))
  ElMessage.info('已移除队列条目')
}

onMounted(() => {
  // 初始化点云渲染器
  if (canvasRef.value) {
    cloudViewer = new PointCloudViewer(canvasRef.value, {
      pointSize: 2,
      enableLod: true,
      maxRenderPoints: 100_000,
      pickMode: false,
      onPick: (p) => {
        pickedPoints.value.push({ x: p.x, y: p.y, z: p.z })
        // 拾取后立即回填边界参数，省去手工粘贴
        form.boundaryParamsJson = buildBoundaryJson()
      }
    })
  }

  void loadPiles()
  // 操作人默认取当前登录用户
  form.operator = userStore.displayName
})
</script>

<style scoped lang="scss">
.calibration {
  &__header-actions {
    display: flex;
    align-items: center;
    gap: 16px;
  }

  &__body {
    display: grid;
    grid-template-columns: 280px minmax(360px, 1fr) 340px;
    gap: 12px;
    align-items: start;
  }

  &__panel {
    min-height: 420px;
  }

  &__select {
    width: 100%;
  }

  &__option {
    display: flex;
    align-items: center;
    justify-content: space-between;
    gap: 8px;
  }

  &__tip {
    font-size: 12px;
    margin-top: 4px;
  }

  &__full {
    width: 100%;
  }

  &__canvas-header {
    display: flex;
    align-items: center;
    justify-content: space-between;
  }

  &__canvas {
    height: 380px;
    border: 1px dashed #c0c4cc;
    border-radius: 6px;
    background: repeating-linear-gradient(
      45deg,
      #fafafa,
      #fafafa 10px,
      #f5f5f5 10px,
      #f5f5f5 20px
    );
    display: flex;
    align-items: center;
    justify-content: center;

    &-hint {
      text-align: center;
      font-size: 12px;
      line-height: 1.8;

      code {
        background: #f0f2f5;
        padding: 1px 4px;
        border-radius: 3px;
      }
    }
  }

  &__queue {
    margin-top: 12px;

    &-list {
      margin-top: 6px;
    }

    &-item {
      display: flex;
      align-items: center;
      gap: 10px;
      font-size: 12px;
      padding: 3px 0;
    }
  }

  &__result {
    margin-top: 4px;
  }

  &__status-tags {
    margin-top: 10px;
    display: flex;
    gap: 8px;
  }

  &__retry-post {
    margin-top: 12px;
    width: 100%;
  }
}

.batch {
  &__dialog {
    :deep(.el-dialog__header) {
      padding: 16px 20px 12px;
      border-bottom: 1px solid #ebeef5;
    }

    :deep(.el-dialog__body) {
      padding: 16px 20px;
      background: #fafbfc;
    }

    :deep(.el-dialog__footer) {
      padding: 12px 20px;
      border-top: 1px solid #ebeef5;
      background: #fff;
    }
  }

  &__title {
    display: flex;
    flex-direction: column;
    gap: 4px;
  }

  &__title-main {
    font-size: 17px;
    font-weight: 600;
    color: #303133;
  }

  &__title-sub {
    font-size: 12px;
    color: #909399;
  }

  &__notice {
    margin-bottom: 14px;
  }

  &__toolbar {
    display: flex;
    align-items: center;
    justify-content: space-between;
    gap: 12px;
    padding: 10px 12px;
    margin-bottom: 10px;
    background: #fff;
    border: 1px solid #ebeef5;
    border-radius: 6px;
  }

  &__toolbar-left {
    display: flex;
    gap: 8px;
  }

  &__toolbar-right {
    display: flex;
    align-items: baseline;
    gap: 5px;
    padding: 4px 12px;
    background: #f0f7ff;
    border-radius: 14px;
  }

  &__count-label,
  &__count-total {
    font-size: 12px;
    color: #909399;
  }

  &__count-value {
    font-size: 18px;
    font-weight: 600;
    line-height: 1;
    color: #409eff;
  }

  &__table {
    border-radius: 6px;
    overflow: hidden;

    :deep(.el-table__header-wrapper th) {
      background: #f5f7fa;
    }
  }

  &__cell {
    width: 100%;
  }

  &__hint {
    display: flex;
    align-items: center;
    gap: 8px;
    margin-top: 10px;
    padding: 8px 12px;
    font-size: 12px;
    color: #606266;
    background: #f4f4f5;
    border-left: 3px solid #909399;
    border-radius: 4px;
  }

  &__hint-dot {
    width: 6px;
    height: 6px;
    flex: none;
    border-radius: 50%;
    background: #909399;
  }

  &__result {
    margin-top: 16px;
    padding: 14px;
    background: #fff;
    border: 1px solid #ebeef5;
    border-radius: 8px;
  }

  &__stats {
    display: grid;
    grid-template-columns: repeat(4, 1fr);
    gap: 10px;
    margin-bottom: 12px;
  }

  &__stat {
    display: flex;
    flex-direction: column;
    gap: 4px;
    padding: 10px 12px;
    border: 1px solid #ebeef5;
    border-radius: 6px;
  }

  &__stat-label {
    font-size: 12px;
    color: #909399;
  }

  &__stat-value {
    font-size: 20px;
    line-height: 1;
  }

  &__stat--total {
    background: #f4f4f5;
    color: #606266;
  }

  &__stat--ok {
    background: #f0f9eb;
    border-color: #e1f3d8;
    color: #67c23a;
  }

  &__stat--dup {
    background: #fdf6ec;
    border-color: #faecd8;
    color: #e6a23c;
  }

  &__stat--bad {
    background: #fef0f0;
    border-color: #fde2e2;
    color: #f56c6c;
  }

  &__result-alert {
    margin-bottom: 10px;
  }

  &__result-table {
    border-radius: 6px;
    overflow: hidden;
  }

  &__errors {
    margin-top: 10px;
    border: 1px solid #fde2e2;
    border-radius: 6px;
    overflow: hidden;
  }

  &__errors-title {
    padding: 6px 10px;
    font-size: 12px;
    font-weight: 600;
    color: #f56c6c;
    background: #fef0f0;
  }

  &__errors-body {
    padding: 8px 10px;
    font-size: 12px;
    line-height: 1.8;
    background: #fffafa;
    max-height: 140px;
    overflow: auto;
  }

  &__footer {
    display: flex;
    justify-content: flex-end;
    gap: 8px;
    width: 100%;
  }
}

@media (max-width: 1400px) {
  .calibration__body {
    grid-template-columns: 260px 1fr;
  }

  .calibration__panel--right {
    grid-column: 1 / -1;
  }
}
</style>
