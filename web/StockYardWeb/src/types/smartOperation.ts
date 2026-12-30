/** 智能作业（3D 可视化料场）前端类型定义，与后端 SmartOperationDto 对齐 */

export interface SmartPileView {
  id: number
  name: string
  number: string
  start: number
  end: number
  volume: number
  weight: number
  materialType: string
}

export interface SmartMaterial {
  id: number
  barCode: string
  name: string
  status: string
  color: string
  volume: number
  weight: number
  modelFile: string
  piles: SmartPileView[]
}

export interface SmartMaterialsResult {
  materials: SmartMaterial[]
  source: string
  stockyardLength: number
}

export interface SmartMachineConfig {
  machineNo: number
  pileCode: string
  pileName: string
  stackingStartAngle: number
  stackingEndAngle: number
  reclaimingStartAngle: number
  reclaimingEndAngle: number
  maxHeight: number
  maxPitchAngle: number
  mixPitchAngle: number
  materialType: string
}

export interface SmartPileClickPayload {
  materialId: number
  materialName: string
  pileCode: string
  pileName: string
  machineNo: string
  operationType: string
  start: number
  end: number
  x: number
  y: number
  z: number
  actualPosition: number
  point2X?: number
  point2Y?: number
  point2Z?: number
  clickTime: string
  useHistoryData: boolean
}

export interface SmartPileClickResult {
  success: boolean
  message: string
  operationType: string
  machineNo: string
  useHistoryData: boolean
  tagsWritten: number
}

export interface SmartTargetPile {
  pileId: string
  pileName: string
  pileCode: string
  barCode: string
  startStation: number
  endStation: number
  materialId: number
  currentMachine: string
  operationType: string
  isNormalOperation: boolean
}

export interface SmartHistoryRecord {
  machineNo: number
  operationMode: number
  operationModeText: string
  xPosition: number
  yPosition: number
  zPosition: number
  startAngle: number
  endAngle: number
  layerCount: number
  createTime: string
}

export interface SmartOperationAnalysis {
  success: boolean
  analysisResult: string
  recommendation: string
  isNormalOperation: boolean
  machineNo: string
  operationType: string
  position: number
  targetPile: SmartTargetPile | null
  historyRecord: SmartHistoryRecord | null
  plcStatus: string
  updatedAt: string
}

export interface SmartPlcSignalPayload {
  machineNo: string
  position: number
  operationType?: string
}

export interface SmartOperationStatus {
  simulation: boolean
  redisAvailable: boolean
  plcConfigured: boolean
  thirdPartyAvailable: boolean
  pileDataSource: string
  timestamp: string
}

/** 3D 场景中用于射线拾取与自动定位的料堆位置信息 */
export interface SmartPilePosition {
  pileId: string
  pileName: string
  pileNumber: string
  materialId: number
  materialName: string
  materialType: string
  start: number
  end: number
  minX: number
  maxX: number
  minY: number
  maxY: number
  minZ: number
  maxZ: number
  centerX: number
  centerY: number
  centerZ: number
  isHorizontal: boolean
}

/** 大机几何参数（移植自原项目 machineParams） */
export interface SmartMachineParam {
  armLength: number
  offset: number
  maxAngle: number
  minAngle: number
  baseHeight: number
}

export interface SmartOperationCoords {
  position: number
  rotationAngle: number
  pitchAngle: number
}
