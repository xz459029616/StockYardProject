using Microsoft.AspNetCore.SignalR;
using StockYard.Application.Services;

namespace StockYard.Api.Jobs;

/// <summary>
/// 台账定时任务后台服务。
/// </summary>
/// <remarks>
/// <para><strong>为什么不用 Hangfire？</strong>本项目的定时需求只有三类（每日对比巡检、
/// 日报生成、预警巡检），都是简单的周期执行。用 .NET 8 内置的 <see cref="BackgroundService"/>
/// 加定时器即可满足，省去一个外部依赖及其版本兼容成本。</para>
/// <para><strong>每日对比数据流</strong>：双库对比需要「3D 扫描库存」和「计量秤库存」两侧数据。
/// 计量秤实时接口（前期准备 P5 / S1.31）接入前，旧实现用空的 CompareRequestDto 调用对比接口，
/// 必然被 CompareAppService 以"料堆编号不能为空"拒绝——每天 00:30 形同虚设。
/// 现在由 <see cref="AutoCompareAppService"/> 在 00:30 先从 stockpile（扫描）与 meter_stock（计量秤）
/// 两路自动对齐并落库，再巡检当日对比缺口、待归因挂账与连续同向偏移；
/// 无有效计量数据的堆跳过并在日志中列出，绝不造假数据。</para>
/// <para><strong>执行策略</strong>：任务之间串行执行，避免数据库并发压力；
/// 单次失败只记录日志，不中断后续周期。</para>
/// </remarks>
public sealed class LedgerJobService : BackgroundService
{
    /// <summary>每日对比巡检的执行时刻（本地时:分）。</summary>
    private const int CompareJobHour = 0;
    private const int CompareJobMinute = 30;

    /// <summary>每日日报预生成的执行时刻（本地时:分）。</summary>
    private const int ReportJobHour = 1;
    private const int ReportJobMinute = 0;

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<LedgerJobService> _logger;

