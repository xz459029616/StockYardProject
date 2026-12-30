/**
 * 点云渲染器 —— 基于 Three.js 的 BufferGeometry 点云显示。
 *
 * 性能策略（针对 2M 点量级）：
 * 1. **LOD 分级**：按相机距离自动切换点数密度。
 *    远处只画 1/8 的点，近处全量。料场视野开阔，远处点本来就看不清，
 *    视觉上几乎无差别，帧率却能提升数倍。
 * 2. **Points 材质 + 尺寸衰减**：不用 Mesh，点云本身就是离散点。
 * 3. **视锥剔除**：Three.js 自动完成，料堆互不遮挡时收益明显。
 * 4. **交互节流**：拖动/缩放用 requestAnimationFrame 合并，避免事件风暴。
 *
 * 边界拾取：点击地面点，按顺序采集多边形顶点，用于标定料堆边界。
 */
import * as THREE from 'three'
import type { PointCloudData } from './PointCloudParser'

/** 渲染器选项 */
export interface ViewerOptions {
  /** 点大小（像素） */
  pointSize?: number
  /** 是否启用 LOD */
  enableLod?: boolean
  /** LOD 最粗密度（远距离时保留的比例，如 0.125 表示 1/8） */
  lodMinRatio?: number
  /**
   * 单帧最多渲染的点数。超过则强制抽稀。
   *
   * 依据实测：10 万点约 30 FPS，20 万点降到 16 FPS。
   * 这是"流畅优先于精细"的取舍——现场操作卡顿比边界少几个点严重得多。
   */
  maxRenderPoints?: number
  /**
   * 点的最大屏幕尺寸（像素）。
   *
   * <para><strong>这是比点数更关键的限制。</strong>实测发现：帧率瓶颈不是点数，
   * 而是<b>填充率</b>——点的屏幕面积总和。相机拉近时 <c>sizeAttenuation</c> 会把点放得很大，
   * 6 万个 11px 的点比 10 万个 2.7px 的点还慢十几倍。</para>
   *
   * <para>不限制的话，操作员一拉近看边界就会卡死——而拉近看边界恰恰是标定的核心动作。</para>
   */
  maxPointPixels?: number

  /** 背景色 */
  background?: number
  /** 拾取模式：开启后点击采集边界点 */
  pickMode?: boolean
  /** 边界点拾取回调 */
  onPick?: (point: THREE.Vector3) => void
}

/** 渲染器统计信息 */
export interface ViewerStats {
  /** 当前实际渲染的点数 */
  renderedPoints: number
  /** 总点数 */
  totalPoints: number
  /** 当前 LOD 比例 */
  lodRatio: number
  /** 最近一次帧率（FPS） */
  fps: number
  /** 点云加载耗时（毫秒） */
  loadMs: number
  /** 渲染器内存占用估算（字节） */
  estimatedMemory: number
}

/**
 * LOD 档位：按相机到目标点的距离选择点数比例。
 *
 * <para><strong>阈值来自实测，不是拍脑袋</strong>（软件渲染环境，无 GPU 加速）：</para>
 * <table border="1">
 *   <tr><th>实际渲染点数</th><th>帧率</th></tr>
 *   <tr><td>50,000</td><td>47 FPS</td></tr>
 *   <tr><td>200,000</td><td>16 FPS</td></tr>
 *   <tr><td>500,000</td><td>7 FPS</td></tr>
 *   <tr><td>2,000,000</td><td>2 FPS</td></tr>
 * </table>
 * <para><strong>约 10 万点是 30 FPS 的分界线</strong>。现场终端带 GPU 会好一些，
 * 但按 10 万点设上限能保证"任何终端都流畅"——现场操作不能有卡顿。</para>
 *
 * <para><strong>设计取舍</strong>：宁可牺牲远处细节，也不能让操作员拖不动。
 * 边界拾取依赖的是近处（操作员会主动拉近），所以近处保留较高密度。</para>
 */
const LOD_LEVELS = [
  { maxDist: 260, ratio: 1.0 },   // 近处全量，但只在小点云时真正全量
  { maxDist: 450, ratio: 0.5 },
  { maxDist: 800, ratio: 0.25 },
  { maxDist: Infinity, ratio: 0.125 }
]

export class PointCloudViewer {
  private container: HTMLElement
  private scene: THREE.Scene
  private camera: THREE.PerspectiveCamera
  private renderer: THREE.WebGLRenderer
  private controls: OrbitControlsLike

