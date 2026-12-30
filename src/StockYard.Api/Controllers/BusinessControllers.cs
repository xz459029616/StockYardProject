using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StockYard.Api.Authorization;
using StockYard.Application.Services;
using StockYard.Domain.Enums;
using StockYard.Shared;

namespace StockYard.Api.Controllers;

/// <summary>
/// 双库对比与偏差归因接口（A4 / A5）。
/// </summary>
/// <remarks>
/// <para><strong>归因必填</strong>：本接口是"只做对比不做归因"风险的控制点。
/// 归因字段与对比同时上线，否则三个月后会出现"知道数据不准但依然不准"的局面。</para>
/// <para><strong>趋势标记</strong>：连续同向偏移自动置位，指向设备问题而非控制问题。</para>
/// </remarks>
[ApiController]
[Route("api/compare")]
[Produces("application/json")]
[Authorize]
public sealed class CompareController : ControllerBase
{
    private readonly CompareAppService _service;

    /// <summary>构造对比控制器。</summary>
    public CompareController(CompareAppService service)
    {
        _service = service;
    }

    /// <summary>
    /// 手动触发一次对比（A4）。通常由定时任务自动调用，此接口供人工补算使用。
    /// </summary>
    /// <param name="request">对比请求。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    [HttpPost("run")]
    [Authorize(Roles = ApiRoles.Compare)]
    public async Task<ActionResult<ApiResponse<CompareResultDto>>> Run(
        [FromBody] CompareRequestDto request,
        CancellationToken cancellationToken)
    {
        var result = await _service.CompareAsync(request, cancellationToken);
        if (!result.Success)
        {
            return BadRequest(ApiResponse<CompareResultDto>.Fail(result.Code, result.Message));
        }

        return Ok(ApiResponse<CompareResultDto>.Ok(result.Data));
    }

    /// <summary>
    /// 对比台账分页查询（A4）。严重偏差项置顶返回。
    /// </summary>
    /// <param name="pileNo">堆号筛选，为空则不过滤。</param>
    /// <param name="level">偏差分级筛选，为空则不过滤。</param>
    /// <param name="onlyDeviation">仅返回有偏差（非正常级）的记录；默认 false，向后兼容旧调用。</param>
    /// <param name="page">页码。</param>
    /// <param name="pageSize">每页条数。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    [HttpGet]
    public async Task<ActionResult<ApiResponse<PagedResult<CompareResultDto>>>> GetPaged(
        [FromQuery] string? pileNo,
        [FromQuery] CompareLevel? level,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] bool onlyDeviation = false,
        CancellationToken cancellationToken = default)
    {
        var result = await _service.GetPagedAsync(pileNo, level, page, pageSize, onlyDeviation, cancellationToken);
        if (!result.Success)
        {
            return BadRequest(ApiResponse<PagedResult<CompareResultDto>>.Fail(result.Code, result.Message));
        }

        return Ok(ApiResponse<PagedResult<CompareResultDto>>.Ok(result.Data));
    }

    /// <summary>
    /// 偏差归因提交（A5）。归因类型必填，不允许留空。
    /// </summary>
    /// <param name="request">归因请求。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    [HttpPost("cause")]
    [Authorize(Roles = ApiRoles.Compare)]
    public async Task<ActionResult<ApiResponse<CompareResultDto>>> AssignCause(
        [FromBody] AssignCauseRequestDto request,
        CancellationToken cancellationToken)
    {
        var result = await _service.AssignCauseAsync(request, cancellationToken);
        if (!result.Success)
        {
            return BadRequest(ApiResponse<CompareResultDto>.Fail(result.Code, result.Message));
        }

        return Ok(ApiResponse<CompareResultDto>.Ok(result.Data));
    }
}

/// <summary>
/// 物料充足性预警接口（A8）。
/// </summary>
/// <remarks>
/// 预警结果同时通过 SignalR 推送（见 <c>AlertHub</c>），此接口用于首次加载与手动刷新。
/// </remarks>
[ApiController]
[Route("api/alert")]
[Produces("application/json")]
[Authorize]
public sealed class MaterialAlertController : ControllerBase
{
    private readonly MaterialAlertAppService _service;

