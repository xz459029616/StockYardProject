#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
系统性清理 XML 注释警告（CS1571/1572/1573）：
把每个文档注释块与它后面的成员签名对齐——
块里出现的 <param name="X"> 必须在该成员签名里存在，反之亦然。
"""
import io, os, re

ROOT = r'C:\Users\StevenXu\WorkBuddy\2026-10-12-44\outputs\StockYardPlatform'
if not os.path.isdir(ROOT):
    ROOT = r'C:\Users\StevenXu\WorkBuddy\2026-10-12-14-44\outputs\StockYardPlatform'

TARGETS = [
    'src/StockYard.Application/Interfaces/IRepositories.cs',
    'src/StockYard.Application/Interfaces/IUnitOfWork.cs',
    'src/StockYard.Application/Services/CalibrationAppService.cs',
    'src/StockYard.Application/Services/MixCheckAppService.cs',
    'src/StockYard.Application/Services/WorkOrderAppService.cs',
    'src/StockYard.Application/Services/HandoverAppService.cs',
    'src/StockYard.Api/Controllers/BusinessControllers.cs',
    'src/StockYard.Api/Controllers/CalibrationController.cs',
    'src/StockYard.Api/Controllers/AuthController.cs',
    'src/StockYard.Api/Hubs/AlertHub.cs',
    'src/StockYard.Domain/Entities/WorkOrder.cs',
]


def param_names(sig: str) -> set:
    """从方法签名里提取参数名（不含类型、默认值）"""
    m = re.search(r'\(([^)]*)\)', sig)
    if not m:
        return set()
    names = set()
    for part in m.group(1).split(','):
        part = part.strip()
        if not part:
            continue
        # 取最后一个标识符（去掉类型的泛型与默认值）
        tokens = re.findall(r'\w+', part)
        if tokens:
            names.add(tokens[-1])
    return names


for rel in TARGETS:
    p = os.path.join(ROOT, rel.replace('/', os.sep))
    if not os.path.exists(p):
        continue
    lines = io.open(p, encoding='utf-8').read().split('\n')
    out = []
    i = 0
    changed = 0
    while i < len(lines):
        line = lines[i]
        if line.strip().startswith('///'):
            # 收集整个注释块
            block = []
            while i < len(lines) and lines[i].strip().startswith('///'):
                block.append(lines[i])
                i += 1
            # 找到注释块后面的成员签名（跳过空行与 {）
            j = i
            while j < len(lines) and (not lines[j].strip() or lines[j].strip() == '{'):
                j += 1
            sig = lines[j] if j < len(lines) else ''
            sig_params = param_names(sig)
            # 收集注释里声明的 param 名
            declared = []
            for bl in block:
                m = re.search(r'<param name="(\w+)"', bl)
                if m and m.group(1) not in declared:
                    declared.append(m.group(1))
            if sig_params and declared:
                # 注释里有、签名里没有的 → 删掉
                new_block = []
                for bl in block:
                    m = re.search(r'<param name="(\w+)"', bl)
                    if m and m.group(1) not in sig_params:
                        changed += 1
                        continue
                    new_block.append(bl)
                # 签名里有、注释里没有的 → 补上
                missing = [x for x in sig_params if x not in declared]
                if missing:
                    # 插在最后一个 <returns> 或 <summary> 之后
                    insert_at = len(new_block)
                    for k, bl in enumerate(new_block):
                        if '<returns>' in bl or '<summary>' in bl:
                            insert_at = k + 1
                    add = [f'    /// <param name="{x}">参数 {x}。</param>' for x in missing]
                    new_block = new_block[:insert_at] + add + new_block[insert_at:]
                    changed += len(missing)
                block = new_block
            out.extend(block)
            continue
        out.append(line)
        i += 1

    text = '\n'.join(out)
    io.open(p, 'w', encoding='utf-8').write(text)
    if changed:
        print(f'  ✓ {rel}：修正 {changed} 处 param 标记')
