#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
修正配对候选规则（上一版改错了方向）：

【上一版的错误】把候选窗口设为"上次标定之后"，以为候选应落在增量区间内。
   但业务时序恰恰相反：
       09:00 下发指令 → 10:00 作业前基线标定 → 11:00 作业后标定
   指令下发于 09:00，早于基线标定，因此落在增量区间【之外】，永远配不上。

【正确规则】
   候选 = 该堆上所有「未完成 且 下发时间早于本次标定」的指令
   取其中【下发时间最近】的一条——多张指令时，最近下发的才最可能对应本次作业。
   增量区间（上次标定 → 本次标定）只用于【算增量】，不用于筛候选。

这样同时解决两个问题：
   · 30 天前卡住的老指令不会再抢走今天的配对（今天的 IssuedAt 更大）
   · 正常时序（指令先下、作业后标定）能正确配上
"""
import io, os

ROOT = r'C:\Users\StevenXu\WorkBuddy\2026-10-12-14-44\outputs\StockYardPlatform'
P = os.path.join(ROOT, 'src', 'StockYard.Application', 'Services', 'WorkOrderPairingService.cs')

s = io.open(P, encoding='utf-8').read()

old = """        // 2) 候选指令：下发时间落在"上次标定 → 本次标定"这个区间内
        //
        // <para><b>窗口必须与增量区间一致</b>。之前用的是"固定 30 天"，
        // 结果是：30 天前卡住的指令会抢走今天的配对，而今天的真指令永远配不上；
        // 更糟的是算出的增量与被选中的指令毫无关系。</para>
        var candidates = await _workOrderRepository.GetOpenByPileAsync(
            calibration.PileNo,
            previous.CreatedAt,
            cancellationToken);

        if (candidates.Count == 0)
        {
            return PairingResult.NotPaired;
        }

        // 按下发时间升序，取最早的那条——一张指令对应一次执行
        var order = candidates.OrderBy(x => x.IssuedAt).First();"""

new = """        // 2) 候选指令：该堆上所有「未完成 且 下发时间早于本次标定」的指令
        //
        // <para><b>注意业务时序</b>：指令先下、作业后标定，所以指令的下发时间
        // 必然早于"作业前基线标定"，也就落在增量区间之外。
        // 因此候选不能按增量区间来筛，要按"早于本次标定"来筛。</para>
        //
        // <para><b>取最近下发的那条</b>：同一堆上有多张未完成指令时，
        // 最近下发的才最可能对应本次作业。取最早的那条会让一张
        // 很久以前就卡住的指令抢走今天的配对，而今天的真指令永远配不上。</para>
        var candidates = await _workOrderRepository.GetOpenByPileAsync(
            calibration.PileNo,
            calibration.CreatedAt,
            cancellationToken);

        if (candidates.Count == 0)
        {
            return PairingResult.NotPaired;
        }

        var order = candidates.OrderByDescending(x => x.IssuedAt).First();"""
assert old in s
s = s.replace(old, new)

io.open(P, 'w', encoding='utf-8').write(s)
print('✓ 配对候选规则已修正为"取最近的未完成指令"')
