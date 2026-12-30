import * as THREE from 'three'
import { OrbitControls } from 'three/examples/jsm/controls/OrbitControls.js'
import { GLTFLoader } from 'three/examples/jsm/loaders/GLTFLoader.js'
import { buildPilePositions, computeModelScale, type BoundsLike, type Vec3Like } from './smartOperationGeometry'
import type { SmartMaterial, SmartOperationCoords, SmartPilePosition } from '@/types/smartOperation'

export interface SmartPickEvent {
  point: Vec3Like
  pile: SmartPilePosition
  isDoubleClick: boolean
}

export interface SmartViewerOptions {
  onPick?: (event: SmartPickEvent) => void
  onLoaded?: (pilePositions: SmartPilePosition[], bounds: BoundsLike) => void
  onError?: (message: string) => void
}

/**
 * 智能作业 3D 料场查看器。
 *
 * <para>基于项目已有 three@0.169 实现，替代原 Razor 页面中 6000 行内联脚本：
 * 支持初始 GLB 模型加载、料堆边界/标签、射线拾取（区分拖拽与点击）、
 * 双击触发堆取料参数、PLC 目标料堆自动聚焦与高亮，以及完整的 GPU 资源释放。</para>
 */
export class SmartStockyardViewer {
  private readonly container: HTMLElement
  private readonly options: SmartViewerOptions
  private readonly scene: THREE.Scene
  private readonly camera: THREE.PerspectiveCamera
  private readonly renderer: THREE.WebGLRenderer
  private readonly controls: OrbitControls
  private readonly loader: GLTFLoader
  private readonly sunLight: THREE.DirectionalLight
  private readonly raycaster = new THREE.Raycaster()
  private readonly resizeObserver: ResizeObserver
  private readonly disposableObjects: Array<{ dispose: () => void }> = []

  private gridHelper: THREE.GridHelper | null = null
  private currentModel: THREE.Object3D | null = null
  private pilePositions: SmartPilePosition[] = []
  private boundaryObjects: THREE.Object3D[] = []
  private markerObjects: THREE.Object3D[] = []
  private highlightObjects: THREE.Object3D[] = []
  private bounds: BoundsLike = { min: { x: 0, y: 0, z: 0 }, max: { x: 1, y: 1, z: 1 } }
  private isHorizontal = false
  private rafId = 0
  private paused = false
  private disposed = false
  private loadSequence = 0
  private overviewBox: THREE.Box3 | null = null
  private isOverviewView = true
  private pointerStart: { x: number; y: number } | null = null

  /** 创建查看器。 */
  constructor(container: HTMLElement, options: SmartViewerOptions = {}) {
    this.container = container
    this.options = options

    this.scene = new THREE.Scene()
    this.scene.background = new THREE.Color(0x182231)
    // 不启用近景雾效，避免远距离观察 500m 料条时画面发灰发糊
    this.scene.fog = null

    const width = Math.max(container.clientWidth, 1)
    const height = Math.max(container.clientHeight, 1)
    this.camera = new THREE.PerspectiveCamera(45, width / height, 0.1, 6000)
    this.camera.position.set(220, 170, 260)

    this.renderer = new THREE.WebGLRenderer({ antialias: true, alpha: false, powerPreference: 'high-performance' })
    this.renderer.setPixelRatio(Math.min(window.devicePixelRatio || 1, 3))
    this.renderer.setSize(width, height)
    this.renderer.outputColorSpace = THREE.SRGBColorSpace
    // 原版 r128 未启用 ACES 色调映射；线性映射避免压缩高光与压暗中间调，保留模型本身的明亮色彩
    this.renderer.toneMapping = THREE.LinearToneMapping
    this.renderer.toneMappingExposure = 1.28
    this.renderer.shadowMap.enabled = true
    this.renderer.shadowMap.type = THREE.PCFSoftShadowMap
    container.appendChild(this.renderer.domElement)

    this.controls = new OrbitControls(this.camera, this.renderer.domElement)
    this.controls.enableDamping = true
    this.controls.dampingFactor = 0.06
    this.controls.minDistance = 10
    this.controls.maxDistance = 2000
    this.controls.maxPolarAngle = Math.PI / 2 - 0.02
    this.controls.target.set(0, 6, 0)

    this.loader = new GLTFLoader()
    this.sunLight = this.addLightsAndGround()

    this.renderer.domElement.addEventListener('pointerdown', this.onPointerDown)
    this.renderer.domElement.addEventListener('pointerup', this.onPointerUp)
    this.renderer.domElement.addEventListener('dblclick', this.onDoubleClick)
    this.renderer.domElement.addEventListener('contextmenu', this.onContextMenu)

    this.resizeObserver = new ResizeObserver(() => this.resize())
    this.resizeObserver.observe(container)
    this.animate()
  }