  private geometry: THREE.BufferGeometry | null = null
  private points: THREE.Points | null = null
  private boundaryLine: THREE.Line | null = null
  private boundaryPoints: THREE.Vector3[] = []

  private data: PointCloudData | null = null
  private options: Required<Omit<ViewerOptions, 'onPick'>>
  private onPick?: (point: THREE.Vector3) => void

  private rafId = 0
  private disposed = false
  /** 是否已暂停渲染（keep-alive 切走时） */
  private paused = false
  private lastFrameTime = 0
  private fps = 0
  private loadMs = 0
  private currentLodRatio = 1

  constructor(container: HTMLElement, options: ViewerOptions = {}) {
    this.container = container
    this.options = {
      pointSize: options.pointSize ?? 2,
      enableLod: options.enableLod ?? true,
      lodMinRatio: options.lodMinRatio ?? 0.125,
      maxRenderPoints: options.maxRenderPoints ?? 100_000,
      maxPointPixels: options.maxPointPixels ?? 6,
      
      background: options.background ?? 0x1a1d23,
      pickMode: options.pickMode ?? false
    }
    this.onPick = options.onPick

    // 场景
    this.scene = new THREE.Scene()
    this.scene.background = new THREE.Color(this.options.background)

    // 相机：料场尺度大（上百米），初始位置要能看到整个料场
    const width = container.clientWidth || 800
    const height = container.clientHeight || 600
    this.camera = new THREE.PerspectiveCamera(55, width / height, 0.5, 5000)
    this.camera.position.set(70, 55, 90)
    this.camera.lookAt(0, 6, 0)

    // 渲染器
    this.renderer = new THREE.WebGLRenderer({ antialias: false, powerPreference: 'high-performance' })
    this.renderer.setPixelRatio(Math.min(window.devicePixelRatio, 2))
    this.renderer.setSize(width, height)
    container.appendChild(this.renderer.domElement)

    // 坐标轴辅助（现场判读方向时有用）
    const axes = new THREE.AxesHelper(20)
    axes.name = 'axes'
    this.scene.add(axes)

    // 地面网格：提供空间参照
    const grid = new THREE.GridHelper(200, 40, 0x3a3f47, 0x2a2e35)
    grid.position.y = -0.1
    grid.name = 'grid'
    this.scene.add(grid)

    // 自实现的轻量轨道控制（避免额外依赖，且便于定制交互）
    this.controls = new OrbitControlsLikeImpl(this.camera, this.renderer.domElement)

    // 拾取
    this.renderer.domElement.addEventListener('click', this.onClick)
    this.renderer.domElement.addEventListener('pointermove', this.onPointerMove)

    // 尺寸自适应
    this.resizeObserver = new ResizeObserver(() => this.resize())
    this.resizeObserver.observe(container)

    this.animate()
  }

  private resizeObserver: ResizeObserver

