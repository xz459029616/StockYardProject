/**
 * 智能洞察 API
 * 对应后端 IntelligenceController（全部只读，不写库、不下发指令）。
 */
import { get } from './request'
import type {
  SmartAdviceCenter,
  DeviceHealth,
  MaterialForecast
} from '@/types/intelligence'

/**
 * 统一智能建议中心。
 * 把设备健康、补料风险、数据质量汇总成一条按优先级排序的清单。
 * @param deviceDays 设备健康统计窗口天数
 * @param shifts 物料预测班次数（1~2）
 */
export function fetchSmartAdvices(
  deviceDays = 30,
  shifts = 2
): Promise<SmartAdviceCenter> {
  return get<SmartAdviceCenter>(
    '/intelligence/advices',
    { deviceDays, shifts },
    { silent: true }
  )
}

/** 设备健康度（M2）：按堆给出 0~100 评分。 */
export function fetchDeviceHealth(days = 30): Promise<DeviceHealth> {
  return get<DeviceHealth>('/intelligence/device-health', { days }, { silent: true })
}

/** 物料需求预测（M3）：未来 1~2 班的补料建议。 */
export function fetchMaterialForecast(shifts = 2): Promise<MaterialForecast> {
  return get<MaterialForecast>(
    '/intelligence/material-forecast',
    { shifts },
    { silent: true }
  )
}
