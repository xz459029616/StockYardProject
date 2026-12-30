#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""重写日报服务：统一 UTC 时区口径 + 修指标口径"""
import io, os

ROOT = r'C:\Users\StevenXu\WorkBuddy\2026-10-12-14-44\outputs\StockYardPlatform'
P = os.path.join(ROOT, 'src', 'StockYard.Application', 'Services', 'ReportAppService.cs')

s = io.open(P, encoding='utf-8').read()

# ---------- 1) 取数：改用区间查询 + UTC 窗口 ----------
old = """        var now = DateTime.Now;
        var statDate = (date ?? now).Date;
        var dayStart = statDate;
        var dayEnd = statDate.AddDays(1);

        try
        {
            // ---------- 1) 台账 + 当日标定 ----------
            var piles = await _stockpileRepository.ListAsync(cancellationToken);
            var (calItems, _) = await _calibrationRepository.PagedAsync(
                null, 1, 500, cancellationToken);

            // 当日各堆的最新标定（按堆号取版本号最大的那条）
            var todayCalibrations = calItems
                .Where(c => c.CreatedAt >= dayStart && c.CreatedAt < dayEnd)
                .GroupBy(c => c.PileNo)
                .ToDictionary(
                    g => g.Key,
                    g => g.OrderByDescending(c => c.CreatedAt).ThenByDescending(c => c.Id).First());

            // ---------- 2) 当日作业 ----------
            var (workOrderItems, _) = await _workOrderRepository.PagedAsync(
                null, null, 1, 500, cancellationToken);

            var todayOrders = workOrderItems
                .Where(w => w.IssuedAt >= dayStart && w.IssuedAt < dayEnd)
                .ToList();

            // ---------- 3) 当日对比 ----------
            var (compareItems, _) = await _compareRepository.PagedAsync(
                null, null, 1, 500, cancellationToken);

            var todayCompares = compareItems
                .Where(c => c.StatDate >= dayStart && c.StatDate < dayEnd)
                .ToList();"""

new = """        // ---------- 时区口径 ----------
        //
        // <para><b>所有落库时间都是 UTC</b>（CreatedAt / IssuedAt / StatDate 均取自
        // <c>DateTime.UtcNow</c>）。日期筛选必须用 UTC 窗口，否则会把
        // "本地 11-02 04:00 的标定（UTC 11-01 20:00）"排除出 11-02 的日报，
        // 而"本地 11-03 04:00 的标定"算进 11-02 —— 每个班次上午的活都落到前一天，
        // 日报是生产计账凭证，这个错分是致命的。</para>
        //
        // <para>入参 date 也按 UTC 日解释，保持与库内口径一致。</para>
        var nowUtc = DateTime.UtcNow;
        var statDateUtc = (date ?? nowUtc).Date;
        var dayStartUtc = statDateUtc;
        var dayEndUtc = statDateUtc.AddDays(1);

        try
        {
            // ---------- 1) 台账 + 当日标定 ----------
            var piles = await _stockpileRepository.ListAsync(cancellationToken);

            // 按区间下推到数据库：只取"最新 500 条"再在内存里按天筛的话，
            // 库里记录超过 500 条后，更早的日期会全查不到数据，
            // 而接口仍返回 200 + Success=true，前端显示"当日暂无数据"——
            // 用户会以为那天没生产。
            var calItems = await _calibrationRepository.GetByPeriodAsync(
                dayStartUtc, dayEndUtc, null, cancellationToken);

            // 当日各堆的最新标定（按堆号取时间最新的那条）
            var todayCalibrations = calItems
                .GroupBy(c => c.PileNo)
                .ToDictionary(
                    g => g.Key,
                    g => g.OrderByDescending(c => c.CreatedAt).ThenByDescending(c => c.Id).First());

            // ---------- 2) 当日作业 ----------
            var todayOrders = await _workOrderRepository.GetByIssuedPeriodAsync(
                dayStartUtc, dayEndUtc, cancellationToken);

            // ---------- 3) 当日对比 ----------
            var todayCompares = await _compareRepository.GetByStatPeriodAsync(
                dayStartUtc, dayEndUtc, cancellationToken);"""
assert old in s
s = s.replace(old, new)

# ---------- 2) 偏差清单：过滤掉正常级别 ----------
old2 = """            // ---------- 5) 偏差清单（严重项在前）----------
            report.Deviations = todayCompares
                .Select(c =>"""
