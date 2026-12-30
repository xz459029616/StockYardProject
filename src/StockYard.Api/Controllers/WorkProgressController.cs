using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StockYard.Api.Authorization;
using StockYard.Application.Services;
using StockYard.Domain.Enums;
using StockYard.Shared;

namespace StockYard.Api.Controllers;

/// <summary>
/// 作业进度看板接口（任务 S2.4 + CR-010 近 7 日趋势）。
/// </summary>
[ApiController]
[Route("api/work-progress")]
[Produces("application/json")]
[Authorize]
public sealed class WorkProgressController : ControllerBase
{
    private readonly WorkProgressService _service;

    public WorkProgressController(WorkProgressService service) => _service = service;

    /// <summary>作业进度看板汇总（四类任务计划 vs 实际 + 近 7 日趋势 + 大机执行状态）。</summary>
    [HttpGet("dashboard")]
    public async Task<ActionResult<ApiResponse<WorkProgressDashboardDto>>> GetDashboard(
        [FromQuery] DateTime? statDate, CancellationToken cancellationToken = default)
    {
        var result = await _service.GetDashboardAsync(statDate, cancellationToken);
        return Ok(ApiResponse<WorkProgressDashboardDto>.Ok(result.Data!));
    }

    /// <summary>作业计划分页查询（可查来源与录入人，支撑数据可信度核对）。</summary>
    [HttpGet("plans")]
    public async Task<ActionResult<ApiResponse<PagedResult<WorkPlanDto>>>> GetPlans(
        [FromQuery] PlanTaskType? taskType,
        [FromQuery] DateTime? from,
        [FromQuery] DateTime? to,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var result = await _service.GetPagedAsync(taskType, from, to, page, pageSize, cancellationToken);
        return result.Success
            ? Ok(ApiResponse<PagedResult<WorkPlanDto>>.Ok(result.Data!))
            : BadRequest(ApiResponse<PagedResult<WorkPlanDto>>.Fail(result.Code, result.Message));
    }

    /// <summary>新增作业计划（人工补录须填录入人，标明是否自动）。</summary>
    [HttpPost("plans")]
    [Authorize(Roles = ApiRoles.WorkOrder)]
    public async Task<ActionResult<ApiResponse<WorkPlanDto>>> CreatePlan(
        [FromBody] WorkPlanCreateDto request, CancellationToken cancellationToken)
    {
        var result = await _service.CreatePlanAsync(request, cancellationToken);
        return result.Success
            ? Ok(ApiResponse<WorkPlanDto>.Ok(result.Data!))
            : BadRequest(ApiResponse<WorkPlanDto>.Fail(result.Code, result.Message));
    }
}