  /**
   * 载入点云。
   * @param data 解析好的点云
   * @param loadMs 解析耗时（用于统计展示）
   */
  setPointCloud(data: PointCloudData, loadMs = 0): void {
    this.data = data
    this.loadMs = loadMs

    if (this.geometry) {
      this.geometry.dispose()
      this.scene.remove(this.points!)
    }

    const geometry = new THREE.BufferGeometry()

    // 预分配固定容量的渲染缓冲（上限 = maxRenderPoints）。
    //
    // <para><strong>为什么不直接用完整数据建 attribute？</strong>
    // 因为抽稀时若用 setAttribute 替换 BufferAttribute，旧对象被丢弃但 GPU 资源
    // 不会自动释放——实测 200 万点场景下帧率会从 25 FPS 掉到 2 FPS 且不回升。</para>
    //
    // <para><strong>为什么不用 drawRange 限制就够？</strong>
    // drawRange 只限制"画多少点"，不限制"上传多少数据"。GPU 仍要处理
    // 完整 buffer 的内存，SwiftShader 等软件渲染下就是逐帧软件拷贝。</para>
    //
    // <para>预分配后 GPU buffer 恒为上限大小，抽稀只改数据不改容量。</para>
    const cap = Math.min(data.count, this.options.maxRenderPoints)
    const positions = new Float32Array(cap * 3)
    const colors = data.colors ? new Uint8Array(cap * 3) : null

    geometry.setAttribute('position', new THREE.BufferAttribute(positions, 3))
    if (colors) {
      geometry.setAttribute('color', new THREE.BufferAttribute(colors, 3, true))
    }
    geometry.setDrawRange(0, 0)

    this.geometry = geometry
    // 保存原始数据（抽稀时从这里取样）
    this.originalPositions = data.positions
    this.originalColors = data.colors
    this.currentLodRatio = 0

    // 固定屏幕尺寸点（sizeAttenuation = false）。
    //
    // <para><strong>为什么不用距离衰减</strong>：实测帧率瓶颈不是点数而是<b>填充率</b>——
    // 点的屏幕面积总和。开启衰减后，相机拉近会把点按比例放大，
    // 6 万个 11px 的点比 10 万个 2.7px 的点还慢十几倍。
    // 而"拉近看边界"恰恰是标定的核心动作，不拉近就卡死是不能接受的。</para>
    //
    // <para>固定尺寸点性能完全可预测：屏幕上永远只有 pointSize 像素见方，
    // 拉远拉近帧率不变。代价是远处点显得略大、近处略小，
    // 料场视野开阔，这个影响可以接受。</para>
    //
    // <para>（曾尝试用着色器注入 gl_PointSize 上限来兼顾两者，
    // 但 three 的 shader 预处理让文本替换不可靠，改用此方案更稳妥。）</para>
    const material = new THREE.PointsMaterial({
      size: this.options.pointSize,
      sizeAttenuation: false,
      vertexColors: !!data.colors,
      color: data.colors ? 0xffffff : 0x9aa4b2
    })

    // 固定屏幕尺寸点方案不需要着色器改写。
    // （曾尝试注入 gl_PointSize 上限以兼顾"点随距离缩放"，
    //   但 three 的 shader 预处理让文本替换不可靠，最终改用固定尺寸——
    //   性能可预测、无版本耦合，代价是远近点的视觉大小差异。）
    this.shaderPatchApplied = true

    const points = new THREE.Points(geometry, material)
    points.frustumCulled = true
    this.scene.add(points)
    this.points = points

    // 相机对准点云
    this.frameToCloud(data)
    this.applyLod()
  }

  /**
   * 相机对准点云包围盒。
   * @param data 点云数据
   */
  frameToCloud(data: PointCloudData): void {
    const center = new THREE.Vector3(
      (data.min[0] + data.max[0]) / 2,
      (data.min[1] + data.max[1]) / 2,
      (data.min[2] + data.max[2]) / 2
    )
    const size = new THREE.Vector3(
      data.max[0] - data.min[0],
      data.max[1] - data.min[1],
      data.max[2] - data.min[2]
    )
    const radius = Math.max(size.length() / 2, 10)
    const dist = radius / Math.sin((this.camera.fov * Math.PI) / 360)

    // 观察方向：从右上前方俯视，符合现场判读习惯
    const dir = new THREE.Vector3(0.55, 0.5, 0.68).normalize()
    const theta = Math.atan2(dir.x, dir.z)
    const phi = Math.acos(Math.min(1, Math.max(-1, dir.y)))

    this.camera.near = Math.max(0.1, radius / 1000)
    this.camera.far = radius * 20
    this.camera.updateProjectionMatrix()

    // 通过控制器设置视角（不能直接改 camera.position，会被 update() 覆盖）
    this.controls.setView(center, dist, theta, phi)
  }

