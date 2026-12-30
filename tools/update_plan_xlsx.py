#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
把本轮落地的新增内容追加到《智能料场开发任务计划表》Excel：
新增"认证与账号体系"任务行 + 新增"部署与数据库"工作表。
"""
import io, os
from openpyxl import load_workbook
from openpyxl.styles import Font, PatternFill, Alignment, Border, Side
from openpyxl.utils import get_column_letter

XLSX = r'C:\Users\StevenXu\WorkBuddy\2026-10-12-14-44\outputs\智能料场开发任务计划表.xlsx'

F_TITLE = Font(name='微软雅黑', size=15, bold=True, color='FFFFFF')
F_SUB   = Font(name='微软雅黑', size=10, color='404040')
F_HDR   = Font(name='微软雅黑', size=10, bold=True, color='FFFFFF')
F_CELL  = Font(name='微软雅黑', size=9.5)
F_BOLD  = Font(name='微软雅黑', size=9.5, bold=True)
FILL_HDR = PatternFill('solid', fgColor='2F5597')
FILL_SUB = PatternFill('solid', fgColor='D9E2F3')
FILL_KEY = PatternFill('solid', fgColor='E2EFDA')
FILL_NEW = PatternFill('solid', fgColor='FFF2CC')
THIN = Side(style='thin', color='BFBFBF')
BORDER = Border(left=THIN, right=THIN, top=THIN, bottom=THIN)
WRAP = Alignment(wrap_text=True, vertical='top')
CTR  = Alignment(horizontal='center', vertical='center', wrap_text=True)


def style_header(ws, row, headers):
    for i, h in enumerate(headers, 1):
        c = ws.cell(row, i, h)
        c.font = F_HDR; c.fill = FILL_HDR; c.alignment = CTR; c.border = BORDER
    ws.row_dimensions[row].height = 32


wb = load_workbook(XLSX)

# ============ 1) 主表追加认证相关任务 ============
if '3-开发任务计划表' in wb.sheetnames:
    ws = wb['3-开发任务计划表']
    # 找到最后一行数据（合计行之前）
    last = ws.max_row
    while last > 4 and (ws.cell(last, 1).value is None or str(ws.cell(last, 1).value).startswith('合计')):
        last -= 1
    insert_at = last + 1

    NEW_TASKS = [
        ['S1.7', '一', '认证与账号', '用户体系与岗位角色模型',
         '1) 新增 SysUser 实体（账号/姓名/BCrypt哈希/岗位/班组/启用状态/失败次数/锁定时间）；2) 新增 JobRole 枚举（人员1调度/人员2库存/人员3标定/人员4报表/管理员）；3) 落库 sys_user 表并加 uk_user_name 唯一索引',
         'SysUser 实体 + JobRole 枚举 + sys_user 表',
         'S1.2', 'BE', 6, '可并行', 'P0',
         '① 账号唯一约束生效 ② 密码仅存 BCrypt 哈希 ③ 连续失败达阈值自动锁定 ④ 四个岗位均可正常登录',
         '岗位即权限边界——按岗位授权而非组织架构，减少维护成本。实体属性只读，状态变更必须走领域方法'],
        ['S1.8', '一', '认证与账号', '登录接口与令牌签发',
         '1) AuthAppService：账号查询→BCrypt 校验→锁定判定→签发 JWT；2) AuthController 三个接口（login/me/change-password）；3) 所有业务控制器加 [Authorize]，登录接口 [AllowAnonymous]',
         'POST /api/auth/login 等 3 个接口',
         'S1.7', 'BE', 8, '依赖S1.7', 'P0',
         '① 正确账号签发可用令牌 ② 错误密码与不存在账号返回相同提示 ③ 无令牌访问业务接口返回 401 ④ 改密后原密码失效',
         '登录失败不区分"账号不存在"与"密码错误"——否则可通过响应差异枚举出有效账号。JWT 密钥不足 32 位时服务拒绝启动'],
    ]

    for r_off, row in enumerate(NEW_TASKS):
        r = insert_at + r_off
        for i, v in enumerate(row, 1):
            c = ws.cell(r, i, v)
            c.font = F_CELL; c.alignment = WRAP; c.border = BORDER
            c.fill = FILL_NEW
        ws.row_dimensions[r].height = 76

    # 合计行下移并更新公式
    total_row = insert_at + len(NEW_TASKS)
    for i in range(1, 14):
        c = ws.cell(total_row, i)
        c.fill = FILL_KEY; c.border = BORDER; c.font = F_BOLD
    ws.cell(total_row, 1, '合计')
    ws.cell(total_row, 9, '=SUM(I4:I{})'.format(total_row - 1))
    print('✓ 主表已追加 2 个认证任务，合计行移至第 {} 行'.format(total_row))

# ============ 2) 新增"部署与数据库"工作表 ============
if '19-部署与数据库' not in wb.sheetnames:
    ws = wb.create_sheet('19-部署与数据库')
    ws.merge_cells(start_row=1, start_column=1, end_row=1, end_column=9)
    c = ws.cell(1, 1, '数据库部署与上线准备')
    c.font = F_TITLE; c.fill = FILL_HDR; c.alignment = CTR
    ws.row_dimensions[1].height = 30

    ws.merge_cells(start_row=2, start_column=1, end_row=2, end_column=9)
    c = ws.cell(2, 1, '核心原则：台账表禁止 auto-migrate。calib_record 是"只增不改"的审计证据，'
                     '自动迁移会破坏该约束。生产库变更必须评审后手工执行 database/deploy.sql。')
    c.font = F_SUB; c.fill = FILL_SUB; c.alignment = Alignment(vertical='center', wrap_text=True)
    ws.row_dimensions[2].height = 32

    headers = ['项', '内容', '产出物', '负责人', '工时\n(人天)', '前置依赖', '执行方式', '验收标准', '风险与注意事项']
    widths = [16, 30, 26, 10, 8, 14, 24, 34, 38]
    for i, (h, w) in enumerate(zip(headers, widths), 1):
        ws.cell(3, i, h)
        ws.column_dimensions[get_column_letter(i)].width = w
    style_header(ws, 3, headers)

    rows = [
        ['环境准备', '确认 MySQL 8.0 实例、字符集 utf8mb4、账号权限；确认 .NET 8 与 Node 18 运行环境',
         '环境检查清单', 'OPS', 2, '—', '人工确认', '库可连通、字符集正确、版本达标',
         '现场开发机往往没有 MySQL——开发联调用 SQLite，勿在开发库上验证生产迁移脚本'],
        ['建库', 'CREATE DATABASE stockyard_ledger DEFAULT CHARACTER SET utf8mb4',
         '建库语句', 'OPS', 0.5, '环境准备', '手工执行', '库存在且字符集为 utf8mb4',
         '不要用 utf8mb3，4 字节字符（部分料种名称含生僻字）会存不进去'],
        ['执行迁移', '按 database/deploy.sql 建 8 张表与全部索引',
         'deploy.sql（14KB，幂等）', 'BE+DBA', 1, '建库', '手工执行（mysql < deploy.sql）',
         '8 张表全部创建；uk_ver / uk_work_order_no / uk_user_name 三个唯一索引存在',
         '★ 禁止 EF Migrate() 或 auto-migrate——会改坏"只增不改"的 calib_record 表'],
        ['种子数据', '开发环境写入 admin + u1001~u1004 五个账号与 4 条料堆样例；生产环境不写入',
         '开发账号与样例数据', 'BE', 1, '执行迁移', 'AutoCreate=true 时自动执行',
         '开发环境登录可用；生产环境确认无种子数据',
         '★ 生产环境 Database:AutoCreate 必须为 false。初始密码上线前必须全部改掉'],
        ['配置核对', '核对生产 appsettings.json：Database:Provider=MySql、AutoCreate=false、Jwt 密钥≥32位、OPC 地址、MixCheck 阈值',
         '生产配置核对单', 'BE+OPS', 1, '执行迁移', '人工核对',
         '六项配置逐条签字确认；JWT 密钥为随机值非示例值',
         'JWT 密钥若为示例值，服务会拒绝启动——这是有意设计，防止误上生产'],
        ['接口自检', '启动服务后逐个调用 21 个接口，确认响应结构与前端契约一致',
         '接口自检记录', 'QA', 2, '配置核对', 'python tools/check_api_contract.py',
         '契约校验脚本输出"全部匹配"；Swagger 21 条路由可访问',
         '★ 前后端契约必须由单一份源生成，不能各写各的——本项目曾出现 12 处路径断裂'],
        ['前端部署', 'npm run build 产出 dist，配置 Nginx 静态托管与 /api、/hubs 反向代理',
         'dist 产物 + Nginx 配置', 'FE+OPS', 2, '接口自检', '手工部署',
         '页面可正常打开、数据可正常加载、无跨域报错',
         'SignalR 需要 WebSocket 支持，Nginx 必须配 upgrade 头，否则预警不实时'],
        ['首次改密', '生产账号强制首次改密；管理员分配正式账号与岗位角色',
         '账号分配表', 'PM+OPS', 1, '前端部署', '人工执行',
         '所有生产账号已完成改密；岗位角色分配与实际人员一致',
         '账号与岗位不对应会导致越权——人员3 能看到作业下发是权限设计缺陷'],
        ['现场联调', 'OPC UA 连通性验证、点云文件服务器路径核对、四个岗位各走一遍业务流程',
         '联调记录', '全员', 3, '首次改密', '现场实测',
         '四个岗位均能正常操作；标定数据当日入库并被其他岗位看到',
         '★ 唯一成功判据：标定数据当天进台账且被他人看到'],
        ['运维交接', '日志路径、备份策略、告警配置、常见问题处置手册',
         '运维手册', 'AR+OPS', 2, '现场联调', '编制并交接',
         '运维方可独立完成日常巡检与故障处置',
         '日志按天滚动保留 30 天；数据库每日全量 + binlog 增量'],
    ]
    r = 4
    for row in rows:
        for i, v in enumerate(row, 1):
            c = ws.cell(r, i, v)
            c.font = F_CELL; c.alignment = WRAP; c.border = BORDER
        ws.row_dimensions[r].height = 50
        r += 1

    total_row = r
    ws.cell(total_row, 1, '合计')
    for i in range(1, 10):
        ws.cell(total_row, i).fill = FILL_KEY
        ws.cell(total_row, i).border = BORDER
        ws.cell(total_row, i).font = F_BOLD
    ws.cell(total_row, 5, '=SUM(E4:E{})'.format(total_row - 1))
    print('✓ 新增工作表 19-部署与数据库（10 项）')

# ============ 3) 总览表补充本次落地状态 ============
if '1-总览与阶段计划' in wb.sheetnames:
    ws = wb['1-总览与阶段计划']
    r = ws.max_row + 2
    ws.cell(r, 1, '【2026-10-30 落地进展】架构骨架已可运行：后端编译 0 错误、单测 31/31 通过、前端构建 0 类型错误、'
                  'API 契约 21 路由全部匹配、端到端链路（登录→台账→标定→防混料→预警）已验证通过。'
                  '本轮新增认证体系（S1.7/S1.8）与部署数据库工作表（表19）。')
    ws.merge_cells(start_row=r, start_column=1, end_row=r, end_column=8)
    ws.cell(r, 1).font = Font(name='微软雅黑', size=10, bold=True, color='C00000')
    ws.cell(r, 1).alignment = WRAP
    ws.row_dimensions[r].height = 40
    print('✓ 总览表已补充落地进展')

wb.save(XLSX)
print('\n已保存:', XLSX)
print('工作表:', ' | '.join(wb.sheetnames))