  /** 加载指定料条的 GLB 模型并重建料堆边界。 */
  async loadMaterial(material: SmartMaterial, stockyardLength = 500): Promise<void> {
    if (this.disposed) return
    const sequence = ++this.loadSequence
    this.clearModel()

    try {
      const gltf = await this.loader.loadAsync(material.modelFile)
      // 快速连续切换料条时，丢弃过期加载结果，避免旧模型覆盖当前选中模型
      if (this.disposed || sequence !== this.loadSequence) {
        this.disposeObject(gltf.scene)
        return
      }

      this.currentModel = gltf.scene
      gltf.scene.traverse((child) => {
        if (child instanceof THREE.Mesh) {
          child.castShadow = true
          child.receiveShadow = true
        }
      })

      // 初始 GLB 为毫米级坐标，按料场长度统一归一化到米制，再水平居中、底部贴地
      const rawBox = new THREE.Box3().setFromObject(gltf.scene)
      const rawSize = rawBox.getSize(new THREE.Vector3())
      const scale = computeModelScale(rawSize, stockyardLength)
      gltf.scene.scale.setScalar(scale)
      gltf.scene.updateMatrixWorld(true)
      const scaledBox = new THREE.Box3().setFromObject(gltf.scene)
      const scaledCenter = scaledBox.getCenter(new THREE.Vector3())
      gltf.scene.position.set(-scaledCenter.x, -scaledBox.min.y, -scaledCenter.z)
      gltf.scene.updateMatrixWorld(true)
      this.scene.add(gltf.scene)

      const box = new THREE.Box3().setFromObject(gltf.scene)
      const size = box.getSize(new THREE.Vector3())
      this.bounds = {
        min: { x: box.min.x, y: box.min.y, z: box.min.z },
        max: { x: box.max.x, y: box.max.y, z: box.max.z }
      }
      this.isHorizontal = size.x >= size.z
      this.overviewBox = box.clone()
      this.isOverviewView = true
      this.fitShadowCamera(box)
      this.fitCamera(box)

      this.pilePositions = buildPilePositions(material, this.bounds, stockyardLength, this.isHorizontal)
      this.buildBoundaries()
      this.options.onLoaded?.(this.pilePositions, this.bounds)
    } catch (error) {
      const message = error instanceof Error ? error.message : '模型加载失败'
      this.options.onError?.(`加载 ${material.name} 模型失败：${message}`)
    }
  }