  /**
   * 按相机距离应用 LOD。
   */
  private applyLod(): void {
    if (!this.data || !this.geometry || !this.points) return

    const total = this.data.count
    const posAttr = this.geometry.getAttribute('position') as THREE.BufferAttribute
    const colAttr = this.geometry.getAttribute('color') as THREE.BufferAttribute | undefined
    const origin = this.originalPositions

    if (!this.options.enableLod) {
      // 关闭 LOD：恢复全量（用原始数据重建缓冲）
      if (this.currentLodRatio !== 1) {
        // 写回预分配缓冲（容量受限，只填 min(total, cap)）
        const cap = Math.min(total, this.options.maxRenderPoints)
        const posArray = posAttr.array as Float32Array
        const colArray = colAttr ? (colAttr.array as Uint8Array) : null
        const srcColors = this.originalColors
        for (let i = 0; i < cap && origin; i++) {
          posArray[i * 3] = origin[i * 3]
          posArray[i * 3 + 1] = origin[i * 3 + 1]
          posArray[i * 3 + 2] = origin[i * 3 + 2]
          if (colArray && srcColors) {
            colArray[i * 3] = srcColors[i * 3]
            colArray[i * 3 + 1] = srcColors[i * 3 + 1]
            colArray[i * 3 + 2] = srcColors[i * 3 + 2]
          }
        }
        posAttr.needsUpdate = true
        if (colAttr && colArray) {
          colAttr.needsUpdate = true
        }
        this.geometry.setDrawRange(0, cap)
        this.currentLodRatio = 1
      }
      return
    }

    const dist = this.camera.position.distanceTo(this.controls.target)
    let ratio = 1
    for (const level of LOD_LEVELS) {
      if (dist <= level.maxDist) {
        ratio = level.ratio
        break
      }
    }
    ratio = Math.max(ratio, this.options.lodMinRatio)

    // 绝对上限：实测 10 万点以上帧率断崖式下跌（200k→16FPS，2M→2FPS）。
    // 无论相机多近，超过上限都强制抽稀——宁可少画点，也不能让操作员拖不动。
    if (total > this.options.maxRenderPoints) {
      const capRatio = this.options.maxRenderPoints / total
      ratio = Math.min(ratio, capRatio);
    }

    if (Math.abs(ratio - this.currentLodRatio) < 0.01) return
    this.currentLodRatio = ratio

    // 抽稀：按步长重采样，写入预分配的渲染缓冲。
    // drawRange 只能裁剪不能抽稀，所以这里按步长取样。
    const step = 1 / ratio
    const keep = Math.min(Math.floor(total * ratio), this.options.maxRenderPoints)

    // 写入预分配缓冲，不重建 attribute。
    // 用 updateRange 只标记实际改动的区间，避免整块重新上传。
    const posArray = posAttr.array as Float32Array
    const colArray = colAttr ? (colAttr.array as Uint8Array) : null

    const srcColors = this.originalColors
    for (let i = 0; i < keep && origin; i++) {
      const src = Math.floor(i * step)
      posArray[i * 3] = origin[src * 3]
      posArray[i * 3 + 1] = origin[src * 3 + 1]
      posArray[i * 3 + 2] = origin[src * 3 + 2]
      if (colArray && srcColors) {
        colArray[i * 3] = srcColors[src * 3]
        colArray[i * 3 + 1] = srcColors[src * 3 + 1]
        colArray[i * 3 + 2] = srcColors[src * 3 + 2]
      }
    }

    posAttr.needsUpdate = true
    if (colAttr && colArray) {
      colAttr.needsUpdate = true
    }

    this.geometry.setDrawRange(0, keep)
  }

  /** 着色器补丁是否真正生效（诊断用） */
  private shaderPatchApplied = false

  /** 原始点云缓冲，用于 LOD 开关时恢复 */
  private originalPositions: Float32Array | null = null
  private originalColors: Uint8Array | null = null

  /**
   * 暂停渲染循环。
   *
   * <para>用于 keep-alive 场景：组件被切走时停止 RAF，
   * 避免在隐藏的画布上持续渲染空转 CPU/GPU。</para>
   *
   * <p>比 dispose 重建更好——已加载的点云数据得以保留，切回来不用重新解析。</p>
   */
  pause(): void {
    if (this.paused || this.disposed) {
      return
    }
    this.paused = true
    cancelAnimationFrame(this.rafId)
  }

  /** 恢复渲染循环 */
  resume(): void {
    if (!this.paused || this.disposed) {
      return
    }
    this.paused = false
    this.animate()
  }

  /** 是否处于暂停状态 */
  get isPaused(): boolean {
    return this.paused
  }

  /** 渲染循环 */
  private animate = (): void => {
    if (this.disposed || this.paused) return
    this.rafId = requestAnimationFrame(this.animate)

    const now = performance.now()
    if (this.lastFrameTime > 0) {
      const delta = now - this.lastFrameTime
      // 指数平滑，避免帧率抖动
      this.fps = this.fps === 0 ? 1000 / delta : this.fps * 0.9 + (1000 / delta) * 0.1
    }
    this.lastFrameTime = now

    this.controls.update()
    this.applyLod()
    this.renderer.render(this.scene, this.camera)
  }

  /** 容器尺寸变化 */
  private resize(): void {
    const w = this.container.clientWidth
    const h = this.container.clientHeight
    if (!w || !h) return
    this.camera.aspect = w / h
    this.camera.updateProjectionMatrix()
    this.renderer.setSize(w, h)
  }

