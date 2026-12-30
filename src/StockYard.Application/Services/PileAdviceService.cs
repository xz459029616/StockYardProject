using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using StockYard.Application.Common;
using StockYard.Application.Interfaces;
using StockYard.Application.Options;
using StockYard.Domain.Entities;
using StockYard.Domain.Enums;
using StockYard.Shared;

namespace StockYard.Application.Services;

/// <summary>
/// 扩堆减堆建议服务（任务 S2.7 / REQ-020、REQ-021）。
/// </summary>
/// <remarks>
/// <para>规则先书面化再开发：用物料预警阈值（红/黄天数、料多吨位）从料堆台账生成建议，
/// 作为 APS 内的协同模块，<strong>只给建议、不自动下发</strong>，必须人工确认。</para>
/// <para>采纳率 = 已采纳 /（已采纳 + 已忽略），是 S2.7 的验收指标（&gt;70%）。</para>
/// </remarks>
public sealed class PileAdviceService
{
    private readonly IPileAdviceRepository _repository;
    private readonly IStockpileRepository _stockpileRepository;
    private readonly MaterialAlertOptions _options;
    private readonly ILogger<PileAdviceService> _logger;

    public PileAdviceService(
        IPileAdviceRepository repository,
        IStockpileRepository stockpileRepository,
        IOptions<MaterialAlertOptions> options,
        ILogger<PileAdviceService> logger)
    {
        _repository = repository;
        _stockpileRepository = stockpileRepository;
        _options = options.Value;
        _logger = logger;
    }

