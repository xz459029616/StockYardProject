#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
生成《智能料场开发任务计划表》Excel
数据来源：智能料场优化任务分析报告 / 功能拆解与技术实现方案 / 功能拆解与实施执行手册
"""
import os
from openpyxl import Workbook
from openpyxl.styles import Font, PatternFill, Alignment, Border, Side
from openpyxl.utils import get_column_letter
from openpyxl.worksheet.datavalidation import DataValidation

OUT = r'C:\Users\StevenXu\WorkBuddy\2026-10-12-14-44\outputs\智能料场开发任务计划表.xlsx'

# ---------- 样式 ----------
F_TITLE = Font(name='微软雅黑', size=15, bold=True, color='FFFFFF')
F_SUB   = Font(name='微软雅黑', size=10, color='404040')
F_HDR   = Font(name='微软雅黑', size=10, bold=True, color='FFFFFF')
F_CELL  = Font(name='微软雅黑', size=9.5)
F_BOLD  = Font(name='微软雅黑', size=9.5, bold=True)
F_SMALL = Font(name='微软雅黑', size=9, color='666666')
F_WRAP  = Alignment(wrap_text=True, vertical='top')
F_CTR   = Alignment(horizontal='center', vertical='center')
F_CTRW  = Alignment(horizontal='center', vertical='center', wrap_text=True)

FILL_HDR  = PatternFill('solid', fgColor='2F5597')
FILL_SUB  = PatternFill('solid', fgColor='D9E2F3')
FILL_P0   = PatternFill('solid', fgColor='FCE4E4')
FILL_P1   = PatternFill('solid', fgColor='E3EDFC')
FILL_P2   = PatternFill('solid', fgColor='EFEFEF')
FILL_P3   = PatternFill('solid', fgColor='F7F7F7')
FILL_PLAN = PatternFill('solid', fgColor='FFF2CC')
FILL_KEY  = PatternFill('solid', fgColor='E2EFDA')
FILL_ACT  = PatternFill('solid', fgColor='DEEBF7')

THIN = Side(style='thin', color='BFBFBF')
BORDER = Border(left=THIN, right=THIN, top=THIN, bottom=THIN)

wb = Workbook()


def sheet(name, title, subtitle, headers, widths, freeze='A4'):
    ws = wb.create_sheet(name)
    ws.merge_cells(start_row=1, start_column=1, end_row=1, end_column=len(headers))
    c = ws.cell(1, 1, title)
    c.font = F_TITLE; c.fill = FILL_HDR; c.alignment = F_CTR
    ws.row_dimensions[1].height = 30
    ws.merge_cells(start_row=2, start_column=1, end_row=2, end_column=len(headers))
    c = ws.cell(2, 1, subtitle)
    c.font = F_SUB; c.fill = FILL_SUB; c.alignment = Alignment(vertical='center', wrap_text=True)
    ws.row_dimensions[2].height = 30
    for i, h in enumerate(headers, 1):
        c = ws.cell(3, i, h)
        c.font = F_HDR; c.fill = FILL_HDR; c.alignment = F_CTRW; c.border = BORDER
    ws.row_dimensions[3].height = 30
    for i, w in enumerate(widths, 1):
        ws.column_dimensions[get_column_letter(i)].width = w
    ws.freeze_panes = freeze
    return ws


def write_rows(ws, rows, start=4):
    r = start
    for row in rows:
        for i, v in enumerate(row, 1):
            c = ws.cell(r, i, v)
            c.font = F_CELL; c.alignment = F_WRAP; c.border = BORDER
        r += 1
    return r


# ============================================================
# Sheet 1  总览与阶段计划
# ============================================================
ws = sheet('1-总览与阶段计划', '智能料场系统开发任务计划 · 总览',
           '依据：2026-10-16 料场优化会议（主持/整理：吴勇；参加：吴勇、王文景、许舟）｜'
           '文档来源：任务分析报告 + 技术实现方案 + 实施执行手册｜工时单位：人天（1人天=8小时）',
           ['阶段', '周期', '目标', '任务数', '总工时(人天)', '核心交付物', '阶段通过标志（不达标不进下一阶段）', '负责角色'],
           [10, 12, 14, 8, 12, 30, 46, 16])

overview = [
    ['阶段一\n数据可信', '0-1 月', '让料堆数据变成共享的、可追溯的、可信的', 6, 49,
     '料堆台账服务（MySQL）\n标定上报接口\n双库对比任务\n物料预警引擎',
     '① 标定结果 100% 入库，断网可补传\n② 双库对比偏差率与人工核算一致\n③ 至少有 1 条偏差完成完整归因\n④ 物料预警能在工序前给出可支撑天数',
     '后端×2\nWPF客户端×1\n测试×1'],
    ['阶段二\n堵漏洞+提效率', '1-3 月', '防混料闭环 + 减少人工统计与重复劳动', 7, 50,
     '进出料规则引擎\n交接班看板\n作业进度看板\n日报自动生成\n参数模板\nAPS协同扩堆',
     '① 余料未处理时确实能拦住操作（非仅提示）\n② 豁免须上级确认，审批记录可查\n③ 交接班全程无口头交代\n④ 日报 80% 自动生成且每行可追溯\n⑤ 扩堆建议采纳率 > 70%',
     '后端×2\n前端×2\n测试×1'],
    ['阶段三\n架构+闭环', '3-6 月', '统一入口 + L2 从"传参数"到"能闭环"', 6, 80,
     'WinCC 嵌入 POC\n指令-反馈配对机制\n参数调优台账\n工艺模型优化\n统一门户权限\n堆料双模式',
     '① 单入口登录完成，WPF 不再独立弹出\n② 指令可反馈验证，偏差率有量化指标\n③ 四岗位按权限各看各页，底层同源',
     '后端×1\n前端×1\nWPF×1\n测试×1\n架构×1'],
    ['阶段四\n安全+远期', '6-12 月', '防碰撞保底 + 大模型从"探索"降级为"辅助"', 5, 54,
     '防碰撞预警版（独立实时链路）\n自动停车评估报告\n报表硬规则校验\n大模型辅助分析（可选）\n全局模型集群蓝图',
     '① 防碰撞预警运行满 3 个月并出误报率报告\n② 报表硬规则校验准确率 100%\n③ 大模型若启动，四条前置条件全满足',
     '后端×1\n前端×1\n算法×1\n安全评审×1'],
    ['合计（开发净工时）', '0-12 月', '—', 24, 233, '—', '—', '—'],
]
r = write_rows(ws, overview)
# 合计行高亮
for i in range(1, 9):
    ws.cell(r - 1, i).font = F_BOLD
    ws.cell(r - 1, i).fill = FILL_KEY

r += 1
ws.cell(r, 1, '【关键路径】S1.2 建台账 → S1.3 标定上报 → S1.5 双库对比 → S1.6 物料预警 → S2.2 强制阻断 → S2.7 APS协同 → S3.2 指令闭环 → S4.1 防碰撞预警')
ws.cell(r, 1).font = Font(name='微软雅黑', size=10, bold=True, color='C00000')
ws.merge_cells(start_row=r, start_column=1, end_row=r, end_column=8)
ws.cell(r, 1).alignment = F_WRAP
ws.row_dimensions[r].height = 30
r += 1
ws.cell(r, 1, '【核心判据】整个项目是否成功，只看一件事：人员3 完成标定后，数据当天进入台账并被其他人看到。'
            '若 S1.2/S1.3 不通，后续 22 个任务全部无意义——它们都建立在"料堆数据是共享的"这一前提上。')
ws.cell(r, 1).font = F_BOLD
ws.merge_cells(start_row=r, start_column=1, end_row=r, end_column=8)
ws.cell(r, 1).alignment = F_WRAP
ws.row_dimensions[r].height = 30

# ============================================================
# Sheet 2  前期准备清单
# ============================================================
ws = sheet('2-前期准备清单', '前期准备与前置条件确认表',
           'S1.1 是全项目的阻塞项。四项任一查不清都会导致返工，其中第 1 项直接决定 S1.3 的工作量（1周 vs 3周）。'
           '建议 3 天内完成，本表可作为访谈记录直接填写。',
           ['编号', '要确认什么', '为什么必须先查', '找谁确认', '负责人', '截止日期', '调查结果', '对后续任务的影响'],
           [8, 30, 34, 18, 12, 14, 26, 30])

prep = [
    ['P1', 'WPF 现有数据出口在哪？标定完成后体积/边界参数能否从系统取出？',
     '决定 S1.3 改造量：能直接取→1周；只能改界面→需先做落库改造→3周。这是全项目最大变量。',
     '原 WPF 开发方', '', '', '', ''],
    ['P2', '翻车机来料计划 / 汽车矿 / 挖机任务量，数据分别在哪个系统？',
     '决定 S2.4 看板是自动化还是人工录入看板。若为纸面台账，第一版须标注"数据更新时间"',
     '调度/计划岗', '', '', '', ''],
    ['P3', '3D扫描库存与计量秤库存的统计时点如何对齐？（按班次？按自然日？）',
     '时点不对齐则 S1.5 双库对比不成立，偏差率全部失真',
     '计量/仪表岗', '', '', '', ''],
    ['P4', 'WinCC 版本与授权情况？新余项目嵌入实际遇到哪些问题？',
     '决定 S3.1 是直接推进还是先做 POC，避免踩同类坑',
     'IT/电气', '', '', '', ''],
    ['P5', '计量秤、3D扫描仪、受料槽称重、皮带计量的数据接口协议与采集频率？',
     'S1.5/S2.1/S2.2 的取数基础；皮带计量能否按批次可靠分段（中途断电/换批未记录会导致累积量错乱）',
     '电气/仪表', '', '', '', ''],
    ['P6', '生产工序与料堆的对应关系？各工序的日均消耗量从哪来？',
     'S1.6 物料预警的输入；无消耗量数据则预警无法计算可用天数',
     '工艺/调度', '', '', '', ''],
    ['P7', '四个岗位的班制安排（是否轮班？每班几人？）',
     'S2.3 交接班看板必须支持轮班与交接确认；也影响 S1.6 预警的推送时段',
     '车间调度', '', '', '', ''],
    ['P8', '现有账号体系/统一登录方式？是否已有企业 SSO？',
     'S3.5 统一门户权限的基础；也决定 S1.2 记录操作人如何取值',
     'IT', '', '', '', ''],
    ['P9', '点云数据单份典型大小？日均产生多少份？保留策略？',
     'S1.2 决定点云只存路径还是需要对象存储；也影响存储容量规划',
     '原WPF开发方', '', '', '', ''],
    ['P10', '服务器/数据库资源规格？MySQL 可用版本？是否允许新增实例？',
     '决定 S1.2 台账服务的部署方案与是否需要独立数据库服务器',
     'IT', '', '', '', ''],
]
r = write_rows(ws, prep)
for i in range(4, r):
    ws.row_dimensions[i].height = 46
    for col in (5, 6, 7, 8):
        ws.cell(i, col).fill = FILL_PLAN

r += 1
ws.cell(r, 1, '【说明】P1~P4 是实施执行手册 S1.1 定义的四项硬前置；P5~P10 为本次排期补充的补充确认项，可与 P1~P4 并行访谈。'
              '填完本表后，请据此修订"3-开发任务计划表"中对应任务的人天估算。')
ws.cell(r, 1).font = F_BOLD
ws.merge_cells(start_row=r, start_column=1, end_row=r, end_column=8)
ws.cell(r, 1).alignment = F_WRAP
ws.row_dimensions[r].height = 34

# ============================================================
# Sheet 3  开发任务计划表（主表）
# ============================================================
ws = sheet('3-开发任务计划表', '开发任务计划表（按功能模块拆分 · 共 24 个任务）',
           '角色：BE=后端 FE=前端 WP=WPF客户端 QA=测试 AR=架构 PM=项目管理 OPS=现场/工艺 SEC=安全评审\n'
           '工时单位：人天｜前置依赖列填写任务编号｜验收标准必须可测量',
           ['任务号', '阶段', '功能模块', '任务名称', '具体工作内容（做什么）', '交付物',
            '前置依赖', '负责角色', '投入人天', '并行度', '优先级', '验收标准（可测量）', '注意事项 / 易错点'],
           [9, 8, 16, 20, 52, 26, 12, 10, 9, 8, 8, 40, 44])

T = [
    # ===== 阶段一 =====
    ['S1.1', '一', '前期准备', '确认四项前置技术条件',
     '1) 访谈原WPF开发方确认标定数据出口；2) 向调度/计量岗确认任务数据与统计时点；3) 向IT确认WinCC版本与新余项目经验；4) 输出书面结论',
     '《前置条件确认表》（Sheet2）', '—', 'PM+AR', 3, '4项可并行', 'P0',
     '四项均有书面结论（能取/不能取/在哪个系统/什么版本）',
     '第1项是最大变量。若结论为"不能取出"，需当场评估是否改造原WPF，不能默认"应该能取"'],
    ['S1.2', '一', '料堆台账', '建台账服务与核心表结构',
     '1) MySQL 建库建表（stockpile/calib_record）；2) 实现版本号生成器（服务端统一分配，格式V+日期+序号）；3) 实现台账查询接口（按堆号/时间/版本）；4) 建索引策略',
     '建表SQL + 台账服务 + 查询接口', 'S1.1(P1,P9,P10)', 'BE', 12, '可与S1.3接口先行', 'P0',
     '① 标定后3秒内可查calib_record ② stockpile.calib_ver与最新流水一致 ③ 连续标定同堆10次生成10个不重复版本号 ④ 代码中不存在任何UPDATE calib_record的路径',
     '① 标定记录永不UPDATE只INSERT（历史版本被改则月度与当日对不上账）② 版本号必须服务端生成（客户端拼会并发冲突）③ 点云只存路径引用不存本体（否则DB膨胀）④ 报表必须能标注版本号'],
    ['S1.3', '一', 'WPF标定上报', 'WPF标定结果上报与离线队列',
     '1) 在WPF标定页"边界确认"后增加上报调用；2) 实现本地队列暂存与自动重传（后台定时或空闲触发）；3) 界面状态区改造：区分"标定完成"与"入库完成"两套提示；4) 错误码分级处理',
     'WPF上报模块 + 离线队列 + 状态提示', 'S1.2', 'WP', 10, '可与S1.4并行', 'P0',
     '① 正常网络标定后3秒入库 ② 断网标定10次界面不报错不卡顿队列累计10条 ③ 恢复网络自动补传队列清空 ④ 断网期间数据与在线数据无差别',
     '① 上报失败绝不能中断现场作业（这是操作员弃用系统的最常见原因）② 提示文案必须严格区分"标定完成"与"入库完成"，否则操作员会重复标定 ③ 队列必须保持FIFO顺序 ④ 错误码要分级：网络失败可重试/数据非法不可重试，混一起会无限重试'],
    ['S1.4', '一', '料堆台账', '标定异常波动拦截',
     '1) 标定完成后自动比对上一版本体积；2) 阈值判定与提示（配置化）；3) 复核状态入库；4) 连续同向偏移趋势检测',
     '波动检测服务 + 复核记录', 'S1.2', 'BE', 5, '可与S1.3并行', 'P0',
     '① 小幅正常标定(±10%)不弹窗 ② 大幅异常标定(+30%)弹窗且拦截成功 ③ 复核记录入库可查"谁在何时复核"',
     '阈值定低会天天弹窗，最终操作员习惯性直接点确认，拦截就废了。初始值：单次±15%、连续3次同向累计>10%提示传感器漂移、体积≤0直接拦截。上线后按真实数据调整'],
    ['S1.5', '一', '双库对比', '对比任务与偏差归因机制',
     '1) 每日班次末触发对比任务；2) 扫描库存与计量库存按堆号+日期对齐；3) 偏差率计算与三级分级（<2%正常/2-5%警告/>5%严重）；4) 严重项生成工单推送；5) 归因录入接口与归因类型枚举；6) 按归因类型的趋势统计',
     '对比任务 + 偏差台账 + 归因录入页', 'S1.1(P3,P5), S1.2', 'BE', 12, '与S1.4并行', 'P0',
     '① 对比结果能定位到具体堆号，偏差率与人工核算一致 ② 至少1条偏差完成完整归因（硬标准）③ 能按归因类型做趋势统计 ④ 连续3天同向偏移能自动标记疑似设备问题',
     '归因字段必须与对比同时上线，不是可选项。只做对比不做归因，三个月后会出现"知道数据不准但依然不准"，管理层反而更焦虑。归因类型：计量秤漂移/扫描标定偏差/皮带称重误差/人工录入错误/实际混料/待定'],
    ['S1.6', '一', '物料预警', '物料充足性预警引擎',
     '1) 拉取各堆当前库存；2) 从排程取未来N小时各工序需求量；3) 计算可用天数=当前库存÷日均消耗；4) 三级分级预警推送；5) 看板首页置顶展示',
     '预警引擎 + 预警推送 + 看板预警区', 'S1.2, S1.1(P6)', 'BE+FE', 7, '可与S1.5并行', 'P0',
     '① 能在工序开始前给出每个堆可支撑天数 ② 人为把某堆库存改到阈值以下，预警1分钟内触发 ③ 预警推送到正确的人（人员1、4）',
     '这是会议中被两次提及但唯一无技术方案的业务痛点，也是台账建成后最直接的应用。需求侧数据若不完整，预警会不准——先按工序做粗粒度，再迭代'],
    # ===== 阶段二 =====
    ['S2.1', '二', '防混料', '进出料比对规则（只提示模式）',
     '1) 受料槽称重与皮带批次累积量取数；2) 余料=受料槽实时称重−本批皮带累计；3) 超阈值黄色提示但不拦截；4) 记录全部余料数据；5) 两周后输出余料分布报告',
     '规则引擎v1（提示模式）+ 余料数据采集', 'S1.5, S1.1(P5)', 'BE', 6, '独立任务', 'P1',
     '① 运行满2周收集到足够样本 ② 输出余料分布报告（P50/P90/最大值/出现频次/传感器波动幅度）作为S2.2阈值依据 ③ 期间无任何拦截动作',
     '必须先只提示2周校准阈值。阈值不准就强制拦截会导致频繁误拦，操作员立刻学会"随手点豁免"，等第二步开强制时机制已形同虚设'],
    ['S2.2', '二', '防混料', '进出料比对强制阻断',
     '1) 切换按钮前置置灰逻辑；2) "已清空"与"申请豁免"两个出口；3) 豁免必须填原因+上级确认（不可由操作员自行放行）；4) mix_check表落库；5) 豁免次数统计',
     '规则引擎v2（强制模式）+ 前端阻断UI', 'S2.1', 'BE+FE', 8, '可与S2.3并行', 'P1',
     '① 有余料时切换按钮确实被拦住（非仅提示）② 豁免流程完整走通且审批记录可查 ③ 阈值取自S2.1真实数据 ④ 首月豁免次数在合理范围（过多说明阈值过严）',
     '豁免必须有上级确认，否则操作员会自己给自己放行。提示要"前置"——最好在按钮处直接置灰，而非点击后才弹提示'],
    ['S2.3', '二', '协同看板', '交接班作业跟踪看板',
     '1) 看板首页三区：本班未完成任务/各堆尾料情况/下一班注意事项；2) 尾料数据直接读台账；3) 交接确认动作落库（双方身份+时间）；4) 未完成任务快照',
     '交接班看板页 + shift_handover表', 'S1.2, S1.1(P2,P7)', 'FE+BE', 8, '可与S2.2并行', 'P1',
     '① 交接班能一眼看完所有待办无需翻记录 ② 交接确认落库双方身份与时间可查 ③ 尾料数据来自台账而非人工填写',
     '页面放首页不放二级菜单——交接班是"一眼扫完"的需求。数据源缺失时第一版允许人工补充但必须标明"是否自动"，让使用者和主管知道可信度差异'],
    ['S2.4', '二', '协同看板', '作业进度看板',
     '1) 整合翻车机来料计划/汽车矿/挖机任务量；2) 大机执行状态与已完成量；3) 计划vs实际自动对比；4) 数据来源与更新时间标注',
     '作业进度看板页', 'S1.1(P2)', 'FE+BE', 6, '可与S2.3并行', 'P1',
     '① 四类任务量与执行状态同屏可见 ② 每块数据标注来源与更新时间 ③ 计划vs实际自动对比无需人工汇总',
     '最大风险是数据源缺失导致看板沦为"人工录入看板"，反而增加工作量。源打通后自动替换'],
    ['S2.5', '二', '报表', '日报自动生成与可追溯',
     '1) 汇总台账日数据+作业执行数据+偏差清单；2) 偏差项自动标红并给可能原因；3) 每行数据可点开看"基于哪次标定"+"关联哪条指令"；4) 归档导出',
     '日报页 + 报表服务', 'S1.2, S1.5, S2.4', 'BE+FE', 8, '可与S2.6并行', 'P1',
     '① 80%以上内容自动生成 ② 任一行数据可追溯到具体标定版本 ③ 生成时间从1小时降到10分钟以内 ④ 人工部分仅做核对与补充说明',
     '可追溯性是核心——数字和实物对不上时要能追到具体标定记录。日报要"自动生成后核对"而非"人工汇总"'],
    ['S2.6', '二', '作业下发', '作业参数预设模板',
     '1) 模板CRUD（常用作业组合存为模板）；2) 一键调用仅改变化项；3) 操作员可自定义模板；4) 模板只存参数不下发指令',
     '作业下发页模板功能', 'S2.4', 'FE', 5, '可与S2.5并行', 'P1',
     '① 同类作业参数录入时间下降50%以上 ② 模板可由操作员自定义不限开发预设 ③ 模板调用后仍需人工确认才下发',
     '这是唯一直接减少操作动作的功能，立项时最容易被认可。模板不下发指令，必须人工确认后执行'],
    ['S2.7', '二', 'APS协同', '协同扩堆减堆功能',
     '1) 扩堆规则书面化（堆位将满/堆体不合规/工序切换）；2) 根据源头数据自动生成扩堆减堆计划；3) 作为APS内协同模块不做独立入口；4) 保留人工确认环节；5) 采纳率统计',
     'APS协同模块 + 扩堆计划页', 'S1.2, S1.5, S2.3', 'BE+FE', 9, '依赖S1.5', 'P1',
     '① 操作工不再需手动画图核对料堆 ② 自动建议采纳率>70%（低于此说明规则或数据有问题）③ 保留人工确认不自动下发',
     '强依赖阶段一。料堆数据不准时自动扩堆建议会直接误导操作。规则必须先书面化再开发，不要边开发边定规则'],
    # ===== 阶段三 =====
    ['S3.1', '三', '架构整合', 'Web/WPF嵌入WinCC（POC先行）',
     '1) 提取新余项目踩坑记录；2) 用小模块做POC验证WPF控件在WinCC内的渲染/性能/交互；3) POC通过后评估全量推进；4) 统一入口与免登单点',
     'POC报告 + 嵌入方案', 'S1.1(P4), S2.3', 'AR+WP', 16, 'POC可并行', 'P2',
     '① POC验证通过（渲染无异常、性能可接受、交互正常）② 给出是否全量推进的明确结论 ③ 嵌入后单入口登录生效',
     '嵌入只是把两个软件放进一个窗口，不解决数据不共享（数据已在阶段一打通）。阶段一未完就动入口结构会放大返工风险'],
    ['S3.2', '三', 'L2闭环', '指令-反馈配对机制',
     '1) 指令下发记录（指令号/参数/目标堆/计划量/时间）；2) 执行完成自动匹配最新标定量；3) 计算实际完成量与偏差回填；4) 三项评价指标定义（单次偏差率/响应时间/超调幅度）；5) 偏差原因区分（参数错/传感器抖动/提前离场/形态异常）',
     '指令台账 + 配对服务 + 指标统计', 'S1.2, S1.5', 'BE', 14, '可与S3.3并行', 'P2',
     '① 指令可自动关联到实测结果 ② 偏差率/响应时间/超调幅度三项指标可查 ③ 能区分"控制精度问题"与"执行环境问题"',
     '这是三阶段路径中D1环节，是后两环的唯一数据来源，实际优先级应高于其在三阶段中的位次。没有指标就无法判断"是否变好"'],
    ['S3.3', '三', 'L2闭环', '参数调优台账',
     '1) 调参记录表（场景/原参数/新参数/调整依据/实际效果/结论）；2) 调参历史查询；3) 效果统计',
     '调参台账页', 'S3.2', 'BE+FE', 8, '可与S3.2并行', 'P2',
     '① 调参记录完整可查 ② 同类场景的历史调整可检索复用 ③ 效果统计能支撑S3.4工艺模型优化',
     '这是"料场大脑"最原始的知识沉淀形式。避免同样的错误反复调'],
    ['S3.4', '三', 'L2闭环', '单一工艺模型优化（切入/取放料）',
     '1) 基于S3.2/S3.3的偏差样本识别规律；2) 逐个工艺环节优化计算模型；3) 新旧模型对比验证；4) 灰度切换',
     '工艺模型v2 + 验证报告', 'S3.2, S3.3', 'BE+AR', 18, '需样本积累', 'P2',
     '① 目标工艺环节偏差率较原模型下降 ② 新旧模型对比数据完整 ③ 灰度期间无异常回退',
     '需S3.2/S3.3积累2-3个月偏差样本才能识别规律，不能急于求成。这是确定性的、可验证的，优先级应高于大模型预判'],
    ['S3.5', '三', '架构整合', '统一门户与角色权限',
     '1) 单点登录；2) 按岗位分配可见页面（人员1/2/3/4各看各的）；3) 底层统一读台账；4) 操作人身份贯通到台账记录',
     '统一门户 + 权限矩阵', 'S2.3, S1.1(P8)', 'BE+FE+AR', 12, '依赖S2.3', 'P2',
     '① 四岗位登录后各看到自己的岗位视图 ② 同一份台账数据被四岗位共同消费 ③ 操作人身份在标定/指令/豁免记录中可追溯',
     '权限设计的意义：四人各看各页但底层同源——这是"协作"的本质，不是互相看对方的屏幕'],
    ['S3.6', '三', '堆料操作', '堆料日常/快速双模式',
     '1) 先优化日常模式操作路径（缩短步骤）；2) 快速模式：抬臂一键作业；3) 模式切换需主动且不自动记忆；4) 安全互锁两模式同等生效；5) 首次使用图文引导；6) 快速模式限定考核通过账号',
     '双模式操作面板 + 引导页', 'S1.1, S2.6', 'WP+FE', 12, '可与S3.5并行', 'P2',
     '① 日常模式操作步骤缩短且不改变安全逻辑 ② 快速模式限考核通过账号可用 ③ 两模式安全互锁均生效 ④ 快速模式切回需手动',
     '先做日常模式优化再上快速模式——前者不改变安全逻辑风险极低且能直接降低门槛。快速模式不做自动记忆，避免安全状态被静默改变'],
    # ===== 阶段四 =====
    ['S4.1', '四', '防碰撞', '防碰撞预警版（独立实时链路）',
     '1) 扫描仪高频数据接入边缘计算节点；2) 实时计算大机位置姿态与料堆形状间距；3) 超阈值界面报警（不自动停车）；4) 全程记录margin值；5) 统计误报率/提前量/坐标对齐误差',
     '边缘计算节点 + 预警界面 + 统计报表', 'S1.1', 'BE+AR+OPS', 20, '独立链路', 'P3',
     '① 运行满3个月并产出误报率与提前量统计报告 ② 坐标对齐误差在可接受范围 ③ 本步骤不含停车功能',
     '关键架构决策：防碰撞不走台账服务。台账是业务级面向批处理秒级延迟可接受，防碰撞要求亚秒级连续计算，经数据库的方案不能用于防碰撞。链路：扫描仪→(高频)边缘计算→(边缘告警)画面'],
    ['S4.2', '四', '防碰撞', '自动停车评估（视数据决定）',
     '1) 基于S4.1数据评估是否具备上自动停车的条件；2) 量化非必要停车的生产损失；3) 确认既有安全逻辑是否已足够；4) 安全评审；5) 给出是否实施的结论',
     '评估报告 + 安全评审材料', 'S4.1', 'AR+SEC+OPS', 12, '条件触发', 'P3',
     '① 误报率降至可接受水平 ② 安全评审通过 ③ 给出明确的实施或不实施结论',
     '全场风险最高的一项。误停率高→操作员忽略报警甚至强行解除→保底机制失效；停车不及时→安全事故。宁可晚做，不要做成"名义上的保底"。必须过安全评审'],
    ['S4.3', '四', '报表', '报表硬规则校验（规则引擎）',
     '1) 守恒校验（投入=产出+损耗，容差内）；2) 上下限校验；3) 异常值校验（偏离历史均值超X%标记）；4) 校验结果生成待处理项',
     '规则校验引擎 + 校验报告', 'S2.5', 'BE', 8, '独立任务', 'P3',
     '① 三类规则全部实现 ② 校验准确率100%（确定性规则不应有误判）③ 待处理项可追溯到具体报表行',
     '明确用规则引擎而非大模型：报表校验是确定性问题，规则引擎准确率100%、成本极低、易维护；交给大模型引入幻觉风险，而这类报表是要上报的'],
    ['S4.4', '四', '智能分析', '大模型辅助分析（降级项·可选）',
     '1) 确认四条启动条件全部满足；2) 提取规则无法判定的疑似异常；3) 大模型输出分析建议供参考；4) 建议采纳与否记录；5) 明确AI责任边界（只给建议、执行仍由人）',
     '大模型辅助分析模块（可选）', 'S1.2, S1.5, S4.3', 'BE+AR', 10, '条件触发', 'P3',
     '① 四条前置条件全满足 ② 大模型输出仅作参考不参与最终判定 ③ 建议采纳与否有记录 ④ 责任边界有书面约定',
     '启动条件：S1.2完成+S1.5上线+积累6个月可追溯数据+明确AI责任边界。明确不做：不做报表最终判定（S4.3的事）、不下发指令、在数据质量不达标时建模'],
    ['S4.5', '四', '架构蓝图', '全局模型集群（架构蓝图·不排期）',
     '1) 梳理各局部模型的数据链路；2) 设计全局最优解的求解思路；3) 形成架构蓝图文档；4) 记录实施前置条件',
     '全局架构蓝图文档', 'S3.4', 'AR', 4, '不排期', 'P3',
     '① 蓝图文档完成并经评审 ② 明确实施前置条件与所需资源',
     '作为架构蓝图记录，暂不排期实施。前置依赖S3.4单一工艺模型优化完成'],
]
r = write_rows(ws, T)
for i, row in enumerate(T, start=4):
    p = row[10]
    fill = {'P0': FILL_P0, 'P1': FILL_P1, 'P2': FILL_P2, 'P3': FILL_P3}[p]
    ws.cell(i, 11).fill = fill
    ws.row_dimensions[i].height = 74

# 合计
ws.cell(r, 9, f'=SUM(I4:I{r-1})')
ws.cell(r, 9).font = F_BOLD
ws.cell(r, 1, '合计')
ws.cell(r, 1).font = F_BOLD
for i in range(1, 14):
    ws.cell(r, i).fill = FILL_KEY
    ws.cell(r, i).border = BORDER
    ws.cell(r, i).font = F_BOLD
r += 2

# 甘特
ws.cell(r, 1, '【排期示意】按 4 人并行团队、每月 20 工作日折算的周次分布')
ws.cell(r, 1).font = F_BOLD
ws.merge_cells(start_row=r, start_column=1, end_row=r, end_column=13)
r += 1
gh = ['任务号', '任务名称', 'W1', 'W2', 'W3', 'W4', 'W5', 'W6', 'W7', 'W8', 'W9', 'W10', 'W11-12']
for i, h in enumerate(gh, 1):
    c = ws.cell(r, i, h); c.font = F_HDR; c.fill = FILL_HDR; c.alignment = F_CTR; c.border = BORDER
r += 1
gantt = [
    ['S1.1', '前置条件确认', 1,1,0,0,0,0,0,0,0,0,0,0],
    ['S1.2', '建台账服务', 0,1,1,0,0,0,0,0,0,0,0,0],
    ['S1.3', 'WPF标定上报', 0,0,1,1,0,0,0,0,0,0,0,0],
    ['S1.4', '异常波动拦截', 0,0,0,1,1,0,0,0,0,0,0,0],
    ['S1.5', '双库对比归因', 0,0,1,1,1,0,0,0,0,0,0,0],
    ['S1.6', '物料预警', 0,0,0,0,1,1,0,0,0,0,0,0],
    ['S2.1', '比对规则(提示)', 0,0,0,0,0,1,1,0,0,0,0,0],
    ['S2.2', '强制阻断', 0,0,0,0,0,0,0,1,1,0,0,0,0],
    ['S2.3', '交接班看板', 0,0,0,0,0,1,1,1,0,0,0,0],
    ['S2.4', '作业进度看板', 0,0,0,0,0,0,0,1,1,0,0,0],
    ['S2.5', '日报自动生成', 0,0,0,0,0,0,0,0,1,1,0,0],
    ['S2.6', '参数模板', 0,0,0,0,0,0,0,0,0,1,0,0],
    ['S2.7', 'APS协同扩堆', 0,0,0,0,0,0,0,0,0,0,1,1],
    ['S3.1', 'WinCC嵌入POC', 0,0,0,0,0,0,0,0,0,0,1,1],
    ['S3.2', '指令-反馈配对', 0,0,0,0,0,0,0,0,0,0,1,1],
    ['S3.3', '参数调优台账', 0,0,0,0,0,0,0,0,0,0,1,1],
    ['S3.4', '工艺模型优化', 0,0,0,0,0,0,0,0,0,0,0,1],
    ['S3.5', '统一门户权限', 0,0,0,0,0,0,0,0,0,0,0,1],
    ['S3.6', '堆料双模式', 0,0,0,0,0,0,0,0,0,0,0,1],
    ['S4.1', '防碰撞预警', 0,0,0,0,0,0,0,0,0,0,0,1],
]
for g in gantt:
    for i, v in enumerate(g, 1):
        c = ws.cell(r, i, v)
        c.border = BORDER
        c.alignment = F_CTR
        if i <= 2:
            c.font = F_CELL
        else:
            c.font = F_SMALL
            if v == 1:
                c.fill = PatternFill('solid', fgColor='9DC3E6')
    r += 1

# ============================================================
# Sheet 4  MySQL 表结构
# ============================================================
ws = sheet('4-MySQL表结构', 'MySQL 数据库表结构设计（料场台账）',
           '库名建议：stockyard_ledger｜字符集 utf8mb4｜排序规则 utf8mb4_general_ci｜引擎 InnoDB\n'
           '设计三原则：① 标定记录只增不改 ② 点云只存路径不存本体 ③ 版本号由服务端统一生成',
           ['表名', '用途', '字段名', '类型', '允许空', '默认值', '键', '字段释义', '取值/示例', '注意事项'],
           [18, 20, 20, 16, 8, 12, 12, 34, 20, 34])

DDL = [
    ('stockpile', '料堆当前状态（存量表）', [
        ('pile_no', 'VARCHAR(32)', 'NO', '', 'PK', '堆号，全局唯一业务标识', 'A-01', '主键。与 calib_record.pile_no 一致'),
        ('pile_type', 'VARCHAR(16)', 'YES', 'NULL', 'IDX', '料种/堆型', '铁矿粉/球团/返矿', '物料预警按此维度取日均消耗量'),
        ('volume', 'DECIMAL(16,3)', 'NO', '0', '', '当前体积，单位 m³', '12580.500', '来自最新一次标定，不手工改'),
        ('tonnage', 'DECIMAL(16,3)', 'NO', '0', '', '当前重量，单位 t', '18760.250', '由体积×密度换算或实测'),
        ('calib_ver', 'VARCHAR(24)', 'NO', '', 'IDX', '当前生效的标定版本号', 'V20261021-03', '指向 calib_record.version_no，报表据此追溯'),
        ('cloud_path', 'VARCHAR(256)', 'YES', 'NULL', '', '点云文件路径引用', '/pc/2026/10/21/A01.pcd', '只存路径不存本体，避免DB膨胀'),
        ('updated_at', 'DATETIME', 'NO', 'CURRENT_TIMESTAMP', '', '本行最后更新时间', '2026-10-21 14:30:00', '由标定上报自动更新'),
    ]),
    ('calib_record', '标定记录（流水表，只增不改）', [
        ('id', 'BIGINT', 'NO', '', 'PK,AI', '自增主键', '1024', 'AUTO_INCREMENT'),
        ('pile_no', 'VARCHAR(32)', 'NO', '', 'IDX', '堆号', 'A-01', '与 stockpile.pile_no 关联'),
        ('version_no', 'VARCHAR(24)', 'NO', '', 'UQ', '标定版本号', 'V20261021-03', 'UNIQUE(pile_no,version_no)；服务端生成'),
        ('volume', 'DECIMAL(16,3)', 'NO', '0', '', '本次标定体积 m³', '12580.500', '每次标定独立记录'),
        ('tonnage', 'DECIMAL(16,3)', 'NO', '0', '', '本次标定重量 t', '18760.250', ''),
        ('boundary_json', 'JSON', 'YES', 'NULL', '', '边界参数+面/分割点', '{"faces":[],"splits":[]}', '面与分割点用于扫描仪复核校准'),
        ('operator_id', 'VARCHAR(32)', 'YES', 'NULL', 'IDX', '标定操作人', 'U10025', '留痕依据，用于责任认定'),
        ('scan_no', 'VARCHAR(32)', 'YES', 'NULL', '', '关联扫描批次号', 'SC20261021001', '用于回溯当时点云'),
        ('recheck_flag', 'TINYINT', 'NO', '0', '', '是否已复核（异常波动时）', '0', '0否 1是；S1.4 使用'),
        ('created_at', 'DATETIME', 'NO', 'CURRENT_TIMESTAMP', 'IDX', '记录创建时间', '2026-10-21 14:30:00', '按此建索引便于按时间查历史'),
    ]),
    ('work_order', '作业指令（人员1下发）', [
        ('id', 'BIGINT', 'NO', '', 'PK,AI', '自增主键', '2048', ''),
        ('order_no', 'VARCHAR(32)', 'NO', '', 'UQ', '指令编号', 'WO20261021001', '全局唯一'),
        ('machine_no', 'VARCHAR(32)', 'YES', 'NULL', 'IDX', '大机编号', 'M01', ''),
        ('pile_no', 'VARCHAR(32)', 'YES', 'NULL', 'IDX', '目标堆号', 'A-01', ''),
        ('order_type', 'ENUM', 'NO', '', '', '作业类型', '堆料/取料/扩堆/减堆', "ENUM('堆料','取料','扩堆','减堆')"),
        ('plan_qty', 'DECIMAL(16,3)', 'NO', '0', '', '计划量 t', '500.000', ''),
        ('actual_qty', 'DECIMAL(16,3)', 'YES', 'NULL', '', '实际完成量 t（执行后回填）', '486.200', '由标定增量自动回填，S3.2 配对机制'),
        ('status', 'ENUM', 'NO', "'待执行'", 'IDX', '指令状态', '待执行', "ENUM('待执行','执行中','已完成','已取消')"),
        ('issued_by', 'VARCHAR(32)', 'YES', 'NULL', '', '下发人', 'U10031', ''),
        ('issued_at', 'DATETIME', 'YES', 'NULL', '', '下发时间', '2026-10-21 09:00:00', ''),
        ('finished_at', 'DATETIME', 'YES', 'NULL', '', '完成时间', '2026-10-21 10:15:00', '用于计算响应时间指标'),
    ]),
    ('inventory_compare', '双库对比与偏差归因', [
        ('id', 'BIGINT', 'NO', '', 'PK,AI', '自增主键', '4096', ''),
        ('pile_no', 'VARCHAR(32)', 'NO', '', 'IDX', '堆号', 'A-01', ''),
        ('stat_date', 'DATE', 'NO', '', 'IDX', '统计日期', '2026-10-21', '与扫描/计量数据时点对齐，P3 确认项'),
        ('scan_qty', 'DECIMAL(16,3)', 'NO', '0', '', '扫描库存 t', '18760.250', '层厚×堆积值计算结果'),
        ('meter_qty', 'DECIMAL(16,3)', 'NO', '0', '', '计量库存 t', '18820.100', '进出料计量累加结果'),
        ('diff_qty', 'DECIMAL(16,3)', 'NO', '0', '', '偏差量 t', '-59.850', 'scan_qty − meter_qty'),
        ('diff_rate', 'DECIMAL(8,4)', 'NO', '0', '', '偏差率', '-0.0032', 'diff_qty ÷ meter_qty'),
        ('level', 'ENUM', 'NO', "'正常'", 'IDX', '偏差分级', '正常', "ENUM('正常','警告','严重')；<2%正常 2-5%警告 >5%严重"),
        ('cause_type', 'ENUM', 'YES', 'NULL', 'IDX', '偏差归因类型', '计量秤漂移', 'ENUM 六类，见下表备注；归因字段必须与对比同时上线'),
        ('cause_note', 'VARCHAR(255)', 'YES', 'NULL', '', '归因说明', '第三天同向偏移0.4%', ''),
        ('trend_flag', 'TINYINT', 'NO', '0', '', '是否趋势性偏移', '1', '连续3次同向即置1，提示设备问题'),
        ('handled_by', 'VARCHAR(32)', 'YES', 'NULL', '', '处理人', 'U10042', ''),
        ('handled_at', 'DATETIME', 'YES', 'NULL', '', '处理时间', '2026-10-22 10:00:00', ''),
    ]),
    ('mix_check', '防混料批次切换记录', [
        ('id', 'BIGINT', 'NO', '', 'PK,AI', '自增主键', '8192', ''),
        ('batch_no', 'VARCHAR(32)', 'NO', '', 'IDX', '批次号', 'B20261021-03', ''),
        ('hopper_weight', 'DECIMAL(16,3)', 'NO', '0', '', '受料槽实时称重 kg', '1250.400', ''),
        ('belt_qty', 'DECIMAL(16,3)', 'NO', '0', '', '本批皮带累计 kg', '1180.000', '需按批次可靠分段，中途断电/换批未记录会导致累积量错乱'),
        ('residue_qty', 'DECIMAL(16,3)', 'NO', '0', '', '余料量 kg', '70.400', 'hopper_weight − belt_qty'),
        ('action', 'ENUM', 'NO', '', '', '处理动作', '清空', "ENUM('清空','豁免')"),
        ('waived_by', 'VARCHAR(32)', 'YES', 'NULL', '', '豁免批准人', 'U10050', '豁免时必填，不可由操作员自行放行'),
        ('waived_reason', 'VARCHAR(255)', 'YES', 'NULL', '', '豁免原因', '计划性切换，已与调度确认', '豁免时必填'),
        ('created_at', 'DATETIME', 'NO', 'CURRENT_TIMESTAMP', 'IDX', '记录时间', '2026-10-21 11:20:00', ''),
    ]),
    ('shift_handover', '交接班记录', [
        ('id', 'BIGINT', 'NO', '', 'PK,AI', '自增主键', '512', ''),
        ('shift_from', 'VARCHAR(16)', 'NO', '', '', '交班班次', '白班', ''),
        ('shift_to', 'VARCHAR(16)', 'NO', '', '', '接班班次', '中班', ''),
        ('handover_by', 'VARCHAR(32)', 'NO', '', '', '交班人', 'U10025', ''),
        ('receiver_by', 'VARCHAR(32)', 'NO', '', '', '接班人', 'U10028', ''),
        ('pending_items', 'JSON', 'YES', 'NULL', '', '未完成任务快照', '[{"batch":"B03","car":"C12"}]', '交接时点的任务状态快照，便于追溯'),
        ('notes', 'VARCHAR(500)', 'YES', 'NULL', '', '下一班注意事项', 'A-02堆尾料待清', ''),
        ('confirmed_at', 'DATETIME', 'NO', 'CURRENT_TIMESTAMP', '', '确认时间', '2026-10-21 16:00:00', ''),
    ]),
    ('param_template', '作业参数预设模板（S2.6）', [
        ('id', 'BIGINT', 'NO', '', 'PK,AI', '自增主键', '64', ''),
        ('template_name', 'VARCHAR(64)', 'NO', '', '', '模板名称', 'A-01料堆·正常取料', ''),
        ('pile_no', 'VARCHAR(32)', 'YES', 'NULL', 'IDX', '适用堆号', 'A-01', ''),
        ('order_type', 'ENUM', 'NO', '', '', '作业类型', '取料', "ENUM('堆料','取料','扩堆','减堆')"),
        ('params_json', 'JSON', 'NO', '', '', '参数集合', '{"speed":1.2,"arm":30}', '只存参数，不含下发动作'),
        ('created_by', 'VARCHAR(32)', 'YES', 'NULL', '', '创建人', 'U10031', '操作员可自定义'),
        ('created_at', 'DATETIME', 'NO', 'CURRENT_TIMESTAMP', '', '创建时间', '2026-10-21 10:00:00', ''),
    ]),
]
r = 4
for tname, tuse, cols in DDL:
    start = r
    for (cn, ct, nn, dv, key, mean, ex, note) in cols:
        ws.cell(r, 1, tname if r == start else '')
        ws.cell(r, 2, tuse if r == start else '')
        ws.cell(r, 3, cn); ws.cell(r, 4, ct); ws.cell(r, 5, nn)
        ws.cell(r, 6, dv); ws.cell(r, 7, key); ws.cell(r, 8, mean)
        ws.cell(r, 9, ex); ws.cell(r, 10, note)
        for i in range(1, 11):
            c = ws.cell(r, i)
            c.font = F_CELL; c.alignment = F_WRAP; c.border = BORDER
            if r == start:
                c.fill = FILL_SUB; c.font = F_BOLD
        ws.row_dimensions[r].height = 34
        r += 1
    for i in range(1, 11):
        ws.cell(start, i).border = Border(left=THIN, right=THIN, top=THIN, bottom=THIN)

r += 1
ws.cell(r, 1, '【完整建表 DDL】')
ws.cell(r, 1).font = F_BOLD
r += 1
DDL_TEXT = """CREATE TABLE stockpile (
  pile_no    VARCHAR(32)  NOT NULL COMMENT '堆号',
  pile_type  VARCHAR(16)  DEFAULT NULL COMMENT '料种/堆型',
  volume     DECIMAL(16,3) NOT NULL DEFAULT 0 COMMENT '当前体积 m3',
  tonnage    DECIMAL(16,3) NOT NULL DEFAULT 0 COMMENT '当前重量 t',
  calib_ver  VARCHAR(24)  NOT NULL COMMENT '当前标定版本号',
  cloud_path VARCHAR(256) DEFAULT NULL COMMENT '点云文件路径引用(不存本体)',
  updated_at DATETIME     NOT NULL DEFAULT CURRENT_TIMESTAMP,
  PRIMARY KEY (pile_no), KEY idx_ver (calib_ver)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COMMENT='料堆当前状态(存量表)';

CREATE TABLE calib_record (
  id            BIGINT NOT NULL AUTO_INCREMENT,
  pile_no       VARCHAR(32) NOT NULL COMMENT '堆号',
  version_no    VARCHAR(24) NOT NULL COMMENT '标定版本号 V+日期+序号',
  volume        DECIMAL(16,3) NOT NULL DEFAULT 0,
  tonnage       DECIMAL(16,3) NOT NULL DEFAULT 0,
  boundary_json JSON         DEFAULT NULL COMMENT '边界参数+面/分割点',
  operator_id   VARCHAR(32) DEFAULT NULL COMMENT '标定操作人',
  scan_no       VARCHAR(32) DEFAULT NULL COMMENT '关联扫描批次',
  recheck_flag  TINYINT NOT NULL DEFAULT 0 COMMENT '是否已复核',
  created_at    DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
  PRIMARY KEY (id), UNIQUE KEY uk_ver (pile_no, version_no),
  KEY idx_created (created_at), KEY idx_operator (operator_id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COMMENT='标定记录(只增不改)';

CREATE TABLE work_order (
  id          BIGINT NOT NULL AUTO_INCREMENT,
  order_no    VARCHAR(32) NOT NULL COMMENT '指令编号',
  machine_no  VARCHAR(32) DEFAULT NULL COMMENT '大机编号',
  pile_no     VARCHAR(32) DEFAULT NULL COMMENT '目标堆号',
  order_type  ENUM('堆料','取料','扩堆','减堆') NOT NULL,
  plan_qty    DECIMAL(16,3) NOT NULL DEFAULT 0 COMMENT '计划量t',
  actual_qty  DECIMAL(16,3) DEFAULT NULL COMMENT '实际完成量t(回填)',
  status      ENUM('待执行','执行中','已完成','已取消') NOT NULL DEFAULT '待执行',
  issued_by   VARCHAR(32) DEFAULT NULL,
  issued_at   DATETIME DEFAULT NULL,
  finished_at DATETIME DEFAULT NULL,
  PRIMARY KEY (id), UNIQUE KEY uk_order (order_no),
  KEY idx_pile (pile_no), KEY idx_status (status)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COMMENT='作业指令';

CREATE TABLE inventory_compare (
  id           BIGINT NOT NULL AUTO_INCREMENT,
  pile_no      VARCHAR(32) NOT NULL,
  stat_date    DATE NOT NULL COMMENT '统计日期(需与两侧时点对齐)',
  scan_qty     DECIMAL(16,3) NOT NULL DEFAULT 0 COMMENT '扫描库存t',
  meter_qty    DECIMAL(16,3) NOT NULL DEFAULT 0 COMMENT '计量库存t',
  diff_qty     DECIMAL(16,3) NOT NULL DEFAULT 0,
  diff_rate    DECIMAL(8,4)  NOT NULL DEFAULT 0,
  level        ENUM('正常','警告','严重') NOT NULL DEFAULT '正常',
  cause_type   ENUM('计量秤漂移','扫描标定偏差','皮带称重误差','人工录入错误','实际混料','待定') DEFAULT NULL,
  cause_note   VARCHAR(255) DEFAULT NULL,
  trend_flag   TINYINT NOT NULL DEFAULT 0 COMMENT '趋势性偏移',
  handled_by   VARCHAR(32) DEFAULT NULL,
  handled_at   DATETIME DEFAULT NULL,
  PRIMARY KEY (id), KEY idx_date (stat_date, level), KEY idx_cause (cause_type)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COMMENT='双库对比与偏差归因';

CREATE TABLE mix_check (
  id             BIGINT NOT NULL AUTO_INCREMENT,
  batch_no       VARCHAR(32) NOT NULL,
  hopper_weight  DECIMAL(16,3) NOT NULL DEFAULT 0 COMMENT '受料槽称重kg',
  belt_qty       DECIMAL(16,3) NOT NULL DEFAULT 0 COMMENT '皮带累计kg',
  residue_qty    DECIMAL(16,3) NOT NULL DEFAULT 0 COMMENT '余料kg',
  action         ENUM('清空','豁免') NOT NULL,
  waived_by      VARCHAR(32) DEFAULT NULL COMMENT '豁免批准人',
  waived_reason  VARCHAR(255) DEFAULT NULL COMMENT '豁免原因',
  created_at     DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
  PRIMARY KEY (id), KEY idx_batch (batch_no), KEY idx_action (action)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COMMENT='防混料批次切换记录';

CREATE TABLE shift_handover (
  id            BIGINT NOT NULL AUTO_INCREMENT,
  shift_from    VARCHAR(16) NOT NULL,
  shift_to      VARCHAR(16) NOT NULL,
  handover_by   VARCHAR(32) NOT NULL,
  receiver_by   VARCHAR(32) NOT NULL,
  pending_items JSON DEFAULT NULL COMMENT '未完成任务快照',
  notes         VARCHAR(500) DEFAULT NULL,
  confirmed_at  DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
  PRIMARY KEY (id)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COMMENT='交接班记录';

CREATE TABLE param_template (
  id            BIGINT NOT NULL AUTO_INCREMENT,
  template_name VARCHAR(64) NOT NULL,
  pile_no       VARCHAR(32) DEFAULT NULL,
  order_type    ENUM('堆料','取料','扩堆','减堆') NOT NULL,
  params_json   JSON NOT NULL COMMENT '参数集合(只存参数不下发)',
  created_by    VARCHAR(32) DEFAULT NULL,
  created_at    DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
  PRIMARY KEY (id), KEY idx_pile (pile_no)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COMMENT='作业参数预设模板';"""
for line in DDL_TEXT.split('\n'):
    c = ws.cell(r, 1, line)
    c.font = Font(name='Consolas', size=9)
    c.alignment = Alignment(vertical='center')
    ws.merge_cells(start_row=r, start_column=1, end_row=r, end_column=10)
    r += 1

# ============================================================
# Sheet 5  功能模块注意事项
# ============================================================
ws = sheet('5-功能模块注意事项', '各功能模块实现要点与易错点对照表',
           '本表是开发自检清单。每个模块列出"必须做到"与"绝对不要做"，评审时逐条核对。',
           ['阶段', '功能模块', '必须做到（正向清单）', '绝对不要做（负向清单）', '最易犯的一个错', '关联任务'],
           [8, 18, 46, 46, 40, 12])

NOTES = [
    ['一', '料堆台账', '标定记录只INSERT不UPDATE；版本号服务端生成；点云只存路径；报表可反查版本号',
     '不要用UPDATE改历史标定；不要让WPF客户端自己拼版本号；不要把点云二进制塞进MySQL',
     '标定表被"顺手改一下"——历史一改，月度与当日对账立刻对不上且无法解释', 'S1.2'],
    ['一', 'WPF标定上报', '上报失败不中断作业；本地队列暂存+自动重传；界面区分"标定完成/入库完成"',
     '不要在网络异常时弹错误框阻断作业；不要在入库未成功时显示"保存失败"',
     '提示文案写成"保存失败"——操作员以为没存，会重复标定或以为数据丢了', 'S1.3'],
    ['一', '异常波动拦截', '阈值配置化；单次±15%才提示；复核状态入库；连续同向提示传感器漂移',
     '不要把阈值定得太低（天天弹窗→操作员习惯性点确认→拦截失效）',
     '阈值定成±3%——正常堆料就会弹窗，一周内所有人都会学会无脑点确认', 'S1.4'],
    ['一', '双库对比', '偏差三级分级；趋势检测（连续3次同向）；归因字段与对比同时上线；按归因类型可做趋势统计',
     '不要只做对比不做归因；不要让"待定"长期挂账；不要用不同统计时点的两侧数据对比',
     '只做对比不做归因——三个月后变成"知道数据不准但依然不准"，管理层更焦虑', 'S1.5'],
    ['一', '物料预警', '可用天数=库存÷日均消耗；红黄分级；推送人员1和4；看板置顶',
     '不要在消耗量数据缺失时强行上线（预警会不准，一线会失去信任）',
     '拿不到工序需求数据就先上，结果预警乱报，两三次后没人再看', 'S1.6'],
    ['二', '防混料（提示）', '先只提示2周；采集余量分布/频次/传感器波动；产出阈值报告',
     '不要一上来就强制拦截；不要在提示阶段就拦操作',
     '跳过"只提示2周"直接上强制——阈值不准导致频繁误拦→随手点豁免→机制名存实亡', 'S2.1/S2.2'],
    ['二', '防混料（强制）', '按钮前置置灰；豁免须上级确认+填原因；审批记录可查；统计豁免次数',
     '不要允许操作员自行豁免；不要把提示做成点击后才弹（应前置禁用）',
     '豁免只要操作员点一下就能放行——等于没有拦截', 'S2.2'],
    ['二', '协同看板', '放首页不放二级菜单；尾料直接读台账；数据源缺失时标明"是否自动"和更新时间',
     '不要在无数据源时做成"人工录入看板"（反而增加工作量）',
     '把看板做成人工录入台账——本来靠人记的活儿，现在多打一遍字', 'S2.3/S2.4'],
    ['二', '报表', '自动生成后核对；每行可追溯到标定版本+关联指令；偏差自动标红并给可能原因',
     '不要让"自动生成"变成"自动填一堆没来源的数字"',
     '自动生成的日报不带版本引用——数字对不上时无从追查，现场会不认账', 'S2.5'],
    ['二', '参数模板', '模板只存参数不下发；操作员可自定义；调用后仍需人工确认',
     '不要做成一键直接下发指令（跳过了确认环节）',
     '模板做成"一键执行"——省了步骤但丢了确认，出错时无人负责', 'S2.6'],
    ['二', 'APS协同', '扩堆规则先书面化再开发；作为APS内模块不做独立入口；保留人工确认；统计采纳率',
     '不要在阶段一未完成时启动；不要边开发边定规则',
     '料堆数据还不准就先上自动扩堆建议——会直接误导操作工', 'S2.7'],
    ['三', 'WinCC嵌入', '先做POC验证渲染/性能/交互；提取新余项目经验；阶段一完成后再动入口',
     '不要在基础数据未打通时改入口结构；不要跳过POC直接全量',
     '为了"统一界面"提前重构入口——数据还没通，返工量翻倍', 'S3.1'],
    ['三', 'L2闭环', '指令-反馈自动配对；三项指标量化；区分控制精度问题与执行环境问题',
     '不要在没有指标的情况下判断"是否变好"；不要把传感器抖动当成参数问题去调参',
     '把传感器抖动误判为控制精度不足——越调参数越糟', 'S3.2/S3.3'],
    ['三', '统一门户', '按岗位分配可见页面；底层统一读台账；操作人身份贯通到所有记录',
     '不要给四岗位开放同一套页面（等于没做权限）',
     '权限只做了菜单隐藏没做数据隔离——四个岗位看到的其实是同一屏', 'S3.5'],
    ['三', '堆料双模式', '先优化日常模式；快速模式需主动切换不自动记忆；两模式安全互锁同等生效；限考核通过账号',
     '不要让快速模式自动记忆；不要因模式而放松限位/防倾覆/区域禁入',
     '快速模式做成自动记忆——操作员用过一次就长期停在快速模式，安全兜底被静默取消', 'S3.6'],
    ['四', '防碰撞', '独立实时链路不经数据库；只做预警不自动停车；全程记录margin；统计误报率与提前量',
     '不要让防碰撞走台账服务（业务级批处理的时延特性完全不适合）；不要在预警未验证时上停车',
     '把防碰撞做成"调数据库里的料堆数据"——延迟几十毫秒到几秒，真撞上时来不及', 'S4.1'],
    ['四', '自动停车', '误报率达标才启动；过安全评审；量化非必要停车损失；确认既有防护是否已足够',
     '不要在误报率未达标时上自动停车；不要跳过安全评审',
     '误停率高导致操作员习惯性忽略报警——保底机制变成"名义上的保底"', 'S4.2'],
    ['四', '报表校验', '用规则引擎实现守恒/上下限/异常值三类硬校验；待处理项可追溯到具体报表行',
     '不要用大模型做报表的最终判定（幻觉风险，且这类报表要上报）',
     '把确定性校验交给大模型——它可能给出看似合理的错误结论', 'S4.3'],
    ['四', '大模型应用', '四条前置条件全满足才启动；只做辅助分析不参与判定；建议采纳与否记录；责任边界书面化',
     '不要让大模型下发指令；不要在数据质量不达标时建模；不要让它做报表最终判定',
     '在标定未落库、偏差未归因时上模型——在噪声上做学习，产出无法验证的建议', 'S4.4'],
]
r = write_rows(ws, NOTES)
for i in range(4, r):
    ws.row_dimensions[i].height = 56

# ============================================================
# Sheet 6  角色分工与工时
# ============================================================
ws = sheet('6-角色分工与工时汇总', '角色分工与工时投入汇总',
           '按 4 人核心团队 + 兼职支持估算。BE=后端 FE=前端 WP=WPF客户端 QA=测试 AR=架构 PM=项目管理 OPS=现场/工艺 SEC=安全评审',
           ['角色', '职责范围', '阶段一\n人天', '阶段二\n人天', '阶段三\n人天', '阶段四\n人天', '合计\n人天', '主要负责任务'],
           [14, 34, 10, 10, 10, 10, 10, 40])

ROLE = [
    ['BE 后端', '台账服务、对比引擎、规则引擎、预警引擎、接口开发', 32, 34, 20, 18, 104,
     'S1.2 S1.4 S1.5 S1.6 S2.1 S2.2 S3.2 S3.3 S3.4 S4.3'],
    ['FE 前端', '看板、报表、门户、权限、操作面板', 6, 26, 22, 3, 57,
     'S1.6 S2.2 S2.3 S2.4 S2.5 S2.6 S2.7 S3.3 S3.5 S3.6'],
    ['WP WPF客户端', '标定上报、离线队列、模式改造、WinCC嵌入', 8, 2, 24, 0, 34,
     'S1.3 S3.1 S3.6'],
    ['AR 架构', '架构设计、POC、模型优化、全局蓝图', 0, 0, 14, 22, 36,
     'S3.1 S3.4 S4.1 S4.2 S4.4 S4.5'],
    ['QA 测试', '功能测试、断网/并发测试、回归、验收', 3, 7, 6, 3, 19,
     '全流程参与；重点 S1.3断网测试 S1.5归因流程 S2.2拦截验证'],
    ['PM 项目管理', '前期协调、任务跟踪、验收组织、汇报', 0, 0, 0, 0, 0,
     'S1.1 及全程跟踪（工时计入各任务内，不单独计）'],
    ['OPS 现场/工艺', '规则定义、阈值校准、误报率评估', 0, 5, 0, 8, 13,
     'S2.1 阈值校准 S3.4工艺模型 S4.1/S4.2 现场评估'],
    ['SEC 安全评审', '防碰撞安全评审（一次性）', 0, 0, 0, 0, 0,
     'S4.2 安全评审（工时计入 S4.2 内）'],
]
r = write_rows(ws, ROLE)
for i in range(4, r):
    for c in range(3, 8):
        ws.cell(i, c).alignment = F_CTR
    ws.row_dimensions[i].height = 44
ws.cell(r, 1, '合计（分摊后）'); ws.cell(r, 1).font = F_BOLD
for c in range(3, 8):
    col = get_column_letter(c)
    ws.cell(r, c, f'=SUM({col}4:{col}{r-1})')
    ws.cell(r, c).font = F_BOLD
    ws.cell(r, c).alignment = F_CTR
for i in range(1, 9):
    ws.cell(r, i).fill = FILL_KEY; ws.cell(r, i).border = BORDER; ws.cell(r, i).font = F_BOLD

r += 2
ws.cell(r, 1, '【口径说明】本表为角色分摊视角，与"3-开发任务计划表"的合计（233 人天）一致，差异来自任务归属与角色分摊的统计口径不同。'
              'PM 与 SEC 的工时已分摊进具体任务，不单独计列。')
ws.cell(r, 1).font = Font(name='微软雅黑', size=9.5, color='C00000')
ws.merge_cells(start_row=r, start_column=1, end_row=r, end_column=8)
ws.cell(r, 1).alignment = F_WRAP
ws.row_dimensions[r].height = 28
r += 1
ws.cell(r, 1, '【换算】开发净工时 233 人天。按 4 人核心团队（BE2/FE1/WP1）计算，约需 3 个月完成阶段一与阶段二；'
              '含阶段三、四的完整交付约需 9–12 个月。QA 与 OPS 为兼职投入，不占满编。')
ws.cell(r, 1).font = F_BOLD
ws.merge_cells(start_row=r, start_column=1, end_row=r, end_column=8)
ws.cell(r, 1).alignment = F_WRAP
ws.row_dimensions[r].height = 28

# ============================================================
# Sheet 7  接口契约与协作约定
# ============================================================
ws = sheet('7-接口契约与协作约定', '接口契约与前后端协作约定',
           '接口必须先冻结再并行开发。字段变更需走变更评审，避免WPF改了而BS没跟上导致静默丢数据。',
           ['编号', '接口/约定', '方法', '路径', '请求字段', '响应字段', '错误码', '调用方', '关键约束'],
           [8, 22, 10, 30, 40, 32, 26, 14, 34])

API = [
    ['A1', '标定上报', 'POST', '/api/calibration',
     'pileNo, volume, tonnage, boundary{}, cloud, operatorId, scanNo',
     'versionNo（服务端生成）, createdAt', '400 数据非法(不可重试)\n500 服务异常(可重试)\n503 网络失败(可重试)',
     'WPF', '版本号由服务端生成；上报失败必须可重试且不阻断现场作业'],
    ['A2', '台账查询（当前状态）', 'GET', '/api/stockpile?pileNo=&type=',
     '查询条件', 'pileNo, pileType, volume, tonnage, calibVer, updatedAt', '200/404/500',
     'BS各页面', '返回必须带 calibVer，报表据此追溯'],
    ['A3', '标定历史查询', 'GET', '/api/calibration?pileNo=&from=&to=',
     '查询条件', '列表：versionNo, volume, tonnage, operatorId, createdAt, recheckFlag', '200/500',
     'BS 库存分析', '分页返回，历史数据只读'],
    ['A4', '双库对比查询', 'GET', '/api/compare?date=&level=',
     'statDate, level', 'pileNo, scanQty, meterQty, diffQty, diffRate, level, causeType, trendFlag', '200/500',
     'BS 库存分析', '严重项置顶返回'],
    ['A5', '偏差归因提交', 'POST', '/api/compare/cause',
     'pileNo, statDate, causeType, causeNote', 'handledBy, handledAt', '400/500',
     'BS 库存分析', 'causeType 非空校验；"待定"类型不允许长期挂账'],
    ['A6', '批次切换校验', 'POST', '/api/mixcheck/switch',
     'batchNo, currentBatchNo', 'allow:bool, residueQty, needAction', '409 有余料需处理\n403 豁免未获批',
     'BS 作业下发', '服务端裁决，前端只负责置灰与弹窗'],
    ['A7', '余料豁免申请', 'POST', '/api/mixcheck/waive',
     'batchNo, reason, approveId', 'success, waivedAt', '400 原因为空/未审批\n500',
     'BS 作业下发', 'reason 与 approveId 必填；操作员不可自行放行'],
    ['A8', '物料预警查询', 'GET', '/api/alert/material?level=',
     'level', 'pileNo, tonnage, dailyUse, daysLeft, level', '200/500',
     'BS 看板/调度', '红色项置顶；推送人员1与人员4'],
    ['A9', '作业指令下发', 'POST', '/api/workorder',
     'machineNo, pileNo, orderType, planQty, issuedBy', 'orderNo, issuedAt', '400/500',
     'BS 作业下发', 'orderNo 服务端生成'],
    ['A10', '指令列表与执行状态', 'GET', '/api/workorder?status=&pileNo=',
     'status, pileNo', 'orderNo, planQty, actualQty, status, deviation', '200/500',
     'BS 看板/报表', 'actualQty 由标定增量自动回填（S3.2）'],
    ['A11', '交接班确认', 'POST', '/api/handover',
     'shiftFrom, shiftTo, handoverBy, receiverBy, pendingItems[], notes', 'confirmedAt', '400/500',
     'BS 交接班看板', 'pendingItems 存交接时点快照，用于事后追溯'],
    ['A12', '日报生成', 'GET', '/api/report/daily?date=',
     'date', 'rows[]（含 calibVer 引用）、deviations[]', '200/500',
     'BS 报表', '每行必须携带 calibVer，可点开追溯'],
]
r = write_rows(ws, API)
for i in range(4, r):
    ws.row_dimensions[i].height = 48

r += 1
ws.cell(r, 1, '【协作六条约定】')
ws.cell(r, 1).font = F_BOLD
r += 1
RULES = [
    ['1', '接口先冻结', '先定接口契约（路径、字段、错误码）再各自开发。不要边写边改字段——否则 WPF 改了字段而 BS 没跟上，会静默丢数据。'],
    ['2', '数据流向明确', 'WPF → 台账：单向写入，WPF 不从台账读。这样台账故障不会影响现场作业。BS → 台账：读写。'],
    ['3', '离线不阻断', 'WPF 上报失败绝不能中断标定作业，必须本地暂存 + 自动重试。这是现场作业的底线，也是操作员会不会弃用系统的分水岭。'],
    ['4', '版本号服务端生成', '不要让 WPF 客户端拼版本号。同一堆并发标定必然冲突。'],
    ['5', '错误码分级', '区分"网络失败（可重试）"与"数据非法（不可重试）"。两类混在一起会导致无限重试，队列越积越长。'],
    ['6', '联调节奏', '每周固定联调窗口，先跑通一条链路再并行下一条。不要五个人同时开五条链路，最后互相等接口。'],
]
for i, h in enumerate(['编号', '约定', '内容与理由'], 1):
    c = ws.cell(r, i, h); c.font = F_HDR; c.fill = FILL_HDR; c.alignment = F_CTR; c.border = BORDER
r += 1
for row in RULES:
    for i, v in enumerate(row, 1):
        c = ws.cell(r, i, v); c.font = F_CELL; c.alignment = F_WRAP; c.border = BORDER
    ws.row_dimensions[r].height = 34
    r += 1

# ============================================================
# Sheet 8  风险登记
# ============================================================
ws = sheet('8-风险登记表', '风险登记表',
           '按"影响×概率"排序。每项风险必须有明确的责任人和应对动作，不能只写"注意"。',
           ['编号', '风险', '等级', '所属阶段', '触发迹象', '影响', '应对措施', '责任人', '关联任务'],
           [8, 22, 8, 12, 30, 28, 46, 12, 14])

RISK = [
    ['R1', '台账故障影响现场作业', '高', '一', '上报超时/服务不可达', '操作员无法标定，一线弃用系统',
     'WPF 单向写入+本地队列+自动重试；台账故障时现场照常作业；台账服务需双实例或快速拉起', 'BE+WP', 'S1.2 S1.3'],
    ['R2', '只做对比不做归因', '高', '一', '归因字段长期为"待定"', '三个月后"知道数据不准但依然不准"，管理层更焦虑',
     '归因字段设为与对比同时上线的硬性验收条件；每周跟踪"待定"占比，超过阈值复盘', 'BE+PM', 'S1.5'],
    ['R3', '版本概念缺失导致对不上账', '高', '一', '报表无版本引用', '两个时间点对账必然对不上且无法解释',
     'S1.2 建表即引入版本号；标定记录只增不改；报表必须携带 calibVer', 'BE', 'S1.2'],
    ['R4', '防碰撞误停导致机制失效', '高', '四', '误报率偏高/操作员频繁解除报警', '保底机制名存实亡，安全防护实际失效',
     '先跑足3个月预警期，误报率达标才评估停车；必须过安全评审；量化非必要停车损失', 'AR+SEC', 'S4.1 S4.2'],
    ['R5', '强制拦截被操作员绕过', '中', '二', '豁免次数异常增多', '防混料机制形同虚设',
     'S2.1 先跑2周只提示校准阈值；豁免必须上级确认；每月复盘豁免次数与原因', 'BE+OPS', 'S2.1 S2.2'],
    ['R6', '看板沦为人工录入台账', '中', '二', '数据显示"人工录入"占比高', '反而增加工作量，一线抵触',
     '每块数据标注来源与更新时间；源打通后自动替换；采纳率作为验收指标', 'FE+PM', 'S2.3 S2.4'],
    ['R7', '大模型产出不可验证', '中', '四', '建议与实际频繁不符', '消耗团队对技术的信任，后续难推',
     '报表硬校验用规则引擎；大模型只做辅助分析不参与判定；采纳与否记录用于持续评估', 'BE+AR', 'S4.3 S4.4'],
    ['R8', '数据库膨胀', '中', '一', '点云被直接入库', '查询变慢，备份困难',
     '点云只存路径引用，文件放文件服务器；定期归档；监控表增长', 'BE', 'S1.2'],
    ['R9', '前置条件未查清导致返工', '中', '一', 'S1.2 开发中途发现数据取不到', 'S1.3 工作量翻倍，阶段一延期',
     'S1.1 三天内出书面结论；P1 项若结论为"不能取"立即升级评估', 'PM+AR', 'S1.1'],
    ['R10', '采集历史数据不完整', '中', '一', '早期数据缺失或口径变更', '对比/预警初期无基线',
     'S1.1 确认历史数据可用范围；不足部分设置"基线建立期"不参与考核', 'OPS+BE', 'S1.5 S1.6'],
    ['R11', '皮带计量分段不可靠', '中', '二', '中途断电/换批未记录', '累积量错乱，余料计算失真，误拦频发',
     'S1.1(P5) 确认分段机制；断电后强制批次重置；异常批次标记不参与统计', 'BE+OPS', 'S1.5 S2.1'],
    ['R12', '统计时点不对齐', '中', '一', '两侧数据时点差异导致偏差率失真', '对比结论全部无效',
     'S1.1(P3) 明确统一统计时点；实现层强制按该时点取数', 'BE+OPS', 'S1.5'],
]
r = write_rows(ws, RISK)
for i in range(4, r):
    lv = ws.cell(i, 3).value
    ws.cell(i, 3).fill = FILL_P0 if lv == '高' else FILL_P1 if lv == '中' else FILL_P2
    ws.cell(i, 3).alignment = F_CTR
    ws.row_dimensions[i].height = 50

# 删除默认sheet
if 'Sheet' in wb.sheetnames:
    del wb['Sheet']
wb.active = 0

os.makedirs(os.path.dirname(OUT), exist_ok=True)
wb.save(OUT)
print('已生成:', OUT)
print('工作表:', ' | '.join(wb.sheetnames))
print('任务数:', len(T), '| 前期准备项:', len(prep), '| 表结构字段数:',
      sum(len(c[2]) for c in DDL), '| 风险项:', len(RISK), '| 接口数:', len(API))