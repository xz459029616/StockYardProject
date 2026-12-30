using Microsoft.Extensions.Logging;
using StockYard.Application.Common;
using StockYard.Application.Interfaces;
using StockYard.Domain.Entities;
using StockYard.Domain.Enums;
using StockYard.Domain.Rules;
using StockYard.Shared;

namespace StockYard.Application.Services;

/// <summary>
/// 作业进度看板服务（任务 S2.4 + CR-010）。
/// </summary>
/// <remarks>
/// <para><strong>计划侧</strong>：读 work_plan（翻车机来料计划 / 汽车矿任务 / 挖机任务量 / 大机作业计划），
/// 每条记录带来源与更新时间。<strong>执行侧</strong>：读 work_order（真实作业指令），
/// 已完成指令的 ActualQty 汇总为实际量，待执行/执行中的指令数为 RunningOrderCount。</para>
/// <para>服务端按任务类型自动配对两路数据，<strong>不把实际量写回计划表</strong>，
/// 杜绝看板沦为"人工录入看板"（S2.4 注意事项）。</para>
/// <para>CR-010：近 7 日计划 vs 实际折线图，由 GetDashboardAsync 一次返回 Trend。</para>
/// </remarks>
public sealed class WorkProgressService
{
    private readonly IWorkPlanRepository _planRepository;
    private readonly IWorkOrderRepository _orderRepository;
    private readonly ILogger<WorkProgressService> _logger;

    /// <summary>趋势天数（CR-010 明确近 7 日）。</summary>
    private const int TrendDays = 7;

    public WorkProgressService(
        IWorkPlanRepository planRepository,
        IWorkOrderRepository orderRepository,
        ILogger<WorkProgressService> logger)
    {
        _planRepository = planRepository;
        _orderRepository = orderRepository;
        _logger = logger;
    }

