using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StockYard.Api.Authorization;
using StockYard.Application.Services;
using StockYard.Domain.Enums;
using StockYard.Shared;

namespace StockYard.Api.Controllers;

/// <summary>
/// 任务表补全功能接口：S1.4 异常波动拦截 / S3.3 参数调优台账 / S2.7 扩堆减堆建议。
/// </summary>
[ApiController]
[Route("api")]
[Produces("application/json")]
[Authorize]
public sealed class FeatureCompletionController : ControllerBase
{
    private readonly CalibrationAnomalyService _anomalyService;
    private readonly TuningRecordService _tuningService;
    private readonly PileAdviceService _adviceService;

    public FeatureCompletionController(
        CalibrationAnomalyService anomalyService,
        TuningRecordService tuningService,
        PileAdviceService adviceService)
    {
        _anomalyService = anomalyService;
        _tuningService = tuningService;
        _adviceService = adviceService;
    }

    // ---------- S1.4 异常波动拦截 ----------

    /// <summary>异常波动检测记录分页查询。</summary>
    [HttpGet("calibration/anomaly")]
    public async Task<ActionResult<ApiResponse<PagedResult<CalibrationAnomalyDto>>>> GetAnomalies(
        [FromQuery] string? pileNo,
        [FromQuery] AnomalyLevel? level,
        [FromQuery] RecheckStatus? status,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var result = await _anomalyService.GetPagedAsync(pileNo, level, status, page, pageSize, cancellationToken);
        return result.Success
            ? Ok(ApiResponse<PagedResult<CalibrationAnomalyDto>>.Ok(result.Data!))
            : BadRequest(ApiResponse<PagedResult<CalibrationAnomalyDto>>.Fail(result.Code, result.Message));
    }

    /// <summary>异常波动看板汇总（含当前阈值配置）。</summary>
    [HttpGet("calibration/anomaly/summary")]
    public async Task<ActionResult<ApiResponse<AnomalySummaryDto>>> GetAnomalySummary(
        CancellationToken cancellationToken = default)
    {
        var result = await _anomalyService.GetSummaryAsync(cancellationToken);
        return Ok(ApiResponse<AnomalySummaryDto>.Ok(result.Data!));
    }

    /// <summary>
    /// 复核 / 豁免异常记录。豁免须上级确认（Reviewer 填批准人），且必须填写原因。
    /// </summary>
    [HttpPost("calibration/anomaly/recheck")]
    [Authorize(Roles = ApiRoles.Compare)]
    public async Task<ActionResult<ApiResponse<CalibrationAnomalyDto>>> RecheckAnomaly(
        [FromBody] AnomalyRecheckRequestDto request, CancellationToken cancellationToken)
    {
        var result = await _anomalyService.RecheckAsync(request, cancellationToken);
        return result.Success
            ? Ok(ApiResponse<CalibrationAnomalyDto>.Ok(result.Data!))
            : BadRequest(ApiResponse<CalibrationAnomalyDto>.Fail(result.Code, result.Message));
    }

    // ---------- S3.3 参数调优台账 ----------

    /// <summary>新建调参记录（只存参数，不下发指令）。</summary>
    [HttpPost("tuning")]
    [Authorize(Roles = ApiRoles.ParamTemplate)]
    public async Task<ActionResult<ApiResponse<TuningRecordDto>>> CreateTuning(
        [FromBody] TuningCreateRequestDto request, CancellationToken cancellationToken)
    {
        var result = await _tuningService.CreateAsync(request, cancellationToken);
        return result.Success
            ? Ok(ApiResponse<TuningRecordDto>.Ok(result.Data!))
            : BadRequest(ApiResponse<TuningRecordDto>.Fail(result.Code, result.Message));
    }

    /// <summary>调参历史分页查询（可按场景/堆号检索）。</summary>
    [HttpGet("tuning")]
    public async Task<ActionResult<ApiResponse<PagedResult<TuningRecordDto>>>> GetTunings(
        [FromQuery] string? scene,
        [FromQuery] string? pileNo,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var result = await _tuningService.GetPagedAsync(scene, pileNo, page, pageSize, cancellationToken);
        return result.Success
            ? Ok(ApiResponse<PagedResult<TuningRecordDto>>.Ok(result.Data!))
            : BadRequest(ApiResponse<PagedResult<TuningRecordDto>>.Fail(result.Code, result.Message));
    }