  /** 聚焦并高亮指定编号的料堆（点击左下角料堆标签或 PLC 自动定位入口）。 */
  focusOnPile(pileNumber: string): SmartPilePosition | null {
    const pile = this.pilePositions.find((p) =>
      p.pileNumber === pileNumber || p.pileName === pileNumber || p.pileId === pileNumber)
    if (!pile) return null

    // 按料堆自身范围构造紧凑取景框（略留周边参照），放大对应料堆比例
    const center = new THREE.Vector3(pile.centerX, (pile.minY + pile.maxY) / 2, pile.centerZ)
    const spanX = Math.max(pile.maxX - pile.minX, 10)
    const spanZ = Math.max(pile.maxZ - pile.minZ, 10)
    const spanY = Math.max(pile.maxY - pile.minY, 6)
    const focusBox = new THREE.Box3(
      new THREE.Vector3(pile.centerX - spanX * 0.72, center.y - spanY * 0.6, pile.centerZ - spanZ * 0.62),
      new THREE.Vector3(pile.centerX + spanX * 0.72, center.y + spanY * 0.9, pile.centerZ + spanZ * 0.62)
    )
    this.isOverviewView = false
    this.fitCamera(focusBox, 0.92)

    this.clearHighlights()
    const geometry = new THREE.BoxGeometry(spanX, spanY, spanZ)
    const edges = new THREE.EdgesGeometry(geometry)
    geometry.dispose()
    const material = new THREE.LineBasicMaterial({ color: 0xffd166, linewidth: 2 })
    const box = new THREE.LineSegments(edges, material)
    box.position.copy(center)
    this.scene.add(box)
    this.highlightObjects.push(box)
    return pile
  }

  /** 显示点击标记。 */
  setClickMarker(point: Vec3Like): void {
    this.removeMarkers()
    const geometry = new THREE.SphereGeometry(0.9, 16, 16)
    const material = new THREE.MeshBasicMaterial({ color: 0x2ea043, depthTest: false })
    const marker = new THREE.Mesh(geometry, material)
    marker.position.set(point.x, point.y + 0.6, point.z)
    marker.renderOrder = 10
    this.scene.add(marker)
    this.markerObjects.push(marker)
  }

  /** 显示大机回转中心与起始参数标记（覆盖旧标记，避免连续点击累积对象）。 */
  setMachineCenterMarker(center: Vec3Like, coords: SmartOperationCoords): void {
    this.removeMarkers()
    const geometry = new THREE.CylinderGeometry(1, 1, 4, 16)
    const material = new THREE.MeshBasicMaterial({ color: 0x58a6ff })
    const marker = new THREE.Mesh(geometry, material)
    marker.position.set(center.x, center.y + 2, center.z)
    marker.userData = { coords }
    this.scene.add(marker)
    this.markerObjects.push(marker)
  }

  /** 清除点击与参数标记。 */
  clearMarkers(): void {
    this.removeMarkers()
  }

  /** 显示/隐藏料堆边界线和标签。 */
  setBoundaryVisible(visible: boolean): void {
    this.boundaryObjects.forEach((obj) => { obj.visible = visible })
  }

  /** 重置视角到当前模型全局。 */
  resetView(): void {
    const min = new THREE.Vector3(this.bounds.min.x, this.bounds.min.y, this.bounds.min.z)
    const max = new THREE.Vector3(this.bounds.max.x, this.bounds.max.y, this.bounds.max.z)
    this.overviewBox = new THREE.Box3(min, max)
    this.isOverviewView = true
    this.fitCamera(this.overviewBox)
  }

  /** 按倍率缩放视角（factor < 1 放大，> 1 缩小）。 */
  zoom(factor: number): void {
    this.isOverviewView = false
    const offset = this.camera.position.clone().sub(this.controls.target)
    const distance = Math.max(this.controls.minDistance, Math.min(this.controls.maxDistance, offset.length() * factor))
    this.camera.position.copy(this.controls.target).add(offset.normalize().multiplyScalar(distance))
    this.controls.update()
  }

  /** 显示/隐藏地面网格（对应原版「切换网格」）。 */
  setGridVisible(visible: boolean): void {
    if (this.gridHelper) this.gridHelper.visible = visible
  }

  /** 暂停渲染（用于 keep-alive 切出页面）。 */
  pause(): void {
    this.paused = true
  }

  /** 恢复渲染。 */
  resume(): void {
    if (!this.disposed) {
      this.paused = false
    }
  }

  /** 释放所有 GPU 资源并移除事件监听。 */
  dispose(): void {
    if (this.disposed) return
    this.disposed = true
    cancelAnimationFrame(this.rafId)
    this.resizeObserver.disconnect()
    this.renderer.domElement.removeEventListener('pointerdown', this.onPointerDown)
    this.renderer.domElement.removeEventListener('pointerup', this.onPointerUp)
    this.renderer.domElement.removeEventListener('dblclick', this.onDoubleClick)
    this.renderer.domElement.removeEventListener('contextmenu', this.onContextMenu)
    this.controls.dispose()
    this.clearModel()
    this.disposableObjects.forEach((item) => item.dispose())
    this.disposableObjects.length = 0
    this.renderer.dispose()
    this.renderer.domElement.remove()
  }

