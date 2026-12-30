using Microsoft.Extensions.Logging;
using StockYard.Application.Common;
using StockYard.Application.Interfaces;
using StockYard.Domain.Entities;
using StockYard.Domain.Enums;
using StockYard.Shared;

namespace StockYard.Application.Services;

/// <summary>
/// 双库对比分析服务（S1.5 补充能力）。
/// </summary>
/// <remarks>
/// <para>计划表 S1.5 的验收标准③④要求「能按归因类型做趋势统计」「连续 3 天同向偏移
/// 能自动标记疑似设备问题」，Sheet5 还要求「待定不允许长期挂账」。原 CompareAppService
/// 只负责单条对比的落库与归因，缺这三个分析视角，故独立出本服务。</para>
/// <para><strong>只读，不写库</strong>：本服务全部基于 inventory_compare 现有记录做统计，
/// 不会臆造扫描量或计量量。计量秤数据源未接通之前，每日对比由人工补算入口
/// POST /api/compare/run 录入，定时任务只做缺口提示，不生成假对比数据。</para>
/// </remarks>
public class CompareAnalyticsService
{
    private readonly ICompareRepository _compareRepository;
    private readonly IStockpileRepository _stockpileRepository;
    private readonly ILogger<CompareAnalyticsService> _logger;

    /// <summary>疑似设备问题要求的最少连续同向天数。</summary>
    private const int ConsecutiveDays = 3;

    /// <summary>参与趋势判定的最小偏差率（%），低于该值视为正常波动。</summary>
    private const decimal TrendMinDiffRate = 2m;

    /// <summary>创建对比分析服务。</summary>
    public CompareAnalyticsService(
        ICompareRepository compareRepository,
        IStockpileRepository stockpileRepository,
        ILogger<CompareAnalyticsService> logger)
    {
        _compareRepository = compareRepository;
        _stockpileRepository = stockpileRepository;
        _logger = logger;
    }