    /// <summary>构造预警控制器。</summary>
    public MaterialAlertController(MaterialAlertAppService service)
    {
        _service = service;
    }

    /// <summary>
    /// 查询物料充足性预警列表（A8）。按可支撑天数升序，红色预警在前。
    /// </summary>
    /// <param name="cancellationToken">取消令牌。</param>
    [HttpGet("material")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<MaterialAlertDto>>>> GetMaterialAlerts(
        CancellationToken cancellationToken = default)
    {
        var result = await _service.CalculateAsync(cancellationToken);
        if (!result.Success)
        {
            return BadRequest(ApiResponse<IReadOnlyList<MaterialAlertDto>>.Fail(result.Code, result.Message));
        }

        return Ok(ApiResponse<IReadOnlyList<MaterialAlertDto>>.Ok(result.Data));
    }
}

/// <summary>
/// 作业指令接口（A9 / A10）。
/// </summary>
/// <remarks>
/// 指令下发后由标定增量自动回填实际完成量（配对机制），前端不做手工填报。
/// </remarks>
[ApiController]
[Route("api/workorder")]
[Produces("application/json")]
[Authorize]
public sealed class WorkOrderController : ControllerBase
{
    private readonly WorkOrderAppService _service;

    /// <summary>构造作业指令控制器。</summary>
    public WorkOrderController(WorkOrderAppService service)
    {
        _service = service;
    }

    /// <summary>
    /// 下发作业指令（A9）。指令编号由服务端生成。
    /// </summary>
    /// <param name="request">指令请求。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    [HttpPost]
    [Authorize(Roles = ApiRoles.WorkOrder)]
    public async Task<ActionResult<ApiResponse<WorkOrderDto>>> Issue(
        [FromBody] CreateWorkOrderRequestDto request,
        CancellationToken cancellationToken)
    {
        var result = await _service.IssueAsync(request, cancellationToken);
        if (!result.Success)
        {
            return BadRequest(ApiResponse<WorkOrderDto>.Fail(result.Code, result.Message));
        }

        return Ok(ApiResponse<WorkOrderDto>.Ok(result.Data));
    }

    /// <summary>
    /// 完成作业指令并回填实际量（A10）。
    /// </summary>
    /// <param name="request">完成请求，指令主键包含在请求体中。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    [HttpPost("complete")]
    [Authorize(Roles = ApiRoles.WorkOrder)]
    public async Task<ActionResult<ApiResponse<WorkOrderDto>>> Complete(
        [FromBody] CompleteWorkOrderRequestDto request,
        CancellationToken cancellationToken)
    {
        var result = await _service.CompleteAsync(request, cancellationToken);
        if (!result.Success)
        {
            return BadRequest(ApiResponse<WorkOrderDto>.Fail(result.Code, result.Message));
        }

        return Ok(ApiResponse<WorkOrderDto>.Ok(result.Data));
    }

    /// <summary>
    /// 作业指令分页查询（A10）。
    /// </summary>
    /// <param name="machineNo">设备编号筛选，为空则不过滤。</param>
    /// <param name="status">状态筛选，为空则不过滤。</param>
    /// <param name="page">页码。</param>
    /// <param name="pageSize">每页条数。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    [HttpGet]
    public async Task<ActionResult<ApiResponse<PagedResult<WorkOrderDto>>>> GetPaged(
        [FromQuery] string? machineNo,
        [FromQuery] WorkOrderStatus? status,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var result = await _service.GetPagedAsync(machineNo, status, page, pageSize, cancellationToken);
        if (!result.Success)
        {
            return BadRequest(ApiResponse<PagedResult<WorkOrderDto>>.Fail(result.Code, result.Message));
        }

        return Ok(ApiResponse<PagedResult<WorkOrderDto>>.Ok(result.Data));
    }
}

/// <summary>
/// 防混料批次切换接口（A6 / A7）。
/// </summary>
/// <remarks>
/// <para><strong>服务端裁决</strong>：切换是否允许完全由服务端判定，前端只负责根据返回值置灰按钮与展示信息。
/// 前端自行判断余料是否可接受等于没有约束。</para>
/// <para><strong>豁免留痕</strong>：豁免必须填写原因并记录批准人，操作员不可自行放行。</para>
/// </remarks>
[ApiController]
[Route("api/mixcheck")]
[Produces("application/json")]
[Authorize]
public sealed class MixCheckController : ControllerBase
{
    private readonly MixCheckAppService _service;
    private readonly MixCheckReportService _reportService;

