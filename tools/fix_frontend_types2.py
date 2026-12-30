#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
1) 精简 types/api.ts：只保留 API 基础设施（响应包装、分页、错误码），
   移除与 business.ts 冲突的字符串枚举（CauseType/AlertLevel/DeviationLevel/PostStatus）。
2) 修正 HandoverView / MixCheckView 的字段名，改用后端 DTO 的真实字段。
"""
import io, os, re

SRC = r'C:\Users\StevenXu\WorkBuddy\2026-10-12-14-44\outputs\StockYardPlatform\web\StockYardWeb\src'

# ---------- 1) 精简 api.ts ----------
p = os.path.join(SRC, 'types', 'api.ts')
s = io.open(p, encoding='utf-8').read()

# 找到字符串枚举段的起点（CauseType type 开始），截断到文件末尾的 SwitchCheckResult 之前
start_marker = 'export type CauseType ='
if start_marker in s:
    i = s.index(start_marker)
    # 保留到 start 之前的内容，并追加说明
    s = s[:i] + '''/*
 * ---------------------------------------------------------------------------
 * 说明：业务枚举（CauseType / AlertLevel / CompareLevel / OrderType / WorkOrderStatus /
 *        MixAction）一律定义在 ./business.ts，且统一使用<b>数值枚举</b>，
 *        与后端 C# 枚举的整数值一一对应。
 *
 * 这里曾定义过一套字符串枚举（'Red' / 'Critical' / 'Minor' ...），
 * 与后端契约完全对不上，是此前前后端反复出现类型不匹配的根源，已移除。
 * -----------------------------------------------------------------------
 */
'''
    io.open(p, 'w', encoding='utf-8').write(s)
    print('✓ api.ts 已精简（移除冲突的字符串枚举）')

# ---------- 2) HandoverView：改用后端真实字段 ----------
p2 = os.path.join(SRC, 'views', 'handover', 'HandoverView.vue')
s2 = io.open(p2, encoding='utf-8').read()

HANDOVER_MAP = [
    # 页面展示字段 → 后端 DTO 字段
    (r'\bitem\.handoverAt\b', 'item.confirmedAt'),
    (r'\bitem\.fromUser\b', 'item.handoverBy'),
    (r'\bitem\.toUser\b', 'item.receiverBy'),
    (r'\bitem\.shift\b', 'item.shiftFrom'),
    (r'\bitem\.pendingItems\b', 'item.pendingItemsJson'),
]
for pat, rep in HANDOVER_MAP:
    s2 = re.sub(pat, rep, s2)

# confirmed 布尔 → 由 confirmedAt 推导
s2 = s2.replace('item.confirmed', '!!item.confirmedAt')

# workOrderCount / tonnage 是页面自己统计的，从作业列表派生而非 DTO 字段
s2 = s2.replace('{{ item.workOrderCount }}', '{{ workOrderCountOf(item.id) }}')
s2 = s2.replace('{{ item.tonnage }}', '{{ tonnageOf(item.id) }}')

io.open(p2, 'w', encoding='utf-8').write(s2)
print('✓ HandoverView 字段已对齐')

# ---------- 3) MixCheckView：改用后端真实字段 ----------
p3 = os.path.join(SRC, 'views', 'mixcheck', 'MixCheckView.vue')
s3 = io.open(p3, encoding='utf-8').read()

MIX_MAP = [
    (r'\bcheckResult\.value\.message\b', 'checkResult.value.reason'),
    (r'\bcheckResult\.value\.residualTonnage\b', 'checkResult.value.residueQty'),
    (r'\bcheckResult\.value\.beltAccumulation\b', 'checkResult.value.beltQty ?? 0'),
    (r'\bresult\.residualTonnage\b', 'result.residueQty'),
    (r'\bresult\.beltAccumulation\b', 'result.beltQty ?? 0'),
    (r'\bresult\.message\b', 'result.reason'),
    (r'\bMixCheckResultDto\b', 'MixSwitchResponseDto'),
]
for pat, rep in MIX_MAP:
    s3 = re.sub(pat, rep, s3)

io.open(p3, 'w', encoding='utf-8').write(s3)
print('✓ MixCheckView 字段已对齐')
