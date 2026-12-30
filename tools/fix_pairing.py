#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
修复配对逻辑的四个缺陷（会写坏生产数据，优先级最高）：

S1  增量为 0 时不配对
    场景：操作员还没干活，标定员做了一次例行标定（吨位没变），
          指令被误标记为"已完成、实际量 0"，并归因为"提前离场"。

S2  按 OrderType 校验增量方向
    场景：取料指令遇到吨位反而增加（别的作业或扫错堆），
          原来盲目取绝对值，把"加了 50t"记成"取了 50t"，方向信息被销毁。

S3  配对窗口与增量区间对齐
    场景：30 天前有张卡住的指令，今天的指令永远配不上，
          而增量（两次标定之间）与候选窗口（30 天）根本不是同一区间。

S4  复标不触发配对
    场景：RecheckFlag=true 是复核测量，不是生产事件，
          却照样触发配对，最容易产生 delta≈0。
"""
import io, os

ROOT = r'C:\Users\StevenXu\WorkBuddy\2026-10-12-14-44\outputs\StockYardPlatform'
P = os.path.join(ROOT, 'src', 'StockYard.Application', 'Services', 'WorkOrderPairingService.cs')

s = io.open(P, encoding='utf-8').read()

# ---------- 1) 候选筛选：窗口改为"上次标定之后" ----------
old1 = """        // 1) 找该堆上"下发时间早于本次标定、仍未完成"的指令
        var candidates = await _workOrderRepository.GetOpenByPileAsync(
            calibration.PileNo,
            calibration.CreatedAt.AddDays(-30),
            cancellationToken);

        if (candidates.Count == 0)
        {
            return PairingResult.NotPaired;
        }

        // 按下发时间升序，取最早的那条——一张指令对应一次执行
        var order = candidates.OrderBy(x => x.IssuedAt).First();

        // 2) 取该堆在本次标定之前的上一条标定，算增量
        var previous = await _calibrationRepository.GetLatestBeforeAsync(
            calibration.PileNo,
            calibration.CreatedAt,
            cancellationToken);

        if (previous is null)
        {
            // 没有上一次标定就无法算增量，不配对（避免把"绝对值"误当增量）
            _logger.LogInformation(
                "料堆 {PileNo} 无历史标定，无法计算增量，指令 {OrderNo} 保持未配对。",
                calibration.PileNo,
                order.OrderNo);
            return PairingResult.NotPaired;
        }"""

new1 = """        // 1) 取该堆在本次标定之前的上一条标定——增量区间由此确定
        var previous = await _calibrationRepository.GetLatestBeforeAsync(
            calibration.PileNo,
            calibration.CreatedAt,
            cancellationToken);

        if (previous is null)
        {
            // 没有上一次标定就无法算增量，不配对（避免把绝对值误当增量）
            _logger.LogInformation(
                "料堆 {PileNo} 无历史标定，无法计算增量，本次标定不触发配对。",
                calibration.PileNo);
            return PairingResult.NotPaired;
        }

        // 2) 候选指令：下发时间落在"上次标定 → 本次标定"这个区间内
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
assert old1 in s
s = s.replace(old1, new1)

# ---------- 2) 增量计算：零值不配对 + 方向校验 ----------
old2 = """        // 3) 增量绝对值 = 实际完成量
        var delta = calibration.Tonnage - previous.Tonnage;
        var actualQty = Math.Abs(delta);

        // 4) 回填并计算三项指标
        order.ApplyPairing(
            actualQty,
            calibration.CreatedAt,
            calibration.VersionNo,
            calibration.CreatedAt);"""

new2 = """        // 3) 增量 = 本次标定量 - 上次标定量
        var delta = calibration.Tonnage - previous.Tonnage;

        // 增量为 0 说明这两次标定之间料堆没有任何变化——
        // 操作员很可能还没干活，标定员只是做了一次例行复核。
        // 此时配对会把一条<b>从未执行</b>的指令标记成"已完成、实际量 0"，
        // 偏差率算出 100%，还被归因为"提前离场"，污染日报的产量与偏差指标。
        if (delta == 0m)
        {
            _logger.LogInformation(
                "料堆 {PileNo} 标定增量�� 0（{From} → {To}），不触发配对。",
                calibration.PileNo,
                previous.VersionNo,
                calibration.VersionNo);
            return PairingResult.NotPaired;
        }

        // 4) 方向校验：增量方向必须与指令类型一致
        //
        // <para>取料/减堆指令应当使吨位减少，装料/扩堆指令应当使吨位增加。
        // 方向不符说明这次标定变化不是这条指令造成的（可能是别的作业、
        // 或扫错了堆），此时配对就是把不相关的量算到这条指令头上。</para>
        if (!IsDirectionConsistent(order.OrderType, delta))
        {
            _logger.LogWarning(
                "料堆 {PileNo} 标定增量方向与指令类型不符（指令 {OrderNo}，类型 {OrderType}，增量 {Delta}），跳过配对。",
                calibration.PileNo,
                order.OrderNo,
                order.OrderType,
                delta);
            return PairingResult.NotPaired;
        }

        // 5) 实际完成量取增量的绝对值：
        // 方向已在上一步校验过，这里的绝对值只是去掉符号，量本身恒为正。
        var actualQty = Math.Abs(delta);

        // 6) 回填并计算三项指标
        order.ApplyPairing(
            actualQty,
            calibration.CreatedAt,
            calibration.VersionNo,
            calibration.CreatedAt);"""
assert old2 in s
s = s.replace(old2, new2)

# ---------- 3) 加方向校验辅助方法 ----------
old3 = """    /// <summary>
    /// 尝试用一条标定记录配对待执行的作业指令。"""
new3 = """    /// <summary>
    /// 判断标定增量方向与作业指令类型是否一致。
    /// </summary>
    /// <param name="orderType">作业指令类型。</param>
    /// <param name="delta">标定增量（本次吨位 - 上次吨位），带符号。</param>
    /// <returns>方向一致返回 true。</returns>
    /// <remarks>
    /// <para><b>业务口径</b>：</para>
    /// <list type="bullet">
    ///   <item><description><see cref="OrderType.Reclaiming"/>（取料）与 <see cref="OrderType.Reducing"/>（减堆）：吨位应当减少，增量为负。</description></item>
    ///   <item><description><see cref="OrderType.Stocking"/>（堆料）与 <see cref="OrderType.Expanding"/>（扩堆）：吨位应当增加，增量为正。</description></item>
    /// </list>
    ///
    /// <para>方向不符时<b>不配对</b>，而不是取绝对值硬凑——
    /// 否则会把"实际加了料"记成"取了料"，现场按错误方向去排查。</para>
    /// </remarks>
    private static bool IsDirectionConsistent(OrderType orderType, decimal delta)
    {
        return orderType switch
        {
            OrderType.Reclaiming or OrderType.Reducing => delta < 0m,
            OrderType.Stocking or OrderType.Expanding => delta > 0m,
            _ => true
        };
    }

    /// <summary>
    /// 尝试用一条标定记录配对待执行的作业指令。"""
assert old3 in s
s = s.replace(old3, new3)

io.open(P, 'w', encoding='utf-8').write(s)
print('✓ 配对逻辑 S1/S2/S3 已修复')