    /// <summary>构造防混料控制器。</summary>
    public MixCheckController(MixCheckAppService service, MixCheckReportService reportService)
    {
        _service = service;
        _reportService = reportService;
    }

    /// <summary>
    /// 防混料阈值校准报告：余料分布（P50/P90/最大值/出现频次/波动幅度）+ 豁免次数统计。
    /// S2.1 验收标准② / S2.2 工作内容⑤ / REQ-013。
    /// </summary>
    [HttpGet("report")]
    public async Task<ActionResult<ApiResponse<MixCheckReportDto>>> GetReport(
        [FromQuery] int days = MixCheckReportService.DefaultWindowDays,
        CancellationToken cancellationToken = default)
    {
        var result = await _reportService.GetReportAsync(days, cancellationToken);
        return Ok(ApiResponse<MixCheckReportDto>.Ok(result.Data!));
    }

    /// <summary>
    /// 批次切换校验（A6）。返回是否允许切换、余料量与需要采取的动作。
    /// </summary>
    /// <param name="request">切换校验请求。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    [HttpPost("switch")]
    [Authorize(Roles = ApiRoles.MixCheck)]
    public async Task<ActionResult<ApiResponse<MixSwitchResponseDto>>> Switch(
        [FromBody] MixSwitchRequestDto request,
        CancellationToken cancellationToken)
    {
        var result = await _service.EvaluateSwitchAsync(request, cancellationToken);
        if (!result.Success)
        {
            return BadRequest(ApiResponse<MixSwitchResponseDto>.Fail(result.Code, result.Message));
        }

        return Ok(ApiResponse<MixSwitchResponseDto>.Ok(result.Data));
    }

    /// <summary>
    /// 执行批次切换（A6/A7）。
    /// </summary>
    /// <returns>执行结果。</returns>
    /// <remarks>
    /// 与 <c>POST /api/mixcheck/switch</c> 的区别：后者只是校验（不改状态），
    /// 本接口会真正执行切换并落库记录。执行时服务端会重新裁决余料，
    /// 不信任前端传回的校验结论。
    /// </remarks>
    [HttpPost("execute")]
    [Authorize(Roles = ApiRoles.MixCheck)]
    public async Task<ActionResult<ApiResponse<MixExecuteResultDto>>> Execute(
        [FromBody] MixExecuteRequestDto request,
        CancellationToken cancellationToken)
    {
        var result = await _service.ExecuteSwitchAsync(request, cancellationToken);
        if (!result.Success)
        {
            return BadRequest(ApiResponse<MixExecuteResultDto>.Fail(result.Code, result.Message));
        }

        return Ok(ApiResponse<MixExecuteResultDto>.Ok(result.Data));
    }

    /// <summary>
    /// 余料豁免申请（A7）。原因与独立审批人必填，审批人不得与操作人同一人（V3）。
    /// </summary>
    [HttpPost("waive")]
    [Authorize(Roles = ApiRoles.MixCheck)]
    public async Task<ActionResult<ApiResponse<MixCheckDto>>> Waive(
        [FromBody] MixWaiveRequestDto request,
        CancellationToken cancellationToken)
    {
        var result = await _service.WaiveAsync(request, cancellationToken);
        if (!result.Success)
        {
            return BadRequest(ApiResponse<MixCheckDto>.Fail(result.Code, result.Message));
        }

        return Ok(ApiResponse<MixCheckDto>.Ok(result.Data));
    }

