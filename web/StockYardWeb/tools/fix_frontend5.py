#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""前端第二批：对比页归因、作业页枚举、防混料单位"""
import io, os, re

ROOT = r'C:\Users\StevenXu\WorkBuddy\2026-10-12-14-44\outputs\StockYardPlatform\web\StockYardWeb\src'


def edit(rel, pairs, label):
    p = os.path.join(ROOT, rel.replace('/', os.sep))
    s = io.open(p, encoding='utf-8').read()
    hits = 0
    for a, b in pairs:
        if a in s:
            s = s.replace(a, b); hits += 1
        else:
            print(f'    ! 未匹配：{a[:70]}')
    io.open(p, 'w', encoding='utf-8').write(s)
    print(f'  ✓ {label}（{hits}/{len(pairs)}）')


# ============ api/pile.ts 补 import ============
edit('api/pile.ts', [
    ("import { get } from './request'",
     "import { get } from './request'\nimport { todayLocalDate } from '@/utils/format'"),
], 'api/pile.ts 补 import')

# ============ 对比页三处 ============
edit('views/compare/CompareView.vue', [
    # F23：causeTypeOptions 必须是"选项数组"，不能是函数
    ('const causeTypeOptions = causeLabel',
     '''/**
 * 归因类型下拉选项。
 *
 * <para><b>必须是数组而不是函数</b>：模板里 <c>v-for="(label, value) in causeTypeOptions"</c>
 * 是按对象遍历的，直接把函数赋给它会渲染出 0 个选项——
 * 归因下拉永远是空的，必填校验过不了，归因功能 100% 不可用。</para>
 */
const causeTypeOptions = computed(() =>
  (Object.keys(CauseTypeLabel) as (keyof typeof CauseTypeLabel)[]).map((value) => ({
    value: Number(value),
    label: CauseTypeLabel[value]
  }))
)'''),
    # F24：counts 的键要按数字级别
    ("const counts: Record<string, number> = { Normal: 0, Warning: 0, Severe: 0 }",
     """// 键必须是<b>数字</b>：后端 level 是数值枚举（0/1/2），
  // 用字符串键会让 counts[r.level] 恒为 undefined，三张汇总卡永远显示 0。
  const counts: Record<number, number> = { 0: 0, 1: 0, 2: 0 }"""),
    # F25：causeType 为 0 是合法值，不能用 v-if 判断
    ('<span v-if="row.causeType">{{ causeLabel(row.causeType) }}</span>',
     '''<!--
              causeType 的合法值包含 0（计量秤漂移），用 v-if="row.causeType"
              会把 0 当假值，已归因的行会显示成"未归因"，归因成果被抹掉。
              必须用 !== null && !== undefined 判断。
            -->
            <span v-if="row.causeType !== null && row.causeType !== undefined">
              {{ causeLabel(row.causeType) }}
            </span>'''),
], '对比页三处修复')
