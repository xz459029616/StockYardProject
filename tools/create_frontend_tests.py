#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""创建前端测试文件"""
import io, os

SRC = r'C:\Users\StevenXu\WorkBuddy\2026-10-12-14-44\outputs\StockYardPlatform\web\StockYardWeb\src'
TESTS = os.path.join(SRC, '__tests__')

FILES = {}

FILES['__tests__/error-codes.spec.ts'] = '''import { describe, it, expect } from 'vitest'
import { ErrorCode, RETRYABLE_CODES, VALIDATION_CODES } from '@/types/api'
import { isRetryableCode, isValidationCode } from '@/api/request'

/**
 * 错误码契约测试。
 *
 * <para>这是前后端最容易悄悄出错的地方：码值写错不会报错，
 * 只会在现场把"可重试"错误显示成"不可重试"，操作员拿不到重试按钮。
 * 所以这里固定住关键码值与分级集合。</para>
 */
describe('错误码契约', () => {
  it('关键错误码值与后端 ApiErrorCodes 一致', () => {
    // 后端 StockYard.Shared/ApiErrorCodes.cs 中的定义
    expect(ErrorCode.Success).toBe(0)
    expect(ErrorCode.ValidationFailed).toBe(10001)
    expect(ErrorCode.Unauthorized).toBe(10005)
    expect(ErrorCode.Forbidden).toBe(10006)
    expect(ErrorCode.BusinessRuleViolation).toBe(20001)
    expect(ErrorCode.ServiceUnavailable).toBe(30003)
    expect(ErrorCode.NotFound).toBe(40001)
    expect(ErrorCode.InternalError).toBe(50001)
  })

  it('可重试集合只包含 3xxxx 与 5xxxx 段', () => {
    for (const code of RETRYABLE_CODES) {
      const segment = Math.floor(code / 10000)
      expect([3, 5]).toContain(segment)
    }
  })

  it('可重试集合包含服务端错误与依赖不可用', () => {
    expect(isRetryableCode(ErrorCode.InternalError)).toBe(true)
    expect(isRetryableCode(ErrorCode.ServiceUnavailable)).toBe(true)
    expect(isRetryableCode(ErrorCode.DependencyUnavailable ?? 30005)).toBe(true)
  })

  it('校验类错误不可重试', () => {
    expect(isRetryableCode(ErrorCode.ValidationFailed)).toBe(false)
    expect(isRetryableCode(ErrorCode.BusinessRuleViolation)).toBe(false)
    expect(isValidationCode(ErrorCode.ValidationFailed)).toBe(true)
    expect(isValidationCode(ErrorCode.BusinessRuleViolation)).toBe(true)
  })

  it('可重试集合与校验集合无交集', () => {
    for (const code of RETRYABLE_CODES) {
      expect(VALIDATION_CODES).not.toContain(code)
    }
  })
})
'''

FILES['__tests__/format.spec.ts'] = '''import { describe, it, expect } from 'vitest'
import { formatNumber, formatDateTime, formatPercent } from '@/utils/format'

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
})
'''

FILES['__tests__/business-types.spec.ts'] = '''import { describe, it, expect } from 'vitest'
import {
  OrderType,
  WorkOrderStatus,
  CompareLevel,
  CauseType,
  MixAction,
  AlertLevel
} from '@/types/business'

/**
 * 业务枚举契约测试。
 *
 * <para>前端枚举必须是<b>数值</b>且与后端 C# 枚举一一对应。
 * 早期版本前端用的是字符串枚举（'Red' / 'Critical'），
 * 与后端完全对不上，导致防混料与偏差页面反复出现类型错配。</para>
 */
describe('业务枚举与后端契约', () => {
  it('OrderType 与后端 WorkOrder.OrderType 一致', () => {
    expect(OrderType.Stock).toBe(0)
    expect(OrderType.Fetch).toBe(1)
    expect(OrderType.Expand).toBe(2)
    expect(OrderType.Reduce).toBe(3)
  })

  it('WorkOrderStatus 与后端一致', () => {
    expect(WorkOrderStatus.Pending).toBe(0)
    expect(WorkOrderStatus.InProgress).toBe(1)
    expect(WorkOrderStatus.Completed).toBe(2)
    expect(WorkOrderStatus.Cancelled).toBe(3)
  })

  it('CompareLevel 与后端一致（正常/警告/严重三级）', () => {
    expect(CompareLevel.Normal).toBe(0)
    expect(CompareLevel.Warning).toBe(1)
    expect(CompareLevel.Severe).toBe(2)
  })

  it('CauseType 六类归因与后端一致', () => {
    expect(CauseType.MeterDrift).toBe(0)
    expect(CauseType.ScanDeviation).toBe(1)
    expect(CauseType.BeltScaleError).toBe(2)
    expect(CauseType.ManualEntryError).toBe(3)
    expect(CauseType.ActualMixing).toBe(4)
    expect(CauseType.Undetermined).toBe(5)
  })

  it('MixAction 与后端一致', () => {
    expect(MixAction.Clear).toBe(0)
    expect(MixAction.Waive).toBe(1)
  })

  it('AlertLevel 与后端一致', () => {
    expect(AlertLevel.None).toBe(0)
    expect(AlertLevel.Yellow).toBe(1)
    expect(AlertLevel.Red).toBe(2)
  })

  it('所有枚举都是数值型（不是字符串）', () => {
    for (const v of Object.values(OrderType)) {
      expect(typeof v).toBe('number')
    }
    for (const v of Object.values(AlertLevel)) {
      expect(typeof v).toBe('number')
    }
  })
})
'''

