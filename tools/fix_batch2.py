#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
后端第一批修复（数据正确性）：
1. DiffGrader 除零 → 区分"空料堆"与"计量故障"
2. 配对逻辑四个缺陷：
   - S1 增量为 0 时不配对
   - S2 按 OrderType 校验增量方向
   - S3 配对窗口改为"上次标定之后"（与增量区间一致）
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
            print(f'    ! 未匹配：{a[:70]}')
    io.open(p, 'w', encoding='utf-8').write(s)
    print(f'  ✓ {label}（{hits}/{len(pairs)}）')


# ============ DiffGrader：区分空料堆与计量故障 ============
edit('src/StockYard.Domain/Rules/DiffGrader.cs', [
    ('''    /// <summary>
    /// 按扫描量与计量量计算差异率并分级。
    /// </summary>
    /// <param name="scanQty">扫描库数量（吨）。</param>
    /// <param name="meterQty">计量秤数量（吨）。</param>
    /// <returns>偏差等级。</returns>
    public static CompareLevel Grade(decimal scanQty, decimal meterQty)
    {
        return Grade(CalculateDiffRate(scanQty, meterQty));
    }''',
     '''    /// <summary>
    /// 按扫描量与计量量计算差异率并分级。
    /// </summary>
    /// <param name="scanQty">扫描库数量（吨）。</param>
    /// <param name="meterQty">计量秤数量（吨）。</param>
    /// <returns>偏差等级。</returns>
    public static CompareLevel Grade(decimal scanQty, decimal meterQty)
    {
        var rate = CalculateDiffRate(scanQty, meterQty);

        // 计量量为 0 时分两种情况：
        //   扫描也为 0 → 空料堆，属正常；
        //   扫描不为 0 → 计量秤故障或数据异常，属严重偏差。
        // 之前一律返回 0 偏差率，会把"扫描 1000t vs 计量 0t"这种巨大差异判成正常，
        // 而双库对比正是为了发现这种异常。
        if (rate is null)
        {
            return scanQty > 0m ? CompareLevel.Severe : CompareLevel.Normal;
        }

        return Grade(rate.Value);
    }'''),
    ('''    /// <returns>差异率百分比；计量量为 0 时无法计算，返回 0。</returns>
    public static decimal CalculateDiffRate(decimal scanQty, decimal meterQty)
    {
        if (meterQty == 0m)
        {
            // 计量库为 0 时不能返回 0——那会把"扫描 1000t vs 计量 0t"
            // 这种 100% 的巨大差异判成"正常"，双库对比正是为了发现这种异常。
            // 返回 null 表示"无法计算偏差率"，调用方据此标记为异常而非正常。
            return null;
        }

        return (scanQty - meterQty) / meterQty * 100m;
    }''',
     '''    /// <returns>差异率百分比；计量量为 0 时无法计算，返回 null。</returns>
    public static decimal? CalculateDiffRate(decimal scanQty, decimal meterQty)
    {
        if (meterQty == 0m)
        {
            // 计量库为 0 时不能返回 0——那会把"扫描 1000t vs 计量 0t"
            // 这种 100% 的巨大差异判成"正常"，双库对比正是为了发现这种异常。
            // 返回 null 表示"无法计算偏差率"，由调用方按业务语义处理。
            return null;
        }

        return (scanQty - meterQty) / meterQty * 100m;
    }'''),
], 'DiffGrader 除零语义')

# ============ CompareAppService：适配可空偏差率 + 拒绝异常数据 ============
edit('src/StockYard.Application/Services/CompareAppService.cs', [
    ('''        var diffQty = request.ScanQty - request.MeterQty;
        var diffRate = DiffGrader.CalculateDiffRate(request.ScanQty, request.MeterQty);
        var level = DiffGrader.Grade(diffRate);''',
     '''        // 计量量为 0 而扫描量不为 0：计量秤故障或数据异常，不是有效业务数据。
        // 直接入库会把这条对比写成"无法计算偏差率"，后续无从追溯，
        // 因此在这里明确拒绝。
        if (request.MeterQty == 0m && request.ScanQty > 0m)
        {
            return Result<CompareResultDto>.Fail(
                ApiErrorCodes.ValidationFailed,
                "计量量为 0 而扫描量不为 0，数据异常（可能是计量秤故障），请核实后重新提交。");
        }

        var diffQty = request.ScanQty - request.MeterQty;
        var diffRate = DiffGrader.CalculateDiffRate(request.ScanQty, request.MeterQty);
        var level = DiffGrader.Grade(request.ScanQty, request.MeterQty);'''),
    ('''            diffQty,
            diffRate,
            level,
            trendFlag);''',
     '''            diffQty,
            diffRate ?? 0m,
            level,
            trendFlag);'''),
], 'CompareAppService 适配')
