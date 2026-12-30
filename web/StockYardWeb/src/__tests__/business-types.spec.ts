import { describe, it, expect } from 'vitest'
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
    expect(OrderType.Stocking).toBe(0)
    expect(OrderType.Reclaiming).toBe(1)
    expect(OrderType.Expanding).toBe(2)
    expect(OrderType.Reducing).toBe(3)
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