    /// <summary>
    /// 防混料记录查询（V3）：按批次号 / 处置动作 / 时间区间分页查询，用于追溯与豁免审计。
    /// </summary>
    /// <param name="batchNo">批次号过滤，为空不限。</param>
    /// <param name="action">处置动作过滤（0=清空 1=切换 2=豁免），为空不限。</param>
    /// <param name="from">起始时间（UTC，含）。</param>
    /// <param name="to">结束时间（UTC，不含）。</param>
    /// <param name="page">页码，从 1 开始。</param>
    /// <param name="pageSize">每页条数，最大 200。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    [HttpGet("records")]
    public async Task<ActionResult<ApiResponse<PagedResult<MixCheckDto>>>> QueryRecords(
        [FromQuery] string? batchNo = null,
        [FromQuery] MixAction? action = null,
        [FromQuery] DateTime? from = null,
        [FromQuery] DateTime? to = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50,
        CancellationToken cancellationToken = default)
    {
        var result = await _service.QueryAsync(new MixCheckQueryDto
        {
            BatchNo = batchNo,
            Action = action,
            From = from,
            To = to,
            Page = page,
            PageSize = pageSize
        }, cancellationToken);

        if (!result.Success)
        {
            return BadRequest(ApiResponse<PagedResult<MixCheckDto>>.Fail(result.Code, result.Message));
        }

        return Ok(ApiResponse<PagedResult<MixCheckDto>>.Ok(result.Data));
    }
}

/// <summary>交接班接口（A11）。</summary>
[ApiController]
[Route("api/handover")]
[Produces("application/json")]
[Authorize]
public sealed class HandoverController : ControllerBase
{
    private readonly HandoverAppService _service;

    /// <summary>构造交接班控制器。</summary>
    public HandoverController(HandoverAppService service)
    {
        _service = service;
    }

    /// <summary>
    /// 提交交接班确认（A11）。双方身份与时间落库，未完成任务以快照形式保存。
    /// </summary>
    /// <param name="request">交接请求。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    [HttpPost]
    [Authorize(Roles = ApiRoles.AllInternal)]
    public async Task<ActionResult<ApiResponse<ShiftHandoverDto>>> Create(
        [FromBody] ShiftHandoverRequestDto request,
        CancellationToken cancellationToken)
    {
        var result = await _service.CreateAsync(request, cancellationToken);
        if (!result.Success)
        {
            return BadRequest(ApiResponse<ShiftHandoverDto>.Fail(result.Code, result.Message));
        }

        return Ok(ApiResponse<ShiftHandoverDto>.Ok(result.Data));
    }

    /// <summary>
    /// 查询交接班记录（A11）。
    /// </summary>
    /// <param name="page">页码，从 1 开始。</param>
    /// <param name="pageSize">每页条数。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>交接班记录分页结果，按交接时间倒序。</returns>
    /// <remarks>
    /// 需求 A11-03 要求"确认后显示确认时间与快照条数"——
    /// 没有查询接口，交接班看板就只能是空的。
    /// </remarks>
    [HttpGet]
    public async Task<ActionResult<ApiResponse<PagedResult<ShiftHandoverDto>>>> GetPaged(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var result = await _service.GetPagedAsync(page, pageSize, cancellationToken);
        if (!result.Success)
        {
            return BadRequest(ApiResponse<PagedResult<ShiftHandoverDto>>.Fail(result.Code, result.Message));
        }

        return Ok(ApiResponse<PagedResult<ShiftHandoverDto>>.Ok(result.Data));
    }
}

/// <summary>
/// 作业参数预设模板接口（S2.6）。
/// </summary>
/// <remarks>
/// 模板只存储参数，不含下发动作；调用模板后仍需人工确认才能执行。
/// </remarks>
[ApiController]
[Route("api/paramtemplate")]
[Produces("application/json")]
[Authorize]
public sealed class ParamTemplateController : ControllerBase
{
    private readonly ParamTemplateAppService _service;

    /// <summary>构造参数模板控制器。</summary>
    public ParamTemplateController(ParamTemplateAppService service)
    {
        _service = service;
    }

    /// <summary>新增模板。</summary>
    /// <param name="request">模板请求。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    [HttpPost]
    [Authorize(Roles = ApiRoles.ParamTemplate)]
    public async Task<ActionResult<ApiResponse<ParamTemplateDto>>> Create(
        [FromBody] ParamTemplateRequestDto request,
        CancellationToken cancellationToken)
    {
        var result = await _service.CreateAsync(request, cancellationToken);
        if (!result.Success)
        {
            return BadRequest(ApiResponse<ParamTemplateDto>.Fail(result.Code, result.Message));
        }

        return Ok(ApiResponse<ParamTemplateDto>.Ok(result.Data));
    }

