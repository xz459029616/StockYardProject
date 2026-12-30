#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
精准修复前端页面的类型不匹配。
物料预警在后端是「按料堆的当前状态」，没有 id / read / title / message / triggeredAt，
也没有"未读"概念——因此相关的界面元素要一并调整，而不是靠类型断言糊过去。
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


# ============ DashboardView.vue ============
def fix_dashboard(s):
    # 模板：未读标签 → 预警总数标签
    s = s.replace(
        '''            <el-tag v-if="alertStore.unreadCount > 0" type="danger" size="small">
              未读 {{ alertStore.unreadCount }} 条
            </el-tag>
            <el-switch v-model="onlyUnread" size="small" active-text="仅看未读" />''',
        '''            <el-tag v-if="alertStore.alertCount > 0" type="danger" size="small">
              共 {{ alertStore.alertCount }} 条预警
            </el-tag>''')
    # 模板：卡片 key / 样式类 / 时间 / 标题 / 描述 / 标记已读
    s = s.replace(':key="alert.id"', ':key="alert.pileNo"')
    s = s.replace('`dashboard__alert-card--${alert.level.toLowerCase()}`',
                  '`dashboard__alert-card--${levelClassName(alert.level)}`')
    s = s.replace("{ 'is-read': alert.read }", '')
    s = s.replace("alert.level === 'Red' ? '红色预警' : alert.level === 'Yellow' ? '黄色预警' : '提示'",
                  'levelText(alert.level)')
    s = s.replace('formatFromNow(alert.triggeredAt)', 'formatFromNow(alert.calculatedAt)')
    s = s.replace('<div class="dashboard__alert-card__title">{{ alert.title }}</div>',
                  '<div class="dashboard__alert-card__title">{{ alert.pileNo }} · {{ alert.pileType }}</div>')
    s = s.replace('<div class="dashboard__alert-card__desc">{{ alert.message }}</div>',
                  '<div class="dashboard__alert-card__desc">{{ alert.reason }}</div>')
    s = s.replace('''            <el-button link type="primary" size="small" @click="markRead(alert.id)">标记已读</el-button>
''', '')
    # 脚本：类型引入
    s = s.replace("import type { AlertLevel } from '@/types/api'",
                  "import { AlertLevel, type AlertLevelValue } from '@/types/business'")
    # 脚本：onlyUnread 状态移除
    s = s.replace('const onlyUnread = ref(false)\n', '')
    s = s.replace('''const filteredAlerts = computed(() =>
  onlyUnread.value ? alertStore.sortedAlerts.filter((a) => !a.read) : alertStore.sortedAlerts
)''', '''const filteredAlerts = computed(() => alertStore.sortedAlerts)''')
    # 脚本：levelTagType 参数类型 + 新增两个辅助函数
    s = s.replace("function levelTagType(level: AlertLevel): 'danger' | 'warning' | 'info' {",
                  "function levelTagType(level: AlertLevelValue): 'danger' | 'warning' | 'info' {")
    s = s.replace('function levelTagType(', '''/** 级别 → CSS 类名 */
function levelClassName(level: AlertLevelValue): string {
  if (level === AlertLevel.Red) return 'red'
  if (level === AlertLevel.Yellow) return 'yellow'
  return 'normal'
}

/** 级别 → 中文文案 */
function levelText(level: AlertLevelValue): string {
  if (level === AlertLevel.Red) return '红色预警'
  if (level === AlertLevel.Yellow) return '黄色预警'
  return '库存充足'
}

function levelTagType(''')
    # 脚本：markRead 移除
    s = re.sub(r'async function markRead\(id: string\): Promise<void> \{\n.*?\n\}\n\n', '', s, flags=re.S)
    # SignalR 推送：服务端推的是数组
    s = s.replace(
        "const data = payload as { alert?: Parameters<typeof alertStore.pushFromSignalR>[0]; timestamp?: string }\n      if (data?.alert) alertStore.pushFromSignalR(data.alert)",
        "const data = payload as { alerts?: MaterialAlertDto[]; timestamp?: string }\n      if (data?.alerts) alertStore.pushFromSignalR(data.alerts)")
    # 补 MaterialAlertDto 引入
    if 'MaterialAlertDto' not in s.split('</script>')[0]:
        s = s.replace("import { AlertLevel, type AlertLevelValue } from '@/types/business'",
                      "import { AlertLevel, type AlertLevelValue, type MaterialAlertDto } from '@/types/business'")
    return s


# ============ DefaultLayout.vue ============
def fix_layout(s):
    return s.replace('alertStore.unreadCount', 'alertStore.alertCount')


# ============ CompareView.vue ============
def fix_compare(s):
    s = re.sub(r'\bDeviationLevel\b(?!Value)', 'CompareLevelValue', s)
    s = re.sub(r'\bCauseType\b(?!Value)', 'CauseTypeValue', s)
    # 引入修正
    if "from '@/types/compare'" in s:
        s = s.replace("from '@/types/compare'", "from '@/types/business'")
    return s


# ============ CalibrationView.vue ============
def fix_calibration(s):
    # CalibrationSubmitResult 缺 updatedAt
    s = s.replace('calibrationId: result.calibrationId\n',
                  'calibrationId: result.calibrationId,\n      updatedAt: result.updatedAt\n')
    # retryPost 调用参数类型不符：队列项传对象
    s = s.replace('retryPost(', 'retryPost(')
    return s


if __name__ == '__main__':
    print('修复页面类型不匹配：')
    edit('views/dashboard/DashboardView.vue', fix_dashboard)
    edit('layout/DefaultLayout.vue', fix_layout)
    edit('views/compare/CompareView.vue', fix_compare)
    edit('views/calibration/CalibrationView.vue', fix_calibration)