  private addLightsAndGround(): THREE.DirectionalLight {
    // 多光源组合：环境光 + 天穹光 + 主方向光 + 反向补光，还原原版明亮清晰的工业料场观感
    const ambient = new THREE.AmbientLight(0xffffff, 1.25)
    const hemisphere = new THREE.HemisphereLight(0xeef6ff, 0x64748b, 0.9)
    const directional = new THREE.DirectionalLight(0xffffff, 1.85)
    directional.position.set(300, 520, 260)
    directional.castShadow = true
    directional.shadow.mapSize.set(2048, 2048)
    directional.shadow.camera.left = -400
    directional.shadow.camera.right = 400
    directional.shadow.camera.top = 400
    directional.shadow.camera.bottom = -400
    directional.shadow.camera.near = 10
    directional.shadow.camera.far = 1600
    directional.shadow.bias = -0.0002
    directional.shadow.normalBias = 0.15
    directional.shadow.radius = 3
    this.scene.add(directional.target)
    const fill = new THREE.DirectionalLight(0xd6e8ff, 0.8)
    fill.position.set(-260, 240, -180)
    const grid = new THREE.GridHelper(1200, 60, 0x6a83a3, 0x3d4d63)
    this.gridHelper = grid
    const ground = new THREE.Mesh(
      new THREE.PlaneGeometry(2000, 2000),
      new THREE.MeshStandardMaterial({ color: 0x2c3a4c, roughness: 0.92, metalness: 0.04 })
    )
    ground.rotation.x = -Math.PI / 2
    ground.position.y = -0.05
    ground.receiveShadow = true
    this.scene.add(ambient, hemisphere, directional, fill, grid, ground)
    this.disposableObjects.push(grid.geometry, grid.material as THREE.Material, ground.geometry, ground.material as THREE.Material)
    return directional
  }

  /** 按模型实际包围盒收紧主光阴影相机，避免 500m 场景阴影糊成暗块。 */
  private fitShadowCamera(box: THREE.Box3): void {
    const center = box.getCenter(new THREE.Vector3())
    const size = box.getSize(new THREE.Vector3())
    const half = Math.max(size.x, size.z) * 0.72 + 30
    const cam = this.sunLight.shadow.camera
    cam.left = -half
    cam.right = half
    cam.top = half
    cam.bottom = -half
    cam.near = 20
    cam.far = Math.max(900, half * 4)
    cam.updateProjectionMatrix()
    this.sunLight.position.set(center.x + half * 0.85, Math.max(box.max.y + 280, 320), center.z + half * 0.65)
    this.sunLight.target.position.copy(center)
    this.sunLight.target.updateMatrixWorld()
  }

  private buildBoundaries(): void {
    this.boundaryObjects.forEach((obj) => this.disposeObject(obj))
    this.boundaryObjects = []

    for (const pile of this.pilePositions) {
      const startMaterial = new THREE.LineBasicMaterial({ color: 0x58a6ff })
      const startGeo = this.createBoundaryGeometry(pile, true)
      const startLine = new THREE.Line(startGeo, startMaterial)
      this.scene.add(startLine)
      this.boundaryObjects.push(startLine)

      const endMaterial = new THREE.LineBasicMaterial({ color: 0xf0885a })
      const endGeo = this.createBoundaryGeometry(pile, false)
      const endLine = new THREE.Line(endGeo, endMaterial)
      this.scene.add(endLine)
      this.boundaryObjects.push(endLine)

      const label = this.createLabel(`${pile.pileNumber}\n${pile.start}-${pile.end}m`, pile.centerX, pile.centerY + 3, pile.centerZ)
      this.scene.add(label)
      this.boundaryObjects.push(label)
    }
  }

