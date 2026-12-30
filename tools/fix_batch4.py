#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
修复配对数据污染与指标不一致：

1. 配对路径加实际量上限校验
   场景：料堆上一次标定在很久以前（中间执行了多条指令），
         本次标定的增量把历史变化全算到一条指令头上——
         实测出现"计划 50t、实际 4955t"的荒谬数据，直接污染日报。

2. 日报的闭环指标只统计"配对出来的"指令
   手工回填的量与 L2 闭环无关，不该混进配对成功率与整体偏差率。

3. 手工回填 Complete() 也要重算三项指标
   否则会出现"实际量 999、偏差率仍按 85 算"的自相矛盾。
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


# ============ 1) 配对服务：实际量上限校验 ============
edit('src/StockYard.Application/Services/WorkOrderPairingService.cs', [
    ('''    private readonly ILogger<WorkOrderPairingService> _logger;''',
     '''    private readonly ILogger<WorkOrderPairingService> _logger;

    /// <summary>
    /// 配对实际量相对计划量的最大允许倍数。
    /// </summary>
    /// <remarks>
    /// <para>配对算出的实际量来自"两次标定之间的吨位差"，而标定间隔里可能执行了
    /// <b>多条</b>指令（料堆上一次标定在很久以前、或标定员不按时标定）。
    /// 这时增量会把历史变化全部算到一条指令头上——实测出现过"计划 50t、实际 4955t"
    /// 的荒谬数据，直接污染日报的产量与偏差指标。</para>
    ///
    /// <para>超过 2 倍即判定为"这个增量不属于这条指令"，跳过配对。
    /// 与手工回填路径的 20% 超收容差相比放宽不少，但仍能拦住跨作业的脏数据。</para>
    /// </remarks>
    private const decimal MaxPairingQtyRatio = 2m;'''),
    ('''        // 5) 实际完成量取增量的绝对值：
        // 方向已在上一步校验过，这里的绝对值只是去掉符号，量本身恒为正。
        var actualQty = Math.Abs(delta);''',
     '''        // 5) 实际完成量取增量的绝对值：
        // 方向已在上一步校验过，这里的绝对值只是去掉符号，量本身恒为正。
        var actualQty = Math.Abs(delta);

        // 6) 上限校验：增量跨了多条指令时不配对
        //
        // 增量 = 两次标定之间的吨位差。这段区间里可能执行了多条指令
        // （料堆上一次标定在很久以前、或标定员不按时标定），
        // 此时增量会把历史变化全部算到这一条指令头上。
        // 实测出现过"计划 50t、实际 4955t"——不拦住就会直接污染日报。
        if (order.PlanQty > 0m && actualQty > order.PlanQty * MaxPairingQtyRatio)
        {
            _logger.LogWarning(
                "料堆 {PileNo} 标定增量 {Delta}t 远超指令 {OrderNo} 的计划量 {Plan}t，"
                + "判定为跨作业增量，跳过配对。",
                calibration.PileNo,
                actualQty,
                order.OrderNo,
                order.PlanQty);
            return PairingResult.NotPaired;
        }'''),
    ('''        // 6) 回填并计算三项指标''',
     '''        // 7) 回填并计算三项指标'''),
], '配对上限校验')

# ============ 2) 日报：闭环指标只统计配对出来的 ============
edit('src/StockYard.Application/Services/ReportAppService.cs', [
    ('''            // 整体偏差率只统计"已配对"的指令。''',
     '''            // <para><b>只统计配对出来的指令</b>：手工回填的量与 L2 闭环无关，
            // 混进来会让"闭环质量"这个指标失真。</para>
            //
            // 整体偏差率只统计"已配对"的指令。'''),
], '日报闭环指标口径')

# ============ 3) 手工回填也重算指标 ============
edit('src/StockYard.Domain/Entities/WorkOrder.cs', [
    ('''        ActualQty = actualQty;
        Status = WorkOrderStatus.Completed;
        FinishedAt = finishedAt;
    }''',
     '''        ActualQty = actualQty;
        Status = WorkOrderStatus.Completed;
        FinishedAt = finishedAt;

        // 手工回填同样要重算三项指标。
        // 之前只在 ApplyPairing 里算，导致"实际量被改成 999、偏差率仍按 85 算"的自相矛盾，
        // 而且 PairedCalibVer 仍声称这个量来自某次标定——溯源链被撒谎。
        DeviationRate = WorkOrderMetrics.DeviationRate(PlanQty, actualQty);
        SupershootRatio = WorkOrderMetrics.SupershootRatio(PlanQty, actualQty);
        ResponseMinutes = WorkOrderMetrics.ResponseMinutes(IssuedAt, finishedAt);

        // 手工回填的量没有标定来源，偏差原因按指标推断，
        // 且必须清掉配对版本——否则会声称这个手工值来自某次标定。
        if (DeviationCause is null)
        {
            DeviationCause = WorkOrderMetrics.InferCause(DeviationRate, SupershootRatio);
        }

        PairedCalibVer = null;
        PairedCalibAt = null;
    }'''),
], '手工回填重算指标')
