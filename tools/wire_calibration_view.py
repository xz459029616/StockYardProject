#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""把标定页的占位区替换为真实的点云渲染组件"""
import io

P = r'C:\Users\StevenXu\WorkBuddy\2026-10-12-14-44\outputs\StockYardPlatform\web\StockYardWeb\src\views\calibration\CalibrationView.vue'
s = io.open(P, encoding='utf-8').read()

# ---------- 1) 模板：占位区 → 真实渲染区 ----------
old_tpl = """        <!--
          【集成点说明】三维点云渲染区
          后续在此处接入 Three.js：
          1) 新增 src/three/PointCloudViewer.ts，封装 Scene / PerspectiveCamera / WebGLRenderer
          2) 通过 provide/inject 或 props 传入 calibVer 与 cloudPath，加载点云文件
          3) 在 viewer 上暴露 pickBoundary() 方法，返回多边形顶点数组写入 boundaryParamsJson
          4) 本区域用 ref（canvasRef）替换占位 div 即可
        -->
        <div ref="canvasRef" class="calibration__canvas">
          <el-empty description="三维点云渲染区（Three.js 集成预留）">
            <template #default>
              <div class="calibration__canvas-hint">
                <p>当前为占位画布，三维点云渲染组件尚未接入。</p>
                <p class="sy-text-muted">
                  集成点：<code>canvasRef</code> 挂载容器 ·
                  <code>src/three/PointCloudViewer.ts</code> 待创建 ·
                  边界拾取回调 <code>onBoundaryPicked</code>
                </p>
                <el-button size="small" type="primary" plain @click="fillMockBoundary">
                  生成模拟边界参数（联调用）
                </el-button>
              </div>
            </template>
          </el-empty>
        </div>"""

new_tpl = """        <!-- 三维点云渲染区：边界拾取模式下的操作提示 -->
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
        </div>"""
assert old_tpl in s
s = s.replace(old_tpl, new_tpl)

# ---------- 2) 脚本：引入渲染器 ----------
old_imp = """import { fetchPileOptions, fetchLatestCalibration, submitCalibration, retryPost } from '@/api/calibration'"""
new_imp = """import { fetchPileOptions, fetchLatestCalibration, submitCalibration, retryPost } from '@/api/calibration'
import { PointCloudViewer } from '@/three/PointCloudViewer'
import { parsePointCloud } from '@/three/PointCloudParser'"""
assert old_imp in s
s = s.replace(old_imp, new_imp)

# ---------- 3) 脚本：状态与逻辑 ----------
old_state = """/** 断网模拟开关（开发调试） */
const offlineSimulate = ref(false)
/** 画布容器 ref（Three.js 集成预留） */
const canvasRef = ref<HTMLElement | null>(null)"""

new_state = """/** 断网模拟开关（开发调试） */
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
const cloudLoaded = ref(false)"""
assert old_state in s
s = s.replace(old_state, new_state)

# ---------- 4) 载入点云与拾取逻辑 ----------
old_logic = """/** 生成模拟边界参数（联调用） */"""
new_logic = """/**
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

/** 生成模拟边界参数（联调用） */"""
assert old_logic in s
s = s.replace(old_logic, new_logic, 1)

# ---------- 5) onMounted：初始化渲染器 ----------
old_mount = """onMounted(() => {"""
new_mount = """onMounted(() => {
  // 初始化点云渲染器
  if (canvasRef.value) {
    cloudViewer = new PointCloudViewer(canvasRef.value, {
      pointSize: 2,
      enableLod: true,
      maxRenderPoints: 100_000,
      pickMode: false,
      onPick: (p) => {
        pickedPoints.value.push({ x: p.x, y: p.y, z: p.z })
      }
    })
  }
"""
assert old_mount in s
s = s.replace(old_mount, new_mount, 1)

io.open(P, 'w', encoding='utf-8').write(s)
print('✓ 标定页已接入真实点云渲染器')
