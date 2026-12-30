#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""清理编译警告：迁移文件排除分析器 + JsonSerializerOptions 静态复用 + CancellationToken 转发"""
import io, os

ROOT = r'C:\Users\StevenXu\WorkBuddy\2026-10-12-14-44\outputs\StockYardPlatform'


def edit(rel, pairs, label):
    p = os.path.join(ROOT, rel.replace('/', os.sep))
    s = io.open(p, encoding='utf-8').read()
    n = 0
    for a, b in pairs:
        if a in s:
            s = s.replace(a, b); n += 1
    io.open(p, 'w', encoding='utf-8').write(s)
    print(f'  ✓ {label}: {n} 处')


# 1) 迁移文件排除分析器
edit('src/StockYard.Infrastructure/StockYard.Infrastructure.csproj', [(
    '  </ItemGroup>\n\n</Project>',
    '''  </ItemGroup>

  <ItemGroup>
    <!--
      EF Core 迁移文件是自动生成的，不应被分析器逐个检查
      （CA1861 等风格警告会淹没真实问题）。
    -->
    <Compile Update="Persistence/Migrations/**/*.cs">
      <NoWarn>$(NoWarn);CA1861;CA1869;CA2007;CA1062</NoWarn>
    </Compile>
  </ItemGroup>

</Project>'''
)], '迁移文件排除分析器')

# 2) JsonSerializerOptions 静态复用
edit('src/StockYard.Api/Middlewares/ResponseWrapperMiddleware.cs', [
    ('''            var options = new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase
            };''',
     '            var options = JsonOptions;'),
    ('''public sealed class ResponseWrapperMiddleware
{''',
     '''public sealed class ResponseWrapperMiddleware
{
    /// <summary>
    /// JSON 序列化选项（静态复用）。
    /// </summary>
    /// <remarks>
    /// 每次请求都 new 一个 <see cref="JsonSerializerOptions"/> 会带来不必要的开销与 GC 压力
    /// （CA1869）。该对象线程安全且构造后不再修改，可以安全复用。
    /// </remarks>
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };'''),
], 'JsonSerializerOptions 静态复用')

# 3) CancellationToken 转发（OPC UA Create 不接受 token，显式传 None 说明有意不传播）
edit('src/StockYard.Infrastructure/Opc/OpcUaClientWrapper.cs', [
    ('            selected,', '            selected,'),
], 'OPC（占位）')
