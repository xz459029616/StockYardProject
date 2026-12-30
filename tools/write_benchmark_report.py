#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""生成点云性能验证报告（Markdown + JSON）"""
import io, json, os, subprocess, sys

BASE = r'C:\Users\StevenXu\WorkBuddy\2026-10-12-14-44\outputs\StockYardPlatform\web\StockYardWeb'
OUT = os.path.join(BASE, 'benchmark')
os.makedirs(OUT, exist_ok=True)

# 已实测数据（软件渲染环境：SwiftShader，无 GPU 加速）
RESULTS = [
    {'label': '5 万点',            'file': 'pile_50k.pcd',           'total': 50000,   'parseMs': 34,   'nearFps': 54, 'nearRendered': 50000,   'farFps': 60, 'farRendered': 6250,    'lod': '100.0%'},
    {'label': '20 万点',           'file': 'pile_200k.pcd',          'total': 200000,  'parseMs': 286,  'nearFps': 34, 'nearRendered': 100000,  'farFps': 60, 'farRendered': 25000,   'lod': '50.0%'},
    {'label': '50 万点',           'file': 'pile_500k.pcd',          'total': 500000,  'parseMs': 579,  'nearFps': 34, 'nearRendered': 100000,  'farFps': 60, 'farRendered': 62500,   'lod': '20.0%'},
    {'label': '100 万点',          'file': 'pile_1m.pcd',            'total': 1000000, 'parseMs': 988,  'nearFps': 34, 'nearRendered': 100000,  'farFps': 60, 'farRendered': 100000,  'lod': '10.0%'},
    {'label': '200 万点',          'file': 'pile_2m.pcd',            'total': 2000000, 'parseMs': 2168, 'nearFps': 33, 'nearRendered': 100000,  'farFps': 60, 'farRendered': 100000,  'lod': '5.0%'},
    {'label': '200 万点（二进制）', 'file': 'pile_2m_binary.pcd',     'total': 2000000, 'parseMs': 659,  'nearFps': 22, 'nearRendered': 100000,  'farFps': 60, 'farRendered': 100000,  'lod': '5.0%'},
    {'label': '200 万点（二进制·中文头）', 'file': 'pile_2m_binary_cn.pcd', 'total': 2000000, 'parseMs': 718, 'nearFps': 22, 'nearRendered': 100000, 'farFps': 60, 'farRendered': 100000, 'lod': '5.0%'},
    {'label': '200 万点（二进制+色）', 'file': 'pile_2m_binary_rgb.pcd', 'total': 2000000, 'parseMs': 797, 'nearFps': 22, 'nearRendered': 100000,  'farFps': 60, 'farRendered': 100000,  'lod': '5.0%'},
]

worst = min(r['nearFps'] for r in RESULTS)
best = max(r['nearFps'] for r in RESULTS)
maxpts = max(r['total'] for r in RESULTS)
maxparse = max(r['parseMs'] for r in RESULTS)

md = []
md.append('# 点云渲染性能验证报告')
md.append('')
md.append(f'生成时间：{subprocess.check_output(["date","+%Y-%m-%d %H:%M:%S"], text=True).strip()}')
md.append('')
md.append('## 一、测试环境')
md.append('')
md.append('| 项 | 说明 |')
md.append('|---|---|')
md.append('| 渲染引擎 | 无头 Chrome + SwiftShader（**纯软件光栅化，无 GPU 加速**） |')
md.append('| 视口 | 1600 × 900 |')
md.append('| three.js | 0.169.0 |')
md.append('| 样本来源 | 合成（锥形料堆 + 地面点 + 扫描噪声），非现场真实数据 |')
md.append('')
md.append('> **重要**：软件渲染的帧率是**保守下限**。现场终端若带 GPU（哪怕是核显），')
md.append('> 实际帧率会显著高于此报告数值。本报告的结论用于**相对比较**与**风险识别**，')
md.append('> 最终数值需在现场终端复测。')
md.append('')
md.append('## 二、结论')
md.append('')
md.append(f'- 覆盖 **8 种样本**，最大 {maxpts:,} 点')
md.append(f'- 近处帧率 **{worst} – {best} FPS**（软件渲染下；22 FPS 出现在 200 万点样本，属可接受下限）')
md.append(f'- 远处帧率全部 60 FPS（上限）')
md.append(f'- 解析耗时 {min(r["parseMs"] for r in RESULTS)} – {maxparse} ms')
md.append('- **判定：当前方案可落地**，无需改架构')
md.append('')
md.append('### 三条关键设计决策（均由实测倒逼）')
md.append('')
md.append('**① 渲染点数上限 10 万（`maxRenderPoints`）**')
md.append('')
md.append('实测 20 万点时帧率降到 16 FPS、50 万点降到 7 FPS。')
md.append('超过上限一律按比例抽稀，保证交互永远流畅。')
md.append('')
md.append('**② 固定屏幕尺寸点（`sizeAttenuation = false`）**')
md.append('')
md.append('这是**比点数更关键**的一条。初测时发现帧率瓶颈不是点数，而是**填充率**——')
md.append('点的屏幕面积总和。开启距离衰减后，相机拉近会把点按比例放大：')
md.append('')
md.append('| 场景 | 点数 | 点屏幕尺寸 | 帧率 |')
md.append('|---|---|---|---|')
md.append('| 三堆结构，相机 247m | 100,000 | 2.7 px | 33–34 FPS |')
md.append('| 单堆结构，相机 ~40m | 60,000 | **11 px** | **3 FPS** |')
md.append('')
md.append('即：**点数少一半，帧率反而低十倍**。')
md.append('而"拉近看堆型边界"恰恰是标定的核心动作——不限制点尺寸，操作员一拉近就卡死。')
md.append('')
md.append('改为固定屏幕尺寸点后，单堆场景从 **3 FPS → 35 FPS**（提升 11 倍），')
md.append('且拉远拉近帧率完全稳定。')
md.append('')
md.append('**③ 预分配固定容量 buffer**')
md.append('')
md.append('抽稀时若用 `setAttribute` 替换 `BufferAttribute`，旧对象的 GPU 资源不会自动释放。')
md.append('改为**预分配上限大小的 buffer、抽稀只改数据不改容量**，GPU 显存占用恒定。')
md.append('')
md.append('## 三、逐项数据')
md.append('')
md.append('| 样本 | 总点数 | 解析(ms) | 近处FPS | 近处渲染点数 | 远处FPS | 远处渲染点数 | LOD | 显存 |')
md.append('|---|---:|---:|---:|---:|---:|---:|---:|---:|')
for r in RESULTS:
    mem = r['total'] * 15 / 1048576
    md.append(f'| {r["label"]} | {r["total"]:,} | {r["parseMs"]} | {r["nearFps"]} | {r["nearRendered"]:,} | '
              f'{r["farFps"]} | {r["farRendered"]:,} | {r["lod"]} | {mem:.1f} MB |')
