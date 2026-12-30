using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StockYard.Application.Services;
using StockYard.Shared;

namespace StockYard.Api.Controllers;

/// <summary>
/// 现阶段可落地的分析类接口（只读，全部基于 MySQL 已有数据）。
/// </summary>
/// <remarks>
/// <para>独立成一个 Controller，避免改动已冻结的 A1~A12 契约接口。</para>
/// <para>对应计划表：S1.5 归因趋势统计、S2.5 真实趋势、S4.3 报表硬规则校验、S1.6 预警参数化。</para>
/// </remarks>
[ApiController]
[Route("api")]
[Produces("application/json")]
[Authorize]
public sealed class AnalyticsController : ControllerBase
{
    private readonly CompareAnalyticsService _compareAnalytics;
    private readonly ReportValidationService _reportValidation;
    private readonly ReportTrendService _reportTrend;
    private readonly MaterialAlertAppService _alertService;

    /// <summary>构造分析接口控制器。</summary>
    public AnalyticsController(
        CompareAnalyticsService compareAnalytics,
        ReportValidationService reportValidation,
        ReportTrendService reportTrend,
        MaterialAlertAppService alertService)
    {
        _compareAnalytics = compareAnalytics;
        _reportValidation = reportValidation;
        _reportTrend = reportTrend;
        _alertService = alertService;
    }

    /// <summary>
    /// 双库对比分析总览（S1.5）：按归因类型统计、待归因挂账、疑似设备问题、今日缺口、每日走势。
    /// </summary>
    /// <param name="days">统计窗口天数，默认 30，最大 90。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    [HttpGet("compare/trend")]
    public async Task<ActionResult<ApiResponse<CompareAnalyticsDto>>> GetCompareAnalytics(
        [FromQuery] int days = 30,
        CancellationToken cancellationToken = default)
    {
        var result = await _compareAnalytics.AnalyzeAsync(days, cancellationToken);
        if (!result.Success)
        {
            return BadRequest(ApiResponse<CompareAnalyticsDto>.Fail(result.Code, result.Message));
        }

        return Ok(ApiResponse<CompareAnalyticsDto>.Ok(result.Data));
    }

    /// <summary>
    /// 日报硬规则校验（S4.3）：守恒 / 上下限 / 异常值三类确定性规则。
    /// </summary>
    /// <param name="date">报表日期，格式 yyyy-MM-dd；不传取当天。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    [HttpGet("report/validate")]
    public async Task<ActionResult<ApiResponse<ReportValidationDto>>> ValidateReport(
        [FromQuery] DateTime? date = null,
        CancellationToken cancellationToken = default)
    {
        var result = await _reportValidation.ValidateAsync(date, cancellationToken);
        if (!result.Success)
        {
            return BadRequest(ApiResponse<ReportValidationDto>.Fail(result.Code, result.Message));
        }

        return Ok(ApiResponse<ReportValidationDto>.Ok(result.Data));
    }

    /// <summary>
    /// 近 N 日真实库存趋势（S2.5）：逐日汇总各堆最新标定值，替换前端单点假趋势。
    /// </summary>
    /// <param name="days">天数，默认 7，最大 31。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    [HttpGet("report/trend")]
    public async Task<ActionResult<ApiResponse<DailyTrendDto>>> GetReportTrend(
        [FromQuery] int days = 7,
        CancellationToken cancellationToken = default)
    {
        var result = await _reportTrend.GetTrendAsync(days, cancellationToken);
        if (!result.Success)
        {
            return BadRequest(ApiResponse<DailyTrendDto>.Fail(result.Code, result.Message));
        }

        return Ok(ApiResponse<DailyTrendDto>.Ok(result.Data));
    }

    /// <summary>
    /// 当前生效的物料预警参数（S1.6）：缺料阈值、消耗窗口、料多上限。
    /// </summary>
    /// <param name="cancellationToken">取消令牌。</param>
    [HttpGet("alert/config")]
    public async Task<ActionResult<ApiResponse<MaterialAlertConfigDto>>> GetAlertConfig(
        CancellationToken cancellationToken = default)
    {
        var result = await _alertService.GetConfigAsync(cancellationToken);
        if (!result.Success)
        {
            return BadRequest(ApiResponse<MaterialAlertConfigDto>.Fail(result.Code, result.Message));
        }

        return Ok(ApiResponse<MaterialAlertConfigDto>.Ok(result.Data));
    }
}
