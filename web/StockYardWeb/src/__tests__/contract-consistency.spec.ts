import { describe, it, expect } from 'vitest'
import { CauseType, CauseTypeLabel, OrderType } from '@/types/business'
import { todayLocalDate, formatNumber } from '@/utils/format'

/**
 * 契约一致性回归测试。
 *
 * <para>这些用例锁住几处<b>曾经出过、且不报错</b>的前后端契约错配：
 * 类型检查与单元测试都测不出来，只有实际调用才暴露。</para>
 */
describe('前后端枚举契约', () => {
  it('OrderType 键名与后端 C# 枚举一致', () => {
    // 后端 StockYard.Domain.Enums.OrderType：Stocking/Reclaiming/Expanding/Reducing
    // 之前前端是 Stock/Fetch/Expand/Reduce，数值虽同但名字对不上。
    expect(OrderType.Stocking).toBe(0)
    expect(OrderType.Reclaiming).toBe(1)
    expect(OrderType.Expanding).toBe(2)
    expect(OrderType.Reducing).toBe(3)
    expect(Object.keys(OrderType)).toEqual([
      'Stocking',
      'Reclaiming',
      'Expanding',
      'Reducing'
    ])
  })

  it('CauseType 的六类归因与后端一致', () => {
    expect(CauseType.MeterDrift).toBe(0)
    expect(CauseType.ScanDeviation).toBe(1)
    expect(CauseType.BeltScaleError).toBe(2)
    expect(CauseType.ManualEntryError).toBe(3)
    expect(CauseType.ActualMixing).toBe(4)
    expect(CauseType.Undetermined).toBe(5)
  })

  it('CauseTypeLabel 覆盖全部归因类型', () => {
    // 下拉选项与标签都从这份映射取，少一个就会出现"有值但没文案"的空洞。
    // 注意用 Object.values 取数值——Object.keys 拿到的是 "MeterDrift" 这类键名。
    for (const value of Object.values(CauseType)) {
      expect(CauseTypeLabel[value]).toBeTruthy()
    }
  })

  it('CauseTypeLabel 的 key 是数字字符串（可直接 Object.keys 遍历成下拉选项）', () => {
    // 下拉曾直接写成 `const causeTypeOptions = causeLabel`（函数），
    // 模板按对象遍历函数 → 渲染 0 个选项 → 归因功能完全不可用。
    const keys = Object.keys(CauseTypeLabel)
    expect(keys.length).toBe(6)
    expect(keys.every((k) => !Number.isNaN(Number(k)))).toBe(true)
  })

  it('CauseTypeLabel 的键顺序与枚举值一致（0 起连续）', () => {
    // 键乱序会让下拉选项的排列与枚举含义脱节
    const keys = Object.keys(CauseTypeLabel).map(Number).sort((a, b) => a - b)
    expect(keys).toEqual([0, 1, 2, 3, 4, 5])
  })
})

describe('日期工具', () => {
  it('todayLocalDate 返回本地日期而非 UTC 日期', () => {
    const today = todayLocalDate()

    // 格式必须是 yyyy-MM-dd
    expect(today).toMatch(/^\d{4}-\d{2}-\d{2}$/)

    // 与本地年月日一致（不能是 toISOString 的 UTC 日期）
    const now = new Date()
    const expected =
      `${now.getFullYear()}-` +
      `${String(now.getMonth() + 1).padStart(2, '0')}-` +
      `${String(now.getDate()).padStart(2, '0')}`
    expect(today).toBe(expected)
  })

  it('零值格式化后仍是 0 而不是 -', () => {
    // 偏差率、吨位为 0 是有效值，显示成 "-" 会让操作员误以为没数据。
    expect(formatNumber(0, 2)).toBe('0.00')
    expect(formatNumber(0, 0)).toBe('0')
  })
})