    /// <summary>
    /// 生成作业进度看板汇总（四类任务 + 近 7 日趋势 + 大机执行状态）。
    /// </summary>
    public async Task<Result<WorkProgressDashboardDto>> GetDashboardAsync(
        DateTime? statDate, CancellationToken cancellationToken = default)
    {
        var date = (statDate ?? DateTime.Today).Date;
        var from = date.AddDays(-(TrendDays - 1));
        var to = date.AddDays(1); // 区间上界不含

        var plans = await _planRepository.GetByPeriodAsync(from, date, cancellationToken);
        var orders = await _orderRepository.GetByIssuedPeriodAsync(from, to, cancellationToken);

        var dashboard = new WorkProgressDashboardDto
        {
            StatDate = date,
            GeneratedAt = DateTime.Now
        };

        // ---------- 四类任务计划 vs 实际 ----------
        foreach (PlanTaskType type in Enum.GetValues<PlanTaskType>())
        {
            // 计划与实际必须落在同一自然日，否则实际量会把 7 天数据累加到单日计划上
            // （黑盒测试发现：翻车机计划 1500 t 却显示实际 7410 t）。
            var typePlans = plans.Where(x => x.TaskType == type && x.PlanDate == date).ToList();
            var typeOrders = orders
                .Where(x => MatchesTaskType(x, type) && x.IssuedAt.Date == date)
                .ToList();

            var planQty = typePlans.Sum(x => x.PlanQty);
            // 执行中的指令也会回填部分实际量（如已干 860 t / 计划 1500 t），
            // 这部分必须计入进度，否则当天看板永远显示 0 而失去调度意义。
            var actualQty = typeOrders
                .Where(x => x.Status != WorkOrderStatus.Cancelled)
                .Sum(x => x.ActualQty);
            var running = typeOrders.Count(x => x.Status is WorkOrderStatus.Pending or WorkOrderStatus.InProgress);
            var completed = typeOrders.Count(x => x.Status == WorkOrderStatus.Completed);

            var state = WorkProgressRule.Evaluate(planQty, actualQty, running > 0);

            dashboard.Blocks.Add(new WorkProgressBlockDto
            {
                TaskType = type,
                TaskTypeName = PlanTaskTypeLabel(type),
                PlanQty = Math.Round(planQty, 3),
                ActualQty = Math.Round(actualQty, 3),
                RemainingQty = Math.Round(Math.Max(0m, planQty - actualQty), 3),
                CompletionRate = WorkProgressRule.CompletionRate(planQty, actualQty),
                State = state,
                StateLabel = WorkProgressRule.Label(state),
                RunningOrderCount = running,
                CompletedOrderCount = completed,
                SourceLabel = BuildSourceLabel(typePlans),
                IsAutomatic = typePlans.Count > 0 && typePlans.All(x => x.SourceKind == PlanSourceKind.Automatic),
                SourceUpdatedAt = typePlans.Count > 0
                    ? typePlans.Max(x => x.SourceUpdatedAt)
                    : null,
                PlanRecordCount = typePlans.Count
            });
        }

        // ---------- CR-010：近 7 日计划 vs 实际趋势 ----------
        for (var i = 0; i < TrendDays; i++)
        {
            var day = from.AddDays(i);
            var dayPlans = plans.Where(x => x.PlanDate == day).ToList();
            var dayOrders = orders.Where(x => x.IssuedAt.Date == day).ToList();
            var planQty = dayPlans.Sum(x => x.PlanQty);
            var actualQty = dayOrders
                .Where(x => x.Status != WorkOrderStatus.Cancelled)
                .Sum(x => x.ActualQty);

            dashboard.Trend.Add(new WorkProgressTrendDto
            {
                StatDate = day,
                PlanQty = Math.Round(planQty, 3),
                ActualQty = Math.Round(actualQty, 3),
                CompletionRate = WorkProgressRule.CompletionRate(planQty, actualQty)
            });
        }

        // ---------- 大机执行状态（执行侧明细） ----------
        var runningOrders = orders
            .Where(x => x.Status is WorkOrderStatus.Pending or WorkOrderStatus.InProgress)
            .OrderBy(x => x.IssuedAt)
            .ToList();

        dashboard.RunningMachineOrderCount = runningOrders.Count;
        dashboard.RunningMachineOrders = runningOrders.Select(x => new RunningMachineOrderDto
        {
            OrderNo = x.OrderNo,
            MachineNo = x.MachineNo ?? string.Empty,
            PileNo = x.PileNo ?? string.Empty,
            OrderType = (int)x.OrderType,
            OrderTypeName = OrderTypeLabel(x.OrderType),
            PlanQty = x.PlanQty,
            ActualQty = x.ActualQty,
            Status = (int)x.Status,
            StatusLabel = WorkOrderStatusLabel(x.Status),
            IssuedAt = x.IssuedAt,
            IssuedBy = x.IssuedBy ?? string.Empty
        }).ToList();

        _logger.LogInformation(
            "作业进度看板生成： StatDate={Date}，计划 {PlanBlocks}/{PlanCount}，执行中指令 {Running}",
            date.ToString("yyyy-MM-dd"), dashboard.Blocks.Count(x => x.PlanRecordCount > 0),
            dashboard.Blocks.Sum(x => x.PlanRecordCount), runningOrders.Count);

        return Result<WorkProgressDashboardDto>.Ok(dashboard);
    }

    /// <summary>新增作业计划（人工补录须录入人；自动来源由集成接口使用）。</summary>
    public async Task<Result<WorkPlanDto>> CreatePlanAsync(
        WorkPlanCreateDto request, CancellationToken cancellationToken = default)
    {
        if (request.PlanQty <= 0m)
        {
            return Result<WorkPlanDto>.Fail(ApiErrorCodes.ValidationFailed, "计划量必须大于 0。");
        }
        if (string.IsNullOrWhiteSpace(request.SourceName))
        {
            return Result<WorkPlanDto>.Fail(ApiErrorCodes.MissingRequiredField, "数据来源不能为空。");
        }
        if (request.SourceKind == PlanSourceKind.Manual && string.IsNullOrWhiteSpace(request.EnteredBy))
        {
            return Result<WorkPlanDto>.Fail(ApiErrorCodes.MissingRequiredField, "人工补录必须填写录入人。");
        }

        var plan = new WorkPlan(
            request.PlanDate,
            request.TaskType,
            request.PlanQty,
            request.SourceKind,
            request.SourceName,
            request.SourceUpdatedAt ?? DateTime.Now,
            request.PileNo,
            request.MachineNo,
            request.EnteredBy,
            request.Remark,
            DateTime.Now);

        await _planRepository.AddAsync(plan, cancellationToken);
        return Result<WorkPlanDto>.Ok(ToDto(plan));
    }