  private createBoundaryGeometry(pile: SmartPilePosition, isStart: boolean): THREE.BufferGeometry {
    const height = Math.max(pile.maxY - pile.minY, 4)
    if (pile.isHorizontal) {
      const x = isStart ? pile.minX : pile.maxX
      return new THREE.BufferGeometry().setFromPoints([
        new THREE.Vector3(x, pile.minY, pile.minZ),
        new THREE.Vector3(x, pile.minY + height, pile.maxZ)
      ])
    }
    const z = isStart ? pile.minZ : pile.maxZ
    return new THREE.BufferGeometry().setFromPoints([
      new THREE.Vector3(pile.minX, pile.minY, z),
      new THREE.Vector3(pile.maxX, pile.minY + height, z)
    ])
  }

  private createLabel(text: string, x: number, y: number, z: number): THREE.Sprite {
    const canvas = document.createElement('canvas')
    canvas.width = 256
    canvas.height = 96
    const ctx = canvas.getContext('2d')
    if (ctx) {
      ctx.fillStyle = 'rgba(13, 17, 23, 0.82)'
      ctx.fillRect(0, 0, canvas.width, canvas.height)
      ctx.fillStyle = '#e6edf3'
      ctx.font = 'bold 28px sans-serif'
      ctx.textAlign = 'center'
      text.split('\n').forEach((line, index) => {
        ctx.fillText(line, canvas.width / 2, 38 + index * 36)
      })
    }
    const texture = new THREE.CanvasTexture(canvas)
    const sprite = new THREE.Sprite(new THREE.SpriteMaterial({ map: texture, depthTest: false }))
    sprite.position.set(x, y, z)
    sprite.scale.set(12, 4.5, 1)
    return sprite
  }

  /**
   * 按画布宽高比自适应计算紧凑视距，使模型/料堆按显示比例尽可能占满画布。
   * 通过把包围盒 8 个角点投影到相机基向量上求最小视距，避免固定倍率在大屏上显得偏小。
   */
  private fitCamera(box: THREE.Box3, padding = 1.08): void {
    const center = box.getCenter(new THREE.Vector3())
    // 适度抬升俯角：既让长料条横向铺满画布，又充分展示 50m 纵深，避免模型被压成一条细线
    const dir = new THREE.Vector3(0.10, 0.52, 0.85).normalize()
    const right = new THREE.Vector3().crossVectors(new THREE.Vector3(0, 1, 0), dir).normalize()
    const up = new THREE.Vector3().crossVectors(dir, right).normalize()
    const vHalf = Math.tan((this.camera.fov * Math.PI) / 360)
    const hHalf = vHalf * Math.max(this.camera.aspect, 0.2)

    let distance = 18
    for (const x of [box.min.x, box.max.x]) {
      for (const y of [box.min.y, box.max.y]) {
        for (const z of [box.min.z, box.max.z]) {
          const rel = new THREE.Vector3(x - center.x, y - center.y, z - center.z)
          const depth = rel.dot(dir)
          distance = Math.max(
            distance,
            depth + Math.abs(rel.dot(right)) / hHalf,
            depth + Math.abs(rel.dot(up)) / vHalf
          )
        }
      }
    }

    this.camera.position.copy(center).addScaledVector(dir, Math.max(this.controls.minDistance + 1, distance * padding))
    this.controls.target.copy(center)
    this.controls.update()
  }

  private pickAt(clientX: number, clientY: number): SmartPickEvent | null {
    if (!this.currentModel || this.pilePositions.length === 0) return null
    const rect = this.renderer.domElement.getBoundingClientRect()
    if (rect.width === 0 || rect.height === 0) return null

    const mouse = new THREE.Vector2(
      ((clientX - rect.left) / rect.width) * 2 - 1,
      -((clientY - rect.top) / rect.height) * 2 + 1
    )
    this.raycaster.setFromCamera(mouse, this.camera)
    const hits = this.raycaster.intersectObject(this.currentModel, true)
    if (hits.length === 0) return null

    const point = hits[0].point
    const pile = this.findPileAtPoint(point)
    if (!pile) return null
    return { point: { x: point.x, y: point.y, z: point.z }, pile, isDoubleClick: false }
  }

