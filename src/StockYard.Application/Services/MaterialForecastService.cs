using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using StockYard.Application.Common;
using StockYard.Application.Interfaces;
using StockYard.Application.Options;
using StockYard.Domain.Enums;
using StockYard.Domain.Rules;
using StockYard.Shared;

namespace StockYard.Application.Services;

/// <summary>
/// 物料需求预测服务（M3）。
/// </summary>
/// <remarks>
/// <para><strong>数据来源</strong>：stockpile（当前库存）+ work_order（近 7 日已完成消耗）
/// + work_plan（未来 1~2 班计划来料），全部只读。</para>
/// <para><strong>与物料预警的区别</strong>：预警看"当前能撑几天"，预测看"这一班结束会不会缺"。
/// 前者是状态快照，后者是时间窗推演，两者互补而非重复。</para>
/// <para><strong>只建议不下发</strong>：本服务不产生任何作业指令，补料量仅供调度员参考。</para>
/// </remarks>
public sealed class MaterialForecastService
{
    private readonly IStockpileRepository _stockpiles;
    private readonly IWorkOrderRepository _orders;
    private readonly IWorkPlanRepository _plans;
    private readonly MaterialAlertOptions _options;
    private readonly ILogger<MaterialForecastService> _logger;

    public MaterialForecastService(
        IStockpileRepository stockpiles,
        IWorkOrderRepository orders,
        IWorkPlanRepository plans,
        IOptions<MaterialAlertOptions> options,
        ILogger<MaterialForecastService> logger)
    {
        _stockpiles = stockpiles;
        _orders = orders;
        _plans = plans;
        _options = options.Value;
        _logger = logger;
    }

    /// <summary>
    /// 预测未来 N 班的物料需求与补料建议。
    /// </summary>
    /// <param name="shiftCount">班次数（1 或 2）。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    public async Task<Result<MaterialForecastDto>> ForecastAsync(
        int shiftCount = 2,
        CancellationToken cancellationToken = default)
    {
        shiftCount = shiftCount < 1 ? 1 : (shiftCount > 2 ? 2 : shiftCount);
        var hoursPerShift = DemandForecastRule.DefaultHoursPerShift;
        var windowDays = _options.ConsumptionWindowDays < 1 ? 7 : _options.ConsumptionWindowDays;
        var forecastHours = hoursPerShift * shiftCount;

        var now = DateTime.Now;
        var piles = await _stockpiles.ListAsync(cancellationToken);

        // 取回溯窗口 2 倍的下发区间，再按完成时间过滤，
        // 避免早期下发、窗口内完成的作业被漏掉（与物料预警同口径）。
        var orders = await _orders.GetByIssuedPeriodAsync(
            now.AddDays(-windowDays * 2), now.AddDays(1), cancellationToken);
        var windowStart = now.AddDays(-windowDays);
        var plans = await _plans.GetByPeriodAsync(now.Date, now.Date.AddDays(2), cancellationToken);

        var items = new List<RefillAdviceItemDto>(piles.Count);
        DateTime? latestDataAt = null;

        foreach (var pile in piles)
        {
            var pileOrders = orders
                .Where(x => x.Status == WorkOrderStatus.Completed
                            && x.FinishedAt.HasValue
                            && x.FinishedAt.Value >= windowStart
                            && string.Equals(x.PileNo, pile.PileNo, StringComparison.OrdinalIgnoreCase))
                .ToList();

            var totalConsumed = pileOrders.Sum(x => x.ActualQty);
            var dailyConsumption = totalConsumed / windowDays;

            // 有效样本天数：按有消耗记录的不同自然日计，决定置信度。
            var sampleDays = pileOrders
                .Select(x => x.FinishedAt!.Value.Date)
                .Distinct()
                .Count();

            var plannedInbound = plans
                .Where(x => string.Equals(x.PileNo, pile.PileNo, StringComparison.OrdinalIgnoreCase))
                .Sum(x => x.PlanQty);

            var result = DemandForecastRule.Evaluate(
                pile.Tonnage, dailyConsumption, plannedInbound, forecastHours, sampleDays);

            var evidence = new List<string>
            {
                $"当前库存 {pile.Tonnage:0.###} t（来源：料堆台账，更新于 {pile.UpdatedAt:yyyy-MM-dd HH:mm}）",
                $"近 {windowDays} 日已完成作业 {pileOrders.Count} 条，累计消耗 {totalConsumed:0.###} t，日均 {dailyConsumption:0.###} t/d",
                $"未来 {shiftCount} 班（{forecastHours:0.#} h）预测消耗 {result.ForecastConsumption:0.###} t",
                $"计划来料 {plannedInbound:0.###} t，按保守口径最多抵消 {result.EffectiveInbound:0.###} t",
                $"预测期末库存 {result.ProjectedTonnage:0.###} t"
            };
            if (sampleDays == 0)
            {
                evidence.Add("窗口内无已完成消耗记录，预测置信度已下调，请结合现场实际判断");
            }

            var pileDataTimes = pileOrders.Select(x => x.FinishedAt!.Value).ToList();
            pileDataTimes.Add(pile.UpdatedAt);
            var pileLatest = pileDataTimes.Count > 0 ? pileDataTimes.Max() : (DateTime?)null;
            if (pileLatest.HasValue && (latestDataAt is null || pileLatest > latestDataAt))
            {
                latestDataAt = pileLatest;
            }

            items.Add(new RefillAdviceItemDto
            {
                PileNo = pile.PileNo,
                PileType = pile.PileType,
                CurrentTonnage = pile.Tonnage,
                DailyConsumption = Math.Round(dailyConsumption, 3),
                ForecastConsumption = result.ForecastConsumption,
                PlannedInbound = Math.Round(plannedInbound, 3),
                ProjectedTonnage = result.ProjectedTonnage,
                AvailableDays = result.AvailableDays,
                SuggestedRefillQty = result.SuggestedRefillQty,
                Level = result.Level,
                Confidence = result.Confidence,
                Evidence = evidence,
                DataAt = pileLatest
            });
        }

        var dto = new MaterialForecastDto
        {
            GeneratedAt = now,
            RuleVersion = DemandForecastRule.RuleVersion,
            ShiftCount = shiftCount,
            HoursPerShift = hoursPerShift,
            WindowDays = windowDays,
            Items = items
                .OrderBy(x => x.Level == "critical" ? 0 : (x.Level == "warning" ? 1 : 2))
                .ThenBy(x => x.AvailableDays ?? decimal.MaxValue)
                .ThenBy(x => x.PileNo, StringComparer.Ordinal)
                .ToList()
        };

        _logger.LogInformation(
            "物料需求预测完成：{Shifts} 班，料堆 {Piles} 个，缺料风险 {Critical} 条，关注 {Warning} 条。",
            shiftCount, dto.Items.Count,
            dto.Items.Count(x => x.Level == "critical"),
            dto.Items.Count(x => x.Level == "warning"));

        return Result<MaterialForecastDto>.Ok(dto);
    }
}
