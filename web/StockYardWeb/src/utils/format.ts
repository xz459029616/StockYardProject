/**
 * 通用格式化工具：数值、日期、百分比等
 */
import dayjs from 'dayjs'

/**
 * 取<b>本地</b>日期字符串（yyyy-MM-dd）。
 *
 * <para><b>不要用 toISOString().slice(0, 10)</b>：那是 <b>UTC</b> 日期。
 * 中国时区 UTC+8，本地 00:00–08:00 期间 UTC 还在前一天，
 * 用它做日报默认日期会拿到"昨天"——夜班交接时尤其容易看错。</para>
 */
export function todayLocalDate(): string {
  const now = new Date()
  const y = now.getFullYear()
  const m = String(now.getMonth() + 1).padStart(2, '0')
  const d = String(now.getDate()).padStart(2, '0')
  return `${y}-${m}-${d}`
}

/** 数字格式化（保留小数位，千分位） */
export function formatNumber(value: number | null | undefined, digits = 2): string {
  if (value === null || value === undefined || Number.isNaN(value)) return '-'
  return value.toLocaleString('zh-CN', {
    minimumFractionDigits: digits,
    maximumFractionDigits: digits
  })
}

/** 吨位格式化（3 位小数） */
export function formatTonnage(value: number | null | undefined): string {
  return `${formatNumber(value, 3)} t`
}

/** 体积格式化（立方米，2 位小数） */
export function formatVolume(value: number | null | undefined): string {
  return `${formatNumber(value, 2)} m³`
}

/** 百分比格式化 */
export function formatPercent(value: number | null | undefined, digits = 2): string {
  if (value === null || value === undefined || Number.isNaN(value)) return '-'
  return `${value.toFixed(digits)}%`
}

/** 日期时间格式化 */
export function formatDateTime(value: string | null | undefined, template = 'YYYY-MM-DD HH:mm:ss'): string {
  if (!value) return '-'
  const d = dayjs(value)
  return d.isValid() ? d.format(template) : '-'
}

/** 仅日期 */
export function formatDate(value: string | null | undefined): string {
  return formatDateTime(value, 'YYYY-MM-DD')
}

/** 相对时间（刚刚 / N 分钟前） */
export function formatFromNow(value: string | null | undefined): string {
  if (!value) return '-'
  const d = dayjs(value)
  if (!d.isValid()) return '-'
  const diffMin = dayjs().diff(d, 'minute')
  if (diffMin < 1) return '刚刚'
  if (diffMin < 60) return `${diffMin} 分钟前`
  const diffHour = dayjs().diff(d, 'hour')
  if (diffHour < 24) return `${diffHour} 小时前`
  return formatDateTime(value, 'YYYY-MM-DD HH:mm')
}

/** 空值占位 */
export function orDash(value: unknown): string {
  if (value === null || value === undefined || value === '') return '-'
  return String(value)
}

/**
 * CSV 单元格转义。
 *
 * <para>后端 relatedOrderNos 等字段用 ", " 连接多个单号，也可能含引号或换行。
 * 直接用 join(',') 拼接会让这些逗号被当成列分隔符，导致导出的 CSV 列错位、
 * 在 Excel 里对不上账。按 RFC 4180：含逗号 / 双引号 / 换行时整体加双引号，
 * 内部的双引号翻倍；null / undefined 输出空串。</para>
 */
export function csvCell(value: string | number | boolean | null | undefined): string {
  if (value === null || value === undefined) return ''
  const text = String(value)
  return /[",\r\n]/.test(text) ? `"${text.replace(/"/g, '""')}"` : text
}

/** 生成最近 N 天的日期数组（yyyy-MM-dd） */
export function recentDates(days: number): string[] {
  const out: string[] = []
  for (let i = days - 1; i >= 0; i--) {
    out.push(dayjs().subtract(i, 'day').format('YYYY-MM-DD'))
  }
  return out
}
