#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
从后端 ApiErrorCodes.cs 生成前端 types/api.ts 的 ErrorCode 段，
确保前后端错误码值永远一致（手抄常量极易出错，且出错时所有错误都会
落到"不可重试"分支，现场库抖动时操作员拿不到重试按钮）。
"""
import io, re, os

BACKEND = r'C:\Users\StevenXu\WorkBuddy\2026-10-12-14-44\outputs\StockYardPlatform\src\StockYard.Shared\ApiErrorCodes.cs'
FRONT = r'C:\Users\StevenXu\WorkBuddy\2026-10-12-14-44\outputs\StockYardPlatform\web\StockYardWeb\src\types\api.ts'

# 需要同步到前端的错误码（其余为服务端内部使用）
EXPORT = [
    ('Success', '成功'),
    ('Failed', '通用失败兜底（前端默认值）'),
    ('ValidationFailed', '参数校验失败（不可重试）'),
    ('BadRequest', '请求参数错误（不可重试）'),
    ('Conflict', '数据冲突（不可重试，需刷新后重试）'),
    ('MissingRequiredField', '缺少必填字段（不可重试）'),
    ('MissingRequiredHeader', '缺少必填请求头（不可重试）'),
    ('Unauthorized', '未授权'),
    ('Forbidden', '无权限'),
    ('BusinessRuleViolation', '业务规则不允许（如余料不允许切换批次）'),
    ('VersionConflict', '版本冲突'),
    ('WaiveInfoMissing', '豁免信息缺失（原因与批准人必填）'),
    ('ImmutableRecordViolation', '违反只增不改约束'),
    ('InvalidStateTransition', '非法状态流转'),
    ('QuantityOutOfRange', '数量超出合理范围'),
    ('NetworkTimeout', '网络超时（可重试）'),
    ('BadGateway', '网关错误（可重试）'),
    ('ServiceUnavailable', '服务不可用（可重试）'),
    ('TooManyRequests', '请求过于频繁（可重试）'),
    ('DependencyUnavailable', '依赖不可用（可重试）'),
    ('NotFound', '资源不存在'),
    ('PileNotFound', '料堆不存在'),
    ('WorkOrderNotFound', '作业指令不存在'),
    ('OpcNodeNotFound', 'OPC 点位不存在'),
    ('InternalError', '服务器内部错误（可重试）'),
    ('PersistenceFailure', '数据持久化失败（可重试）'),
    ('ConcurrencyConflict', '并发冲突（可重试）'),
    ('UnknownError', '未知错误（可重试）'),
]

src = io.open(BACKEND, encoding='utf-8').read()
consts = dict(re.findall(r'public const int (\w+)\s*=\s*(\d+);', src))
print(f'后端解析到 {len(consts)} 个错误码常量')

lines = []
for name, desc in EXPORT:
    if name not in consts:
        print(f'  ! 后端缺少 {name}，跳过')
        continue
    lines.append(f"  /** {desc} */\n  {name}: {consts[name]},")

block = (
    "/**\n"
    " * 后端统一错误码。\n"
    " *\n"
    " * 本段由脚本从 StockYard.Shared/ApiErrorCodes.cs 自动生成，请勿手工修改。\n"
    " * 手抄常量极易出错：一旦前后端码值不一致，所有错误都会落到「不可重试」分支，\n"
    " * 现场数据库临时不可用时，操作员将拿不到「重试」按钮，只能反复提交失败请求。\n"
    " * 生成命令：python tools/sync_error_codes.py\n"
    " */\n"
    "export const ErrorCode = {\n"
    + '\n'.join(lines) + "\n"
    "} as const"
)

# 替换前端文件中的 ErrorCode 段
# 用锚点定位：从 "export const ErrorCode = {" 到其配对的 "} as const"
front = io.open(FRONT, encoding='utf-8').read()
start = front.find('export const ErrorCode = {')
if start < 0:
    print('! 未找到 export const ErrorCode 起始标记，未改动')
    raise SystemExit(1)

end = front.find('} as const', start)
if end < 0:
    print('! 未找到 }} as const 结束标记，未改动')
    raise SystemExit(1)
end += len('} as const')

# 同时把上方那段注释块一起替换掉
comment_start = front.rfind('/**', 0, start)
if comment_start < 0 or front[comment_start:start].count('*/') != 1:
    comment_start = start

front = front[:comment_start] + block + front[end:]
io.open(FRONT, 'w', encoding='utf-8').write(front)
print(f'已同步 {len(lines)} 个错误码到前端')

# 打印对照表
print('\n=== 前后端错误码对照 ===')
for name, _ in EXPORT:
    if name in consts:
        print(f'  {name:28} = {consts[name]}')
