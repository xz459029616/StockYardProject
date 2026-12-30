/**
 * 物料预警状态管理（Pinia）
 *
 * 提供预警列表、SignalR 实时推送、轮询兜底。
 *
 * 重要：后端物料预警是<b>按料堆的当前状态</b>，不是逐条事件流——
 * 每条预警对应一个料堆，同一料堆只有一条最新状态。
 * 因此没有"已读/未读"概念，也没有条目 id，排序键是堆号。
 */
import { defineStore } from 'pinia'
import { ref, computed } from 'vue'
import { listMaterialAlerts } from '@/api/alert'
import type { MaterialAlertDto } from '@/types/business'
import { AlertLevel } from '@/types/business'

export const useAlertStore = defineStore('alert', () => {
  /** 预警列表 */
  const alerts = ref<MaterialAlertDto[]>([])
  /** 加载中 */
  const loading = ref<boolean>(false)
  /** 是否已通过 SignalR 建立连接（用于页面展示实时状态） */
  const realtimeConnected = ref<boolean>(false)
  /** 最近一次推送时间 */
  const lastPushAt = ref<string>('')

  /** 预警条数（物料预警没有"未读"概念，用总数代替） */
  const alertCount = computed<number>(() => alerts.value.length)

  /** 红色预警（必须置顶显示，不可折叠） */
  const redAlerts = computed<MaterialAlertDto[]>(() =>
    alerts.value.filter((a) => a.level === AlertLevel.Red)
  )

  /** 黄色预警 */
  const yellowAlerts = computed<MaterialAlertDto[]>(() =>
    alerts.value.filter((a) => a.level === AlertLevel.Yellow)
  )

  /** 正常级别（当前充足，不预警） */
  const normalAlerts = computed<MaterialAlertDto[]>(() =>
    alerts.value.filter((a) => a.level === AlertLevel.None)
  )

  /**
   * 排序后的预警：红色 → 黄色 → 正常；同级按可支撑天数升序。
   *
   * 可支撑天数为 null 表示"无消耗记录"，排在同级最后——
   * 无消耗不代表有风险，但也无法评估，应排在已评估项之后。
   */
  const sortedAlerts = computed<MaterialAlertDto[]>(() => {
    const weight: Record<number, number> = {
      [AlertLevel.Red]: 0,
      [AlertLevel.Yellow]: 1,
      [AlertLevel.None]: 2
    }
    return [...alerts.value].sort((a, b) => {
      const w = (weight[a.level] ?? 9) - (weight[b.level] ?? 9)
      if (w !== 0) return w
      // null 视为无穷大，排在后面
      const da = a.availableDays ?? Number.MAX_SAFE_INTEGER
      const db = b.availableDays ?? Number.MAX_SAFE_INTEGER
      if (da !== db) return da - db
      return a.pileNo.localeCompare(b.pileNo)
    })
  })

  /** 拉取预警列表（首次加载 / 轮询兜底） */
  async function fetchAlerts(): Promise<void> {
    loading.value = true
    try {
      alerts.value = await listMaterialAlerts()
    } catch {
      // 静默失败：保留上一次数据，避免看板闪烁
    } finally {
      loading.value = false
    }
  }

  /**
   * 接收 SignalR 推送的预警。
   *
   * 服务端推送的是<b>整份预警列表</b>（见 LedgerJobService），不是单条增量，
   * 因此这里直接整体替换——同一料堆只保留最新状态，天然无重复。
   */
  function pushFromSignalR(list: MaterialAlertDto[] | MaterialAlertDto): void {
    if (!list) return
    lastPushAt.value = new Date().toISOString()
    alerts.value = Array.isArray(list) ? list : [list]
  }

  /** 清空预警（登出时调用） */
  function reset(): void {
    alerts.value = []
    realtimeConnected.value = false
    lastPushAt.value = ''
  }

  return {
    alerts,
    loading,
    realtimeConnected,
    lastPushAt,
    alertCount,
    redAlerts,
    yellowAlerts,
    normalAlerts,
    sortedAlerts,
    fetchAlerts,
    pushFromSignalR,
    reset
  }
})
