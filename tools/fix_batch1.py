#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
后端第一批修复（数据正确性优先）：
1. 异常中间件与 MVC 统一 JSON 序列化选项 → 修前端"服务端 500 被当成空数据"
2. DiffGrader 除零 → 不再把 100% 差异判成正常
3. 配对逻辑三个缺陷：
   - S1 增量为 0 时不配对（避免把没执行的指令标记为已完成）
   - S2 按 OrderType 校验增量方向（不盲目取绝对值）
   - S3 配对窗口改为"上次标定之后"而非固定 30 天
   - 复标（RecheckFlag）不触发配对
"""
import io, os

ROOT = r'C:\Users\StevenXu\WorkBuddy\2026-10-12-14-44\outputs\StockYardPlatform'


def edit(rel, pairs, label):
    p = os.path.join(ROOT, rel.replace('/', os.sep))
    s = io.open(p, encoding='utf-8').read()
    hits = 0
    for a, b in pairs:
        if a in s:
            s = s.replace(a, b); hits += 1
        else:
            print(f'    ! 未匹配：{a[:60]}...')
    io.open(p, 'w', encoding='utf-8').write(s)
    print(f'  ✓ {label}（{hits}/{len(pairs)}）')


# ============ 1) 异常中间件统一序列化 ============
edit('src/StockYard.Api/Middlewares/ExceptionMiddleware.cs', [
    ('await context.Response.WriteAsync(JsonSerializer.Serialize(payload));',
     'await context.Response.WriteAsync(JsonSerializer.Serialize(payload, ApiJsonOptions.Default));'),
], '异常中间件序列化统一')

# MVC 也用同一份选项
edit('src/StockYard.Api/Program.cs', [
    ('''    builder.Services.AddControllers();''',
     '''    // 与异常中间件共用同一份序列化选项，
    // 否则异常路径返回 PascalCase、正常路径返回 camelCase，
    // 前端按 'code' in body 判断成败就会在异常时失效。
    builder.Services.AddControllers()
        .AddJsonOptions(options =>
        {
            var shared = StockYard.Shared.ApiJsonOptions.Default;
            options.JsonSerializerOptions.PropertyNamingPolicy = shared.PropertyNamingPolicy;
            options.JsonSerializerOptions.PropertyNameCaseInsensitive = shared.PropertyNameCaseInsensitive;
            options.JsonSerializerOptions.DefaultIgnoreCondition = shared.DefaultIgnoreCondition;
            foreach (var converter in shared.Converters)
            {
                options.JsonSerializerOptions.Converters.Add(converter);
            }
        });'''),
], 'MVC 序列化选项统一')

# ============ 2) DiffGrader 除零 ============
edit('src/StockYard.Domain/Rules/DiffGrader.cs', [
    ('''        if (meterQty == 0m)
        {
            return 0m;
        }''',
     '''        if (meterQty == 0m)
        {
            // 计量库为 0 时不能返回 0——那会把"扫描 1000t vs 计量 0t"
            // 这种 100% 的巨大差异判成"正常"，双库对比正是为了发现这种异常。
            // 返回 null 表示"无法计算偏差率"，调用方据此标记为异常而非正常。
            return null;
        }'''),
], 'DiffGrader 除零')
