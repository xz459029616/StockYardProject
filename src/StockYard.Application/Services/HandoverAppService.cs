using Microsoft.Extensions.Logging;
using StockYard.Application.Common;
using StockYard.Application.Interfaces;
using StockYard.Domain.Entities;
using StockYard.Shared;

namespace StockYard.Application.Services;

/// <summary>
/// 交接班应用服务。
/// </summary>
public class HandoverAppService
{
    private readonly IShiftHandoverRepository _handoverRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<HandoverAppService> _logger;

    /// <summary>创建交接班应用服务。</summary>
    /// <param name="handoverRepository">交接班仓储。</param>
    /// <param name="unitOfWork">工作单元。</param>
    /// <param name="logger">日志器。</param>
    public HandoverAppService(
        IShiftHandoverRepository handoverRepository,
        IUnitOfWork unitOfWork,
        ILogger<HandoverAppService> logger)
    {
        _handoverRepository = handoverRepository;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    /// <summary>
    /// 提交交接班记录。
    /// </summary>
    /// <param name="request">交接班请求。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    public async Task<Result<ShiftHandoverDto>> CreateAsync(
        ShiftHandoverRequestDto request,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.ShiftFrom))
        {
            return Result<ShiftHandoverDto>.Fail(ApiErrorCodes.MissingRequiredField, "交班班次不能为空。");
        }

        if (string.IsNullOrWhiteSpace(request.ShiftTo))
        {
            return Result<ShiftHandoverDto>.Fail(ApiErrorCodes.MissingRequiredField, "接班班次不能为空。");
        }

        var handover = new ShiftHandover(
            request.ShiftFrom,
            request.ShiftTo,
            request.HandoverBy,
            request.ReceiverBy,
            request.PendingItemsJson,
            request.Notes,
            request.ConfirmedAt);

        await _handoverRepository.AddAsync(handover, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "交接班记录已保存：{ShiftFrom} -> {ShiftTo}, HandoverBy={HandoverBy}",
            request.ShiftFrom, request.ShiftTo, request.HandoverBy);

        return Result<ShiftHandoverDto>.Ok(new ShiftHandoverDto
        {
            Id = handover.Id,
            ShiftFrom = handover.ShiftFrom,
            ShiftTo = handover.ShiftTo,
            HandoverBy = handover.HandoverBy,
            ReceiverBy = handover.ReceiverBy,
            PendingItemsJson = handover.PendingItemsJson,
            Notes = handover.Notes,
            ConfirmedAt = handover.ConfirmedAt
        });
    }

    /// <summary>
    /// 分页查询交接班记录。
    /// </summary>
    /// <param name="page">页码，从 1 开始。</param>
    /// <param name="pageSize">每页条数。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>交接班记录分页结果。</returns>
    /// <remarks>
    /// 需求 A11-03：交接班看板要能看到历史交接与确认时间，
    /// 没有查询接口看板只能是空的。
    /// </remarks>
    public async Task<Result<PagedResult<ShiftHandoverDto>>> GetPagedAsync(
        int page = 1,
        int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        if (page < 1)
        {
            page = 1;
        }

        if (pageSize is < 1 or > 200)
        {
            pageSize = 20;
        }

        var (items, total) = await _handoverRepository.PagedAsync(page, pageSize, cancellationToken);

        var dtos = items.Select(h => new ShiftHandoverDto
        {
            Id = h.Id,
            ShiftFrom = h.ShiftFrom,
            ShiftTo = h.ShiftTo,
            HandoverBy = h.HandoverBy,
            ReceiverBy = h.ReceiverBy,
            PendingItemsJson = h.PendingItemsJson,
            Notes = h.Notes,
            ConfirmedAt = h.ConfirmedAt
        }).ToList();

        return Result<PagedResult<ShiftHandoverDto>>.Ok(new PagedResult<ShiftHandoverDto>
        {
            Items = dtos,
            Total = total,
            Page = page,
            PageSize = pageSize
        });
    }
}