  private findPileAtPoint(point: THREE.Vector3): SmartPilePosition | null {
    return this.pilePositions.find((pile) =>
      point.x >= pile.minX - 0.01 &&
      point.x <= pile.maxX + 0.01 &&
      point.z >= pile.minZ - 0.01 &&
      point.z <= pile.maxZ + 0.01
    ) ?? null
  }

  private readonly onPointerDown = (event: PointerEvent): void => {
    this.pointerStart = { x: event.clientX, y: event.clientY }
  }

  private readonly onPointerUp = (event: PointerEvent): void => {
    if (!this.pointerStart || event.button !== 0) return
    const moved = Math.hypot(event.clientX - this.pointerStart.x, event.clientY - this.pointerStart.y)
    this.pointerStart = null
    // 拖拽旋转视角时不触发拾取，修复原项目视角操作误发作业参数的问题
    if (moved > 5) return

    const picked = this.pickAt(event.clientX, event.clientY)
    if (picked) {
      this.setClickMarker(picked.point)
      this.options.onPick?.(picked)
    }
  }

  private readonly onDoubleClick = (event: MouseEvent): void => {
    const picked = this.pickAt(event.clientX, event.clientY)
    if (picked) {
      this.setClickMarker(picked.point)
      this.options.onPick?.({ ...picked, isDoubleClick: true })
    }
  }

  private readonly onContextMenu = (event: MouseEvent): void => {
    event.preventDefault()
  }

  private clearModel(): void {
    this.removeMarkers()
    this.clearHighlights()
    this.boundaryObjects.forEach((obj) => this.disposeObject(obj))
    this.boundaryObjects = []
    this.pilePositions = []
    if (this.currentModel) {
      this.disposeObject(this.currentModel)
      this.scene.remove(this.currentModel)
      this.currentModel = null
    }
  }

  private removeMarkers(): void {
    this.markerObjects.forEach((obj) => this.disposeObject(obj))
    this.markerObjects = []
  }

  private clearHighlights(): void {
    this.highlightObjects.forEach((obj) => this.disposeObject(obj))
    this.highlightObjects = []
  }

  private disposeObject(root: THREE.Object3D): void {
    const textures = new Set<THREE.Texture>()
    const releaseMaterial = (mat?: THREE.Material): void => {
      if (!mat) return
      // GLB 材质可能含 map/normalMap/roughnessMap/emissiveMap 等多种贴图，统一收集去重后释放
      for (const value of Object.values(mat)) {
        if (value instanceof THREE.Texture) {
          textures.add(value)
        }
      }
      mat.dispose()
    }

    root.traverse((child) => {
      if (child instanceof THREE.Mesh || child instanceof THREE.Line || child instanceof THREE.Points) {
        child.geometry?.dispose()
        const materials = Array.isArray(child.material) ? child.material : [child.material]
        materials.forEach(releaseMaterial)
      } else if (child instanceof THREE.Sprite) {
        releaseMaterial(child.material)
      }
    })
    textures.forEach((texture) => texture.dispose())
    root.parent?.remove(root)
  }

  private resize(): void {
    if (this.disposed) return
    const width = Math.max(this.container.clientWidth, 1)
    const height = Math.max(this.container.clientHeight, 1)
    this.camera.aspect = width / height
    this.camera.updateProjectionMatrix()
    this.renderer.setSize(width, height)
    // 容器比例变化时按新视野重新完整适配模型，避免缩放页面后模型被裁切或留白过多
    if (this.isOverviewView && this.overviewBox) {
      this.fitCamera(this.overviewBox)
    }
  }

  private animate = (): void => {
    if (this.disposed) return
    this.rafId = requestAnimationFrame(this.animate)
    if (this.paused) return
    this.controls.update()
    this.renderer.render(this.scene, this.camera)
  }
}
