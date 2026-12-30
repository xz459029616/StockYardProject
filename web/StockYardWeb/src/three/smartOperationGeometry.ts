import type {
  SmartMachineParam,
  SmartMaterial,
  SmartOperationCoords,
  SmartPilePosition
} from '@/types/smartOperation'

/** 点或向量的最小三维结构（避免与 three 强耦合，便于纯函数单测） */
export interface Vec3Like {
  x: number
  y: number
  z: number
}

/** 模型包围盒范围 */
export interface BoundsLike {
  min: Vec3Like
  max: Vec3Like
}

/** 大机几何参数（移植自原项目 machineParams） */
export const SMART_MACHINE_PARAMS: Record<string, SmartMachineParam> = {
  '2': { armLength: 33.2, offset: 7.413, maxAngle: 13, minAngle: -9.3, baseHeight: 7.8 },
  '3': { armLength: 33.2, offset: 7.336, maxAngle: 10, minAngle: -9.3, baseHeight: 7.6 },
  '4': { armLength: 33.2, offset: 7.158, maxAngle: 8.5, minAngle: -9.3, baseHeight: 8.1 },
  '5': { armLength: 29.2, offset: 6.913, maxAngle: 3.4, minAngle: -9.3, baseHeight: 7.8 }
}

/**
 * 大机与料条的对应关系及回转角正负规则（与后端 SmartOperationRules.GetAngleSign 一致）：
 * 大机在上半区料条时回转角为正，在下半区料条时为负。
 * A(+2) / B(-2,+3) / C1(-3) / C2(+4) / D(-4,+5) / E(-5)
 */
export const SMART_MACHINE_STRIPS: Record<string, { upper: string; lower: string }> = {
  '2': { upper: 'A', lower: 'B' },
  '3': { upper: 'B', lower: 'C1' },
  '4': { upper: 'C2', lower: 'D' },
  '5': { upper: 'D', lower: 'E' }
}

export const SMART_ANGLE_SIGN_RULES: Record<string, Record<string, number>> = {
  '2': { A: 1, B: -1 },
  '3': { B: 1, C1: -1 },
  '4': { C2: 1, D: -1 },
  '5': { D: 1, E: -1 }
}

/** 按「机号 + 料条编码」取得回转角符号（+1 正角 / -1 负角） */
export function getRotationSign(machineNo: string, barCode: string): number {
  return SMART_ANGLE_SIGN_RULES[machineNo]?.[barCode] ?? 1
}

/** 取得可作业指定料条的机号；优先沿用当前机号，否则取该料条默认大机 */
export function resolveMachineForStrip(barCode: string, preferredMachineNo?: string): string {
  const owners = Object.keys(SMART_MACHINE_STRIPS).filter((no) => {
    const strips = SMART_MACHINE_STRIPS[no]
    return strips.upper === barCode || strips.lower === barCode
  })
  if (preferredMachineNo && owners.includes(preferredMachineNo)) return preferredMachineNo
  return owners[0] ?? '2'
}

/** 配置缺失时的默认回转结束角（符号遵循机号+料条规则） */
export function getDefaultEndAngle(
  machineNo: string,
  barCode: string,
  isStacking: boolean
): number {
  const magnitudes: Record<string, { stack: number; reclaim: number }> = {
    A: { stack: 16, reclaim: 22 },
    B: { stack: machineNo === '3' ? 38 : 60, reclaim: machineNo === '3' ? 45 : 80 },
    C1: { stack: 26, reclaim: 20 },
    C2: { stack: 26, reclaim: 26 },
    D: { stack: machineNo === '5' ? 65 : 60, reclaim: machineNo === '5' ? 65 : 72 },
    E: { stack: 27, reclaim: 56 }
  }
  const value = magnitudes[barCode]?.[isStacking ? 'stack' : 'reclaim'] ?? 26
  return value * getRotationSign(machineNo, barCode)
}

/** 高度 → 俯仰角映射表（2.3m ~ 10m） */
const HEIGHT_ANGLE_POINTS = [
  { h: 2.3, a: -9.3 },
  { h: 4.1, a: -6.2 },
  { h: 5.95, a: -3.0 },
  { h: 7.8, a: 0 },
  { h: 9.45, a: 3.1 },
  { h: 10.0, a: 4.04 }
]

