#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
前端第二批修复（契约错配类）：

F2  toISOString 用 UTC → 本地 00:00–08:00 日期差一天
F8  角色字符串与后端 JobRole 对不上 → 菜单全隐藏
F19 作业列表状态判断混用字符串与数字 → "开始作业"按钮永不渲染
F20 作业类型下拉值是字符串 → 绑定失败 400
F22 状态筛选下拉值是字符串 → 绑定失败，列表被清空
F23 对比页 causeTypeOptions = causeLabel（函数当对象用）→ 归因下拉渲染 0 个选项
F24 对比页 counts 键是字符串而 level 是数字 → 三张汇总卡永远显示 0
F25 对比页 v-if="row.causeType" → causeType=0 是假值，归因成果被抹掉
F17 防混料单位 t vs kg → 操作员填 2 吨被当成 2 kg
F26 料堆台账传了后端不支持的分页/关键字参数
"""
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


# ============ F2：本地日期工具 ============
edit('utils/format.ts', [
    ('''/**
 * 格式化工具函数。''',
     '''/**
 * 取<b>本地</b>日期字符串（yyyy-MM-dd）。
 *
 * <para><b>不要用 toISOString().slice(0,10)</b>：那是 UTC 日期。
 * 中国时区 UTC+8，本地 00:00–08:00 期间 UTC 还在前一天，
 * 用它做日报默认日期会拿到"昨天"，夜班交接时尤其容易看错。</para>
 */
export function todayLocalDate(): string {
  const now = new Date()
  const y = now.getFullYear()
  const m = String(now.getMonth() + 1).padStart(2, '0')
  const d = String(now.getDate()).padStart(2, '0')
  return `${y}-${m}-${d}`
}

/**
 * 格式化工具函数。'''),
], 'format.ts 加本地日期工具')

# ============ F2：日报页用本地日期 ============
edit('views/report/DailyReportView.vue', [
    ("const reportDate = ref<string>(new Date().toISOString().slice(0, 10))",
     "const reportDate = ref<string>(todayLocalDate())"),
    ("import { formatNumber } from '@/utils/format'",
     "import { formatNumber, todayLocalDate } from '@/utils/format'"),
], '日报页本地日期')

# ============ F2：堆趋势的 today 标签 ============
edit('api/pile.ts', [
    ("const today = new Date().toISOString().slice(0, 10)",
     "const today = todayLocalDate()"),
], 'api/pile.ts 本地日期')

# ============ F8：角色编码与后端 JobRole 对齐 ============
edit('router/index.ts', [
    ("roles: ['Admin', 'Manager']", "roles: ['Administrator', 'Reporter']"),
    ("roles: ['Operator', 'Admin', 'Surveyor']", "roles: ['Operator', 'Administrator']"),
    ("roles: ['Admin', 'Surveyor', 'Manager']", "roles: ['Administrator', 'Inventory']"),
], 'router 角色编码')

edit('layout/DefaultLayout.vue', [
    ("roles: ['Admin', 'Manager']", "roles: ['Administrator', 'Reporter']"),
    ("roles: ['Operator', 'Admin', 'Surveyor']", "roles: ['Operator', 'Administrator']"),
    ("roles: ['Admin', 'Surveyor', 'Manager']", "roles: ['Administrator', 'Inventory']"),
], 'DefaultLayout 角色编码')

io.open(os.path.join(ROOT, 'utils', 'format.ts'), 'a', encoding='utf-8').write('')
print('✓ 第二批（日期与角色）已应用')
