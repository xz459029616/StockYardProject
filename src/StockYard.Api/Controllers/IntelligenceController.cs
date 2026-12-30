using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StockYard.Application.Services;
using StockYard.Shared;

namespace StockYard.Api.Controllers;

/// <summary>
/// 智能洞察接口（M2 设备健康度 / M3 物料需求预测 / 统一建议中心）。
/// </summary>
/// <remarks>
/// <para>全部为只读接口，基于 MySQL 现有台账计算，不新增数据源、不写库、不下发指令。</para>
/// <para><strong>职责边界</strong>：本控制器只输出"建议 + 依据 + 置信度 + 规则版本"，
/// 最终判定与执行一律由人工在其他业务页完成。这样现场即使不信任建议，
/// 也能看到它基于哪些数据得出，避免黑盒。</para>
/// </remarks>
[ApiController]
[Route("api/intelligence")]
[Produces("application/json")]
[Authorize]
public sealed class IntelligenceController : ControllerBase
{
    private readonly DeviceHealthService _deviceHealth;
    private readonly MaterialForecastService _forecast;
    private readonly SmartAdviceService _adviceCenter;

    public IntelligenceController(
        DeviceHealthService deviceHealth,
        MaterialForecastService forecast,
        SmartAdviceService adviceCenter)
    {
        _deviceHealth = deviceHealth;
        _forecast = forecast;
        _adviceCenter = adviceCenter;
    }

    /// <summary>
    /// 统一智能建议中心：把设备健康、补料风险、数据质量汇总为一条按优先级排序的清单。
    /// </summary>
    /// <param name="deviceDays">设备健康统计窗口天数，默认 30。</param>
    /// <param name="shifts">物料预测班次数（1~2），默认 2。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    [HttpGet("advices")]
    public async Task<ActionResult<ApiResponse<SmartAdviceCenterDto>>> GetAdvices(
        [FromQuery] int deviceDays = 30,
        [FromQuery] int shifts = 2,
        CancellationToken cancellationToken = default)
    {
        var result = await _adviceCenter.GetAsync(deviceDays, shifts, cancellationToken);
        if (!result.Success)
        {
            return BadRequest(ApiResponse<SmartAdviceCenterDto>.Fail(result.Code, result.Message));
        }

        return Ok(ApiResponse<SmartAdviceCenterDto>.Ok(result.Data));
    }

    /// <summary>
    /// 设备健康度（M2）：按堆给出 0~100 评分、风险等级与扣分明细。
    /// </summary>
    /// <param name="days">统计窗口天数，默认 30，最大 90。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    [HttpGet("device-health")]
    public async Task<ActionResult<ApiResponse<DeviceHealthDto>>> GetDeviceHealth(
        [FromQuery] int days = 30,
        CancellationToken cancellationToken = default)
    {
        var result = await _deviceHealth.AnalyzeAsync(days, cancellationToken);
        if (!result.Success)
        {
            return BadRequest(ApiResponse<DeviceHealthDto>.Fail(result.Code, result.Message));
        }

        return Ok(ApiResponse<DeviceHealthDto>.Ok(result.Data));
    }

    /// <summary>
    /// 物料需求预测（M3）：未来 1~2 班的缺料风险与补料建议（只建议不下发）。
    /// </summary>
    /// <param name="shifts">班次数（1~2），默认 2。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    [HttpGet("material-forecast")]
    public async Task<ActionResult<ApiResponse<MaterialForecastDto>>> GetMaterialForecast(
        [FromQuery] int shifts = 2,
        CancellationToken cancellationToken = default)
    {
        var result = await _forecast.ForecastAsync(shifts, cancellationToken);
        if (!result.Success)
        {
            return BadRequest(ApiResponse<MaterialForecastDto>.Fail(result.Code, result.Message));
        }

        return Ok(ApiResponse<MaterialForecastDto>.Ok(result.Data));
    }
}
