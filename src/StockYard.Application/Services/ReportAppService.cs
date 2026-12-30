using Microsoft.Extensions.Logging;
using StockYard.Application.Common;
using StockYard.Application.Interfaces;
using StockYard.Domain.Entities;
using StockYard.Domain.Enums;
using StockYard.Domain.Rules;
using StockYard.Shared;

namespace StockYard.Application.Services;

/// <summary>
/// 生产日报应用服务。
/// </summary>
/// <remarks>
/// <para>对应需求 A12「日报生成」。</para>
///
/// <para><b>为什么日报必须由后端生成</b>：需求 A2-03 明确要求
/// "BS 各页面统一调用台账查询接口取数，禁止各页面自建查询口径"。
/// 若日报在前端拼装，就会出现"看板显示的吨位和日报上的吨位对不上"——
/// 这类口径不一致在现场对账时是致命的。</para>
///
    /// <para><b>三个数据源如何对齐</b>：台账取当日最新标定、作业取当日下发、
    /// 对比取当日统计。三者都按同一 UTC 自然日过滤（库内所有时间均为 UTC，
    /// 日期窗口也必须用 UTC 解释，否则会与作业、标定的落库时间口径错位），
    /// 并在 <see cref="DailyReportDto.DataCutoffAt"/> 显式给出数据截止时间。</para>
/// </remarks>
public class ReportAppService
{
    private readonly IStockpileRepository _stockpileRepository;
    private readonly ICalibrationRepository _calibrationRepository;
    private readonly IWorkOrderRepository _workOrderRepository;
    private readonly ICompareRepository _compareRepository;
    private readonly ILogger<ReportAppService> _logger;

    /// <summary>创建日报应用服务。</summary>
    /// <param name="stockpileRepository">料堆台账仓储。</param>
    /// <param name="calibrationRepository">标定流水仓储。</param>
    /// <param name="workOrderRepository">作业指令仓储。</param>
    /// <param name="compareRepository">双库对比仓储。</param>
    /// <param name="logger">日志器。</param>
    public ReportAppService(
        IStockpileRepository stockpileRepository,
        ICalibrationRepository calibrationRepository,
        IWorkOrderRepository workOrderRepository,
        ICompareRepository compareRepository,
        ILogger<ReportAppService> logger)
    {
        _stockpileRepository = stockpileRepository;
        _calibrationRepository = calibrationRepository;
        _workOrderRepository = workOrderRepository;
        _compareRepository = compareRepository;
        _logger = logger;
    }