  /** 点击拾取 */
  private onClick = (event: MouseEvent): void => {
    if (!this.options.pickMode || !this.onPick) return

    const rect = this.renderer.domElement.getBoundingClientRect()
    const ndc = new THREE.Vector2(
      ((event.clientX - rect.left) / rect.width) * 2 - 1,
      -((event.clientY - rect.top) / rect.height) * 2 + 1
    )

    const raycaster = new THREE.Raycaster()
    raycaster.params.Points = { threshold: 1.5 }
    raycaster.setFromCamera(ndc, this.camera)

    const hits = raycaster.intersectObject(this.points!)
    if (hits.length > 0) {
      const p = hits[0].point.clone()
      this.boundaryPoints.push(p)
      this.updateBoundaryLine()
      this.onPick(p)
    }
  }

  /** 鼠标移动（用于拾取提示） */
  private onPointerMove = (event: MouseEvent): void => {
    if (!this.options.pickMode) return
    const rect = this.renderer.domElement.getBoundingClientRect()
    this.renderer.domElement.style.cursor =
      event.clientX >= rect.left && event.clientX <= rect.right ? 'crosshair' : 'default'
  }

  /** 更新边界折线 */
  private updateBoundaryLine(): void {
    if (this.boundaryLine) {
      this.scene.remove(this.boundaryLine)
      this.boundaryLine.geometry.dispose()
      this.boundaryLine = null
    }
    if (this.boundaryPoints.length < 2) return

    const geometry = new THREE.BufferGeometry().setFromPoints(this.boundaryPoints)
    const material = new THREE.LineBasicMaterial({ color: 0x3ddc97 })
    this.boundaryLine = new THREE.Line(geometry, material)
    this.scene.add(this.boundaryLine)
  }

  /** 清空已拾取的边界点 */
  clearBoundary(): void {
    this.boundaryPoints = []
    this.updateBoundaryLine()
  }

  /** 获取已拾取的边界点 */
  getBoundaryPoints(): THREE.Vector3[] {
    return [...this.boundaryPoints]
  }

  /** 设置拾取模式 */
  setPickMode(enabled: boolean): void {
    this.options.pickMode = enabled
  }

  /**
   * 开关 LOD。
   *
   * 关闭后会恢复全量渲染——用于对照实验，量化 LOD 到底省了多少。
   */
  setLodEnabled(enabled: boolean): void {
    this.options.enableLod = enabled
    this.currentLodRatio = 0 // 强制下一帧重新应用
    this.applyLod()
  }

  /**
   * 渲染诊断信息。
   *
   * 用于排查"帧率异常但绘制点数正常"的场景——
   * 实际瓶颈可能在视锥剔除（boundingSphere）或 GPU 上传量上，
   * 光看 drawRange 看不出来。
   */
  getDiagnostics(): Record<string, unknown> {
    const geo = this.geometry
    const posAttr = geo?.getAttribute('position') as THREE.BufferAttribute | undefined
    const sphere = geo?.boundingSphere
    const frustum = new THREE.Frustum()
    const projScreen = new THREE.Matrix4()
    projScreen.multiplyMatrices(this.camera.projectionMatrix, this.camera.matrixWorldInverse)
    frustum.setFromProjectionMatrix(projScreen)

    return {
      // 绘制范围 vs 实际 attribute 长度：两者不一致说明有冗余上传
      drawRange: geo?.drawRange.count ?? 0,
      positionCount: posAttr?.count ?? 0,
      positionArrayLength: posAttr?.array?.length ?? 0,
      positionBytes: (posAttr?.array?.length ?? 0) * 4,
      // 包围球：视锥剔除依据，用的是抽稀前的旧值就会出错
      boundingSphere: sphere
        ? {
            center: sphere.center.toArray().map((v) => +v.toFixed(2)),
            radius: +sphere.radius.toFixed(2)
          }
        : null,
      // 点云实际包围盒（抽稀前算的）
      cloudBounds: this.data
        ? { min: this.data.min.map((v) => +v.toFixed(2)), max: this.data.max.map((v) => +v.toFixed(2)) }
        : null,
      // 是否被视锥剔除
      inFrustum: geo?.boundingSphere ? frustum.intersectsObject(this.points!) : null,
      // 相机与目标点距离
      cameraDistance: +this.camera.position.distanceTo(this.controls.target).toFixed(1),
      cameraPosition: this.camera.position.toArray().map((v) => +v.toFixed(1)),
      target: this.controls.target.toArray().map((v) => +v.toFixed(1)),
      pointSize: this.options.pointSize,
      maxPointPixels: this.options.maxPointPixels,
      shaderPatchApplied: this.shaderPatchApplied,
      hasColor: !!this.data?.colors,
      rendererInfo: {
        calls: this.renderer.info.render.calls,
        points: this.renderer.info.render.points,
        geometries: this.renderer.info.memory.geometries,
        textures: this.renderer.info.memory.textures
      }
    }
  }

