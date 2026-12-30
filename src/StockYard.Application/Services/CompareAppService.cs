using Microsoft.Extensions.Logging;
using StockYard.Application.Common;
using StockYard.Application.Interfaces;
using StockYard.Domain.Entities;
using StockYard.Domain.Enums;
using StockYard.Domain.Rules;
using StockYard.Shared;

namespace StockYard.Application.Services;

/// <summary>
/// 双库对比应用服务。
/// </summary>
/// <remarks>
/// 职责：计算差异量/差异率 → 调用 <see cref="DiffGrader"/> 分级 → 判定趋势 → 落库 → 登记归因。
/// </remarks>
public class CompareAppService
{
    private readonly ICompareRepository _compareRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<CompareAppService> _logger;

    /// <summary>趋势判定窗口：最近 N 次同向偏差即认为趋势恶化。</summary>
    private const int TrendWindow = 3;

    /// <summary>创建双库对比应用服务。</summary>
    /// <param name="compareRepository">对比仓储。</param>
    /// <param name="unitOfWork">工作单元。</param>
    /// <param name="logger">日志器。</param>
    public CompareAppService(
        ICompareRepository compareRepository,
        IUnitOfWork unitOfWork,
        ILogger<CompareAppService> logger)
    {
        _compareRepository = compareRepository;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    /// <summary>
    /// 执行一次双库对比并落库。
    /// </summary>
    /// <param name="request">对比请求。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    public async Task<Result<CompareResultDto>> CompareAsync(
        CompareRequestDto request,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.PileNo))
        {
            return Result<CompareResultDto>.Fail(ApiErrorCodes.MissingRequiredField, "料堆编号不能为空。");
        }

        if (request.ScanQty < 0m || request.MeterQty < 0m)
        {
            return Result<CompareResultDto>.Fail(ApiErrorCodes.ValidationFailed, "扫描量与计量量不能为负数。");
        }

        var statDate = (request.StatDate ?? DateTime.Now).Date;

        // 计量量为 0 而扫描量不为 0：计量秤故障或数据异常，不是有效业务数据。
        // 直接入库会把这条对比写成"无法计算偏差率"，后续无从追溯，
        // 因此在这里明确拒绝。
        if (request.MeterQty == 0m && request.ScanQty > 0m)
        {
            return Result<CompareResultDto>.Fail(
                ApiErrorCodes.ValidationFailed,
                "计量量为 0 而扫描量不为 0，数据异常（可能是计量秤故障），请核实后重新提交。");
        }

        var diffQty = request.ScanQty - request.MeterQty;
        var diffRate = DiffGrader.CalculateDiffRate(request.ScanQty, request.MeterQty);
        var level = DiffGrader.Grade(request.ScanQty, request.MeterQty);

        // 趋势判定：最近 TrendWindow 次对比若同向且均达到警告级别，则标记趋势恶化。
        var recent = await _compareRepository.GetRecentAsync(request.PileNo, TrendWindow, cancellationToken);
        var trendFlag = HasPersistentTrend(recent, diffQty);

        var compare = new InventoryCompare(
            request.PileNo,
            statDate,
            request.ScanQty,
            request.MeterQty,
            diffQty,
            diffRate ?? 0m,
            level,
            trendFlag);

        await _compareRepository.AddAsync(compare, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "双库对比完成：PileNo={PileNo}, Scan={Scan}, Meter={Meter}, DiffRate={Rate}%, Level={Level}, Trend={Trend}",
            request.PileNo, request.ScanQty, request.MeterQty, diffRate, level, trendFlag);

        return Result<CompareResultDto>.Ok(ToDto(compare));
    }

    /// <summary>
    /// 分页查询对比记录。
    /// </summary>
    /// <param name="pileNo">料堆编号过滤。</param>
    /// <param name="level">等级过滤。</param>
    /// <param name="page">页码（从 1 开始）。</param>
    /// <param name="pageSize">每页条数。</param>
    /// <param name="onlyDeviation">仅返回有偏差（非正常级）的记录；默认 false 保持旧调用语义。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    public async Task<Result<PagedResult<CompareResultDto>>> GetPagedAsync(
        string? pileNo,
        CompareLevel? level,
        int page,
        int pageSize,
        bool onlyDeviation = false,
        CancellationToken cancellationToken = default)
    {
        page = page < 1 ? 1 : page;
        pageSize = pageSize < 1 || pageSize > 200 ? 20 : pageSize;

        var (items, total) = await _compareRepository.PagedAsync(
            pileNo, level, page, pageSize, onlyDeviation, cancellationToken);
        var list = items.Select(ToDto).ToList();

        return Result<PagedResult<CompareResultDto>>.Ok(PagedResult<CompareResultDto>.Create(list, total, page, pageSize));
    }

    /// <summary>
    /// 登记偏差归因。
    /// </summary>
    /// <param name="request">归因请求。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    public async Task<Result<CompareResultDto>> AssignCauseAsync(
        AssignCauseRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var compare = await _compareRepository.GetByIdAsync(request.Id, cancellationToken);
        if (compare == null)
        {
            return Result<CompareResultDto>.Fail(ApiErrorCodes.NotFound, "对比记录不存在。");
        }

        if (string.IsNullOrWhiteSpace(request.HandledBy))
        {
            return Result<CompareResultDto>.Fail(ApiErrorCodes.MissingRequiredField, "处理人不能为空。");
        }

        compare.AssignCause(request.CauseType, request.CauseNote, request.HandledBy!, DateTime.Now);
        await _compareRepository.UpdateAsync(compare, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<CompareResultDto>.Ok(ToDto(compare));
    }

    /// <summary>
    /// 判断是否存在持续同向偏差。
    /// </summary>
    /// <param name="recent">最近的历史对比记录（时间倒序）。</param>
    /// <param name="currentDiffQty">本次差异量。</param>
    /// <returns>true 表示趋势恶化。</returns>
    private static bool HasPersistentTrend(IReadOnlyList<InventoryCompare> recent, decimal currentDiffQty)
    {
        if (recent.Count < TrendWindow || currentDiffQty == 0m)
        {
            return false;
        }

        var sameDirection = 0;
        foreach (var item in recent)
        {
            if (item.DiffQty != 0m && Math.Sign(item.DiffQty) == Math.Sign(currentDiffQty))
            {
                sameDirection++;
            }
            else
            {
                break;
            }
        }

        return sameDirection >= TrendWindow;
    }

    /// <summary>实体转 DTO。</summary>
    private static CompareResultDto ToDto(InventoryCompare entity)
    {
        return new CompareResultDto
        {
            Id = entity.Id,
            PileNo = entity.PileNo,
            StatDate = entity.StatDate,
            ScanQty = entity.ScanQty,
            MeterQty = entity.MeterQty,
            DiffQty = entity.DiffQty,
            DiffRate = entity.DiffRate,
            Level = entity.Level,
            CauseType = entity.CauseType,
            CauseNote = entity.CauseNote,
            TrendFlag = entity.TrendFlag,
            HandledBy = entity.HandledBy,
            HandledAt = entity.HandledAt
        };
    }
}
