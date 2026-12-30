using Microsoft.Extensions.Logging;
using StockYard.Application.Common;
using StockYard.Application.Interfaces;
using StockYard.Domain.Entities;
using StockYard.Shared;

namespace StockYard.Application.Services;

/// <summary>
/// 参数模板应用服务（CRUD）。
/// </summary>
public class ParamTemplateAppService
{
    private readonly IParamTemplateRepository _templateRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<ParamTemplateAppService> _logger;

    /// <summary>创建参数模板应用服务。</summary>
    /// <param name="templateRepository">模板仓储。</param>
    /// <param name="unitOfWork">工作单元。</param>
    /// <param name="logger">日志器。</param>
    public ParamTemplateAppService(
        IParamTemplateRepository templateRepository,
        IUnitOfWork unitOfWork,
        ILogger<ParamTemplateAppService> logger)
    {
        _templateRepository = templateRepository;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    /// <summary>
    /// 新增参数模板。
    /// </summary>
    /// <param name="request">请求。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    public async Task<Result<ParamTemplateDto>> CreateAsync(
        ParamTemplateRequestDto request,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.TemplateName))
        {
            return Result<ParamTemplateDto>.Fail(ApiErrorCodes.MissingRequiredField, "模板名称不能为空。");
        }

        var template = new ParamTemplate(
            request.TemplateName,
            request.PileNo,
            request.OrderType,
            request.ParamsJson,
            request.CreatedBy,
            DateTime.Now);

        await _templateRepository.AddAsync(template, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<ParamTemplateDto>.Ok(ToDto(template));
    }

    /// <summary>
    /// 更新参数模板。
    /// </summary>
    /// <param name="id">模板主键。</param>
    /// <param name="request">请求。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    public async Task<Result<ParamTemplateDto>> UpdateAsync(
        long id,
        ParamTemplateRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var template = await _templateRepository.GetByIdAsync(id, cancellationToken);
        if (template == null)
        {
            return Result<ParamTemplateDto>.Fail(ApiErrorCodes.NotFound, "参数模板不存在。");
        }

        if (string.IsNullOrWhiteSpace(request.TemplateName))
        {
            return Result<ParamTemplateDto>.Fail(ApiErrorCodes.MissingRequiredField, "模板名称不能为空。");
        }

        template.Update(request.TemplateName, request.PileNo, request.OrderType, request.ParamsJson);
        await _templateRepository.UpdateAsync(template, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result<ParamTemplateDto>.Ok(ToDto(template));
    }

    /// <summary>
    /// 删除参数模板。
    /// </summary>
    /// <param name="id">模板主键。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    public async Task<Result<bool>> DeleteAsync(long id, CancellationToken cancellationToken = default)
    {
        var deleted = await _templateRepository.DeleteAsync(id, cancellationToken);
        if (!deleted)
        {
            return Result<bool>.Fail(ApiErrorCodes.NotFound, "参数模板不存在。");
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("参数模板已删除：Id={Id}", id);

        return Result<bool>.Ok(true);
    }

    /// <summary>
    /// 按主键查询。
    /// </summary>
    /// <param name="id">模板主键。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    public async Task<Result<ParamTemplateDto>> GetByIdAsync(long id, CancellationToken cancellationToken = default)
    {
        var template = await _templateRepository.GetByIdAsync(id, cancellationToken);
        if (template == null)
        {
            return Result<ParamTemplateDto>.Fail(ApiErrorCodes.NotFound, "参数模板不存在。");
        }

        return Result<ParamTemplateDto>.Ok(ToDto(template));
    }

    /// <summary>
    /// 分页查询参数模板。
    /// </summary>
    /// <param name="pileNo">料堆编号过滤。</param>
    /// <param name="page">页码（从 1 开始）。</param>
    /// <param name="pageSize">每页条数。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    public async Task<Result<PagedResult<ParamTemplateDto>>> GetPagedAsync(
        string? pileNo,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        page = page < 1 ? 1 : page;
        pageSize = pageSize < 1 || pageSize > 200 ? 20 : pageSize;

        var (items, total) = await _templateRepository.PagedAsync(pileNo, page, pageSize, cancellationToken);
        var list = items.Select(ToDto).ToList();

        return Result<PagedResult<ParamTemplateDto>>.Ok(PagedResult<ParamTemplateDto>.Create(list, total, page, pageSize));
    }

    /// <summary>实体转 DTO。</summary>
    private static ParamTemplateDto ToDto(ParamTemplate entity)
    {
        return new ParamTemplateDto
        {
            Id = entity.Id,
            TemplateName = entity.TemplateName,
            PileNo = entity.PileNo,
            OrderType = entity.OrderType,
            ParamsJson = entity.ParamsJson,
            CreatedBy = entity.CreatedBy,
            CreatedAt = entity.CreatedAt
        };
    }
}
