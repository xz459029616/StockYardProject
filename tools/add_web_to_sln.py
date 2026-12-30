#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""把前端工程加入 .sln（手工编辑 solution 文件，绕过 JavaScript SDK 依赖）"""
import io, re, uuid

SLN = r'C:\Users\StevenXu\WorkBuddy\2026-10-12-14-44\outputs\StockYardPlatform\StockYardPlatform.sln'
WEB_GUID = '{7A1E9C34-5D82-4F16-A3B7-9E4D2C6F8B01}'

s = io.open(SLN, encoding='utf-8-sig').read()

if 'StockYardWeb.esproj' in s:
    print('前端项目已在解决方案中，无需处理')
    raise SystemExit(0)

# 1) web 解决方案文件夹
web_folder_guid = '{' + str(uuid.uuid4()).upper() + '}'
block = (
    'Project("{2150E333-8FDC-42A3-9474-1A3956D46DE8}") = "web", "web", "' + web_folder_guid + '"\n'
    'EndProject\n'
)
s = s.replace('Global\n', block + 'Global\n', 1)

# 2) 前端项目项
ptype = '{FAE04EC0-301F-11D3-BF4B-00C04F79EFBC}'
proj_block = (
    'Project("' + ptype + '") = "StockYardWeb", '
    '"web\\StockYardWeb\\StockYardWeb.esproj", '
    '"' + WEB_GUID + '"\n'
    'EndProject\n'
)
s = s.replace('Global\n', proj_block + 'Global\n', 1)

# 3) NestedProjects：把前端项目挂到 web 文件夹下
nest_line = '\t\t' + WEB_GUID + ' = ' + web_folder_guid + '\n'
if 'NestedProjects' in s:
    s = re.sub(r'(\tEndGlobalSection\n)(\tGlobalSection\(NestedProjects\))',
               lambda m: m.group(1) + m.group(2), s)
    # 在 NestedProjects 段末尾插入
    idx = s.find('GlobalSection(NestedProjects)')
    if idx > 0:
        end = s.find('EndGlobalSection', idx)
        s = s[:end] + nest_line + s[end:]

# 4) 构建配置
cfg_lines = []
for cfg in ('Debug', 'Release'):
    for plat in ('Any CPU', 'x64', 'x86'):
        cfg_lines.append('\t\t' + WEB_GUID + '.' + cfg + '|' + plat + '.ActiveCfg = ' + cfg + '|Any CPU\n')
        cfg_lines.append('\t\t' + WEB_GUID + '.' + cfg + '|' + plat + '.Build.0 = ' + cfg + '|Any CPU\n')
cfg = ''.join(cfg_lines)

marker = '\tEndGlobalSection\n'
idx = s.find('GlobalSection(ProjectConfigurationPlatforms)')
if idx > 0:
    end = s.find(marker, idx)
    s = s[:end] + cfg + s[end:]

io.open(SLN, 'w', encoding='utf-8-sig').write(s)
print('✓ 前端工程已加入解决方案')
print('  web 文件夹 GUID:', web_folder_guid)
