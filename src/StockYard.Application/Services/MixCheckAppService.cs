using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using StockYard.Application.Common;
using StockYard.Application.Interfaces;
using StockYard.Application.Options;
using StockYard.Domain.Entities;
using StockYard.Domain.Enums;
using StockYard.Domain.Rules;
using StockYard.Shared;

namespace StockYard.Application.Services;

/// <summary>
/// 防混料应用服务。
/// </summary>
/// <remarks>
/// 职责：批次切换裁决 + 豁免登记。
/// <para><strong>豁免校验</strong>：豁免必须同时提供 waivedBy（操作人）与 waivedReason（原因），
/// 缺一不可——现场"跳批"属于高风险操作，没有责任人就没有追责依据。</para>
/// </remarks>
public class MixCheckAppService
{
    private readonly IMixCheckRepository _mixCheckRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly MixCheckOptions _options;
    private readonly ILogger<MixCheckAppService> _logger;

    /// <summary>创建防混料应用服务。</summary>
    /// <param name="mixCheckRepository">防混料仓储。</param>
    /// <param name="unitOfWork">工作单元。</param>
    /// <param name="options">防混料配置。</param>
    /// <param name="logger">日志器。</param>
    public MixCheckAppService(
        IMixCheckRepository mixCheckRepository,
        IUnitOfWork unitOfWork,
        IOptions<MixCheckOptions> options,
        ILogger<MixCheckAppService> logger)
    {
        _mixCheckRepository = mixCheckRepository;
        _unitOfWork = unitOfWork;
        _options = options.Value;
        _logger = logger;
    }