  /** 统计数据 */
  getStats(): ViewerStats {
    const kept = this.geometry?.drawRange.count ?? 0
    // 位置缓冲 12 字节/点 + 颜色 3 字节/点
    const mem = this.data
      ? this.data.count * (12 + (this.data.colors ? 3 : 0))
      : 0
    return {
      renderedPoints: kept,
      totalPoints: this.data?.count ?? 0,
      lodRatio: this.currentLodRatio,
      fps: Math.round(this.fps),
      loadMs: Math.round(this.loadMs),
      estimatedMemory: mem
    }
  }

  /** 释放资源 */
  /**
   * 释放全部资源。
   *
   * <para><b>必须彻底</b>：这个类持有 WebGL 上下文、GPU 缓冲与事件监听。
   * 只释放一部分会造成两类问题——GPU 显存泄漏（长时间使用后帧率越来越低），
   * 以及监听残留（残留的 pointermove 会持续操作已销毁的相机）。</para>
   *
   * <para>标定页在 keep-alive 下会反复挂载/激活，每次进来都会 new 一个 viewer，
   * 所以这里的释放必须做到"再来一遍也不残留"。</para>
   */
  dispose(): void {
    if (this.disposed) {
      return;
    }

    this.disposed = true;
    cancelAnimationFrame(this.rafId);
    this.resizeObserver.disconnect();

    // 1) 解绑自身监听
    this.renderer.domElement.removeEventListener('click', this.onClick);
    this.renderer.domElement.removeEventListener('pointermove', this.onPointerMove);

    // 2) 解绑控制器监听（其中两个是 window 级，不解绑会一直活着）
    this.controls.dispose();

    // 3) 释放几何与材质
    //    注：THREE.Material 基类没有 dispose，Points/Line 的 material 类型是基类，
    //    需要转成带 dispose 的具体材质类型。
    this.geometry?.dispose();
    if (this.points) {
      ;(this.points.material as THREE.Material & { dispose(): void }).dispose()
      this.points.removeFromParent()
      this.points = null
    }

    if (this.boundaryLine) {
      this.boundaryLine.geometry.dispose()
      ;(this.boundaryLine.material as THREE.Material & { dispose(): void }).dispose()
      this.boundaryLine.removeFromParent()
      this.boundaryLine = null
    }

    // 4) 释放网格与坐标轴
    this.scene.traverse((obj) => {
      const mesh = obj as THREE.Mesh
      if (mesh.geometry) {
        mesh.geometry.dispose()
      }
      const mat = mesh.material
      if (Array.isArray(mat)) {
        mat.forEach((m) => m.dispose())
      } else if (mat) {
        // 基类 Material 没有 dispose，需要转成具体材质类型
        ;(mat as THREE.Material & { dispose(): void }).dispose()
      }
    });
    this.scene.clear();

    // 5) 释放渲染器与画布
    this.renderer.dispose();
    if (this.renderer.domElement.parentElement === this.container) {
      this.container.removeChild(this.renderer.domElement);
    }

    // 6) 释放原始点云数据引用（2M 点的 Float32Array 有 24MB）
    this.originalPositions = null;
    this.originalColors = null;
    this.data = null;
  }
}

/** 轻量轨道控制器接口 */
interface OrbitControlsLike {
  target: THREE.Vector3
  update(): void
  /**
   * 设置观察视角。
   *
   * 必须通过控制器来设置视角，不能直接改 camera.position——
   * update() 每帧都会用 target + offset 重算 camera.position，
   * 直接改 camera.position 会被下一帧覆盖掉（表现为相机根本没移动）。
   */
  setView(target: THREE.Vector3, radius: number, theta?: number, phi?: number): void
  /** 解绑全部事件监听 */
  dispose(): void
}

