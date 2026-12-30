#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
统一前端类型定义：
1) 删除废弃的旧类型文件（字段与后端 DTO 不一致，是此前类型错误的根源）
2) 把仍引用旧类型的 3 个页面改到统一类型
3) 新增 types/index.ts 作为唯一出口
"""
import io, os, re

SRC = r'C:\Users\StevenXu\WorkBuddy\2026-10-12-14-44\outputs\StockYardPlatform\web\StockYardWeb\src'
TYPES = os.path.join(SRC, 'types')

# ---------- 1) 先看旧文件里有什么定义，供迁移参考 ----------
print('=== 旧类型文件内容摘要（迁移后删除）===')
for name in ['calibration', 'compare', 'mixcheck', 'pile', 'workorder']:
    p = os.path.join(TYPES, f'{name}.ts')
    if os.path.exists(p):
        s = io.open(p, encoding='utf-8').read()
        names = re.findall(r'export (?:interface|type|const) (\w+)', s)
        print(f'  {name}.ts: {names}')

# ---------- 2) 迁移 3 个页面的引用 ----------
MIGRATIONS = [
    ('views/handover/HandoverView.vue',
     "import type { HandoverRecordDto } from '@/types/workorder'",
     "import type { ShiftHandoverDto } from '@/types/business'",
     'HandoverRecordDto', 'ShiftHandoverDto'),
    ('views/mixcheck/MixCheckView.vue',
     "import type { MixCheckResultDto } from '@/types/mixcheck'",
     "import type { MixSwitchResponseDto } from '@/types/business'",
     'MixCheckResultDto', 'MixSwitchResponseDto'),
    ('views/report/DailyReportView.vue',
     "import type { PileTrendPoint } from '@/types/pile'",
     "import type { PileTrendPoint } from '@/api/pile'",
     'PileTrendPoint', 'PileTrendPoint'),
]

for rel, old_imp, new_imp, old_name, new_name in MIGRATIONS:
    p = os.path.join(SRC, rel.replace('/', os.sep))
    s = io.open(p, encoding='utf-8').read()
    if old_imp in s:
        s = s.replace(old_imp, new_imp)
    # 类型名替换（避免误伤，词边界匹配）
    s = re.sub(rf'\b{old_name}\b', new_name, s)
    io.open(p, 'w', encoding='utf-8').write(s)
    print(f'  ✓ {rel}: {old_name} → {new_name}')

# ---------- 3) 删除废弃类型文件 ----------
print('\n=== 删除废弃类型文件 ===')
for name in ['calibration', 'compare', 'mixcheck', 'pile', 'workorder']:
    p = os.path.join(TYPES, f'{name}.ts')
    if os.path.exists(p):
        os.remove(p)
        print(f'  ✓ 已删除 types/{name}.ts')

# ---------- 4) 新增 types/index.ts 统一出口 ----------
index_ts = '''/**
 * 类型统一出口。
 *
 * <para><b>约定</b>：业务类型一律从 <c>@/types</c> 导入，不要深入到具体子文件。
 * 这样类型文件可以自由拆分/合并，调用方不受影响。</para>
 *
 * <para>历史上存在多份同名字段不一致的类型文件（如 <c>deviation</c> vs <c>diffQty</c>），
 * 导致前后端反复出现类型不匹配。统一出口 + 单一来源即是对那个问题的根治。</para>
 */
export * from './api'
export * from './auth'
export * from './business'
'''
io.open(os.path.join(TYPES, 'index.ts'), 'w', encoding='utf-8').write(index_ts)
print('  ✓ 已创建 types/index.ts')

# ---------- 5) 残留检查 ----------
print('\n=== 残留引用检查 ===')
left = 0
for root, _, files in os.walk(SRC):
    for f in files:
        if not f.endswith(('.ts', '.vue')):
            continue
        fp = os.path.join(root, f)
        s = io.open(fp, encoding='utf-8').read()
        for old in ['types/calibration', 'types/compare', 'types/mixcheck', 'types/pile', 'types/workorder']:
            if old in s:
                print(f'  ! {os.path.relpath(fp, SRC)} 仍引用 {old}')
                left += 1
print('  无残留' if left == 0 else f'  仍有 {left} 处残留')
