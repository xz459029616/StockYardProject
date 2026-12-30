import { get, post } from './request'
import type {
  SmartMaterialsResult,
  SmartMachineConfig,
  SmartOperationAnalysis,
  SmartOperationStatus,
  SmartPileClickPayload,
  SmartPileClickResult,
  SmartPlcSignalPayload
} from '@/types/smartOperation'

/** 获取 6 条料条、默认初始 GLB 模型路径与料堆分区 */
export function fetchSmartMaterials() {
  return get<SmartMaterialsResult>('/smart-operation/materials')
}

/** 查询大机-料条角度配置（无匹配时由调用方按规则降级，不弹全局 404 提示） */
export function fetchSmartMachineConfig(machineNo: string, pileCode: string, materialType?: string) {
  return get<SmartMachineConfig>('/smart-operation/machine-config', { machineNo, pileCode, materialType }, { silent: true })
}

/** 获取 PLC 下发目标料堆与方案分析结果 */
export function fetchSmartAnalysisResult() {
  return get<SmartOperationAnalysis>('/smart-operation/analysis-result')
}

/** 获取最近一次 PLC 目标料堆（供页面加载后自动定位） */
export function fetchSmartLatestTargetPile() {
  return get<SmartOperationAnalysis>('/smart-operation/latest-target-pile')
}

/** 获取数据源与 PLC 通道状态 */
export function fetchSmartOperationStatus() {
  return get<SmartOperationStatus>('/smart-operation/status')
}

/** 提交 3D 双击双点参数并下发 PLC */
export function submitSmartPileClick(payload: SmartPileClickPayload) {
  return post<SmartPileClickResult>('/smart-operation/pile-click', payload, { silent: true })
}

/** 按具体料堆及其历史记录解析机号、作业、PLC 料位与方案分析 */
export function fetchSmartPileAnalysis(pileCode: string) {
  return get<SmartOperationAnalysis>('/smart-operation/pile-analysis', { pileCode }, { silent: true })
}

/** 模拟 PLC 下发指定料位号，触发料堆定位与调度 */
export function submitSmartPlcSignal(payload: SmartPlcSignalPayload) {
  return post<SmartOperationAnalysis>('/smart-operation/simulate-plc-signal', payload, { silent: true })
}

/** 按具体料堆动态解析机号与料位，模拟 PLC 下发并自动定位 */
export function submitSmartPilePlcSignal(pileCode: string) {
  return post<SmartOperationAnalysis>('/smart-operation/simulate-pile-signal', { pileCode }, { silent: true })
}
