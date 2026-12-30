#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
修复对比页与标定页的类型不匹配。
核心差异：对比页原本用「四级偏差 + deviation/deviationRate 字段名」，
        而后端契约是「三级偏差（正常/警告/严重）+ diffQty/diffRate」。
        以任务计划表为准（<2%正常、2-5%警告、>5%严重），改页面而不是改后端。
"""
import io, os, re

SRC = r'C:\Users\StevenXu\WorkBuddy\2026-10-12-14-44\outputs\StockYardPlatform\web\StockYardWeb\src'


def edit(rel, fn):
    p = os.path.join(SRC, rel)
    s = io.open(p, encoding='utf-8').read()
    before = s
    s = fn(s)
    if s != before:
        io.open(p, 'w', encoding='utf-8').write(s)
        print(f'  ✓ {rel}')
    else:
        print(f'  · {rel} 无变化')


def fix_compare(s):
    # 1) 类型引入：CauseTypeLabel / DeviationLevelLabel 在 types/api 里，需自建
    s = s.replace("import { CauseTypeLabel, DeviationLevelLabel } from '@/types/api'",
                  "import { CompareLevel, CauseType, type CauseTypeValue, type CompareLevelValue } from '@/types/business'")

    # 2) 查询条件：keyword → pileNo
    s = s.replace('v-model="query.keyword"', 'v-model="query.pileNo"')
    s = s.replace('keyword: query.keyword || undefined,', 'pileNo: query.pileNo || undefined,')
    s = s.replace("query.keyword = ''", "query.pileNo = ''")
    s = s.replace("  keyword: '',", "  pileNo: '',")

    # 3) 分级选项：四级 → 三级（与后端一致）
    s = s.replace('''            <el-option label="正常" value="Normal" />
            <el-option label="轻微" value="Minor" />
            <el-option label="较重" value="Major" />
            <el-option label="严重" value="Critical" />''',
'''            <el-option label="正常" :value="CompareLevel.Normal" />
            <el-option label="警告" :value="CompareLevel.Warning" />
            <el-option label="严重" :value="CompareLevel.Severe" />''')

    # 4) 字段名对齐
    s = s.replace('row.scanTonnage', 'row.scanQty')
    s = s.replace('row.measureTonnage', 'row.meterQty')
    s = s.replace('row.deviationRate', 'row.diffRate')
    s = s.replace('row.deviation', 'row.diffQty')
    s = s.replace('current?.deviationRate', 'current?.diffRate')
    s = s.replace('current?.deviation', 'current?.diffQty')

    # 5) 统计卡片：四级 → 三级
    s = s.replace("const counts = { Normal: 0, Minor: 0, Major: 0, Critical: 0 }",
                  "const counts = { Normal: 0, Warning: 0, Severe: 0 }")
    s = s.replace("""    { key: 'Normal', label: '正常', value: counts.Normal, color: '#2ea043' },
    { key: 'Minor', label: '轻微偏差', value: counts.Minor, color: '#d29922' },
    { key: 'Major', label: '较重偏差', value: counts.Major, color: '#e3592c' },
    { key: 'Critical', label: '严重偏差', value: counts.Critical, color: '#d1242f' }""",
"""    { key: 'Normal', label: '正常', value: counts.Normal, color: '#2ea043' },
    { key: 'Warning', label: '警告', value: counts.Warning, color: '#d29922' },
    { key: 'Severe', label: '严重', value: counts.Severe, color: '#d1242f' }""")

    # 6) 计数逻辑
    s = re.sub(r"if \(item\.level === 'Normal'\) counts\.Normal\+\+",
               'if (item.level === CompareLevel.Normal) counts.Normal++', s)
    s = re.sub(r"else if \(item\.level === 'Minor'\) counts\.Minor\+\+",
               'else if (item.level === CompareLevel.Warning) counts.Warning++', s)
    s = re.sub(r"else if \(item\.level === 'Major'\) counts\.Major\+\+",
               'else if (item.level === CompareLevel.Severe) counts.Severe++', s)
    s = re.sub(r"else counts\.Critical\+\+", 'else counts.Severe++', s)

    # 7) 行样式判断
    s = s.replace("if (item.level === 'Critical') return 'compare-row--critical'",
                  'if (item.level === CompareLevel.Severe) return \'compare-row--critical\'')
    s = re.sub(r"if \(item\.level === 'Minor'\) return 'compare-row--minor'",
               'if (item.level === CompareLevel.Warning) return \'compare-row--minor\'', s)
    s = re.sub(r"if \(item\.level === 'Major'\) return 'compare-row--major'",
               'if (item.level === CompareLevel.Severe) return \'compare-row--major\'', s)

    # 8) DeviationLevelLabel / CauseTypeLabel 使用处改为本地映射
    s = s.replace('DeviationLevelLabel', 'levelLabel')
    s = s.replace('CauseTypeLabel', 'causeLabel')

    # 9) 注入本地标签映射函数
    helper = '''
/** 偏差级别 → 中文 */
function levelLabel(level: CompareLevelValue): string {
  if (level === CompareLevel.Severe) return '严重'
  if (level === CompareLevel.Warning) return '警告'
  return '正常'
}

/** 归因类型 → 中文 */
function causeLabel(cause: CauseTypeValue | null): string {
  if (cause === null || cause === undefined) return '未归因'
  switch (cause) {
    case CauseType.MeterDrift:
      return '计量秤漂移'
    case CauseType.ScanDeviation:
      return '扫描标定偏差'
    case CauseType.BeltScaleError:
      return '皮带称重误差'
    case CauseType.ManualEntryError:
      return '人工录入错误'
    case CauseType.ActualMixing:
      return '实际混料'
    default:
      return '待定'
  }
}
'''
    if 'function levelLabel(' not in s:
        # 插到最后一个 </script> 之前
        idx = s.rfind('</script>')
        s = s[:idx] + helper + '\n' + s[idx:]
    return s


def fix_calibration(s):
    # submitState 类型补 updatedAt
    s = s.replace("""  calibrated: boolean
  posted: boolean
  calibrationId?: string
} | null>(null)""",
"""  calibrated: boolean
  posted: boolean
  calibrationId?: string
  updatedAt?: string
} | null>(null)""")
    # 各分支补 updatedAt
    s = s.replace('calibrationId: result.calibrationId\n',
                  'calibrationId: result.calibrationId,\n      updatedAt: result.updatedAt\n')
    # retryPost 参数：队列项 id（string）→ 队列项对象
    s = s.replace('retryPost(item.id)', 'retryPost(item)')
    return s


if __name__ == '__main__':
    print('修复对比页与标定页：')
    edit('views/compare/CompareView.vue', fix_compare)
    edit('views/calibration/CalibrationView.vue', fix_calibration)