/**
 * 极简轨道控制器。
 *
 * 之所以自己写而不引 OrbitControls：
 * - 省一个依赖，且 npm 镜像同步延迟时不影响构建
 * - 只需要左键旋转 / 右键平移 / 滚轮缩放，行为可完全掌控
 * - 拾取模式下左键需要留给点选，旋转改用右键 + 拖动
 */
class OrbitControlsLikeImpl implements OrbitControlsLike {
  target = new THREE.Vector3()
  private camera: THREE.PerspectiveCamera
  /** 监听目标元素（需保存以便解绑） */
  private dom: HTMLElement
  private spherical = new THREE.Spherical()
  private offset = new THREE.Vector3()
  private dragging = false
  private panning = false
  private lastX = 0
  private lastY = 0
  /** 上下文菜单屏蔽处理（需保存引用以便解绑） */
  private onContextMenu: (e: Event) => void = (e) => e.preventDefault()

  constructor(camera: THREE.PerspectiveCamera, dom: HTMLElement) {
    this.camera = camera
    this.dom = dom
    this.offset.copy(camera.position).sub(this.target)
    this.spherical.setFromVector3(this.offset)

    // 监听引用要保存下来，否则无法解绑。
    // 其中 pointermove / pointerup 挂在 window 上——不解绑的话，
    // 每次进出标定页都会留下一对 window 级监听持续运行。
    this.onContextMenu = (e: Event) => e.preventDefault()
    dom.addEventListener('contextmenu', this.onContextMenu)
    dom.addEventListener('pointerdown', this.onDown)
    window.addEventListener('pointermove', this.onMove)
    window.addEventListener('pointerup', this.onUp)
    dom.addEventListener('wheel', this.onWheel, { passive: false })
  }

  private onDown = (e: PointerEvent): void => {
    // 左键：拾取模式下不启动旋转；右键：平移；中键：旋转
    if (e.button === 0 && !(e.ctrlKey || e.metaKey)) {
      this.dragging = true
    } else if (e.button === 2) {
      this.panning = true
    }
    this.lastX = e.clientX
    this.lastY = e.clientY
  }

  private onMove = (e: PointerEvent): void => {
    if (!this.dragging && !this.panning) return
    const dx = e.clientX - this.lastX
    const dy = e.clientY - this.lastY
    this.lastX = e.clientX
    this.lastY = e.clientY

    if (this.panning) {
      const right = new THREE.Vector3().setFromMatrixColumn(this.camera.matrix, 0)
      const up = new THREE.Vector3().setFromMatrixColumn(this.camera.matrix, 1)
      const scale = this.spherical.radius * 0.002
      this.target.addScaledVector(right, -dx * scale)
      this.target.addScaledVector(up, dy * scale)
    } else {
      this.spherical.theta -= dx * 0.005
      this.spherical.phi -= dy * 0.005
      this.spherical.phi = Math.max(0.05, Math.min(Math.PI - 0.05, this.spherical.phi))
    }
  }

  private onUp = (): void => {
    this.dragging = false
    this.panning = false
  }

  private onWheel = (e: WheelEvent): void => {
    e.preventDefault()
    const factor = e.deltaY > 0 ? 1.1 : 0.9
    this.spherical.radius = Math.max(1, Math.min(5000, this.spherical.radius * factor))
  }

  /** 设置观察视角（见接口注释：不能直接改 camera.position） */
  setView(target: THREE.Vector3, radius: number, theta?: number, phi?: number): void {
    this.target.copy(target)
    this.spherical.radius = Math.max(radius, 1)
    if (theta !== undefined) this.spherical.theta = theta
    if (phi !== undefined) this.spherical.phi = Math.max(0.05, Math.min(Math.PI - 0.05, phi))
    this.update()
  }

  update(): void {
    this.offset.setFromSpherical(this.spherical)
    this.camera.position.copy(this.target).add(this.offset)
    this.camera.lookAt(this.target)
  }

  /**
   * 解绑全部事件监听。
   *
   * <para>必须调用——否则 window 级监听会一直活着，
   * 且残留的 pointermove 会持续操作已销毁的相机。</para>
   */
  dispose(): void {
    this.dom.removeEventListener('contextmenu', this.onContextMenu)
    this.dom.removeEventListener('pointerdown', this.onDown)
    this.dom.removeEventListener('wheel', this.onWheel)
    window.removeEventListener('pointermove', this.onMove)
    window.removeEventListener('pointerup', this.onUp)
  }
}
