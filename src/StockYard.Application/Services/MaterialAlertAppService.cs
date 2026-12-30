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
/// 物料预警应用服务（S1.6）。
/// </summary>
/// <remarks>
/// <para>职责：遍历料堆台账，按"当前吨位 / 日均消耗"计算可用天数，输出红/黄两级缺料预警；
/// 并按配置给出「料多」预警。</para>
/// <para><strong>日均消耗估算已改为数据库侧按时间窗取数</strong>：旧实现只取前 200 条已完成指令
/// 再在内存里过滤，一旦库里记录超过 200 条，早期数据会把窗口内的实际消耗漏掉，
/// 可用天数被高估。现在一次取回整个窗口的作业单，按堆聚合。</para>
/// </remarks>
public class MaterialAlertAppService
{
    private readonly IStockpileRepository _stockpileRepository;
    private readonly IWorkOrderRepository _workOrderRepository;
    private readonly MaterialAlertOptions _options;
    private readonly ILogger<MaterialAlertAppService> _logger;

    /// <summary>创建物料预警应用服务。</summary>
    public MaterialAlertAppService(
        IStockpileRepository stockpileRepository,
        IWorkOrderRepository workOrderRepository,
        IOptions<MaterialAlertOptions> options,
        ILogger<MaterialAlertAppService> logger)
    {
        _stockpileRepository = stockpileRepository;
        _workOrderRepository = workOrderRepository;
        _options = options.Value;
        _logger = logger;
    }

    /// <summary>
    /// 计算全部料堆的物料预警。
    /// </summary>
    public async Task<Result<List<MaterialAlertDto>>> CalculateAsync(CancellationToken cancellationToken = default)
    {
        var piles = await _stockpileRepository.ListAsync(cancellationToken);
        var calculator = new MaterialAlertCalculator(_options.RedDays, _options.YellowDays);
        var now = DateTime.Now;

        // 一次取回整个窗口，避免每个料堆各查一次库。
        var consumptionMap = await BuildDailyConsumptionMapAsync(cancellationToken);

        var alerts = new List<MaterialAlertDto>(piles.Count);
        foreach (var pile in piles)
        {
            consumptionMap.TryGetValue(pile.PileNo, out var dailyConsumption);
            var result = calculator.Evaluate(pile.Tonnage, dailyConsumption);

            var level = result.Level;
            var reason = result.Reason;
            var alertType = level == AlertLevel.None ? "normal" : "shortage";

            // 料多预警：参数可配置，0 表示关闭。计划表 S1.6 第 6 条新增诉求。
            if (_options.OverstockTonnage > 0m && pile.Tonnage >= _options.OverstockTonnage)
            {
                level = AlertLevel.Yellow;
                alertType = "overstock";
                reason = $"料多预警：当前库存 {pile.Tonnage:0.###} t 已达到设定上限 "
                    + $"{_options.OverstockTonnage:0.###} t，建议核查后续来料计划与堆位容量。";
            }

            alerts.Add(new MaterialAlertDto
            {
                PileNo = pile.PileNo,
                PileType = pile.PileType,
                CurrentTonnage = result.CurrentTonnage,
                DailyConsumption = result.DailyConsumption,
                // 无消耗记录时领域层返回 decimal.MaxValue 表示"无穷"，
                // 对外统一转为 null，语义明确且前端可直接判断。
                AvailableDays = result.AvailableDays == decimal.MaxValue ? null : result.AvailableDays,
                Level = level,
                Reason = reason,
                AlertType = alertType,
                CalculatedAt = now
            });
        }

        // 红色在前，其次黄色，再按可支撑天数升序（无消耗记录的排最后）。
        var ordered = alerts
            .OrderByDescending(x => (int)x.Level)
            .ThenBy(x => x.AvailableDays ?? decimal.MaxValue)
            .ThenBy(x => x.PileNo, StringComparer.Ordinal)
            .ToList();

        _logger.LogInformation(
            "物料预警计算完成，共 {Count} 个料堆，缺料预警 {Shortage} 条，料多预警 {Overstock} 条。",
            ordered.Count,
            ordered.Count(x => x.AlertType == "shortage"),
            ordered.Count(x => x.AlertType == "overstock"));

        return Result<List<MaterialAlertDto>>.Ok(ordered);
    }

    /// <summary>
    /// 返回当前生效的预警参数。
    /// </summary>
    /// <remarks>计划表 S1.6：预警要提供具体参数设定，参数不能是黑盒。</remarks>
    public Task<Result<MaterialAlertConfigDto>> GetConfigAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        return Task.FromResult(Result<MaterialAlertConfigDto>.Ok(new MaterialAlertConfigDto
        {
            RedDays = _options.RedDays,
            YellowDays = _options.YellowDays,
            ConsumptionWindowDays = _options.ConsumptionWindowDays,
            OverstockTonnage = _options.OverstockTonnage,
            Description = "缺料预警按『可支撑天数 = 当前库存 ÷ 日均消耗』判定；"
                + "料多预警按当前吨位上限判定（0 表示关闭）。参数来自 appsettings.json 的 MaterialAlert 节。"
        }));
    }

    /// <summary>
    /// 按堆估算日均消耗量（吨/天）。
    /// </summary>
    /// <remarks>
    /// 取「回溯窗口 × 2」内下发的作业单，再按完成时间过滤到窗口内，
    /// 这样早期下发、窗口内完成的作业不会被漏掉。无数据的堆返回 0。
    /// </remarks>
    private async Task<Dictionary<string, decimal>> BuildDailyConsumptionMapAsync(CancellationToken cancellationToken)
    {
        var windowDays = _options.ConsumptionWindowDays < 1 ? 7 : _options.ConsumptionWindowDays;
        var now = DateTime.Now;
        var windowStart = now.AddDays(-windowDays);

        var orders = await _workOrderRepository.GetByIssuedPeriodAsync(
            now.AddDays(-windowDays * 2),
            now.AddDays(1),
            cancellationToken);

        return orders
            .Where(x => x.Status == WorkOrderStatus.Completed)
            .Where(x => x.FinishedAt.HasValue && x.FinishedAt.Value >= windowStart)
            .Where(x => !string.IsNullOrWhiteSpace(x.PileNo))
            .GroupBy(x => x.PileNo!, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(
                g => g.Key,
                g => g.Sum(x => x.ActualQty) / windowDays,
                StringComparer.OrdinalIgnoreCase);
    }
}
