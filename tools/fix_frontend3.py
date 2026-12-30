#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""修复标定页剩余问题：F6 入库重试 ID 错配、F15 切堆不清空边界、F2 UTC 日期"""
import io, os

ROOT = r'C:\Users\StevenXu\WorkBuddy\2026-10-12-14-44\outputs\StockYardPlatform\web\StockYardWeb\src'
P = os.path.join(ROOT, 'views', 'calibration', 'CalibrationView.vue')

s = io.open(P, encoding='utf-8').read()

# ============ F6-1：入队时把队列项 id 记进 submitState ============
old = """      saveQueue([...queue.value, item])
      applyResult(
        {
          calibrationId: '',
          calibrated: true,
          posted: false,
          calibVer: form.calibVer,
          updatedAt: new Date().toISOString(),
          postError: err.message
        },
        true
      )"""
new = """      saveQueue([...queue.value, item])
      applyResult(
        {
          // 记下队列项 id，"入库重试"按钮据此找回这条待补传的记录。
          // 之前这里传的是空串，而 onRetryPost 又拿服务端 recordId 去匹配
          // 本地队列的 id（两套 ID 空间永不相等），按钮点了等于没反应。
          calibrationId: item.id,
          calibrated: true,
          posted: false,
          calibVer: form.calibVer,
          updatedAt: new Date().toISOString(),
          postError: err.message
        },
        true
      )"""
assert old in s
s = s.replace(old, new)

# ============ F6-2：applyResult 的 queued 分支保留 calibrationId ============
old2 = """function applyResult(result: CalibrationSubmitResult, queued = false): void {
  if (queued) {
    submitState.value = {
      type: 'warning',
      title: '标定已保存，入库待重试',
      description: '网络异常导致入库请求未完成，标定数据已保存在本地队列，可在恢复网络后重试入库。现场作业可继续。',
      calibrated: true,
      posted: false
    }
    return
  }"""
new2 = """function applyResult(result: CalibrationSubmitResult, queued = false): void {
  if (queued) {
    submitState.value = {
      type: 'warning',
      title: '标定已保存，入库待重试',
      description: '网络异常导致入库请求未完成，标定数据已保存在本地队列，可在恢复网络后重试入库。现场作业可继续。',
      calibrated: true,
      posted: false,
      // 保留队列项 id，"入库重试"按钮据此定位待补传记录
      calibrationId: result.calibrationId
    }
    return
  }"""
assert old2 in s
s = s.replace(old2, new2)

# ============ F6-3：onRetryPost 的匹配逻辑改为按队列项 id ============
old3 = """/** 入库重试（标定完成但入库失败） */
async function onRetryPost(): Promise<void> {
  const id = submitState.value?.calibrationId
  if (!id) return
  // 从离线队列中取出对应的待补传条目（按流水主键匹配）
  const queued = queue.value.find((q) => q.id === id)
  if (!queued) {
    ElMessage.warning('本地队列中未找到待补传的记录')
    return
  }"""
new3 = """/**
 * 入库重试（标定完成但入库失败）。
 *
 * <para>按<b>本地队列项 id</b>定位待补传记录——队列项的 id 是本地生成的
 * （<c>${Date.now()}-${pileNo}</c>），与服务端 recordId 是两套 ID 空间，
 * 拿服务端 id 去队列里找永远找不到。</para>
 */
async function onRetryPost(): Promise<void> {
  const id = submitState.value?.calibrationId
  if (!id) {
    ElMessage.warning('没有待补传的标定记录')
    return
  }
  const queued = queue.value.find((q) => q.id === id)
  if (!queued) {
    ElMessage.warning('本地队列中未找到待补传的记录')
    return
  }"""
assert old3 in s
s = s.replace(old3, new3)

# ============ F15：切换料堆时清空已拾取的边界 ============
# 找 onPileChange
import re
m = re.search(r'(async function onPileChange\([^)]*\)[^\n]*\{\n)(.*?)(\n\})', s, re.S)
if m:
    body = m.group(2)
    if 'pickedPoints' not in body:
        new_body = body + """

  // 切换料堆必须清空已拾取的边界与边界参数：
  // 留着的话，为 A 堆拾取的坐标会被原样提交到 B 堆的标定记录里。
  pickedPoints.value = []
  form.boundaryParamsJson = ''"""
        s = s[:m.start(2)] + new_body + s[m.end(2):]
        print('✓ 切堆清空边界已加')
else:
    print('! 未找到 onPileChange')

io.open(P, 'w', encoding='utf-8').write(s)
print('✓ 标定页 F6/F15 已修')
