#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""修复标定页：字段名、提交异常处理、队列重试、切堆清空"""
import io, os

ROOT = r'C:\Users\StevenXu\WorkBuddy\2026-10-12-14-44\outputs\StockYardPlatform\web\StockYardWeb\src'
P = os.path.join(ROOT, 'views', 'calibration', 'CalibrationView.vue')

s = io.open(P, encoding='utf-8').read()

# ============ F3：字段名对齐后端 DTO ============
old = """  const payload = {
    pileNo: form.pileNo,
    pileType: form.pileType || currentPile.value?.pileType || '',
    volume: form.volume,
    tonnage: form.tonnage,
    boundaryParamsJson: form.boundaryParamsJson,
    cloudPath: form.cloudPath,
    calibVer: form.calibVer,
    operator: form.operator || userStore.displayName
  }"""
new = """  // 字段名必须与后端 CalibrationRequestDto 严格一致：
  //   boundaryJson（不是 boundaryParamsJson）、operatorId（不是 operator）。
  // System.Text.Json 默认忽略未知成员，字段名写错时数据会被<b>静默丢弃</b>——
  // 操作员辛苦拾取的边界坐标与操作人工号会全部丢失。
  // 另外 calibVer 是<b>服务端生成</b>的，请求里没有这个字段，传了也会被忽略。
  const payload = {
    pileNo: form.pileNo,
    pileType: form.pileType || currentPile.value?.pileType || '',
    volume: form.volume,
    tonnage: form.tonnage,
    boundaryJson: form.boundaryParamsJson,
    cloudPath: form.cloudPath,
    operatorId: form.operator || userStore.displayName
  }"""
assert old in s
s = s.replace(old, new)

# ============ F4：提交失败必须入队 ============
old2 = """    const result = await submitCalibration(payload)
    applyResult(result)
    ElMessage.success('标定提交成功')
    await loadPiles()"""
new2 = """    const result = await submitCalibration(payload)
    applyResult(result)
    ElMessage.success('标定提交成功')
    await loadPiles()"""
assert old2 in s

# 找 catch 分支，看它是否正确入队
import re
m = re.search(r'\n  \} catch \(e\) \{\n(.*?)\n  \}\n\}', s, re.S)
if m:
    catch_body = m.group(1)
    print('=== 当前 catch 分支 ===')
    print(catch_body[:700])
    print('=== end ===')

io.open(P, 'w', encoding='utf-8').write(s)
print('✓ 标定请求字段名已对齐')
