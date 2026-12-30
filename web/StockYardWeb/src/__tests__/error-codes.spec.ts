import { describe, it, expect } from 'vitest'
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
