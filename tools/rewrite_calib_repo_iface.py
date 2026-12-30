#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""整块重写 ICalibrationRepository，保证 XML 注释与签名严格对应"""
import io, os, re

P = r'C:\Users\StevenXu\WorkBuddy\2026-10-12-14-44\outputs\StockYardPlatform\src\StockYard.Application\Interfaces\IRepositories.cs'

BLOCK = '''public interface ICalibrationRepository
{
    /// <summary>新增一条标定流水（只增）。</summary>
    /// <param name="record">标定流水实体。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>新增记录的主键。</returns>
    Task<long> AddAsync(CalibrationRecord record, CancellationToken cancellationToken = default);

    /// <summary>按主键查询。</summary>
    /// <param name="id">主键。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>标定流水；不存在时返回 null。</returns>
    Task<CalibrationRecord?> GetByIdAsync(long id, CancellationToken cancellationToken = default);

    /// <summary>按料堆编号与版本号查询。</summary>
    /// <param name="pileNo">料堆编号。</param>
    /// <param name="versionNo">版本号。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>标定流水；不存在时返回 null。</returns>
    Task<CalibrationRecord?> GetByVersionAsync(string pileNo, string versionNo, CancellationToken cancellationToken = default);

    /// <summary>查询某时间区间内的标定记录（按时间倒序）。</summary>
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

    /// <summary>查询某料堆在指定时刻之前的最新一条标定记录。</summary>
    /// <param name="pileNo">料堆编号。</param>
    /// <param name="before">时间上界（不含），用于取"上一次标定"。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>最新一条记录；无则返回 null。</returns>
    /// <remarks>
    /// 指令-反馈配对（需求 S3.2.3）需要算标定增量，
    /// 而增量 = 本次标定量 - 上一次标定量，所以必须能取到"上一次"。
    /// </remarks>
    Task<CalibrationRecord?> GetLatestBeforeAsync(
        string pileNo,
        DateTime before,
        CancellationToken cancellationToken = default);

    /// <summary>查询某料堆当日已有的最大版本序号。</summary>
    /// <param name="pileNo">料堆编号。</param>
    /// <param name="date">日期。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>最大序号；无记录时返回 0。</returns>
    Task<int> GetMaxSequenceOfDayAsync(string pileNo, DateTime date, CancellationToken cancellationToken = default);

    /// <summary>分页查询标定历史。</summary>
    /// <param name="pileNo">料堆编号，为空则查询全部。</param>
    /// <param name="page">页码（从 1 开始）。</param>
    /// <param name="pageSize">每页条数。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>分页结果。</returns>
    Task<(List<CalibrationRecord> Items, long Total)> PagedAsync(
        string? pileNo,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);
}'''

s = io.open(P, encoding='utf-8').read()

# 定位 ICalibrationRepository 块：从 "public interface ICalibrationRepository" 到其后的第一个 "}"
start = s.index('public interface ICalibrationRepository')
# 找配对的结束大括号（按层级计数）
i = s.index('{', start)
depth = 0
for j in range(i, len(s)):
    if s[j] == '{':
        depth += 1
    elif s[j] == '}':
        depth -= 1
        if depth == 0:
            end = j + 1
            break

s = s[:start] + BLOCK + s[end:]
io.open(P, 'w', encoding='utf-8').write(s)
print('✓ ICalibrationRepository 已整块重写')