    /// <summary>复盘调参效果（实际效果 + 结论）。</summary>
    [HttpPost("tuning/effect")]
    [Authorize(Roles = ApiRoles.ParamTemplate)]
    public async Task<ActionResult<ApiResponse<TuningRecordDto>>> ApplyTuningEffect(
        [FromBody] TuningEffectRequestDto request, CancellationToken cancellationToken)
    {
        var result = await _tuningService.ApplyEffectAsync(request, cancellationToken);
        return result.Success
            ? Ok(ApiResponse<TuningRecordDto>.Ok(result.Data!))
            : BadRequest(ApiResponse<TuningRecordDto>.Fail(result.Code, result.Message));
    }

    /// <summary>按场景统计调参效果（有效率）。</summary>
    [HttpGet("tuning/stats")]
    public async Task<ActionResult<ApiResponse<TuningStatsDto>>> GetTuningStats(
        CancellationToken cancellationToken = default)
    {
        var result = await _tuningService.GetStatsAsync(cancellationToken);
        return Ok(ApiResponse<TuningStatsDto>.Ok(result.Data!));
    }

    // ---------- S2.7 扩堆减堆建议 ----------

    /// <summary>按当前台账与预警阈值生成一轮建议（只建议，不自动下发）。</summary>
    [HttpPost("pile-advice/generate")]
    [Authorize(Roles = ApiRoles.Compare)]
    public async Task<ActionResult<ApiResponse<List<PileAdviceDto>>>> GenerateAdvice(
        [FromBody] GenerateAdviceRequestDto request, CancellationToken cancellationToken)
    {
        var result = await _adviceService.GenerateAsync(
            request.DailyUseTons, request.PileNo, request.DecidedBy, cancellationToken);
        return result.Success
            ? Ok(ApiResponse<List<PileAdviceDto>>.Ok(result.Data!))
            : BadRequest(ApiResponse<List<PileAdviceDto>>.Fail(result.Code, result.Message));
    }

    /// <summary>建议分页查询。</summary>
    [HttpGet("pile-advice")]
    public async Task<ActionResult<ApiResponse<PagedResult<PileAdviceDto>>>> GetAdvice(
        [FromQuery] string? pileNo,
        [FromQuery] AdviceStatus? status,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var result = await _adviceService.GetPagedAsync(pileNo, status, page, pageSize, cancellationToken);
        return result.Success
            ? Ok(ApiResponse<PagedResult<PileAdviceDto>>.Ok(result.Data!))
            : BadRequest(ApiResponse<PagedResult<PileAdviceDto>>.Fail(result.Code, result.Message));
    }

    /// <summary>人工确认采纳或忽略（绝不自动下发作业指令）。</summary>
    [HttpPost("pile-advice/decide")]
    [Authorize(Roles = ApiRoles.Compare)]
    public async Task<ActionResult<ApiResponse<PileAdviceDto>>> DecideAdvice(
        [FromBody] AdviceDecisionRequestDto request, CancellationToken cancellationToken)
    {
        var result = await _adviceService.DecideAsync(request, cancellationToken);
        return result.Success
            ? Ok(ApiResponse<PileAdviceDto>.Ok(result.Data!))
            : BadRequest(ApiResponse<PileAdviceDto>.Fail(result.Code, result.Message));
    }

    /// <summary>采纳率统计（S2.7 验收指标）。</summary>
    [HttpGet("pile-advice/stats")]
    public async Task<ActionResult<ApiResponse<AdviceStatsDto>>> GetAdviceStats(
        CancellationToken cancellationToken = default)
    {
        var result = await _adviceService.GetStatsAsync(cancellationToken);
        return Ok(ApiResponse<AdviceStatsDto>.Ok(result.Data!));
    }
}