    /// <summary>更新模板。</summary>
    /// <param name="id">模板主键。</param>
    /// <param name="request">模板请求。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    [HttpPut("{id:long}")]
    [Authorize(Roles = ApiRoles.ParamTemplate)]
    public async Task<ActionResult<ApiResponse<ParamTemplateDto>>> Update(
        long id,
        [FromBody] ParamTemplateRequestDto request,
        CancellationToken cancellationToken)
    {
        var result = await _service.UpdateAsync(id, request, cancellationToken);
        if (!result.Success)
        {
            return BadRequest(ApiResponse<ParamTemplateDto>.Fail(result.Code, result.Message));
        }

        return Ok(ApiResponse<ParamTemplateDto>.Ok(result.Data));
    }

    /// <summary>删除模板。</summary>
    /// <param name="id">模板主键。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    [HttpDelete("{id:long}")]
    [Authorize(Roles = ApiRoles.ParamTemplate)]
    public async Task<ActionResult<ApiResponse<bool>>> Delete(long id, CancellationToken cancellationToken)
    {
        var result = await _service.DeleteAsync(id, cancellationToken);
        if (!result.Success)
        {
            return BadRequest(ApiResponse<bool>.Fail(result.Code, result.Message));
        }

        return Ok(ApiResponse<bool>.Ok(result.Data));
    }

    /// <summary>查询单个模板。</summary>
    /// <param name="id">模板主键。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    [HttpGet("{id:long}")]
    public async Task<ActionResult<ApiResponse<ParamTemplateDto>>> GetById(long id, CancellationToken cancellationToken)
    {
        var result = await _service.GetByIdAsync(id, cancellationToken);
        if (!result.Success)
        {
            return BadRequest(ApiResponse<ParamTemplateDto>.Fail(result.Code, result.Message));
        }

        return Ok(ApiResponse<ParamTemplateDto>.Ok(result.Data));
    }

    /// <summary>分页查询模板。</summary>
    /// <param name="pileNo">堆号筛选。</param>
    /// <param name="page">页码。</param>
    /// <param name="pageSize">每页条数。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    [HttpGet]
    public async Task<ActionResult<ApiResponse<PagedResult<ParamTemplateDto>>>> GetPaged(
        [FromQuery] string? pileNo,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var result = await _service.GetPagedAsync(pileNo, page, pageSize, cancellationToken);
        if (!result.Success)
        {
            return BadRequest(ApiResponse<PagedResult<ParamTemplateDto>>.Fail(result.Code, result.Message));
        }

        return Ok(ApiResponse<PagedResult<ParamTemplateDto>>.Ok(result.Data));
    }
}

/// <summary>
/// 生产日报接口（A12）。
/// </summary>
/// <remarks>
/// 日报由后端统一汇总台账、作业与对比三个数据源，
/// 保证与看板、料堆台账等页面的口径完全一致（需求 A2-03）。
/// </remarks>
[ApiController]
[Route("api/report")]
[Produces("application/json")]
[Authorize]
public sealed class ReportController : ControllerBase
{
    private readonly ReportAppService _service;

    /// <summary>构造日报控制器。</summary>
    public ReportController(ReportAppService service)
    {
        _service = service;
    }

    /// <summary>
    /// 生成生产日报（A12）。
    /// </summary>
    /// <param name="date">报表日期，格式 yyyy-MM-dd；不传取当天。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>日报数据，含行集合、偏差清单与汇总指标。</returns>
    /// <remarks>
    /// 行级必带 <c>calibVer</c>，可追溯到标定版本与关联指令（需求 A12-01）。
    /// </remarks>
    [HttpGet("daily")]
    public async Task<ActionResult<ApiResponse<DailyReportDto>>> GetDaily(
        [FromQuery] DateTime? date = null,
        CancellationToken cancellationToken = default)
    {
        var result = await _service.GenerateDailyAsync(date, cancellationToken);
        if (!result.Success)
        {
            return BadRequest(ApiResponse<DailyReportDto>.Fail(result.Code, result.Message));
        }

        return Ok(ApiResponse<DailyReportDto>.Ok(result.Data));
    }
}