    /// <summary>
    /// 批次切换裁决。
    /// </summary>
    /// <param name="request">切换检查请求。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <remarks>
    /// 阈值优先取请求传入值（现场临时上调需留痕），否则取配置默认值；
    /// 两者都来自外部注入，领域规则内不硬编码任何阈值。
    /// </remarks>
    public async Task<Result<MixSwitchResponseDto>> EvaluateSwitchAsync(
        MixSwitchRequestDto request,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.BatchNo))
        {
            return Result<MixSwitchResponseDto>.Fail(ApiErrorCodes.MissingRequiredField, "批次号不能为空。");
        }

        var threshold = request.Threshold ?? _options.ResidueThresholdKg;
        if (threshold < 0m)
        {
            return Result<MixSwitchResponseDto>.Fail(ApiErrorCodes.ValidationFailed, "残料阈值不能为负数。");
        }

        var decision = BatchSwitchRule.Evaluate(request.HopperWeight, request.BeltQty, threshold);

        long? mixCheckId = null;
        if (!decision.Allowed)
        {
            // 不允许切换：记录一条"清空"处置，作为后续追踪依据。
            var record = new MixCheck(
                request.BatchNo,
                request.HopperWeight,
                request.BeltQty,
                decision.ResidueQty,
                MixAction.Clear,
                null,
                null,
                DateTime.Now);

            mixCheckId = await _mixCheckRepository.AddAsync(record, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }

        _logger.LogInformation(
            "批次切换裁决：BatchNo={BatchNo}, Allowed={Allowed}, Residue={Residue}, Threshold={Threshold}",
            request.BatchNo, decision.Allowed, decision.ResidueQty, threshold);

        return Result<MixSwitchResponseDto>.Ok(new MixSwitchResponseDto
        {
            Allowed = decision.Allowed,
            ResidueQty = decision.ResidueQty,
            Reason = decision.Reason,
            NeedClear = decision.NeedClear,
            Threshold = threshold,
            MixCheckId = mixCheckId
        });
    }

    /// <summary>
    /// 执行批次切换。
    /// </summary>
    /// <param name="request">执行请求。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <remarks>
    /// <para><b>与校验（/switch）的区别</b>：校验只是"看一眼能不能切"，不改任何状态；
    /// 执行会真正落库切换事实。两者必须分开——
    /// 否则前端在"校验通过"后直接当成功处理，服务器上的批次状态从未改变。</para>
    ///
    /// <para><b>执行时重新裁决</b>：不信任前端传回的结论。
    /// 从校验到执行之间余料可能已经变化（操作员又加了料），
    /// 必须基于执行时刻的称重值重新判定，否则等于给了个绕过检查的后门。</para>
    /// </remarks>
    public async Task<Result<MixExecuteResultDto>> ExecuteSwitchAsync(
        MixExecuteRequestDto request,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.BatchNo))
        {
            return Result<MixExecuteResultDto>.Fail(ApiErrorCodes.MissingRequiredField, "批次号不能为空。");
        }

        var threshold = request.Threshold ?? _options.ResidueThresholdKg;
        if (threshold < 0m)
        {
            return Result<MixExecuteResultDto>.Fail(ApiErrorCodes.ValidationFailed, "残料阈值不能为负数。");
        }

        // 1) 执行前重新裁决
        var decision = BatchSwitchRule.Evaluate(request.HopperWeight, request.BeltQty, threshold);

        // 2) 余料超阈值：除非引用了已批准的豁免记录，否则拒绝执行
        if (!decision.Allowed)
        {
            long? waiveId = null;
            if (request.WaiveId.HasValue)
            {
                var waive = await _mixCheckRepository.GetByIdAsync(request.WaiveId.Value, cancellationToken);
                if (waive is not null && waive.Action == MixAction.Waive && waive.BatchNo == request.BatchNo)
                {
                    waiveId = waive.Id;
                }
            }

            if (waiveId is null)
            {
                // 记录一条"清空"处置，作为后续追踪依据
                var blocked = new MixCheck(
                    request.BatchNo,
                    request.HopperWeight,
                    request.BeltQty,
                    decision.ResidueQty,
                    MixAction.Clear,
                    null,
                    null,
                    DateTime.Now);

                await _mixCheckRepository.AddAsync(blocked, cancellationToken);
                await _unitOfWork.SaveChangesAsync(cancellationToken);

                _logger.LogInformation(
                    "批次切换被拒绝：BatchNo={BatchNo}, Residue={Residue}, Threshold={Threshold}",
                    request.BatchNo, decision.ResidueQty, threshold);

                return Result<MixExecuteResultDto>.Fail(
                    ApiErrorCodes.BusinessRuleViolation,
                    $"切换被拒绝：{decision.Reason}");
            }
        }

        // 3) 落一条"已切换"记录，作为切换事实的追溯依据
        var record = new MixCheck(
            request.BatchNo,
            request.HopperWeight,
            request.BeltQty,
            decision.ResidueQty,
            MixAction.Switch,
            null,
            null,
            DateTime.Now);

        var recordId = await _mixCheckRepository.AddAsync(record, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "批次切换已执行：BatchNo={BatchNo}, Residue={Residue}, Threshold={Threshold}, RecordId={RecordId}",
            request.BatchNo, decision.ResidueQty, threshold, recordId);

        return Result<MixExecuteResultDto>.Ok(new MixExecuteResultDto
        {
            Success = true,
            BatchNo = request.BatchNo,
            ResidueQty = decision.ResidueQty,
            Threshold = threshold,
            ExecutedAt = record.CreatedAt,
            MixCheckId = recordId,
            Message = $"已切换至批次 {request.BatchNo}"
        });
    }

    /// <summary>
    /// 人工豁免批次切换。
    /// </summary>
    /// <param name="request">豁免请求。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    public async Task<Result<MixCheckDto>> WaiveAsync(
        MixWaiveRequestDto request,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.BatchNo))
        {
            return Result<MixCheckDto>.Fail(ApiErrorCodes.MissingRequiredField, "批次号不能为空。");
        }

        // 豁免必须校验操作人与原因都非空。
        if (string.IsNullOrWhiteSpace(request.WaivedBy))
        {
            return Result<MixCheckDto>.Fail(ApiErrorCodes.WaiveInfoMissing, "豁免操作人不能为空。");
        }

        if (string.IsNullOrWhiteSpace(request.WaivedReason))
        {
            return Result<MixCheckDto>.Fail(ApiErrorCodes.WaiveInfoMissing, "豁免原因不能为空。");
        }

        // V3：独立审批人必填，且不得与操作人同一人。
        // 高风险"跳批放行"必须双人参与——否则一个人就能自己申请、自己批准，
        // 留痕再完整也只是"自己给自己签字"，起不到制衡作用。
        if (string.IsNullOrWhiteSpace(request.ApprovedBy))
        {
            return Result<MixCheckDto>.Fail(ApiErrorCodes.ApprovalRequired, "独立审批人不能为空。");
        }

        if (string.Equals(request.ApprovedBy.Trim(), request.WaivedBy.Trim(),
                StringComparison.OrdinalIgnoreCase))
        {
            return Result<MixCheckDto>.Fail(
                ApiErrorCodes.ApprovalRequired, "审批人不得与豁免操作人为同一人，请由他人审批。");
        }

        var residue = request.HopperWeight - request.BeltQty;
        if (residue < 0m)
        {
            residue = 0m;
        }

        var record = new MixCheck(
            request.BatchNo,
            request.HopperWeight,
            request.BeltQty,
            residue,
            MixAction.Waive,
            request.WaivedBy,
            request.WaivedReason,
            request.ApprovedBy,
            DateTime.Now);

        var recordId = await _mixCheckRepository.AddAsync(record, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        _logger.LogWarning(
            "防混料豁免登记：BatchNo={BatchNo}, WaivedBy={WaivedBy}, ApprovedBy={ApprovedBy}, Reason={Reason}, Residue={Residue}",
            request.BatchNo, request.WaivedBy, request.ApprovedBy, request.WaivedReason, residue);

        return Result<MixCheckDto>.Ok(ToDto(record, recordId));
    }

    /// <summary>
    /// 查询防混料记录（V3）：支持批次号 / 动作 / 时间区间过滤与分页。
    /// </summary>
    /// <remarks>
    /// 默认查最近 30 天，避免全表扫描；时间上界不含，与仓储口径一致。
    /// 结果按创建时间倒序， newest first，方便现场先看最新处置。
    /// </remarks>
    public async Task<Result<PagedResult<MixCheckDto>>> QueryAsync(
        MixCheckQueryDto query, CancellationToken cancellationToken = default)
    {
        query ??= new MixCheckQueryDto();

        var to = query.To ?? DateTime.Now.AddDays(1);
        var from = query.From ?? to.AddDays(-30);
        var all = await _mixCheckRepository.GetByPeriodAsync(from, to, cancellationToken);

        var filtered = all.AsEnumerable();
        if (!string.IsNullOrWhiteSpace(query.BatchNo))
        {
            filtered = filtered.Where(x => x.BatchNo.Contains(query.BatchNo.Trim(), StringComparison.OrdinalIgnoreCase));
        }
        if (query.Action.HasValue)
        {
            filtered = filtered.Where(x => x.Action == query.Action.Value);
        }

        var page = query.Page < 1 ? 1 : query.Page;
        var pageSize = query.PageSize < 1 ? 50 : (query.PageSize > 200 ? 200 : query.PageSize);
        var ordered = filtered.OrderByDescending(x => x.CreatedAt).ToList();
        var total = ordered.Count;
        var items = ordered
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(x => ToDto(x, x.Id))
            .ToList();

        return Result<PagedResult<MixCheckDto>>.Ok(new PagedResult<MixCheckDto>
        {
            Items = items,
            Total = total,
            Page = page,
            PageSize = pageSize
        });
    }

    /// <summary>实体转 DTO。</summary>
    private static MixCheckDto ToDto(MixCheck entity, long id)
    {
        return new MixCheckDto
        {
            Id = id,
            BatchNo = entity.BatchNo,
            HopperWeight = entity.HopperWeight,
            BeltQty = entity.BeltQty,
            ResidueQty = entity.ResidueQty,
            Action = entity.Action,
            WaivedBy = entity.WaivedBy,
            WaivedReason = entity.WaivedReason,
            ApprovedBy = entity.ApprovedBy,
            CreatedAt = entity.CreatedAt
        };
    }
}
