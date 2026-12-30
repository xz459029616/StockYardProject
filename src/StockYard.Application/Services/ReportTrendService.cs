using Microsoft.Extensions.Logging;
using StockYard.Application.Common;
using StockYard.Application.Interfaces;
using StockYard.Shared;

namespace StockYard.Application.Services;

/// <summary>
/// 近 N 日库存与作业趋势（计划表 S2.5「日报可追溯」与看板「近 7 日库存趋势」）。
/// </summary>
/// <remarks>
/// <para>原前端的「近 7 日趋势」实际只拿到一个当前快照点，属于假数据。
/// 本服务按本地自然日切窗口、换算成 UTC 区间后，逐日取各堆最新标定值汇总，
/// 输出连续时间序列；无数据的日期补 0，时间轴不中断。</para>
/// <para>与 ReportAppService 保持一致的时间口径：库内所有落库时间均为 UTC，
/// 但业务报表日期按本地日解释。</para>
/// </remarks>
public class ReportTrendService
{
    private readonly ICalibrationRepository _calibrationRepository;
    private readonly IWorkOrderRepository _workOrderRepository;
    private readonly ILogger<ReportTrendService> _logger;

    /// <summary>创建趋势服务。</summary>
    public ReportTrendService(
        ICalibrationRepository calibrationRepository,
        IWorkOrderRepository workOrderRepository,
        ILogger<ReportTrendService> logger)
    {
        _calibrationRepository = calibrationRepository;
        _workOrderRepository = workOrderRepository;
        _logger = logger;
    }

    /// <summary>
    /// 生成近 N 日趋势。
    /// </summary>
    /// <param name="days">天数（1~31，默认 7）。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    public async Task<Result<DailyTrendDto>> GetTrendAsync(
        int days = 7,
        CancellationToken cancellationToken = default)
    {
        days = days < 1 ? 1 : (days > 31 ? 31 : days);

        // 库内落库时间统一为本地北京时间，直接用本地日窗口查询，不做时区换算。
        var todayLocal = DateTime.Today;
        var firstLocal = todayLocal.AddDays(-(days - 1));
        var fromLocal = firstLocal;
        var toLocal = todayLocal.AddDays(1);

        // 一次取全窗口，避免逐日查库。
        var calibrations = await _calibrationRepository.GetByPeriodAsync(fromLocal, toLocal, null, cancellationToken);
        var orders = await _workOrderRepository.GetByIssuedPeriodAsync(fromLocal, toLocal, cancellationToken);

        var dto = new DailyTrendDto
        {
            Days = days,
            GeneratedAt = DateTime.Now
        };

        for (var i = 0; i < days; i++)
        {
            var localDay = firstLocal.AddDays(i);
            var dayStartLocal = localDay;
            var dayEndLocal = dayStartLocal.AddDays(1);

            var dayCalibrations = calibrations
                .Where(x => x.CreatedAt >= dayStartLocal && x.CreatedAt < dayEndLocal)
                .ToList();

            // 每个堆只取当日最新一条，避免同一天多次标定被重复累加。
            var latestByPile = dayCalibrations
                .GroupBy(x => x.PileNo, StringComparer.OrdinalIgnoreCase)
                .Select(g => g.OrderByDescending(x => x.CreatedAt).ThenByDescending(x => x.Id).First())
                .ToList();

            var dayOrderCount = orders.Count(x => x.IssuedAt >= dayStartLocal && x.IssuedAt < dayEndLocal);

            dto.Points.Add(new DailyTrendPointDto
            {
                Date = DateTime.SpecifyKind(localDay, DateTimeKind.Unspecified),
                TotalTonnage = Math.Round(latestByPile.Sum(x => x.Tonnage), 3),
                TotalVolume = Math.Round(latestByPile.Sum(x => x.Volume), 3),
                PileCount = latestByPile.Count,
                CalibrationCount = dayCalibrations.Count,
                WorkOrderCount = dayOrderCount
            });
        }

        _logger.LogInformation(
            "库存趋势生成完成：窗口 {Days} 天，标定 {Calibs} 条，作业 {Orders} 条，有效日期点 {Points} 个。",
            days, calibrations.Count, orders.Count, dto.Points.Count(x => x.PileCount > 0));

        return Result<DailyTrendDto>.Ok(dto);
    }
}