/** 把点击点高度换算为俯仰角（线性插值） */
export function heightToAngleOptimized(height: number): number {
  if (height <= HEIGHT_ANGLE_POINTS[0].h) return HEIGHT_ANGLE_POINTS[0].a
  const last = HEIGHT_ANGLE_POINTS[HEIGHT_ANGLE_POINTS.length - 1]
  if (height >= last.h) return last.a

  for (let i = 0; i < HEIGHT_ANGLE_POINTS.length - 1; i++) {
    const left = HEIGHT_ANGLE_POINTS[i]
    const right = HEIGHT_ANGLE_POINTS[i + 1]
    if (height >= left.h && height <= right.h) {
      const t = (height - left.h) / (right.h - left.h)
      return left.a + t * (right.a - left.a)
    }
  }
  return 0
}

/** 按料条名称获取水平回转角允许范围 */
export function getAngleRange(materialName: string): { min: number; max: number } {
  return materialName.includes('B跨') || materialName.includes('D跨')
    ? { min: 10, max: 40 }
    : { min: 10, max: 26 }
}

/**
 * 计算 GLB 模型归一化缩放系数。
 *
 * 原项目初始 GLB 采用毫米级坐标（最长边约 499700，对应料场 500 米），
 * 直接加载会超出相机 far / OrbitControls.maxDistance 导致画面空白。
 * 统一将最长边缩放到 targetSpan（默认 500），使 1 场景单位约等于 1 米，
 * 与 pile.start/end、大机臂长、回转中心高度等米制参数保持一致。
 */
export function computeModelScale(size: Vec3Like, targetSpan = 500): number {
  const longest = Math.max(Math.abs(size.x), Math.abs(size.y), Math.abs(size.z))
  return longest > 1e-6 ? targetSpan / longest : 1
}

/** 将 3D 点击点换算为料堆实际米数 */
export function calcActualPosition(point: Vec3Like, pile: SmartPilePosition): number {
  const span = pile.end - pile.start
  const ratio = pile.isHorizontal
    ? safeRatio(point.x - pile.minX, pile.maxX - pile.minX)
    : safeRatio(point.z - pile.minZ, pile.maxZ - pile.minZ)
  return pile.start + ratio * span
}

/** 计算大机回转中心的 3D 坐标（用于视觉标记与几何计算） */
export function getMachineCenter3D(
  centerActual: number,
  pile: SmartPilePosition,
  machine: SmartMachineParam,
  endAngle: number,
  angleSign?: number
): Vec3Like {
  const ratio = safeRatio(centerActual - pile.start, pile.end - pile.start)
  const negative = (angleSign ?? (endAngle < 0 ? -1 : 1)) < 0
  if (pile.isHorizontal) {
    return {
      x: pile.minX + ratio * (pile.maxX - pile.minX),
      y: machine.baseHeight,
      z: negative ? pile.minZ - 6 : pile.maxZ + 6
    }
  }
  return {
    x: negative ? pile.minX - 6 : pile.maxX + 6,
    y: machine.baseHeight,
    z: pile.minZ + ratio * (pile.maxZ - pile.minZ)
  }
}

/** 计算回转起始角 Y1 */
export function computeRotationAngle(
  point: Vec3Like,
  pile: SmartPilePosition,
  endAngle: number,
  angleSign?: number
): number {
  const sign = angleSign ?? (endAngle < 0 ? -1 : 1)
  const ratio = pile.isHorizontal
    ? clamp(safeRatio(point.x - pile.minX, pile.maxX - pile.minX), 0, 1)
    : clamp(safeRatio(point.z - pile.minZ, pile.maxZ - pile.minZ), 0, 1)

  // 以走行中心点为基准：越靠近料堆中心回转角越大，越靠近两端越小
  const distanceFromCenter = Math.abs(ratio - 0.5) * 2
  const magnitude = 40 - 30 * distanceFromCenter
  const range = getAngleRange(pile.materialName)
  const clamped = clamp(magnitude, range.min, range.max)

  let finalAngle = sign * clamped
  const endAbs = Math.abs(endAngle)
  if (Math.abs(finalAngle) > endAbs && endAbs >= range.min) {
    finalAngle = sign * Math.max(range.min, endAbs - 1)
  }
  return Number(finalAngle.toFixed(2))
}