    /// <summary>
    /// 按当前台账与预警阈值生成一轮建议。
    /// </summary>
    /// <param name="dailyUseTons">各堆日均消耗量（t/天）；为空时按保守默认值 0 处理，跳过缺料判断。</param>
    /// <param name="pileNo">仅生成指定堆；为空生成全部。</param>
    /// <param name="decidedBy">生成人（留痕用，可空）。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    public async Task<Result<List<PileAdviceDto>>> GenerateAsync(
        IReadOnlyDictionary<string, decimal>? dailyUseTons,
        string? pileNo,
        string? decidedBy,
        CancellationToken cancellationToken = default)
    {
        var piles = await _stockpileRepository.ListAsync(cancellationToken);
        if (!string.IsNullOrWhiteSpace(pileNo))
        {
            piles = piles.Where(x => x.PileNo == pileNo).ToList();
        }

        var generated = new List<PileAdviceDto>();
        var now = DateTime.Now;
        var window = Math.Max(1, _options.ConsumptionWindowDays);

        foreach (var pile in piles)
        {
            if (pile.Tonnage <= 0m)
            {
                continue;
            }

            var dailyUse = 0m;
            if (dailyUseTons is not null)
            {
                dailyUseTons.TryGetValue(pile.PileNo, out dailyUse);
            }
            var days = dailyUse > 0m ? Math.Round(pile.Tonnage / dailyUse, 2) : (decimal?)null;

            int? adviceType = null;
            decimal suggested = 0m;
            string reason;
            decimal? daysForRule = days;

            if (days.HasValue && days.Value <= _options.RedDays)
            {
                adviceType = 0; // 扩堆
                // 补足到黄色线 + 1 天缓冲
                suggested = Math.Round(Math.Max(0m, dailyUse * (_options.YellowDays + 1m) - pile.Tonnage), 3);
                reason = $"可支撑 {days.Value} 天 ≤ 红线 {_options.RedDays} 天，建议扩堆补足至黄色线以上。";
            }
            else if (_options.OverstockTonnage > 0m && pile.Tonnage >= _options.OverstockTonnage)
            {
                adviceType = 1; // 减堆
                suggested = Math.Round(pile.Tonnage - _options.OverstockTonnage, 3);
                reason = $"库存 {pile.Tonnage:0.###} t ≥ 料多阈值 {_options.OverstockTonnage:0.###} t，建议减堆释放库容。";
            }
            else if (days.HasValue && days.Value > _options.YellowDays * 2m && _options.OverstockTonnage <= 0m)
            {
                // 料多阈值未配置时，用"超过黄色线 2 倍"作保守减堆建议
                adviceType = 1;
                suggested = Math.Round(pile.Tonnage * 0.2m, 3);
                reason = $"可支撑 {days.Value} 天远超黄色线 {_options.YellowDays} 天，且未配置料多阈值，建议按 20% 保守减堆。";
            }
            else
            {
                continue; // 无建议，不生成记录
            }

            var basis = JsonSerializer.Serialize(new
            {
                redDays = _options.RedDays,
                yellowDays = _options.YellowDays,
                consumptionWindowDays = window,
                overstockTonnage = _options.OverstockTonnage,
                dailyUse = dailyUse,
                availableDays = daysForRule,
                generatedBy = decidedBy
            });

            var advice = new PileAdvice(
                pile.PileNo, adviceType.Value, pile.Tonnage, suggested, days, reason, basis, now);
            await _repository.AddAsync(advice, cancellationToken);
            generated.Add(ToDto(advice));
        }

        _logger.LogInformation("扩堆减堆建议生成完成：{Count} 条，生成人 {By}", generated.Count, decidedBy);
        return Result<List<PileAdviceDto>>.Ok(generated);
    }

    public async Task<Result<PagedResult<PileAdviceDto>>> GetPagedAsync(
        string? pileNo, AdviceStatus? status, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        page = page < 1 ? 1 : page;
        pageSize = pageSize < 1 || pageSize > 200 ? 20 : pageSize;
        var (items, total) = await _repository.PagedAsync(pileNo, status, page, pageSize, cancellationToken);
        return Result<PagedResult<PileAdviceDto>>.Ok(
            PagedResult<PileAdviceDto>.Create(items.Select(ToDto).ToList(), total, page, pageSize));
    }

    /// <summary>人工确认；绝不自动下发作业指令。</summary>
    public async Task<Result<PileAdviceDto>> DecideAsync(
        AdviceDecisionRequestDto request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.DecidedBy))
        {
            return Result<PileAdviceDto>.Fail(ApiErrorCodes.MissingRequiredField, "决策人不能为空。");
        }

        var advice = await _repository.GetByIdAsync(request.Id, cancellationToken);
        if (advice is null)
        {
            return Result<PileAdviceDto>.Fail(ApiErrorCodes.NotFound, "建议记录不存在。");
        }

        try
        {
            advice.Decide(request.Accepted, request.DecidedBy, DateTime.Now);
            await _repository.UpdateAsync(advice, cancellationToken);
            _logger.LogInformation("扩堆减堆建议已确认：ID {Id}，采纳 {Accepted}，决策人 {By}",
                advice.Id, request.Accepted, request.DecidedBy);
            return Result<PileAdviceDto>.Ok(ToDto(advice));
        }
        catch (InvalidOperationException ex)
        {
            return Result<PileAdviceDto>.Fail(ApiErrorCodes.InvalidStateTransition, ex.Message);
        }
    }

    public async Task<Result<AdviceStatsDto>> GetStatsAsync(CancellationToken cancellationToken = default)
    {
        var counts = await _repository.CountByStatusAsync(cancellationToken);
        var accepted = counts.GetValueOrDefault(AdviceStatus.Accepted);
        var ignored = counts.GetValueOrDefault(AdviceStatus.Ignored);
        var decided = accepted + ignored;
        return Result<AdviceStatsDto>.Ok(new AdviceStatsDto
        {
            Total = counts.Values.Sum(),
            Pending = counts.GetValueOrDefault(AdviceStatus.Pending),
            Accepted = accepted,
            Ignored = ignored,
            AdoptionRate = decided > 0 ? Math.Round((decimal)accepted / decided * 100m, 2) : 0m
        });
    }

    private static PileAdviceDto ToDto(PileAdvice x) => new()
    {
        Id = x.Id,
        PileNo = x.PileNo,
        AdviceType = x.AdviceType,
        CurrentTonnage = x.CurrentTonnage,
        SuggestedQty = x.SuggestedQty,
        AvailableDays = x.AvailableDays,
        Reason = x.Reason,
        BasisJson = x.BasisJson,
        Status = x.Status,
        DecidedBy = x.DecidedBy,
        DecidedAt = x.DecidedAt,
        CreatedAt = x.CreatedAt
    };
}