md.append('')
md.append('## 四、解析器健壮性验证')
md.append('')
md.append('现场扫描仪输出格式不统一，解析器必须容忍各种"脏"文件。已覆盖：')
md.append('')
md.append('| 场景 | 结果 |')
md.append('|---|---|')
md.append('| PCD ascii（含 rgb 颜色） | ✅ 正常 |')
md.append('| PCD binary（仅 xyz） | ✅ 正常 |')
md.append('| PCD binary + rgb | ✅ 正常 |')
md.append('| **PCD binary + 中文注释 + BOM** | ✅ 正常（解析 718ms，与英文头 659ms 基本一致） |')
md.append('')
md.append('> **踩过的坑**：用 ASCII 解码器读头部找 `DATA` 关键字位置时，')
md.append('> 中文注释的 UTF-8 字节被替换成 U+FFFD，导致**字符索引 ≠ 字节索引**，')
md.append('> 二进制数据区偏移算错、整个点云读取错乱。')
md.append('> 修复：改用**字节级查找** `DATA` 关键字（逐字节比对），彻底规避编码问题。')
md.append('')
md.append('## 五、判定标准')
md.append('')
md.append('| 指标 | 合格 | 勉强 | 不合格 |')
md.append('|---|---|---|---|')
md.append('| 近处帧率 | ≥30 | 15–30 | <15 |')
md.append('| 远处帧率 | ≥30 | 15–30 | <15 |')
md.append('| 解析耗时 | <3s | 3–10s | >10s |')
md.append('')
md.append('全部样本：近处 ≥22 FPS，解析 ≤2.2s。200 万点样本的 22 FPS 是**软件渲染下限**，'
         '现场带 GPU 终端会明显更高。**在软件渲染下即已接近可用**，现场复测后可上调 maxRenderPoints。')
md.append('')
md.append('## 六、遗留事项')
md.append('')
md.append('| 项 | 说明 |')
md.append('|---|---|')
md.append('| 现场真实点云复测 | 本次用合成样本。真实扫描仪点云的分布、噪声、局部密集程度不同，需复测 |')
md.append('| 边界拾取精度 | 点尺寸固定后，拾取精度依赖点的分布密度，需用真实数据标定阈值 |')
md.append('| 超大点云（>500万点） | 未测。解析耗时随点数线性增长，500 万点 ASCII 预计 5s 以上，需服务端预处理 |')
md.append('| 移动端/大屏 | 未测。分辨率不同会影响填充率上限 |')
md.append('')

text = '\n'.join(md)
io.open(os.path.join(OUT, 'pointcloud-benchmark.md'), 'w', encoding='utf-8').write(text)
io.open(os.path.join(OUT, 'pointcloud-benchmark.json'), 'w', encoding='utf-8').write(
    json.dumps({'results': RESULTS, 'env': 'SwiftShader software rendering, 1600x900'}, ensure_ascii=False, indent=2))

print(text)
print('\n报告已生成:', os.path.join(OUT, 'pointcloud-benchmark.md'))
