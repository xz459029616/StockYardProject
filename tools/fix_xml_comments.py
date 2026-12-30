#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""清理 XML 注释的重复/错配 param 标记（CS1571/1572/1573）"""
import io, os, re

ROOT = r'C:\Users\StevenXu\WorkBuddy\2026-10-12-14-44\outputs\StockYardPlatform'

TARGETS = [
    'src/StockYard.Api/Controllers/BusinessControllers.cs',
    'src/StockYard.Application/Interfaces/IRepositories.cs',
    'src/StockYard.Application/Services/CalibrationAppService.cs',
]

for rel in TARGETS:
    p = os.path.join(ROOT, rel.replace('/', os.sep))
    s = io.open(p, encoding='utf-8').read()
    orig = s

    # 1) 同一段注释块内重复的 <param name="X"> —— 保留第一处，删后续
    #    按注释块（/// 连续行）分组处理
    out = []
    block = []
    for line in s.split('\n'):
        if line.strip().startswith('///'):
            block.append(line)
            continue
        if block:
            # 块内按 param 名去重
            seen = set()
            new_block = []
            for bl in block:
                m = re.search(r'<param name="(\w+)"', bl)
                if m:
                    name = m.group(1)
                    if name in seen:
                        continue
                    seen.add(name)
                new_block.append(bl)
            out.extend(new_block)
            block = []
        out.append(line)
    if block:
        seen = set()
        new_block = []
        for bl in block:
            m = re.search(r'<param name="(\w+)"', bl)
            if m:
                name = m.group(1)
                if name in seen:
                    continue
                seen.add(name)
            new_block.append(bl)
        out.extend(new_block)
    s = '\n'.join(out)

    if s != orig:
        io.open(p, 'w', encoding='utf-8').write(s)
        print(f'  ✓ {rel} 已去重 param 标记')
