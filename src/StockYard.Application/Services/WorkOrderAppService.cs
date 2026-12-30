using Microsoft.Extensions.Logging;
using StockYard.Application.Common;
using StockYard.Application.Interfaces;
using StockYard.Domain.Entities;
using StockYard.Domain.Enums;
using StockYard.Shared;

namespace StockYard.Application.Services;

/// <summary>
/// 作业指令应用服务。
/// </summary>
/// <remarks>
/// 职责：指令下发 + 实际量回填配对。
/// <para>"配对"指同一条指令上 PlanQty 与 ActualQty 的对应关系：下发时写计划量，
/// 回填时写实际量并置为已完成，二者永远落在同一条 <see cref="WorkOrder"/> 记录上，
/// 从而保证产量统计不会出现"计划与实际对不上账"的错配。</para>
/// </remarks>
public class WorkOrderAppService
{
    private readonly IWorkOrderRepository _workOrderRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<WorkOrderAppService> _logger;

    /// <summary>实际量相对计划量的最大允许超收比例（20%），超出视为异常。</summary>
    private const decimal MaxOverrunRatio = 0.2m;

    /// <summary>创建作业指令应用服务。</summary>
    /// <param name="workOrderRepository">作业指令仓储。</param>
    /// <param name="unitOfWork">工作单元。</param>
    /// <param name="logger">日志器。</param>
    public WorkOrderAppService(
        IWorkOrderRepository workOrderRepository,
        IUnitOfWork unitOfWork,
        ILogger<WorkOrderAppService> logger)
    {
        _workOrderRepository = workOrderRepository;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    /// <summary>
    /// 下发作业指令。
    /// </summary>
    /// <param name="request">下发请求。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    public async Task<Result<WorkOrderDto>> IssueAsync(
        CreateWorkOrderRequestDto request,
        CancellationToken cancellationToken = default)
    {
        if (request.PlanQty <= 0m)
        {
            return Result<WorkOrderDto>.Fail(ApiErrorCodes.ValidationFailed, "计划作业量必须大于 0。");
        }

        var orderNo = string.IsNullOrWhiteSpace(request.OrderNo)
            ? GenerateOrderNo()
            : request.OrderNo.Trim();

        var exists = await _workOrderRepository.GetByOrderNoAsync(orderNo, cancellationToken);
        if (exists != null)
        {
            return Result<WorkOrderDto>.Fail(ApiErrorCodes.VersionConflict, $"指令单号 {orderNo} 已存在。");
        }

        var now = DateTime.Now;
        var workOrder = new WorkOrder(
            orderNo,
            request.MachineNo,
            request.PileNo,
            request.OrderType,
            request.PlanQty,
            request.IssuedBy,
            now);

        await _workOrderRepository.AddAsync(workOrder, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "作业指令已下发：OrderNo={OrderNo}, Machine={Machine}, Type={Type}, PlanQty={PlanQty}",
            orderNo, request.MachineNo, request.OrderType, request.PlanQty);

        return Result<WorkOrderDto>.Ok(ToDto(workOrder));
    }

    /// <summary>
    /// 回填实际完成量，与计划量配对。
    /// </summary>
    /// <param name="request">回填请求。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    public async Task<Result<WorkOrderDto>> CompleteAsync(
        CompleteWorkOrderRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var workOrder = await _workOrderRepository.GetByIdAsync(request.Id, cancellationToken);
        if (workOrder == null)
        {
            return Result<WorkOrderDto>.Fail(ApiErrorCodes.WorkOrderNotFound, "作业指令不存在。");
        }

        if (workOrder.Status == WorkOrderStatus.Cancelled)
        {
            return Result<WorkOrderDto>.Fail(ApiErrorCodes.InvalidStateTransition, "已取消的指令不能回填实际量。");
        }

        if (request.ActualQty < 0m)
        {
            return Result<WorkOrderDto>.Fail(ApiErrorCodes.ValidationFailed, "实际完成量不能为负数。");
        }

        var maxAllowed = workOrder.PlanQty * (1m + MaxOverrunRatio);
        if (request.ActualQty > maxAllowed)
        {
            return Result<WorkOrderDto>.Fail(
                ApiErrorCodes.QuantityOutOfRange,
                $"实际完成量 {request.ActualQty} 超过计划量 {workOrder.PlanQty} 的允许上限 {maxAllowed}。");
        }

        var finishedAt = request.FinishedAt ?? DateTime.Now;
        workOrder.Complete(request.ActualQty, finishedAt);

        await _workOrderRepository.UpdateAsync(workOrder, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "作业指令实际量回填：OrderNo={OrderNo}, PlanQty={PlanQty}, ActualQty={ActualQty}",
            workOrder.OrderNo, workOrder.PlanQty, workOrder.ActualQty);

        return Result<WorkOrderDto>.Ok(ToDto(workOrder));
    }

    /// <summary>
    /// 分页查询作业指令。
    /// </summary>
    /// <param name="machineNo">设备编号过滤。</param>
    /// <param name="status">状态过滤。</param>
    /// <param name="page">页码（从 1 开始）。</param>
    /// <param name="pageSize">每页条数。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    public async Task<Result<PagedResult<WorkOrderDto>>> GetPagedAsync(
        string? machineNo,
        WorkOrderStatus? status,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        page = page < 1 ? 1 : page;
        pageSize = pageSize < 1 || pageSize > 200 ? 20 : pageSize;

        var (items, total) = await _workOrderRepository.PagedAsync(machineNo, status, page, pageSize, cancellationToken);
        var list = items.Select(ToDto).ToList();

        return Result<PagedResult<WorkOrderDto>>.Ok(PagedResult<WorkOrderDto>.Create(list, total, page, pageSize));
    }

    /// <summary>
    /// 生成指令单号：WO + yyyyMMdd + 6 位随机数（由服务端生成，保证唯一）。
    /// </summary>
    private static string GenerateOrderNo()
    {
        var suffix = Random.Shared.Next(0, 999999).ToString("D6");
        return $"WO{DateTime.Now:yyyyMMdd}{suffix}";
    }

    /// <summary>实体转 DTO。</summary>
    private static WorkOrderDto ToDto(WorkOrder entity)
    {
        return new WorkOrderDto
        {
            Id = entity.Id,
            OrderNo = entity.OrderNo,
            MachineNo = entity.MachineNo,
            PileNo = entity.PileNo,
            OrderType = entity.OrderType,
            PlanQty = entity.PlanQty,
            ActualQty = entity.ActualQty,
            Status = entity.Status,
            IssuedBy = entity.IssuedBy,
            IssuedAt = entity.IssuedAt,
            FinishedAt = entity.FinishedAt,
            // 三项评价指标（需求 S3.2.5/6/7）与偏差原因（S3.2.8）
            DeviationRate = entity.DeviationRate,
            ResponseMinutes = entity.ResponseMinutes,
            SupershootRatio = entity.SupershootRatio,
            DeviationCause = entity.DeviationCause,
            DeviationCauseLabel = entity.DeviationCause is null
                ? null
                : DeviationCauseLabels.Label(entity.DeviationCause.Value),
            PairedCalibVer = entity.PairedCalibVer
        };
    }
}