    /// <summary>构造定时任务服务。</summary>
    public LedgerJobService(
        IServiceScopeFactory scopeFactory,
        ILogger<LedgerJobService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    /// <inheritdoc />
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("台账定时任务服务已启动。");

        // 失败降频：数据库不可用时，5 分钟一次的重试会刷满日志且无意义。
        var consecutiveFailures = 0;

        while (!stoppingToken.IsCancellationRequested)
        {
            var failed = false;

            try
            {
                await RunDailyCompareInspectionAsync(stoppingToken);
                await RunDailyReportAsync(stoppingToken);
                await RunMaterialAlertRefreshAsync(stoppingToken);
                await RunSmartAdviceRefreshAsync(stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                failed = true;
                consecutiveFailures++;
                if (consecutiveFailures == 1 || (consecutiveFailures & (consecutiveFailures - 1)) == 0)
                {
                    _logger.LogError(ex, "台账定时任务执行异常（连续第 {Count} 次）。", consecutiveFailures);
                }
                else
                {
                    _logger.LogWarning("台账定时任务执行异常（连续第 {Count} 次），稍后重试。", consecutiveFailures);
                }
            }

            if (!failed)
            {
                consecutiveFailures = 0;
            }

            var delay = TimeSpan.FromMinutes(failed
                ? Math.Min(5 * Math.Pow(2, Math.Min(consecutiveFailures, 3)), 30)
                : 5);

            try
            {
                await Task.Delay(delay, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }

        _logger.LogInformation("台账定时任务服务已停止。");
    }

    /// <summary>
    /// 每日对比巡检：只做缺口与挂账检查，不写入任何对比数据。
    /// </summary>
    private async Task RunDailyCompareInspectionAsync(CancellationToken cancellationToken)
    {
        var now = DateTime.Now;
        if (now.Hour != CompareJobHour || now.Minute != CompareJobMinute)
        {
            return;
        }

        using var scope = _scopeFactory.CreateScope();

        // 先接通真实数据：把第一路（3D扫描台账）与第二路（计量秤）按统计时点对齐，
        // 自动生成昨日双库对比并落库。计量秤接口（P5/S1.31）接入前这里只能巡检不写库，
        // 现在两路数据源都已就绪，定时任务从"只巡检"升级为"先对比再巡检"。
        var autoCompare = scope.ServiceProvider.GetRequiredService<AutoCompareAppService>();
        var statDate = DateTime.Today.AddDays(-1);
        var cutoffAt = statDate.AddDays(1).AddMilliseconds(-1);
        var autoResult = await autoCompare.RunAsync(statDate, cutoffAt, cancellationToken: cancellationToken);
        if (autoResult.Success && autoResult.Data is not null)
        {
            _logger.LogInformation(
                "自动双库对比（统计日 {StatDate:yyyy-MM-dd}）：总堆 {Total}，成功 {Compared}，"
                + "无计量 {NoMeter}，无扫描 {NoScan}，已对比 {Already}，失败 {Failed}。",
                autoResult.Data.StatDate, autoResult.Data.TotalPiles, autoResult.Data.Compared.Count,
                autoResult.Data.SkippedNoMeterData.Count, autoResult.Data.SkippedNoScanData.Count,
                autoResult.Data.SkippedAlreadyCompared.Count, autoResult.Data.Failed.Count);
        }
        else
        {
            _logger.LogWarning(
                "自动双库对比未成功：{Code} {Message}", autoResult.Code, autoResult.Message);
        }

        var analytics = scope.ServiceProvider.GetRequiredService<CompareAnalyticsService>();
        var result = await analytics.AnalyzeAsync(30, cancellationToken);
        if (!result.Success || result.Data is null)
        {
            _logger.LogWarning("每日对比巡检未成功：{Code} {Message}", result.Code, result.Message);
            return;
        }

        var data = result.Data;
        _logger.LogInformation(
            "每日对比巡检：窗口 {Days} 天，对比 {Total} 条，待归因 {Pending} 条，"
            + "疑似设备问题 {Suspicion} 个，今日未对比堆 {Missing} 个（{Piles}）。",
            data.WindowDays, data.TotalCompared, data.UnassignedCount,
            data.SuspectedDeviceIssues.Count, data.MissingTodayPileNos.Count,
            string.Join(", ", data.MissingTodayPileNos));

        foreach (var item in data.SuspectedDeviceIssues)
        {
            _logger.LogWarning(
                "疑似设备问题：堆 {PileNo} 连续 {Days} 天{Direction}，最大偏差率 {Rate}%。{Hint}",
                item.PileNo, item.ConsecutiveDays, item.Direction, item.MaxAbsDiffRate, item.Hint);
        }
    }

    /// <summary>
    /// 每日日报预生成：触发一次聚合并记录结果，保证次日打开日报页时口径已核对。
    /// </summary>
    private async Task RunDailyReportAsync(CancellationToken cancellationToken)
    {
        var now = DateTime.Now;
        if (now.Hour != ReportJobHour || now.Minute != ReportJobMinute)
        {
            return;
        }

        using var scope = _scopeFactory.CreateScope();
        var reportService = scope.ServiceProvider.GetRequiredService<ReportAppService>();
        var validationService = scope.ServiceProvider.GetRequiredService<ReportValidationService>();

        var report = await reportService.GenerateDailyAsync(DateTime.Today.AddDays(-1), cancellationToken);
        if (!report.Success || report.Data is null)
        {
            _logger.LogWarning("每日日报预生成未成功：{Code} {Message}", report.Code, report.Message);
            return;
        }

        var validation = await validationService.ValidateAsync(DateTime.Today.AddDays(-1), cancellationToken);
        _logger.LogInformation(
            "每日日报预生成完成：日期 {Date:yyyy-MM-dd}，行 {Rows} 条，偏差 {Deviations} 条；"
            + "硬规则校验 {Passed}/{Total} 类通过，待处理 {Issues} 条。",
            report.Data.StatDate, report.Data.Rows.Count, report.Data.Deviations.Count,
            validation.Data?.PassedRules ?? 0, validation.Data?.TotalRules ?? 3,
            validation.Data?.TotalIssues ?? 0);
    }

    /// <summary>
    /// 物料预警刷新任务：重新计算预警并通过 SignalR 推送。
    /// </summary>
    private async Task RunMaterialAlertRefreshAsync(CancellationToken cancellationToken)
    {
        using var scope = _scopeFactory.CreateScope();
        var alertService = scope.ServiceProvider.GetRequiredService<MaterialAlertAppService>();

        var result = await alertService.CalculateAsync(cancellationToken);
        if (!result.Success)
        {
            _logger.LogWarning("物料预警刷新未成功：{Code} {Message}", result.Code, result.Message);
            return;
        }

        var hub = scope.ServiceProvider.GetRequiredService<IHubContext<StockYard.Api.Hubs.AlertHub>>();
        await hub.Clients.All.SendAsync(
            StockYard.Api.Hubs.AlertHub.ReceiveMethod,
            result.Data,
            cancellationToken);

        _logger.LogInformation("物料预警已刷新并推送，共 {Count} 条。", result.Data?.Count ?? 0);
    }

    /// <summary>
    /// 智能建议中心刷新任务：重新汇总建议并通过 SignalR 推送。
    /// </summary>
    /// <remarks>
    /// 与物料预警共用 5 分钟周期，但独立方法名推送——
    /// 前端订阅各自的方法，建议中心的载荷不会被只关心预警的页面处理。
    /// 计算失败只记日志，不影响预警通道。
    /// </remarks>
    private async Task RunSmartAdviceRefreshAsync(CancellationToken cancellationToken)
    {
        using var scope = _scopeFactory.CreateScope();
        var adviceService = scope.ServiceProvider.GetRequiredService<SmartAdviceService>();

        var result = await adviceService.GetAsync(cancellationToken: cancellationToken);
        if (!result.Success)
        {
            _logger.LogWarning("智能建议刷新未成功：{Code} {Message}", result.Code, result.Message);
            return;
        }

        var hub = scope.ServiceProvider.GetRequiredService<IHubContext<StockYard.Api.Hubs.AlertHub>>();
        await hub.Clients.All.SendAsync(
            StockYard.Api.Hubs.AlertHub.ReceiveAdviceMethod,
            result.Data,
            cancellationToken);

        _logger.LogInformation(
            "智能建议已刷新并推送，共 {Total} 条（预警 {Critical} / 关注 {Warning}）。",
            result.Data?.TotalCount ?? 0,
            result.Data?.CriticalCount ?? 0,
            result.Data?.WarningCount ?? 0);
    }
}