    /// <summary>作业计划分页查询。</summary>
    public async Task<Result<PagedResult<WorkPlanDto>>> GetPagedAsync(
        PlanTaskType? taskType, DateTime? from, DateTime? to,
        int page, int pageSize, CancellationToken cancellationToken = default)
    {
        page = page < 1 ? 1 : page;
        pageSize = pageSize < 1 || pageSize > 200 ? 20 : pageSize;

        var (items, total) = await _planRepository.PagedAsync(taskType, from, to, page, pageSize, cancellationToken);
        return Result<PagedResult<WorkPlanDto>>.Ok(
            PagedResult<WorkPlanDto>.Create(items.Select(ToDto).ToList(), total, page, pageSize));
    }

    /// <summary>
    /// 计划任务类型与作业指令的配对规则。
    /// </summary>
    /// <remarks>
    /// 计划侧按"业务来源"分类（翻车机 / 汽车矿 / 挖机 / 大机），执行侧 work_order 按设备分类。
    /// 用设备编号前缀建立映射：EX=翻车机、TR=汽车矿、EXC=挖机；其余（M-xxx 等大机）归入大机作业。
    /// 这样配对完全由服务端完成，无需人工汇总（S2.4 验收标准③）。
    /// </remarks>
    private static bool MatchesTaskType(WorkOrder order, PlanTaskType type)
    {
        var machine = order.MachineNo ?? string.Empty;
        return type switch
        {
            PlanTaskType.CarDumper => machine.StartsWith("EX-", StringComparison.OrdinalIgnoreCase),
            PlanTaskType.TruckOre => machine.StartsWith("TR-", StringComparison.OrdinalIgnoreCase),
            PlanTaskType.Excavator => machine.StartsWith("EXC-", StringComparison.OrdinalIgnoreCase),
            // 其余大机（M-101 / M-102 / M-103 ...）归入大机作业
            PlanTaskType.Machine => !machine.StartsWith("EX-", StringComparison.OrdinalIgnoreCase)
                                 && !machine.StartsWith("TR-", StringComparison.OrdinalIgnoreCase)
                                 && !machine.StartsWith("EXC-", StringComparison.OrdinalIgnoreCase),
            _ => false
        };
    }

    private static string BuildSourceLabel(List<WorkPlan> plans)
    {
        if (plans.Count == 0) return "无计划数据";
        var parts = plans
            .Select(x => $"{x.SourceName}{(x.SourceKind == PlanSourceKind.Manual ? "（人工补录）" : "（自动）")}")
            .Distinct(StringComparer.Ordinal)
            .ToList();
        return string.Join(" / ", parts);
    }

    private static string PlanTaskTypeLabel(PlanTaskType type) => type switch
    {
        PlanTaskType.CarDumper => "翻车机来料计划",
        PlanTaskType.TruckOre => "汽车矿任务",
        PlanTaskType.Excavator => "挖机任务量",
        PlanTaskType.Machine => "大机作业计划",
        _ => "未知"
    };

    private static string OrderTypeLabel(OrderType type) => type switch
    {
        OrderType.Stocking => "堆料",
        OrderType.Reclaiming => "取料",
        OrderType.Expanding => "扩堆",
        OrderType.Reducing => "减堆",
        _ => "未知"
    };

    private static string WorkOrderStatusLabel(WorkOrderStatus status) => status switch
    {
        WorkOrderStatus.Pending => "待执行",
        WorkOrderStatus.InProgress => "执行中",
        WorkOrderStatus.Completed => "已完成",
        WorkOrderStatus.Cancelled => "已取消",
        _ => "未知"
    };

    private static WorkPlanDto ToDto(WorkPlan x) => new()
    {
        Id = x.Id,
        PlanDate = x.PlanDate,
        TaskType = x.TaskType,
        PileNo = x.PileNo,
        MachineNo = x.MachineNo,
        PlanQty = x.PlanQty,
        SourceKind = x.SourceKind,
        SourceName = x.SourceName,
        SourceUpdatedAt = x.SourceUpdatedAt,
        EnteredBy = x.EnteredBy,
        Remark = x.Remark,
        CreatedAt = x.CreatedAt
    };
}
