using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StockYard.Api.Authorization;
using StockYard.Application.SmartOperation;
using StockYard.Shared;

namespace StockYard.Api.Controllers;

/// <summary>
/// 智能作业（3D 可视化料场）接口：模型/料条数据、3D 点击堆取料下发、PLC 料位定位与方案分析。
/// </summary>
[ApiController]
[Route("api/smart-operation")]
[Produces("application/json")]
[Authorize]
public sealed class SmartOperationController : ControllerBase
{
    private readonly SmartOperationService _service;

    /// <summary>创建控制器。</summary>
    public SmartOperationController(SmartOperationService service)
    {
        _service = service;
    }

    /// <summary>获取六条料条、默认 GLB 模型路径与料堆分区。</summary>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>料条列表及数据来源。</returns>
    [HttpGet("materials")]
    public async Task<ActionResult<ApiResponse<object>>> GetMaterials(CancellationToken cancellationToken)
    {
        var (materials, source) = await _service.GetMaterialsAsync(cancellationToken);
        return Ok(ApiResponse<object>.Ok(new { materials, source, stockyardLength = _service.Options.StockyardLengthMeters }));
    }

    /// <summary>获取大机对指定料条的角度配置。</summary>
    /// <param name="machineNo">机号（2~5）。</param>
    /// <param name="pileCode">料条编码或料堆编号。</param>
    /// <param name="materialType">物料类型。</param>
    /// <returns>角度配置；未匹配返回 404。</returns>
    [HttpGet("machine-config")]
    public ActionResult<ApiResponse<SmartMachineConfigDto>> GetMachineConfig(
        [FromQuery] string machineNo,
        [FromQuery] string pileCode,
        [FromQuery] string? materialType = null)
    {
        var config = _service.GetMachineConfig(machineNo, pileCode, materialType);
        if (config is null)
        {
            return NotFound(ApiResponse<SmartMachineConfigDto>.Fail(ApiErrorCodes.NotFound, "未找到匹配的大机角度配置"));
        }

        return Ok(ApiResponse<SmartMachineConfigDto>.Ok(config));
    }

    /// <summary>获取当前 PLC 下发目标料堆与方案分析结果。</summary>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>分析结果。</returns>
    [HttpGet("analysis-result")]
    public async Task<ActionResult<ApiResponse<SmartOperationAnalysisDto>>> GetAnalysisResult(CancellationToken cancellationToken)
    {
        return Ok(ApiResponse<SmartOperationAnalysisDto>.Ok(await _service.GetAnalysisResultAsync(cancellationToken)));
    }

    /// <summary>获取最近一次目标料堆（页面加载后据此自动定位 3D 料堆）。</summary>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>目标料堆与分析结果。</returns>
    [HttpGet("latest-target-pile")]
    public async Task<ActionResult<ApiResponse<SmartOperationAnalysisDto>>> GetLatestTargetPile(CancellationToken cancellationToken)
    {
        return Ok(ApiResponse<SmartOperationAnalysisDto>.Ok(await _service.GetLatestTargetPileAsync(cancellationToken)));
    }

    /// <summary>获取智能作业数据源与 PLC 通道状态。</summary>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>状态摘要。</returns>
    [HttpGet("status")]
    public async Task<ActionResult<ApiResponse<SmartOperationStatusDto>>> GetStatus(CancellationToken cancellationToken)
    {
        return Ok(ApiResponse<SmartOperationStatusDto>.Ok(await _service.GetStatusAsync(cancellationToken)));
    }

    /// <summary>提交 3D 模型双击选定的双点参数并下发 PLC。</summary>
    /// <param name="request">点击参数。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>真实下发结果。</returns>
    [HttpPost("pile-click")]
    [Authorize(Roles = ApiRoles.WorkOrder)]
    public async Task<ActionResult<ApiResponse<SmartPileClickResponse>>> HandlePileClick(
        [FromBody] SmartPileClickRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _service.ProcessPileClickAsync(request, cancellationToken);
        return result.Success
            ? Ok(ApiResponse<SmartPileClickResponse>.Ok(result))
            : BadRequest(ApiResponse<SmartPileClickResponse>.Fail(ApiErrorCodes.BusinessRuleViolation, result.Message));
    }

