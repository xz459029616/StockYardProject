#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
修复 keep-alive 下的定时器与 SignalR 连接泄漏：

主布局用了 <keep-alive :max="5">，被缓存的组件切走时
<b>onBeforeUnmount 不会触发</b>——只有真正销毁时才触发。
结果是：离开看板后，60 秒轮询与 SignalR 连接仍在后台跑，
现场机器 CPU/GPU 空转；标定页的 WebGL 渲染循环也不会停。
"""
import io, os

ROOT = r'C:\Users\StevenXu\WorkBuddy\2026-10-12-14-44\outputs\StockYardPlatform\web\StockYardWeb\src'


def edit(rel, pairs, label):
    p = os.path.join(ROOT, rel.replace('/', os.sep))
    s = io.open(p, encoding='utf-8').read()
    hits = 0
    for a, b in pairs:
        if a in s:
            s = s.replace(a, b); hits += 1
        else:
            print(f'    ! 未匹配：{a[:70]}')
    io.open(p, 'w', encoding='utf-8').write(s)
    print(f'  ✓ {label}（{hits}/{len(pairs)}）')


# ══════════════ DashboardView ══════════════
edit('views/dashboard/DashboardView.vue', [
    ("import { computed, onBeforeUnmount, onMounted, ref } from 'vue'",
     "import { computed, onActivated, onBeforeUnmount, onDeactivated, onMounted, ref } from 'vue'"),
    ("""onMounted(async () => {
  await Promise.all([alertStore.fetchAlerts(), loadTrend(), loadWorkOrders()])
  await connectSignalR()
  startPolling()
})

onBeforeUnmount(async () => {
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
})""",
     """/** 停止轮询与实时连接 */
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
  await Promise.all([alertStore.fetchAlerts(), loadTrend(), loadWorkOrders()])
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
  await connectSignalR()
  startPolling()
})

/** 组件真正销毁时兜底清理（onDeactivated 已处理大部分情况） */
onBeforeUnmount(async () => {
  await stopBackgroundWork()
})"""),
], 'DashboardView 生命周期')

# ══════════════ 标定页：点云渲染循环同样要停 ══════════════
edit('views/calibration/CalibrationView.vue', [
    ("import { computed, onBeforeUnmount, onMounted, reactive, ref } from 'vue'",
     "import { computed, onActivated, onBeforeUnmount, onDeactivated, onMounted, reactive, ref } from 'vue'"),
], 'CalibrationView 引入生命周期钩子')