    /// <summary>
    /// 生成窗口内的对比分析总览。
    /// </summary>
    /// <param name="windowDays">统计窗口天数（1~90）。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    public async Task<Result<CompareAnalyticsDto>> AnalyzeAsync(
        int windowDays = 30,
        CancellationToken cancellationToken = default)
    {
        windowDays = windowDays < 1 ? 1 : (windowDays > 90 ? 90 : windowDays);

        var todayUtc = DateTime.Now.Date;
        var fromUtc = todayUtc.AddDays(-(windowDays - 1));
        var toUtc = todayUtc.AddDays(1);

        var records = await _compareRepository.GetByStatPeriodAsync(fromUtc, toUtc, cancellationToken);
        var piles = await _stockpileRepository.ListAsync(cancellationToken);

        var dto = new CompareAnalyticsDto
        {
            WindowDays = windowDays,
            GeneratedAt = DateTime.Now,
            TotalCompared = records.Count,
            TotalDeviated = records.Count(x => x.Level != CompareLevel.Normal)
        };

        // ---------- 1) 按归因类型统计 ----------
        // 口径：窗口内「已登记归因」的全部记录 + 「有偏差但尚未归因」的记录。
        // 不限制为只统计当前仍超阈值的偏差项——现场把问题处理完、级别回落后，
        // 归因成果仍应留在趋势里；否则页面归因分布长期空白，等于抹掉已做的工作。
        // 正常且未归因的记录不计入，避免"未归因"被大量正常数据稀释掉占比。
        var deviated = records.Where(x => x.Level != CompareLevel.Normal).ToList();
        var causeScope = records
            .Where(x => x.CauseType.HasValue || x.Level != CompareLevel.Normal)
            .ToList();
        dto.CauseStats = causeScope
            .GroupBy(x => x.CauseType.HasValue ? (int)x.CauseType.Value : -1)
            .Select(g => new CompareCauseStatDto
            {
                CauseType = g.Key,
                CauseText = DescribeCause(g.Key),
                Count = g.Count(),
                AvgAbsDiffRate = g.Any() ? Math.Round(g.Average(x => Math.Abs(x.DiffRate)), 4) : 0m,
                MaxAbsDiffRate = g.Any() ? Math.Round(g.Max(x => Math.Abs(x.DiffRate)), 4) : 0m,
                Share = causeScope.Count > 0 ? Math.Round((decimal)g.Count() / causeScope.Count, 4) : 0m
            })
            .OrderByDescending(x => x.Count)
            .ThenBy(x => x.CauseType)
            .ToList();

        // ---------- 2) 待归因 / 待定挂账 ----------
        dto.PendingCauses = deviated
            .Where(x => !x.CauseType.HasValue || x.CauseType.Value == CauseType.Undetermined)
            .Select(x => new ComparePendingDto
            {
                Id = x.Id,
                PileNo = x.PileNo,
                StatDate = x.StatDate,
                DiffRate = x.DiffRate,
                Level = (int)x.Level,
                PendingDays = Math.Max(0, (todayUtc - x.StatDate.Date).Days),
                Reason = x.CauseType.HasValue ? "已挂「待定」，需补录真实归因" : "尚未登记归因"
            })
            .OrderByDescending(x => x.PendingDays)
            .ThenByDescending(x => Math.Abs(x.DiffRate))
            .ToList();
        dto.UnassignedCount = dto.PendingCauses.Count;

        // ---------- 3) 连续同向偏移 → 疑似设备问题 ----------
        dto.SuspectedDeviceIssues = DetectPersistentBias(records);

        // ---------- 4) 今日对比缺口 ----------
        var comparedToday = records
            .Where(x => x.StatDate.Date == todayUtc)
            .Select(x => x.PileNo)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        dto.MissingTodayPileNos = piles
            .Select(x => x.PileNo)
            .Where(no => !comparedToday.Contains(no))
            .OrderBy(x => x, StringComparer.Ordinal)
            .ToList();

        // ---------- 5) 每日偏差走势（补齐无数据的日期，保证时间轴连续） ----------
        var byDay = records
            .GroupBy(x => x.StatDate.Date)
            .ToDictionary(g => g.Key, g => g.ToList());
        for (var i = 0; i < windowDays; i++)
        {
            var day = fromUtc.AddDays(i);
            byDay.TryGetValue(day, out var dayItems);
            dayItems ??= new List<InventoryCompare>();
            dto.DailyPoints.Add(new CompareDailyPointDto
            {
                Date = day,
                Count = dayItems.Count,
                AvgAbsDiffRate = dayItems.Count > 0
                    ? Math.Round(dayItems.Average(x => Math.Abs(x.DiffRate)), 4)
                    : 0m,
                SevereCount = dayItems.Count(x => x.Level == CompareLevel.Severe)
            });
        }

        _logger.LogInformation(
            "对比分析完成：窗口 {Days} 天，对比 {Total} 条，偏差 {Deviated} 条，待归因 {Pending} 条，疑似设备问题 {Suspicion} 个，今日缺口 {Missing} 个堆。",
            windowDays, dto.TotalCompared, dto.TotalDeviated, dto.UnassignedCount,
            dto.SuspectedDeviceIssues.Count, dto.MissingTodayPileNos.Count);

        return Result<CompareAnalyticsDto>.Ok(dto);
    }

    /// <summary>
    /// 检测连续同向偏移：按堆逐日取当日最新一条，找最长连续同向且达到警告级别的序列。
    /// </summary>
    private static List<CompareSuspicionDto> DetectPersistentBias(IReadOnlyList<InventoryCompare> records)
    {
        var result = new List<CompareSuspicionDto>();

        foreach (var group in records.GroupBy(x => x.PileNo, StringComparer.OrdinalIgnoreCase))
        {
            // 同一天可能人工补算多次，按当天最后一条为准。
            var byDay = group
                .GroupBy(x => x.StatDate.Date)
                .Select(g => g.OrderByDescending(x => x.Id).First())
                .OrderBy(x => x.StatDate.Date)
                .ToList();

            var best = 0;
            var current = 0;
            int? direction = null;
            decimal maxRate = 0m;
            int? bestDirection = null;

            foreach (var item in byDay)
            {
                if (item.DiffQty == 0m || Math.Abs(item.DiffRate) < TrendMinDiffRate)
                {
                    current = 0;
                    direction = null;
                    continue;
                }

                var sign = Math.Sign(item.DiffQty);
                if (direction.HasValue && direction.Value == sign)
                {
                    current++;
                }
                else
                {
                    current = 1;
                    direction = sign;
                }

                if (current > best)
                {
                    best = current;
                    bestDirection = sign;
                    maxRate = Math.Abs(item.DiffRate);
                }
                else if (current == best && best > 0)
                {
                    maxRate = Math.Max(maxRate, Math.Abs(item.DiffRate));
                }
            }

            if (best < ConsecutiveDays)
            {
                continue;
            }

            result.Add(new CompareSuspicionDto
            {
                PileNo = group.Key,
                ConsecutiveDays = best,
                Direction = bestDirection > 0 ? "扫描偏高" : "扫描偏低",
                MaxAbsDiffRate = Math.Round(maxRate, 4),
                Hint = "连续同向偏移多为计量秤漂移或扫描标定偏差，建议先核查设备，不要直接调整作业参数。"
            });
        }

        return result
            .OrderByDescending(x => x.ConsecutiveDays)
            .ThenByDescending(x => x.MaxAbsDiffRate)
            .ToList();
    }

    /// <summary>归因类型数值转中文。</summary>
    private static string DescribeCause(int value)
    {
        return value switch
        {
            -1 => "未归因",
            (int)CauseType.ScaleDrift => "计量秤漂移",
            (int)CauseType.ScanCalibrationBias => "扫描标定偏差",
            (int)CauseType.BeltWeighError => "皮带称重误差",
            (int)CauseType.ManualEntryError => "人工录入错误",
            (int)CauseType.ActualMixing => "实际混料",
            (int)CauseType.Undetermined => "待定",
            _ => "其它"
        };
    }
}
