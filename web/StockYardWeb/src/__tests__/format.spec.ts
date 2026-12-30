import { describe, it, expect } from 'vitest'
import { formatNumber, formatDateTime, formatPercent, csvCell } from '@/utils/format'

/**
 * 格式化工具测试。
 *
 * <para>这些函数直接决定报表与看板上的数字怎么显示——
 * 单位错、精度错，现场对不上账。</para>
 */
describe('格式化工具', () => {
  it('formatNumber 按小数位格式化并补千分位', () => {
    expect(formatNumber(1234567.891, 2)).toBe('1,234,567.89')
    expect(formatNumber(1000, 0)).toBe('1,000')
  })

  it('formatNumber 处理空值', () => {
    expect(formatNumber(null)).toBe('-')
    expect(formatNumber(undefined)).toBe('-')
  })

  it('formatNumber 处理零', () => {
    // 零是有效值，不能显示成 '-'
    expect(formatNumber(0, 2)).toBe('0.00')
  })

  it('formatPercent 按百分号输出', () => {
    expect(formatPercent(12.345)).toContain('%')
  })

  it('formatDateTime 输出可读时间', () => {
    const text = formatDateTime('2026-10-30T08:00:00Z')
    expect(text).not.toBe('-')
    expect(text.length).toBeGreaterThan(0)
  })

  it('formatDateTime 处理非法输入', () => {
    expect(formatDateTime('not-a-date')).toBe('-')
    expect(formatDateTime(null)).toBe('-')
  })

  it('csvCell 含逗号的值整体加引号，避免关联单号把一列拆成多列', () => {
    expect(csvCell('WO-1, WO-2')).toBe('"WO-1, WO-2"')
    expect(csvCell('A-01')).toBe('A-01')
  })

  it('csvCell 内部双引号翻倍，空值输出空串', () => {
    expect(csvCell('say "hi"')).toBe('"say ""hi"""')
    expect(csvCell(null)).toBe('')
    expect(csvCell(undefined)).toBe('')
    expect(csvCell(0)).toBe('0')
  })
})
