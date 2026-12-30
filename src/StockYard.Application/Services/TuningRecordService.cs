using Microsoft.Extensions.Logging;
using StockYard.Application.Common;
using StockYard.Application.Interfaces;
using StockYard.Domain.Entities;
using StockYard.Shared;

namespace StockYard.Application.Services;

/// <summary>
/// 参数调优台账应用服务（任务 S3.3 / REQ-026）。
/// </summary>
/// <remarks>
/// <para>调参记录完整可查、同类场景可检索复用、效果统计支撑 S3.4 工艺模型优化。</para>
/// <para><strong>只存参数不下发指令</strong>：本服务不创建、不修改任何作业指令。</para>
/// </remarks>
public sealed class TuningRecordService
{
    private readonly ITuningRecordRepository _repository;
    private readonly ILogger<TuningRecordService> _logger;

    public TuningRecordService(ITuningRecordRepository repository, ILogger<TuningRecordService> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    public async Task<Result<TuningRecordDto>> CreateAsync(
        TuningCreateRequestDto request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Scene))
        {
            return Result<TuningRecordDto>.Fail(ApiErrorCodes.MissingRequiredField, "工艺场景不能为空。");
        }
        if (string.IsNullOrWhiteSpace(request.OldParamsJson) || string.IsNullOrWhiteSpace(request.NewParamsJson))
        {
            return Result<TuningRecordDto>.Fail(ApiErrorCodes.MissingRequiredField, "调整前后参数不能为空。");
        }
        if (string.IsNullOrWhiteSpace(request.Reason))
        {
            return Result<TuningRecordDto>.Fail(ApiErrorCodes.MissingRequiredField, "调整依据不能为空。");
        }
        if (string.IsNullOrWhiteSpace(request.AdjustedBy))
        {
            return Result<TuningRecordDto>.Fail(ApiErrorCodes.MissingRequiredField, "调整人不能为空。");
        }

        var record = new TuningRecord(
            request.Scene,
            request.PileNo,
            request.OrderType,
            request.OldParamsJson,
            request.NewParamsJson,
            request.Reason,
            request.AdjustedBy,
            null,
            null,
            request.RelatedOrderNo,
            DateTime.Now);

        await _repository.AddAsync(record, cancellationToken);
        _logger.LogInformation("调参记录已入库：场景 {Scene}，调整人 {By}，堆 {Pile}",
            record.Scene, record.AdjustedBy, record.PileNo);
        return Result<TuningRecordDto>.Ok(ToDto(record));
    }

    public async Task<Result<PagedResult<TuningRecordDto>>> GetPagedAsync(
        string? scene, string? pileNo, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        page = page < 1 ? 1 : page;
        pageSize = pageSize < 1 || pageSize > 200 ? 20 : pageSize;
        var (items, total) = await _repository.PagedAsync(scene, pileNo, page, pageSize, cancellationToken);
        return Result<PagedResult<TuningRecordDto>>.Ok(
            PagedResult<TuningRecordDto>.Create(items.Select(ToDto).ToList(), total, page, pageSize));
    }

    /// <summary>复盘调参效果；结论有效/无效/待观察由填写方给出，系统不做推断。</summary>
    public async Task<Result<TuningRecordDto>> ApplyEffectAsync(
        TuningEffectRequestDto request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.EffectJson))
        {
            return Result<TuningRecordDto>.Fail(ApiErrorCodes.MissingRequiredField, "实际效果不能为空。");
        }

        var record = await _repository.GetByIdAsync(request.Id, cancellationToken);
        if (record is null)
        {
            return Result<TuningRecordDto>.Fail(ApiErrorCodes.NotFound, "调参记录不存在。");
        }

        record.ApplyEffect(request.EffectJson, request.Conclusion);
        await _repository.UpdateAsync(record, cancellationToken);
        return Result<TuningRecordDto>.Ok(ToDto(record));
    }

    /// <summary>效果统计：按场景汇总有效/无效/待观察，计算有效率。</summary>
    public async Task<Result<TuningStatsDto>> GetStatsAsync(CancellationToken cancellationToken = default)
    {
        var scenes = new[]
        {
            "切入", "取放料", "堆料", "减堆", "扩堆"
        }.ToList();

        // 纳入库内实际出现的其他场景，避免统计漏项。
        var (all, _) = await _repository.PagedAsync(null, null, 1, 500, cancellationToken);
        foreach (var scene in all.Select(x => x.Scene).Where(s => !scenes.Contains(s)).Distinct())
        {
            scenes.Add(scene);
        }

        var stats = new List<TuningSceneStatDto>();
        foreach (var scene in scenes)
        {
            var records = await _repository.GetBySceneAsync(scene, cancellationToken);
            if (records.Count == 0 && !all.Any(x => x.Scene == scene))
            {
                continue;
            }

            var effective = records.Count(x => x.Conclusion == "有效");
            var ineffective = records.Count(x => x.Conclusion == "无效");
            var decided = effective + ineffective;
            stats.Add(new TuningSceneStatDto
            {
                Scene = scene,
                Total = records.Count,
                Effective = effective,
                Ineffective = ineffective,
                Pending = records.Count - decided,
                EffectiveRate = decided > 0 ? Math.Round((decimal)effective / decided * 100m, 2) : 0m
            });
        }

        return Result<TuningStatsDto>.Ok(new TuningStatsDto
        {
            Total = stats.Sum(x => x.Total),
            Scenes = stats.OrderByDescending(x => x.Total).ToList()
        });
    }

    private static TuningRecordDto ToDto(TuningRecord x) => new()
    {
        Id = x.Id,
        Scene = x.Scene,
        PileNo = x.PileNo,
        OrderType = x.OrderType,
        OldParamsJson = x.OldParamsJson,
        NewParamsJson = x.NewParamsJson,
        Reason = x.Reason,
        AdjustedBy = x.AdjustedBy,
        ActualEffectJson = x.ActualEffectJson,
        Conclusion = x.Conclusion,
        RelatedOrderNo = x.RelatedOrderNo,
        CreatedAt = x.CreatedAt
    };
}
