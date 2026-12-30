#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
补齐批次切换执行接口：

【问题】
后端只有 POST /api/mixcheck/switch（纯评估），没有"执行切换"的接口。
前端"确认切换批次"调的还是评估接口——于是：
  · 服务器上的批次状态**从未改变**
  · 界面却提示"批次切换成功"并把重量清零
  · 评估失败时后端还会额外插一条 MixCheck 记录，重复点击灌垃圾数据

【方案】
1. MixAction 枚举增加 Switch（已执行切换）
2. 新增 POST /api/mixcheck/execute：
   · 服务端**重新裁决**（不信任前端传的结果）——前端评估通过后、
     执行前余料可能已变化，必须再判一次
   · 余料超阈值直接拒绝，不落库
   · 通过则落一条 Action=Switch 的 MixCheck 记录，作为切换事实
3. 前端"确认切换批次"改为调 /execute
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
            print(f'    ! 未匹配：{a[:70]}')
    io.open(p, 'w', encoding='utf-8').write(s)
    print(f'  ✓ {label}（{hits}/{len(pairs)}）')


# ══════════════ 1) MixAction 加 Switch ══════════════
edit('src/StockYard.Domain/Enums/MixAction.cs', [
    ("""    /// <summary>豁免：由有权限的人工确认后跳过清空。</summary>
    Waive = 1
}""",
     """    /// <summary>豁免：由有权限的人工确认后跳过清空。</summary>
    Waive = 1,

    /// <summary>
    /// 已切换：批次切换已实际执行。
    /// </summary>
    /// <remarks>
    /// 与 <see cref="Clear"/>、<see cref="Waive"/> 的区别是：前两者是"被拦截"时的处置记录，
    /// 本值是"切换真正发生了"的证据——用于追溯批次切换历史。
    /// </remarks>
    Switch = 2
}"""),
], 'MixAction 加 Switch')

# ══════════════ 2) DTO：执行请求与响应 ══════════════
edit('src/StockYard.Shared/MixCheckDto.cs', [
    ("""public class MixSwitchRequestDto
{""",
     """public class MixSwitchRequestDto
{"""),
], 'MixCheckDto 锚点检查')

# 在 MixCheckDto.cs 末尾追加执行相关 DTO
p = os.path.join(ROOT, 'src', 'StockYard.Shared', 'MixCheckDto.cs')
s = io.open(p, encoding='utf-8').read()
if 'class MixExecuteRequestDto' not in s:
    s = s.rstrip() + '''

/// <summary>
/// 批次切换执行请求。
/// </summary>
/// <remarks>
/// 与 <see cref="MixSwitchRequestDto"/> 的字段相同，但语义不同：
/// 校验（/switch）只是"看一眼能不能切"，执行（/execute）会真正改变批次状态并落库。
/// </remarks>
public class MixExecuteRequestDto
{
    /// <summary>目标批次号。</summary>
    public string BatchNo { get; set; } = string.Empty;

    /// <summary>料仓称重值（千克 kg）。</summary>
    public decimal HopperWeight { get; set; }

    /// <summary>皮带秤累计走量（千克 kg）。</summary>
    public decimal BeltQty { get; set; }

    /// <summary>
    /// 残料阈值（千克 kg）。为空时使用配置默认值。
    /// </summary>
    public decimal? Threshold { get; set; }

    /// <summary>
    /// 豁免记录主键。传入表示本次切换基于已批准的豁免放行。
    /// </summary>
    /// <remarks>
    /// 豁免必须由有权限的人单独申请（/waive），执行时引用那条记录，
    /// 不能由操作员在切换时顺带申请——那等于自己批准自己。
    /// </remarks>
    public long? WaiveId { get; set; }
}

/// <summary>
/// 批次切换执行结果。
/// </summary>
public class MixExecuteResultDto
{
    /// <summary>是否执行成功。</summary>
    public bool Success { get; set; }

    /// <summary>当前批次号。</summary>
    public string BatchNo { get; set; } = string.Empty;

    /// <summary>切换时的残料量（千克 kg）。</summary>
    public decimal ResidueQty { get; set; }

    /// <summary>使用的阈值（千克 kg）。</summary>
    public decimal Threshold { get; set; }

    /// <summary>执行时间（UTC）。</summary>
    public DateTime ExecutedAt { get; set; }

    /// <summary>落库的防混料记录主键。</summary>
    public long? MixCheckId { get; set; }

    /// <summary>说明。</summary>
    public string Message { get; set; } = string.Empty;
}
'''
    io.open(p, 'w', encoding='utf-8').write(s)
    print('  ✓ MixExecuteRequestDto / MixExecuteResultDto 已加')
