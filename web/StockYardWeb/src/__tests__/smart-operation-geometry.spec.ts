import { describe, expect, it } from 'vitest'
import {
  SMART_MACHINE_PARAMS,
  SMART_MACHINE_STRIPS,
  buildPilePositions,
  calcActualPosition,
  calcOperationCoords,
  computeModelScale,
  computeEndPoint3D,
  computeRotationAngle,
  getAngleRange,
  getDefaultEndAngle,
  getMachineCenter3D,
  getRotationSign,
  resolveMachineForStrip,
  heightToAngleOptimized,
  verifyClickPosition,
  type BoundsLike
} from '../three/smartOperationGeometry'
import type { SmartMaterial } from '../types/smartOperation'

const bounds: BoundsLike = {
  min: { x: 0, y: 0, z: 0 },
  max: { x: 200, y: 12, z: 30 }
}

const material: SmartMaterial = {
  id: 2,
  barCode: 'B',
  name: 'B跨料条',
  status: '正常',
  color: '#2ea043',
  volume: 1000,
  weight: 1650,
  modelFile: '/storagemodels/B101.glb',
  piles: [
    { id: 1, name: 'B01', number: 'B01', start: 0, end: 250, volume: 1000, weight: 1650, materialType: '球矿' },
    { id: 2, name: 'B02', number: 'B02', start: 250, end: 500, volume: 1000, weight: 1650, materialType: '球矿' }
  ]
}