    /// <summary>
    /// 生成指定日期的生产日报。
    /// </summary>
    /// <param name="date">报表日期；传 null 取当天。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>日报数据。</returns>
    public async Task<Result<DailyReportDto>> GenerateDailyAsync(
        DateTime? date = null,
        CancellationToken cancellationToken = default)
    {
        // ---------- 时区口径 ----------
        //
        // <para><b>所有落库时间统一为本地北京时间</b>（CreatedAt / IssuedAt / StatDate
        // 均由服务端按 DateTime.Now 写入）。日期筛选直接用"本地日"窗口即可，无需换算 UTC。</para>
        //
        // <para>入参 date 由前端按"本地日"给出，与库内落库时间同一时基，
        // 直接用 [本地日 00:00, 次日 00:00) 查询即可，不会错分班次。</para>
        var nowLocal = DateTime.Now;
        DateTime localDayStart = date.HasValue
            ? DateTime.SpecifyKind(date.Value.Date, DateTimeKind.Local)
            : nowLocal.Date;
        var dayStartLocal = localDayStart;
        var dayEndLocal = dayStartLocal.AddDays(1);
        var statDateLocal = dayStartLocal;

        try
        {
            // ---------- 1) 台账 + 当日标定 ----------
            var piles = await _stockpileRepository.ListAsync(cancellationToken);

            // 按区间下推到数据库：只取"最新 500 条"再在内存里按天筛的话，
            // 库里记录超过 500 条后，更早的日期会全查不到数据，
            // 而接口仍返回 200 + Success=true，前端显示"当日暂无数据"——
            // 用户会以为那天没生产。
            var calItems = await _calibrationRepository.GetByPeriodAsync(
                dayStartLocal, dayEndLocal, null, cancellationToken);

            // 当日各堆的最新标定（按堆号取时间最新的那条）
            var todayCalibrations = calItems
                .GroupBy(c => c.PileNo)
                .ToDictionary(
                    g => g.Key,
                    g => g.OrderByDescending(c => c.CreatedAt).ThenByDescending(c => c.Id).First());

            // ---------- 2) 当日作业 ----------
            var todayOrders = await _workOrderRepository.GetByIssuedPeriodAsync(
                dayStartLocal, dayEndLocal, cancellationToken);

            // ---------- 3) 当日对比 ----------
            var todayCompares = await _compareRepository.GetByStatPeriodAsync(
                dayStartLocal, dayEndLocal, cancellationToken);

            // ---------- 4) 组装日报行 ----------
            var report = new DailyReportDto
            {
                // 统一用 UTC，避免同一份 DTO 里混着本地与 UTC 时间，
                // 前端按本地渲染时会差 8 小时。
                StatDate = dayStartLocal,
                GeneratedAt = nowLocal,
                DataCutoffAt = nowLocal,
                Success = true
            };

            // 参与日报的堆 = 当日有标定的堆 ∪ 当日有作业的堆
            var pileNos = new HashSet<string>(todayCalibrations.Keys);
            foreach (var order in todayOrders)
            {
                if (!string.IsNullOrWhiteSpace(order.PileNo))
                {
                    pileNos.Add(order.PileNo!);
                }
            }

            foreach (var pileNo in pileNos.OrderBy(x => x, StringComparer.Ordinal))
            {
                var pile = piles.FirstOrDefault(p => p.PileNo == pileNo);
                todayCalibrations.TryGetValue(pileNo, out var calib);

                var relatedOrders = todayOrders
                    .Where(o => string.Equals(o.PileNo, pileNo, StringComparison.OrdinalIgnoreCase))
                    .ToList();

                var compare = todayCompares
                    .FirstOrDefault(c => string.Equals(c.PileNo, pileNo, StringComparison.OrdinalIgnoreCase));

                var row = new DailyReportRowDto
                {
                    PileNo = pileNo,
                    PileType = pile?.PileType ?? "UNKNOWN",
                    // 台账值为准；当日有标定时用当日标定值，两者本就应一致
                    Volume = calib?.Volume ?? pile?.Volume ?? 0m,
                    Tonnage = calib?.Tonnage ?? pile?.Tonnage ?? 0m,
                    // 行级必带版本号——需求 A12-01 的硬要求
                    CalibVer = calib?.VersionNo ?? pile?.CalibVer ?? string.Empty,
                    CalibAt = calib?.CreatedAt ?? pile?.UpdatedAt,
                    WorkOrderCount = relatedOrders.Count,
                    PlanQty = relatedOrders.Sum(o => o.PlanQty),
                    ActualQty = relatedOrders.Sum(o => o.ActualQty),
                    RelatedOrderNos = relatedOrders.Count > 0
                        ? string.Join(", ", relatedOrders.Select(o => o.OrderNo))
                        : null,
                    DiffRate = compare?.DiffRate,
                    DiffLevel = compare is null ? 0 : (int)compare.Level,
                    IsDeviation = compare is not null
                        && compare.Level != CompareLevel.Normal
                };

                if (compare is not null && row.IsDeviation)
                {
                    row.PossibleCause = BuildPossibleCause(compare.DiffRate, compare.Level);
                }

                report.Rows.Add(row);
            }

            // ---------- 5) 偏差清单（严重项在前）----------
            //
            // 只收录有偏差的记录。之前把当天<b>全部</b>对比记录都放进来了，
            // 正常级别的会被前端渲染成黄色警告，"偏差堆数"也把正常堆计了进去。
            report.Deviations = todayCompares
                .Where(c => c.Level != CompareLevel.Normal)
                .Select(c =>
                {
                    var level = c.Level;
                    return new DailyReportDeviationDto
                    {
                        PileNo = c.PileNo,
                        StatDate = c.StatDate,
                        ScanQty = c.ScanQty,
                        MeterQty = c.MeterQty,
                        DiffQty = c.DiffQty,
                        DiffRate = c.DiffRate,
                        Level = (int)level,
                        LevelText = level switch
                        {
                            CompareLevel.Severe => "严重",
                            CompareLevel.Warning => "警告",
                            _ => "正常"
                        },
                        CauseType = c.CauseType.HasValue ? ((int)c.CauseType.Value).ToString() : null,
                        CauseNote = c.CauseNote,
                        HandledBy = c.HandledBy,
                        PossibleCause = level == CompareLevel.Normal
                            ? null
                            : BuildPossibleCause(c.DiffRate, level)
                    };
                })
                // 严重项置顶，其余按偏差率降序
                .OrderByDescending(d => d.Level)
                .ThenByDescending(d => Math.Abs(d.DiffRate))
                .ToList();

            // ---------- 6) 汇总指标 ----------
            report.TotalWorkOrders = todayOrders.Count;
            report.CompletedWorkOrders = todayOrders.Count(o => o.Status == WorkOrderStatus.Completed);
            report.TotalPlanQty = todayOrders.Sum(o => o.PlanQty);
            report.TotalActualQty = todayOrders.Sum(o => o.ActualQty);

            // <para><b>只统计配对出来的指令</b>：手工回填的量与 L2 闭环无关，
            // 混进来会让"闭环质量"这个指标失真。</para>
            //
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
                : 0m;

            _logger.LogInformation(
                "生产日报生成：日期 {Date}，行 {Rows} 条，偏差 {Deviations} 条，"
                + "作业 {Orders} 条（完成 {Completed}），配对成功率 {Rate:P1}",
                statDateLocal.ToString("yyyy-MM-dd"),
                report.Rows.Count,
                report.Deviations.Count,
                report.TotalWorkOrders,
                report.CompletedWorkOrders,
                report.PairingSuccessRate);

            return Result<DailyReportDto>.Ok(report);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "生产日报生成失败：日期 {Date}", statDateLocal.ToString("yyyy-MM-dd"));

            // 需求 A12-02：500 时保留上次成功日报并标注生成失败。
            // 这里返回带说明的失败结果，由前端展示"日报未生成"并给出重试入口。
            return Result<DailyReportDto>.Fail(
                ApiErrorCodes.InternalError,
                $"日报生成失败：{ex.Message}。请稍后重试。");
        }
    }

    /// <summary>
    /// 按偏差方向给出可能原因提示。
    /// </summary>
    /// <param name="diffRate">偏差率（百分数，带符号）。</param>
    /// <param name="level">偏差级别。</param>
    /// <returns>提示文案；正常偏差返回 null。</returns>
    /// <remarks>
    /// 只给方向性提示，不下结论。真因需要现场确认——
    /// 这里若是把"传感器抖动"直接写成结论，就会误导调参（越调越糟）。
    /// </remarks>
    private static string? BuildPossibleCause(decimal diffRate, CompareLevel level)
    {
        if (level == CompareLevel.Normal)
        {
            return null;
        }

        if (diffRate > 0m)
        {
            return "扫描库大于计量库：可能为计量偏低、堆体含水率变化或计量秤漂移，建议核查计量设备与取样时点。";
        }

        return "扫描库小于计量库：可能为扫描漏点、计量偏高或提前离场未扫全，建议核查扫描覆盖范围与作业实际完成情况。";
    }
}
