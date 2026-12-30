#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
修复日报的时区错分与口径问题：

S4/I2  时区混用 → 统一用 UTC 日窗口
    场景：本地 11-02 04:00 的标定（UTC 11-01 20:00）被排除出 11-02 日报，
          本地 11-03 04:00 的标定被算进 11-02 日报。每个班次上午的活都落到前一天。

I2     只取前 500 条 → 按日期过滤下沉到仓储，避免历史日期查不到
I8     偏差清单混入正常级别 → 过滤
I9     整体偏差率把未配对指令按实际量 0 计入 → 只算已配对的
I1     配对成功率口径 → 改为"当日完成的作业单里由标定增量配上的比例"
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


# ============ 仓储接口：加按日期区间查询 ============
edit('src/StockYard.Application/Interfaces/IRepositories.cs', [
    # 标定
    ('''    /// <summary>查询某料堆在指定时刻之前的最新一条标定记录。</summary>''',
     '''    /// <summary>查询某时间区间内的标定记录（按时间倒序）。</summary>
    /// <param name="fromUtc">起始时间（UTC，含）。</param>
    /// <param name="toUtc">结束时间（UTC，不含）。</param>
    /// <param name="pileNo">料堆编号；为空表示不限。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>区间内的标定记录。</returns>
    /// <remarks>
    /// 日报按日汇总时用它把过滤下推到数据库——否则只能取"最新 N 条"再在内存里按天筛，
    /// 历史日期会查不到数据（库里超过 N 条记录后，更早的日期全为空）。
    /// </remarks>
    Task<List<CalibrationRecord>> GetByPeriodAsync(
        DateTime fromUtc,
        DateTime toUtc,
        string? pileNo = null,
        CancellationToken cancellationToken = default);

    /// <summary>查询某料堆在指定时刻之前的最新一条标定记录。</summary>'''),
    # 作业
    ('''    /// <summary>
    /// 查询某料堆下处于待执行/执行中、且下发时间早于指定时刻的指令。''',
     '''    /// <summary>查询某时间区间内下发的作业指令。</summary>
    /// <param name="fromUtc">起始时间（UTC，含）。</param>
    /// <param name="toUtc">结束时间（UTC，不含）。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>区间内的作业指令。</returns>
    /// <remarks>日报按日汇总用，避免"只取最新 N 条"导致历史日期查不到。</remarks>
    Task<List<WorkOrder>> GetByIssuedPeriodAsync(
        DateTime fromUtc,
        DateTime toUtc,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// 查询某料堆下处于待执行/执行中、且下发时间早于指定时刻的指令。'''),
    # 对比
    ('''    /// <summary>查询某料堆最近 N 条对比记录（按时间倒序），用于趋势判定。</summary>''',
     '''    /// <summary>查询某统计日期区间内的对比记录。</summary>
    /// <param name="fromUtc">起始日期（UTC，含）。</param>
    /// <param name="toUtc">结束日期（UTC，不含）。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>区间内的对比记录。</returns>
    /// <remarks>日报按日汇总用。</remarks>
    Task<List<InventoryCompare>> GetByStatPeriodAsync(
        DateTime fromUtc,
        DateTime toUtc,
        CancellationToken cancellationToken = default);

    /// <summary>查询某料堆最近 N 条对比记录（按时间倒序），用于趋势判定。</summary>'''),
], '仓储接口加区间查询')