/** 计算俯仰角 Z1 */
export function computePitchAngleValue(
  point: Vec3Like,
  center: Vec3Like,
  isStacking: boolean,
  machine: SmartMachineParam,
  bounds: BoundsLike,
  pile: SmartPilePosition
): number {
  const ratio = pile.isHorizontal
    ? clamp(safeRatio(point.x - pile.minX, pile.maxX - pile.minX), 0, 1)
    : clamp(safeRatio(point.z - pile.minZ, pile.maxZ - pile.minZ), 0, 1)

  const modelHeight = bounds.max.y - bounds.min.y
  const relativeY = modelHeight > 0.01
    ? clamp((point.y - bounds.min.y) / modelHeight, 0, 1)
    : 0.5

  const minHeight = 2.3
  const maxHeight = 10.0
  const distanceFromCenter = Math.abs(ratio - 0.5) * 2
  const edgeFactor = 0.6 + 0.4 * (1 - distanceFromCenter)
  const clickHeight = clamp((minHeight + relativeY * (maxHeight - minHeight)) * edgeFactor, minHeight, maxHeight)

  let pitch = heightToAngleOptimized(clickHeight)
  if (isStacking) {
    const horizontalDist = Math.hypot(point.x - center.x, point.z - center.z)
    const compensation = 1 + Math.min(horizontalDist / machine.armLength, 1) * 2
    pitch = heightToAngleOptimized(Math.min(maxHeight, clickHeight + compensation))
  }

  return Number(clamp(pitch, machine.minAngle, machine.maxAngle).toFixed(2))
}

/** 综合计算大机走行位置、回转角、俯仰角 */
export function calcOperationCoords(
  point: Vec3Like,
  pile: SmartPilePosition,
  endAngle: number,
  center: Vec3Like,
  isStacking: boolean,
  machine: SmartMachineParam,
  bounds: BoundsLike,
  angleSign?: number
): SmartOperationCoords {
  const actual = calcActualPosition(point, pile)
  return {
    position: Number((actual + machine.armLength + machine.offset).toFixed(2)),
    rotationAngle: computeRotationAngle(point, pile, endAngle, angleSign),
    pitchAngle: computePitchAngleValue(point, center, isStacking, machine, bounds, pile)
  }
}

/** 根据臂长与结束角计算第二个 3D 点（修复原实现重复乘符号的问题） */
export function computeEndPoint3D(
  center: Vec3Like,
  armLength: number,
  endAngle: number,
  isHorizontal: boolean
): Vec3Like {
  const rad = (endAngle * Math.PI) / 180
  if (isHorizontal) {
    return {
      x: center.x + armLength * Math.cos(rad),
      y: center.y,
      z: center.z + armLength * Math.sin(rad)
    }
  }
  return {
    x: center.x + armLength * Math.sin(rad),
    y: center.y,
    z: center.z + armLength * Math.cos(rad)
  }
}