describe('智能作业 3D 几何算法', () => {
  it('高度转俯仰角按边界与插值返回', () => {
    expect(heightToAngleOptimized(2.3)).toBe(-9.3)
    expect(heightToAngleOptimized(7.8)).toBe(0)
    expect(heightToAngleOptimized(10)).toBeCloseTo(4.04, 2)
    expect(heightToAngleOptimized(5.95)).toBeCloseTo(-3.0, 2)
  })

  it('B跨与D跨的角度范围特殊，其它料条为默认范围', () => {
    expect(getAngleRange('B跨料条')).toEqual({ min: 10, max: 40 })
    expect(getAngleRange('D跨料条')).toEqual({ min: 10, max: 40 })
    expect(getAngleRange('A跨料条')).toEqual({ min: 10, max: 26 })
  })

  it('水平料条按模型包围盒换算料堆位置', () => {
    const positions = buildPilePositions(material, bounds, 500, true)
    expect(positions).toHaveLength(2)
    expect(positions[0].minX).toBeCloseTo(0, 4)
    expect(positions[0].maxX).toBeCloseTo(100, 4)
    expect(positions[1].minX).toBeCloseTo(100, 4)
    expect(positions[1].maxX).toBeCloseTo(200, 4)
    expect(positions.every((p) => p.isHorizontal)).toBe(true)
  })

  it('点击点实际米数与走行位置计算正确', () => {
    const pile = buildPilePositions(material, bounds, 500, true)[0]
    expect(calcActualPosition({ x: 50, y: 6, z: 15 }, pile)).toBeCloseTo(125, 4)
    const machine = SMART_MACHINE_PARAMS['2']
    const center = getMachineCenter3D(125 + machine.armLength + machine.offset, pile, machine, -30)
    const coords = calcOperationCoords(
      { x: 50, y: 6, z: 15 },
      pile,
      -30,
      center,
      true,
      machine,
      bounds
    )
    expect(coords.position).toBeCloseTo(125 + machine.armLength + machine.offset, 2)
    expect(coords.rotationAngle).toBeLessThan(0)
    expect(coords.pitchAngle).toBeGreaterThanOrEqual(machine.minAngle)
    expect(coords.pitchAngle).toBeLessThanOrEqual(machine.maxAngle)
  })

  it('回转角不超过结束角且符号跟随结束角', () => {
    const pile = buildPilePositions(material, bounds, 500, true)[0]
    const center = getMachineCenter3D(100, pile, SMART_MACHINE_PARAMS['2'], -30)
    expect(computeRotationAngle({ x: 50, y: 6, z: 15 }, pile, -30)).toBeGreaterThanOrEqual(-30)
    expect(computeRotationAngle({ x: 50, y: 6, z: 15 }, pile, 30)).toBeLessThanOrEqual(30)
    expect(center.y).toBe(SMART_MACHINE_PARAMS['2'].baseHeight)
  })

  it('结束点方向遵循负角在负向、正角在正向', () => {
    const center = { x: 10, y: 8, z: 40 }
    const negative = computeEndPoint3D(center, 30, -30, true)
    const positive = computeEndPoint3D(center, 30, 30, true)
    expect(negative.z).toBeLessThan(center.z)
    expect(positive.z).toBeGreaterThan(center.z)
  })

  it('坐标核对覆盖正常、越界、走行位置不匹配与角度限位', () => {
    const pile = buildPilePositions(material, bounds, 500, true)[0]
    const machine = SMART_MACHINE_PARAMS['2']
    const actual = 125
    const coords = {
      position: Number((actual + machine.armLength + machine.offset).toFixed(2)),
      rotationAngle: -25,
      pitchAngle: -3
    }
    expect(verifyClickPosition(pile, coords, actual, -40, machine)).toBeNull()

    expect(verifyClickPosition(pile, coords, 260, -40, machine)).toContain('不在料堆')
    expect(verifyClickPosition(pile, { ...coords, position: 10 }, actual, -40, machine)).toContain('走行位置核对不通过')
    expect(verifyClickPosition(pile, { ...coords, rotationAngle: -60 }, actual, -40, machine)).toContain('不能大于结束角')
    expect(verifyClickPosition(pile, { ...coords, pitchAngle: 12 }, actual, -40, machine, { min: -9, max: 1.5 }))
      .toContain('俯仰角')
    expect(verifyClickPosition(pile, { ...coords, position: Number.NaN }, actual, -40, machine)).toContain('无效数值')
  })

  it('毫米级初始 GLB 按料场长度归一化为米制尺度', () => {
    // B101.glb POSITION 包围盒：约 499700 × 12578 × 51199
    const scale = computeModelScale({ x: 499699.9, y: 12578, z: 51198.8 }, 500)
    expect(scale).toBeCloseTo(500 / 499699.9, 6)
    expect(499699.9 * scale).toBeCloseTo(500, 3)
    expect(12578 * scale).toBeCloseTo(12.586, 2)
    expect(computeModelScale({ x: 0, y: 0, z: 0 }, 500)).toBe(1)
  })

  it('回转角正负严格遵循机号与料条上下区规则', () => {
    const rules: Array<[string, string, number]> = [
      ['2', 'A', 1], ['2', 'B', -1],
      ['3', 'B', 1], ['3', 'C1', -1],
      ['4', 'C2', 1], ['4', 'D', -1],
      ['5', 'D', 1], ['5', 'E', -1]
    ]
    for (const [machineNo, barCode, sign] of rules) {
      expect(getRotationSign(machineNo, barCode)).toBe(sign)
      expect(Math.sign(getDefaultEndAngle(machineNo, barCode, true))).toBe(sign)
      expect(Math.sign(getDefaultEndAngle(machineNo, barCode, false))).toBe(sign)
      expect(Math.sign(computeRotationAngle({ x: 50, y: 6, z: 15 },
        buildPilePositions(material, bounds, 500, true)[0], 60 * sign, sign))).toBe(sign)
    }
    expect(resolveMachineForStrip('A', '3')).toBe('2')
    expect(resolveMachineForStrip('B', '3')).toBe('3')
    expect(resolveMachineForStrip('C1', '2')).toBe('3')
    expect(resolveMachineForStrip('C2', '5')).toBe('4')
    expect(resolveMachineForStrip('D', '5')).toBe('5')
    expect(resolveMachineForStrip('E', '2')).toBe('5')
  })

  it('料条归属机号与上下区正负角规则完整对应', () => {
    const expected: Array<[string, string[], number[]]> = [
      ['A', ['2'], [1]],
      ['B', ['2', '3'], [-1, 1]],
      ['C1', ['3'], [-1]],
      ['C2', ['4'], [1]],
      ['D', ['4', '5'], [-1, 1]],
      ['E', ['5'], [-1]]
    ]
    for (const [barCode, machines, signs] of expected) {
      const owners = Object.keys(SMART_MACHINE_STRIPS).filter((no) =>
        SMART_MACHINE_STRIPS[no].upper === barCode || SMART_MACHINE_STRIPS[no].lower === barCode
      )
      expect(owners).toEqual(machines)
      machines.forEach((machineNo, i) => {
        expect(getRotationSign(machineNo, barCode)).toBe(signs[i])
        expect(resolveMachineForStrip(barCode, machineNo)).toBe(machineNo)
      })
    }
  })

  it('大机中心侧与结束角符号一致并拦截符号错误', () => {
    const pile = buildPilePositions(material, bounds, 500, true)[0]
    const machine = SMART_MACHINE_PARAMS['3']
    const positiveCenter = getMachineCenter3D(100, pile, machine, 35, 1)
    const negativeCenter = getMachineCenter3D(100, pile, machine, -35, -1)
    expect(positiveCenter.z).toBeGreaterThan(pile.maxZ)
    expect(negativeCenter.z).toBeLessThan(pile.minZ)

    const coords = { position: 100, rotationAngle: 25, pitchAngle: -3 }
    expect(verifyClickPosition(pile, coords, 60, 35, machine, undefined, 1)).toBeNull()
    expect(verifyClickPosition(pile, coords, 60, 35, machine, undefined, -1)).toContain('规则')
    // 与后端 VerifyClickPosition 一致：0° 起始角不应被误判为符号错误
    expect(verifyClickPosition(pile, { ...coords, rotationAngle: 0 }, 60, 35, machine, undefined, 1)).toBeNull()
  })
})