FILES['__tests__/pointcloud-parser.spec.ts'] = '''import { describe, it, expect } from 'vitest'
import { parsePointCloud } from '@/three/PointCloudParser'

/**
 * 点云解析器测试。
 *
 * <para>重点验证<b>字节级 DATA 定位</b>：PCD 头部允许出现中文注释，
 * 若用字符索引定位数据区，非 ASCII 字节会让偏移算错、整个点云读取错乱。
 * 这类问题不会报错，只会静默画出错误的点——必须用测试锁住。</para>
 */
describe('点云解析器', () => {
  /** 构造 PCD 二进制文件内容 */
  function makeBinaryPcd(points: number[][], comment = ''): Blob {
    const header =
      '# .PCD v0.7 - Point Cloud Data file format\\n' +
      comment +
      'VERSION 0.7\\nFIELDS x y z\\nSIZE 4 4 4\\nTYPE F F F\\nCOUNT 1 1 1\\n' +
      `WIDTH ${points.length}\\nHEIGHT 1\\nVIEWPOINT 0 0 0 1 0 0 0\\n` +
      `POINTS ${points.length}\\nDATA binary\\n`

    const headerBytes = new TextEncoder().encode(header)
    const body = new Uint8Array(points.length * 12)
    const view = new DataView(body.buffer)
    points.forEach((p, i) => {
      view.setFloat32(i * 12, p[0], true)
      view.setFloat32(i * 12 + 4, p[1], true)
      view.setFloat32(i * 12 + 8, p[2], true)
    })

    const all = new Uint8Array(headerBytes.length + body.length)
    all.set(headerBytes, 0)
    all.set(body, headerBytes.length)
    return new Blob([all])
  }

  it('解析标准 binary PCD', async () => {
    const pts = [[1, 2, 3], [4, 5, 6], [7, 8, 9]]
    const data = await parsePointCloud(makeBinaryPcd(pts), 'test.pcd')

    expect(data.count).toBe(3)
    expect(data.positions[0]).toBeCloseTo(1)
    expect(data.positions[4]).toBeCloseTo(5)
    expect(data.positions[8]).toBeCloseTo(9)
  })

  it('头部含中文注释时数据区偏移仍正确', async () => {
    // 这是最容易出错的地方：中文注释占 3 字节/字符，
    // 用字符索引定位会偏移 (字节数 - 字符数) 个字节。
    const pts = [[1.5, 2.5, 3.5], [4.5, 5.5, 6.5]]
    const data = await parsePointCloud(
      makeBinaryPcd(pts, '# 智能料场点云样本（含中文注释）\\n'),
      'test.pcd'
    )

    expect(data.count).toBe(2)
    expect(data.positions[0]).toBeCloseTo(1.5)
    expect(data.positions[4]).toBeCloseTo(2.5)
    expect(data.positions[7]).toBeCloseTo(6.5)
  })

  it('计算包围盒', async () => {
    const pts = [[0, 0, 0], [10, 20, 30]]
    const data = await parsePointCloud(makeBinaryPcd(pts), 'test.pcd')

    expect(data.min).toEqual([0, 0, 0])
    expect(data.max).toEqual([10, 20, 30])
  })

  it('空文件抛出明确错误', async () => {
    await expect(parsePointCloud(new Blob(['garbage']), 'x.pcd')).rejects.toThrow()
  })
})
'''

for rel, content in FILES.items():
    path = os.path.join(SRC, rel.replace('/', os.sep))
    os.makedirs(os.path.dirname(path), exist_ok=True)
    io.open(path, 'w', encoding='utf-8').write(content)
    print(f'  ✓ {rel}')