    /// <summary>按具体料堆及其历史记录解析机号、作业、PLC 料位与方案分析结果。</summary>
    /// <param name="pileCode">料堆编号，如 B07。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>该料堆对应的方案分析结果。</returns>
    [HttpGet("pile-analysis")]
    public async Task<ActionResult<ApiResponse<SmartOperationAnalysisDto>>> GetPileAnalysis(
        [FromQuery] string pileCode,
        CancellationToken cancellationToken)
    {
        var result = await _service.ResolvePileAnalysisAsync(pileCode, cancellationToken);
        return result.Success
            ? Ok(ApiResponse<SmartOperationAnalysisDto>.Ok(result))
            : BadRequest(ApiResponse<SmartOperationAnalysisDto>.Fail(ApiErrorCodes.ValidationFailed, result.AnalysisResult));
    }

    /// <summary>按当前选中料条动态解析实际机号、作业、PLC 料位与方案分析结果。</summary>
    /// <param name="materialId">料条 ID（1~6）。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>该料条对应的动态方案分析结果。</returns>
    [HttpGet("material-analysis")]
    public async Task<ActionResult<ApiResponse<SmartOperationAnalysisDto>>> GetMaterialAnalysis(
        [FromQuery] int materialId,
        CancellationToken cancellationToken)
    {
        var result = await _service.ResolveMaterialAnalysisAsync(materialId, cancellationToken);
        return result.Success
            ? Ok(ApiResponse<SmartOperationAnalysisDto>.Ok(result))
            : BadRequest(ApiResponse<SmartOperationAnalysisDto>.Fail(ApiErrorCodes.ValidationFailed, result.AnalysisResult));
    }

    /// <summary>
    /// 模拟 PLC 下发指定料位号：执行与真实信号一致的调度、自动定位与历史数据推送。
    /// </summary>
    /// <param name="request">机号与料位号（1~30）。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>调度与分析结果。</returns>
    [HttpPost("simulate-plc-signal")]
    [Authorize(Roles = ApiRoles.WorkOrder)]
    public async Task<ActionResult<ApiResponse<SmartOperationAnalysisDto>>> SimulatePlcSignal(
        [FromBody] SmartPlcSignalRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _service.ProcessSignalForMachineAsync(
            request.MachineNo, request.Position, request.OperationType, cancellationToken);
        return result.Success
            ? Ok(ApiResponse<SmartOperationAnalysisDto>.Ok(result))
            : BadRequest(ApiResponse<SmartOperationAnalysisDto>.Fail(ApiErrorCodes.ValidationFailed, result.AnalysisResult));
    }

    /// <summary>按具体料堆动态解析机号与料位，模拟 PLC 下发并自动定位。</summary>
    /// <param name="request">料堆编号。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>调度与分析结果。</returns>
    [HttpPost("simulate-pile-signal")]
    [Authorize(Roles = ApiRoles.WorkOrder)]
    public async Task<ActionResult<ApiResponse<SmartOperationAnalysisDto>>> SimulatePileSignal(
        [FromBody] SmartPileSignalRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _service.SimulatePileSignalAsync(request.PileCode, cancellationToken);
        return result.Success
            ? Ok(ApiResponse<SmartOperationAnalysisDto>.Ok(result))
            : BadRequest(ApiResponse<SmartOperationAnalysisDto>.Fail(ApiErrorCodes.ValidationFailed, result.AnalysisResult));
    }

    /// <summary>按当前选中料条动态解析机号与料位，模拟 PLC 下发并自动定位。</summary>
    /// <param name="request">料条 ID（1~6）。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>调度与分析结果。</returns>
    [HttpPost("simulate-material-signal")]
    [Authorize(Roles = ApiRoles.WorkOrder)]
    public async Task<ActionResult<ApiResponse<SmartOperationAnalysisDto>>> SimulateMaterialSignal(
        [FromBody] SmartMaterialSignalRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _service.SimulateMaterialSignalAsync(request.MaterialId, cancellationToken);
        return result.Success
            ? Ok(ApiResponse<SmartOperationAnalysisDto>.Ok(result))
            : BadRequest(ApiResponse<SmartOperationAnalysisDto>.Fail(ApiErrorCodes.ValidationFailed, result.AnalysisResult));
    }
}