/** 核对点击下发坐标与角度（与后端 SmartOperationRules.VerifyClickPosition 口径一致） */
export function verifyClickPosition(
  pile: SmartPilePosition,
  coords: SmartOperationCoords,
  actualPosition: number,
  endAngle: number,
  machine: SmartMachineParam,
  pitchLimits?: { min: number; max: number },
  angleSign?: number
): string | null {
  const values = [coords.position, coords.rotationAngle, coords.pitchAngle, actualPosition, endAngle]
  if (values.some((n) => !Number.isFinite(n))) return '坐标包含无效数值（NaN / Infinity）'
  if (actualPosition < pile.start - 0.5 || actualPosition > pile.end + 0.5) {
    return `点击实际位置 ${actualPosition.toFixed(2)}m 不在料堆 ${pile.pileNumber} 区间 ${pile.start}~${pile.end}m 内`
  }
  const expectedX = actualPosition + machine.armLength + machine.offset
  if (Math.abs(coords.position - expectedX) > 2) {
    return `走行位置核对不通过：期望 ${expectedX.toFixed(2)}m，实际 ${coords.position.toFixed(2)}m`
  }
  if (Math.abs(coords.rotationAngle) > 90) return `回转起始角 ${coords.rotationAngle}° 超出合理范围`
  if (Math.abs(endAngle) > 90) return `回转结束角 ${endAngle}° 超出合理范围`
  // 与后端 VerifyClickPosition 保持一致：0° 初始角允许，仅对明显非零角核对符号
  if (angleSign && Math.abs(coords.rotationAngle) > 0.01 && Math.sign(coords.rotationAngle) !== angleSign) {
    return `回转起始角 ${coords.rotationAngle}° 与当前大机/料条规则（${angleSign > 0 ? '正角' : '负角'}）不符`
  }
  if (angleSign && Math.abs(endAngle) > 0.01 && Math.sign(endAngle) !== angleSign) {
    return `回转结束角 ${endAngle}° 与当前大机/料条规则（${angleSign > 0 ? '正角' : '负角'}）不符`
  }
  if (Math.abs(coords.rotationAngle) > Math.abs(endAngle) + 0.5) {
    return `回转起始角 |${coords.rotationAngle}|° 不能大于结束角 |${endAngle}|°`
  }
  const lower = pitchLimits ? Math.min(pitchLimits.min, pitchLimits.max) : machine.minAngle
  const upper = pitchLimits ? Math.max(pitchLimits.min, pitchLimits.max) : machine.maxAngle
  if (coords.pitchAngle < lower - 1 || coords.pitchAngle > upper + 1) {
    return `俯仰角 ${coords.pitchAngle}° 超出大机限位 ${lower}~${upper}°`
  }
  return null
}

/** 将料条与模型包围盒转换为可拾取、可定位的料堆位置列表 */
export function buildPilePositions(
  material: SmartMaterial,
  bounds: BoundsLike,
  stockyardLength: number,
  isHorizontal: boolean
): SmartPilePosition[] {
  const size = {
    x: bounds.max.x - bounds.min.x,
    y: bounds.max.y - bounds.min.y,
    z: bounds.max.z - bounds.min.z
  }
  const denominator = stockyardLength > 0 ? stockyardLength : 500

  return material.piles.map((pile) => {
    const startRatio = pile.start / denominator
    const endRatio = pile.end / denominator
    if (isHorizontal) {
      const minX = bounds.min.x + startRatio * size.x
      const maxX = bounds.min.x + endRatio * size.x
      return {
        pileId: pile.number,
        pileName: pile.name,
        pileNumber: pile.number,
        materialId: material.id,
        materialName: material.name,
        materialType: pile.materialType,
        start: pile.start,
        end: pile.end,
        minX,
        maxX,
        minY: bounds.min.y,
        maxY: bounds.max.y,
        minZ: bounds.min.z,
        maxZ: bounds.max.z,
        centerX: (minX + maxX) / 2,
        centerY: bounds.max.y,
        centerZ: bounds.min.z + size.z / 2,
        isHorizontal: true
      }
    }

    const minZ = bounds.min.z + startRatio * size.z
    const maxZ = bounds.min.z + endRatio * size.z
    return {
      pileId: pile.number,
      pileName: pile.name,
      pileNumber: pile.number,
      materialId: material.id,
      materialName: material.name,
      materialType: pile.materialType,
      start: pile.start,
      end: pile.end,
      minX: bounds.min.x,
      maxX: bounds.max.x,
      minY: bounds.min.y,
      maxY: bounds.max.y,
      minZ,
      maxZ,
      centerX: bounds.min.x + size.x / 2,
      centerY: bounds.max.y,
      centerZ: (minZ + maxZ) / 2,
      isHorizontal: false
    }
  })
}

function safeRatio(numerator: number, denominator: number): number {
  return Math.abs(denominator) < 1e-6 ? 0 : numerator / denominator
}

function clamp(value: number, min: number, max: number): number {
  return Math.max(min, Math.min(max, value))
}
