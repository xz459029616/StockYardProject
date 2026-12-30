#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""实现三个仓储的区间查询方法"""
import io, os

ROOT = r'C:\Users\StevenXu\WorkBuddy\2026-10-12-14-44\outputs\StockYardPlatform'


def edit(rel, pairs, label):
    p = os.path.join(ROOT, rel.replace('/', os.sep))
    s = io.open(p, encoding='utf-8').read()
    hits = 0
    for a, b in pairs:
        if a in s:
            s = s.replace(a, b, 1); hits += 1
        else:
            print(f'    ! 未匹配：{a[:70]}')
    io.open(p, 'w', encoding='utf-8').write(s)
    print(f'  ✓ {label}（{hits}/{len(pairs)}）')


# ============ CalibrationRepository ============
edit('src/StockYard.Infrastructure/Persistence/Repositories/CalibrationRepository.cs', [
    ('''    /// <inheritdoc />
    public async Task<CalibrationRecord?> GetLatestBeforeAsync(''',
     '''    /// <inheritdoc />
    public async Task<List<CalibrationRecord>> GetByPeriodAsync(
        DateTime fromUtc,
        DateTime toUtc,
        string? pileNo = null,
        CancellationToken cancellationToken = default)
    {
        // 日报按日汇总时把过滤下推到数据库，避免"取最新 N 条再在内存里筛"
        // 导致历史日期查不到数据。
        var query = _dbContext.CalibrationRecords.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(pileNo))
        {
            query = query.Where(x => x.PileNo == pileNo);
        }

        return await query
            .Where(x => x.CreatedAt >= fromUtc && x.CreatedAt < toUtc)
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<CalibrationRecord?> GetLatestBeforeAsync('''),
], 'CalibrationRepository.GetByPeriodAsync')

# ============ WorkOrderRepository ============
edit('src/StockYard.Infrastructure/Persistence/Repositories/WorkOrderRepository.cs', [
    ('''    /// <inheritdoc />
    public async Task<List<WorkOrder>> GetOpenByPileAsync(''',
     '''    /// <inheritdoc />
    public async Task<List<WorkOrder>> GetByIssuedPeriodAsync(
        DateTime fromUtc,
        DateTime toUtc,
        CancellationToken cancellationToken = default)
    {
        // 日报按日汇总用：把时间过滤下推到数据库，
        // 否则只能取"最新 N 条"再在内存里筛，历史日期会查不到。
        return await _dbContext.WorkOrders
            .AsNoTracking()
            .Where(x => x.IssuedAt >= fromUtc && x.IssuedAt < toUtc)
            .OrderByDescending(x => x.IssuedAt)
            .ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<List<WorkOrder>> GetOpenByPileAsync('''),
], 'WorkOrderRepository.GetByIssuedPeriodAsync')

# ============ CompareRepository ============
edit('src/StockYard.Infrastructure/Persistence/Repositories/CompareRepository.cs', [
    ('''    /// <summary>查询某料堆最近 N 条对比记录（按时间倒序），用于趋势判定。</summary>''',
     '''    /// <inheritdoc />
    public async Task<List<InventoryCompare>> GetByStatPeriodAsync(
        DateTime fromUtc,
        DateTime toUtc,
        CancellationToken cancellationToken = default)
    {
        // 日报按日汇总用：过滤下推到数据库。
        return await _dbContext.InventoryCompares
            .AsNoTracking()
            .Where(x => x.StatDate >= fromUtc && x.StatDate < toUtc)
            .OrderByDescending(x => x.StatDate)
            .ToListAsync(cancellationToken);
    }

    /// <summary>查询某料堆最近 N 条对比记录（按时间倒序），用于趋势判定。</summary>'''),
], 'CompareRepository.GetByStatPeriodAsync')
