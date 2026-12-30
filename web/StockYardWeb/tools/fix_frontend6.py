#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
前端第三批：作业页枚举数字化、防混料单位统一

F19 row.status === 'Pending'（字符串）→ 数字枚举，后端序列化为数字
F20 作业类型下拉值是字符串 'Loading' 等 → 后端枚举绑定失败 400
F22 状态筛选下拉值是字符串 'Draft' 等 → 绑定失败，列表被清空
F17 防混料输入框标 "t" 但后端按 kg 计算 → 操作员填 2 吨被当成 2 kg
"""
import io, os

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


# ══════════════ 作业页 ══════════════
edit('views/workorder/WorkOrderView.vue', [
    # F20：作业类型下拉改为数值枚举
    ('''                <el-option label="装车" value="Loading" />
                <el-option label="倒堆" value="Restacking" />
                <el-option label="转运" value="Transfer" />
                <el-option label="采样" value="Sampling" />''',
     '''                <!--
                  作业类型的值必须是后端 OrderType 枚举的<b>数值</b>。
                  用字符串（'Loading' 等）时后端枚举绑定失败，返回 400，
                  而页面又取不到错误信息，只显示"数据校验未通过"。
                -->
                <el-option label="堆料" :value="OrderType.Stocking" />
                <el-option label="取料" :value="OrderType.Reclaiming" />
                <el-option label="扩堆" :value="OrderType.Expanding" />
                <el-option label="减堆" :value="OrderType.Reducing" />'''),
    # F22：状态筛选下拉改为数值枚举
    ('''                <el-option label="草稿" value="Draft" />
                <el-option label="待下发" value="Pending" />
                <el-option label="作业中" value="InProgress" />
                <el-option label="已完成" value="Completed" />
                <el-option label="已取消" value="Cancelled" />''',
     '''                <!-- 状态值同样必须是数值枚举，字符串会绑定失败 -->
                <el-option label="待执行" :value="WorkOrderStatus.Pending" />
                <el-option label="执行中" :value="WorkOrderStatus.InProgress" />
                <el-option label="已完成" :value="WorkOrderStatus.Completed" />
                <el-option label="已取消" :value="WorkOrderStatus.Cancelled" />'''),
    # F19：行状态判断统一用数字
    ('''v-if="row.status === 'Pending'"''',
     '''v-if="row.status === WorkOrderStatus.Pending"'''),
], '作业页枚举数字化')

# ══════════════ 防混料页：单位统一为千克 ══════════════
edit('views/mixcheck/MixCheckView.vue', [
    ('''<el-form-item label="当前受料槽重量" prop="slotWeight">''',
     '''<el-form-item label="当前受料槽重量（kg）" prop="hopperWeight">'''),
    ('''<el-form-item label="当前批次皮带累计" prop="beltAccumulation">''',
     '''<el-form-item label="当前批次皮带累计（kg）" prop="beltAccumulation">'''),
], '防混料单位统一')
