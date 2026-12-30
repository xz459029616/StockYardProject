/**
 * 物料预警 API
 * 对应后端 MaterialAlertController 的 GET /api/alert/material
 */
import { get } from './request'
import type { MaterialAlertDto } from '@/types/business'
import type { MaterialAlertConfig } from '@/types/analytics'

/**
 * 查询物料充足性预警列表。
 * 服务端按可支撑天数升序返回，红色预警在前。
 * 实时推送通过 SignalR 订阅 AlertHub，本接口用于首次加载与手动刷新。
 */
export function listMaterialAlerts(): Promise<MaterialAlertDto[]> {
  return get<MaterialAlertDto[]>('/alert/material', undefined, { silent: true })
}

/**
 * 当前生效的预警参数（S1.6）：缺料红/黄阈值、消耗回溯窗口、料多吨位上限。
 * 把参数外显，避免"为什么这堆报警"变成黑盒判定。
 */
export function fetchAlertConfig(): Promise<MaterialAlertConfig> {
  return get<MaterialAlertConfig>('/alert/config', undefined, { silent: true })
}

/* ---------- 兼容别名（供既有页面使用） ---------- */

/** @deprecated 请改用 listMaterialAlerts */
export const fetchAlerts = listMaterialAlerts

/** @deprecated 已读标记功能服务端暂未提供，保留空实现以免页面报错 */
export async function markAlertRead(_id: string): Promise<void> {
  /* 服务端未提供已读标记接口，此处不做实际请求 */
}

/** @deprecated 同上 */
export async function markAllAlertsRead(): Promise<void> {
  /* 服务端未提供批量已读接口 */
}
