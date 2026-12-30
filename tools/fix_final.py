#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""收尾：统一页面局部类型声明与后端字段名"""
import io, re

SRC = r'C:\Users\StevenXu\WorkBuddy\2026-10-12-14-44\outputs\StockYardPlatform\web\StockYardWeb\src'


def edit(rel, fn):
    p = SRC + '\\' + rel.replace('/', '\\')
    s = io.open(p, encoding='utf-8').read()
    before = s
    s = fn(s)
    if s != before:
        io.open(p, 'w', encoding='utf-8').write(s)
        print(f'  ✓ {rel}')
    else:
        print(f'  · {rel} 无变化')


def fix_compare(s):
    # 归因弹窗表单：operator → handledBy
    s = s.replace('operator: form.operator', 'handledBy: form.operator')
    s = re.sub(r'(\n\s*)operator:(\s*)', r'\1handledBy:\2', s)
    return s


def fix_dashboard(s):
    # 作业列表类型：改为 WorkOrderViewDto
    s = re.sub(r"import type \{ WorkOrderDto \} from '@/types/business'",
               "import type { WorkOrderViewDto } from '@/api/workorder'", s)
    s = s.replace('WorkOrderDto[]', 'WorkOrderViewDto[]')
    # 级别比较
    s = s.replace("item.level === 'Red'", 'item.level === AlertLevel.Red')
    s = s.replace("item.level === 'Yellow'", 'item.level === AlertLevel.Yellow')
    # MaterialAlertDto 引入
    if 'MaterialAlertDto' not in s.split('</script>')[0]:
        s = s.replace("import { AlertLevel, type AlertLevelValue, type MaterialAlertDto } from '@/types/business'",
                      "import { AlertLevel, type AlertLevelValue, type MaterialAlertDto } from '@/types/business'")
        if 'MaterialAlertDto' not in s.split('</script>')[0]:
            s = s.replace("import { AlertLevel, type AlertLevelValue } from '@/types/business'",
                          "import { AlertLevel, type AlertLevelValue, type MaterialAlertDto } from '@/types/business'")
    return s


def fix_handover(s):
    # shift → shiftFrom（后端交接班请求是 shiftFrom/shiftTo 两个班次）
    s = re.sub(r'\bshift:\s*', 'shiftFrom: ', s)
    return s


def fix_mixcheck(s):
    # slotWeight → hopperWeight
    s = re.sub(r'\bslotWeight:\s*', 'hopperWeight: ', s)
    # 请求体构造
    s = s.replace('hopperWeight: form.slotWeight', 'hopperWeight: form.hopperWeight')
    # 豁免原因：reason → waivedReason
    s = re.sub(r'\breason:\s*form\.', 'waivedReason: form.', s)
    s = re.sub(r'(\n\s*)reason:(\s*form)', r'\1waivedReason:\2', s)
    # checkResult 可能为 null
    s = s.replace('checkResult.value.allowed', 'checkResult.value?.allowed')
    s = s.replace('checkResult.value.residualTonnage', 'checkResult.value?.residualTonnage')
    s = s.replace('checkResult.value.message', 'checkResult.value?.message')
    s = s.replace('checkResult.value.requireExemption', 'checkResult.value?.requireExemption')
    return s


def fix_pilelist(s):
    # 后端返回数组，页面按分页用 → 改为数组处理
    s = s.replace('PagedResult<PileDto>', 'PileDto[]')
    s = re.sub(r"import type \{ PagedResult \} from '@/types/api'\n", '', s)
    return s


def fix_report(s):
    s = re.sub(r"import type \{ WorkOrderDto \} from '@/types/business'",
               "import type { WorkOrderViewDto } from '@/api/workorder'", s)
    s = s.replace('WorkOrderDto[]', 'WorkOrderViewDto[]')
    s = s.replace("item.status === 'Completed'", 'item.status === STATUS_COMPLETED')
    s = s.replace("item.status === 'Pending'", 'item.status === STATUS_PENDING')
    return s


if __name__ == '__main__':
    print('收尾修复：')
    edit('views/compare/CompareView.vue', fix_compare)
    edit('views/dashboard/DashboardView.vue', fix_dashboard)
    edit('views/handover/HandoverView.vue', fix_handover)
    edit('views/mixcheck/MixCheckView.vue', fix_mixcheck)
    edit('views/pile/PileListView.vue', fix_pilelist)
    edit('views/report/DailyReportView.vue', fix_report)