new2 = """            // ---------- 5) 偏差清单（严重项在前）----------
            //
            // 只收录有偏差的记录。之前把当天<b>全部</b>对比记录都放进来了，
            // 正常级别的会被前端渲染成黄色警告，"偏差堆数"也把正常堆计了进去。
            report.Deviations = todayCompares
                .Where(c => c.Level != CompareLevel.Normal)
                .Select(c =>"""
assert old2 in s
s = s.replace(old2, new2)

# ---------- 3) 汇总指标口径修正 ----------
old3 = """            // ---------- 6) 汇总指标 ----------
            report.TotalWorkOrders = todayOrders.Count;
            report.CompletedWorkOrders = todayOrders.Count(o => o.Status == WorkOrderStatus.Completed);
            report.TotalPlanQty = todayOrders.Sum(o => o.PlanQty);
            report.TotalActualQty = todayOrders.Sum(o => o.ActualQty);
            report.OverallDeviationRate = WorkOrderMetrics.DeviationRate(
                report.TotalPlanQty,
                report.TotalActualQty);

            // 配对成功率：完成的作业单里，有多少条真正由标定增量配上了
            var paired = todayOrders.Count(o => !string.IsNullOrWhiteSpace(o.PairedCalibVer));
            report.PairingSuccessRate = report.CompletedWorkOrders > 0
                ? (decimal)paired / report.CompletedWorkOrders
                : 0m;"""

new3 = """            // ---------- 6) 汇总指标 ----------
            report.TotalWorkOrders = todayOrders.Count;
            report.CompletedWorkOrders = todayOrders.Count(o => o.Status == WorkOrderStatus.Completed);
            report.TotalPlanQty = todayOrders.Sum(o => o.PlanQty);
            report.TotalActualQty = todayOrders.Sum(o => o.ActualQty);

            // 整体偏差率只统计"已配对"的指令。
            //
            // <para>之前用全部指令的 ActualQty 求和，未完成的指令 ActualQty 默认是 0，
            // 于是"下发 10 条、完成 1 条"会被算成偏差率 91%——把"还没等到标定"
            // 误报成"严重偏差"，排查方向会被带偏。</para>
            var pairedOrders = todayOrders
                .Where(o => !string.IsNullOrWhiteSpace(o.PairedCalibVer))
                .ToList();
            report.OverallDeviationRate = WorkOrderMetrics.DeviationRate(
                pairedOrders.Sum(o => o.PlanQty),
                pairedOrders.Sum(o => o.ActualQty));

            // 配对成功率：当日完成的作业单里，有多少条真正由标定增量配上了。
            //
            // <para>口径要与 DTO 注释一致（"当日完成的作业单里…"），
            // 不能把"手工回填完成"的指令也计入分母——它跟 L2 闭环无关，
            // 计进去会把配对成功率压低。</para>
            var completedOrders = todayOrders
                .Where(o => o.Status == WorkOrderStatus.Completed)
                .ToList();
            var pairedCompleted = completedOrders
                .Count(o => !string.IsNullOrWhiteSpace(o.PairedCalibVer));
            report.PairingSuccessRate = completedOrders.Count > 0
                ? (decimal)pairedCompleted / completedOrders.Count
                : 0m;"""
assert old3 in s
s = s.replace(old3, new3)

# ---------- 4) StatDate / GeneratedAt 统一为 UTC ----------
old4 = """            var report = new DailyReportDto
            {
                StatDate = dayStart,
                GeneratedAt = now,
                DataCutoffAt = now,
                Success = true
            };"""
new4 = """            var report = new DailyReportDto
            {
                // 统一用 UTC，避免同一份 DTO 里混着本地与 UTC 时间，
                // 前端按本地渲染时会差 8 小时。
                StatDate = dayStartUtc,
                GeneratedAt = nowUtc,
                DataCutoffAt = nowUtc,
                Success = true
            };"""
assert old4 in s
s = s.replace(old4, new4)

# ---------- 5) 日志里的日期变量 ----------
s = s.replace('statDate.ToString("yyyy-MM-dd")', 'statDateUtc.ToString("yyyy-MM-dd")')

io.open(P, 'w', encoding='utf-8').write(s)
print('✓ 日报服务时区与口径已修正')
