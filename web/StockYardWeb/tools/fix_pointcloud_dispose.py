#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
修复点云渲染器的资源泄漏：

1. 控制器的 5 个事件监听（含 2 个 window 级）从不解绑
   → 每次进出标定页泄漏一批监听，且残留的 pointermove 会持续操作已销毁的相机。
2. dispose 不释放材质（PointsMaterial / LineBasicMaterial）
   → GPU 侧资源泄漏。
3. dispose 不从场景移除 Points / 边界线
   → 场景对象残留。
"""
import io, os

ROOT = r'C:\Users\StevenXu\WorkBuddy\2026-10-12-14-44\outputs\StockYardPlatform\web\StockYardWeb\src\three'
P = os.path.join(ROOT, 'PointCloudViewer.ts')

s = io.open(P, encoding='utf-8').read()

# ---------- 1) dispose：完整释放 ----------
old = """  dispose(): void {
    this.disposed = true
    cancelAnimationFrame(this.rafId)
    this.resizeObserver.disconnect()
    this.renderer.domElement.removeEventListener('click', this.onClick)
    this.renderer.domElement.removeEventListener('pointermove', this.onPointerMove)
    this.geometry?.dispose()
    this.boundaryLine?.geometry.dispose()
    this.renderer.dispose()
    if (this.renderer.domElement.parentElement === this.container) {
      this.container.removeChild(this.renderer.domElement)
    }
  }"""

new = """  /**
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
    this.geometry?.dispose();
    this.points?.material.dispose();
    this.points?.removeFromParent();
    this.points = null;

    this.boundaryLine?.geometry.dispose();
    this.boundaryLine?.material.dispose();
    this.boundaryLine?.removeFromParent();
    this.boundaryLine = null;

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
        mat.dispose()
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
  }"""
assert old in s
s = s.replace(old, new)

# ---------- 2) 控制器：保存监听引用并提供 dispose ----------
old2 = """    dom.addEventListener('contextmenu', (e) => e.preventDefault())
    dom.addEventListener('pointerdown', this.onDown)
    window.addEventListener('pointermove', this.onMove)
    window.addEventListener('pointerup', this.onUp)
    dom.addEventListener('wheel', this.onWheel, { passive: false })"""

new2 = """    // 监听引用要保存下来，否则无法解绑。
    // 其中 pointermove / pointerup 挂在 window 上——不解绑的话，
    // 每次进出标定页都会留下一对 window 级监听持续运行。
    this.onContextMenu = (e: Event) => e.preventDefault()
    dom.addEventListener('contextmenu', this.onContextMenu)
    dom.addEventListener('pointerdown', this.onDown)
    window.addEventListener('pointermove', this.onMove)
    window.addEventListener('pointerup', this.onUp)
    dom.addEventListener('wheel', this.onWheel, { passive: false })"""
assert old2 in s
s = s.replace(old2, new2)

# ---------- 3) 控制器：加 dispose 与字段 ----------
old3 = """  private dragging = false
  private panning = false
  private lastX = 0
  private lastY = 0"""
new3 = """  private dragging = false
  private panning = false
  private lastX = 0
  private lastY = 0
  /** 上下文菜单屏蔽处理（需保存引用以便解绑） */
  private onContextMenu: (e: Event) => void = (e) => e.preventDefault()"""
assert old3 in s
s = s.replace(old3, new3)

old4 = """  update(): void {
    this.offset.setFromSpherical(this.spherical)
    this.camera.position.copy(this.target).add(this.offset)
    this.camera.lookAt(this.target)
  }
}"""
new4 = """  update(): void {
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
}"""
assert old4 in s
s = s.replace(old4, new4)

# ---------- 4) 控制器接口加 dispose ----------
old5 = """  setView(target: THREE.Vector3, radius: number, theta?: number, phi?: number): void
}"""
new5 = """  setView(target: THREE.Vector3, radius: number, theta?: number, phi?: number): void
  /** 解绑全部事件监听 */
  dispose(): void
}"""
assert old5 in s
s = s.replace(old5, new5)

# ---------- 5) 控制器持有 dom 引用 ----------
old6 = """  private camera: THREE.PerspectiveCamera
  private spherical = new THREE.Spherical()"""
new6 = """  private camera: THREE.PerspectiveCamera
  /** 监听目标元素（需保存以便解绑） */
  private dom: HTMLElement
  private spherical = new THREE.Spherical()"""
assert old6 in s
s = s.replace(old6, new6)

old7 = """    this.camera = camera
    this.offset.copy(camera.position).sub(this.target)"""
new7 = """    this.camera = camera
    this.dom = dom
    this.offset.copy(camera.position).sub(this.target)"""
assert old7 in s
s = s.replace(old7, new7)

io.open(P, 'w', encoding='utf-8').write(s)
print('✓ 点云资源释放已修复')
