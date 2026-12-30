using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StockYard.Api.Authorization;
using StockYard.Application.Services;
using StockYard.Domain.Enums;
using StockYard.Shared;

namespace StockYard.Api.Controllers;

/// <summary>
/// 计量秤实时库存与自动双库对比接口（S1.31 + S1.5 第二路数据源）。
/// </summary>
/// <remarks>
/// <para>本组接口接通此前缺失的"计量秤实时数据"一路（前期准备 P5、任务 S1.31），
/// 使双库对比不再依赖人工补算。</para>
/// <para><strong>写入单向</strong>：计量秤只写台账不读，接口网络失败由调用方本地暂存重传（离线不阻断）。</para>
/// </remarks>
[ApiController]
[Route("api/meter")]
[Produces("application/json")]
[Authorize]
public sealed class MeterController : ControllerBase
{
    private readonly MeterStockAppService _service;
    private readonly AutoCompareAppService _autoCompare;
    private readonly DualSourceInsightService _insight;

    public MeterController(
        MeterStockAppService service,
        AutoCompareAppService autoCompare,
        DualSourceInsightService insight)
    {
        _service = service;
        _autoCompare = autoCompare;
        _insight = insight;
    }

    /// <summary>计量秤实时读数上报（S1.31，幂等）。</summary>
    [HttpPost("reading")]
    [Authorize(Roles = ApiRoles.Meter)]
    public async Task<ActionResult<ApiResponse<MeterStockResultDto>>> Ingest(
        [FromBody] MeterStockRequestDto request, CancellationToken cancellationToken)
    {
        var result = await _service.IngestAsync(request, cancellationToken);
        if (!result.Success)
        {
            return BadRequest(ApiResponse<MeterStockResultDto>.Fail(result.Code, result.Message));
        }

        return Ok(ApiResponse<MeterStockResultDto>.Ok(result.Data));
    }

    /// <summary>批量上报（本地队列补传，逐条处理不中断）。</summary>
    [HttpPost("readings/batch")]
    [Authorize(Roles = ApiRoles.Meter)]
    public async Task<ActionResult<ApiResponse<MeterStockBatchResultDto>>> IngestBatch(
        [FromBody] List<MeterStockRequestDto> requests, CancellationToken cancellationToken)
    {
        var result = await _service.IngestBatchAsync(requests, cancellationToken);
        if (!result.Success)
        {
            return BadRequest(ApiResponse<MeterStockBatchResultDto>.Fail(result.Code, result.Message));
        }

        return Ok(ApiResponse<MeterStockBatchResultDto>.Ok(result.Data));
    }

    /// <summary>
    /// 第三方皮带秤定时上传（批量）。语义与 /api/meter/readings/batch 相同，
    /// 保留本路径是为了兼容现场已配置的第三方定时推送地址。
    /// </summary>
    /// <remarks>
    /// 每条读数可同时给出存量（stockBalance / realtimeReduce）与增量（deltaQty：+入料 / -出料）。
    /// 只传增量时服务端按增量积分参与双源核对，不会伪造存量快照。
    /// </remarks>
    [HttpPost("compare/batch")]
    [Authorize(Roles = ApiRoles.Meter)]
    public async Task<ActionResult<ApiResponse<MeterStockBatchResultDto>>> IngestCompareBatch(
        [FromBody] List<MeterStockRequestDto> requests, CancellationToken cancellationToken)
    {
        var result = await _service.IngestBatchAsync(requests, cancellationToken);
        if (!result.Success)
        {
            return BadRequest(ApiResponse<MeterStockBatchResultDto>.Fail(result.Code, result.Message));
        }

        return Ok(ApiResponse<MeterStockBatchResultDto>.Ok(result.Data));
    }

    /// <summary>
    /// 标定（存量：体积/密度/吨位）与皮带秤（增量：增减料）双源核对结果。
    /// </summary>
    /// <remarks>
    /// 只读，不写偏差台账。用来回答「标定基线 + 皮带秤累计增减」推算出来的库存，
    /// 与下一轮标定是否对得上，同时暴露异常剔除、堆号不匹配、标定任务失败等数据健康问题。
    /// </remarks>
    [HttpGet("compare/insight")]
    public async Task<ActionResult<ApiResponse<DualSourceInsightDto>>> GetInsight(
        [FromQuery] DateTime? from,
        [FromQuery] DateTime? to,
        [FromQuery] string? pileNo,
        [FromQuery] int hours = 24,
        CancellationToken cancellationToken = default)
    {
        var data = await _insight.GetAsync(from, to, pileNo, hours, cancellationToken);
        return Ok(ApiResponse<DualSourceInsightDto>.Ok(data));
    }

    /// <summary>分页查询计量秤读数。</summary>
    [HttpGet("reading")]
    public async Task<ActionResult<ApiResponse<PagedResult<MeterStockResultDto>>>> GetPaged(
        [FromQuery] string? pileNo,
        [FromQuery] DateTime? from,
        [FromQuery] DateTime? to,
        [FromQuery] MeterQualityFlag? qualityFlag,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var result = await _service.GetPagedAsync(
            pileNo, from, to, qualityFlag, page, pageSize, cancellationToken);
        if (!result.Success)
        {
            return BadRequest(ApiResponse<PagedResult<MeterStockResultDto>>.Fail(result.Code, result.Message));
        }

        return Ok(ApiResponse<PagedResult<MeterStockResultDto>>.Ok(result.Data));
    }

    /// <summary>
    /// 执行自动双库对比（扫描库存 vs 计量秤），按堆号+统计时点对齐并落库（S1.5）。
    /// </summary>
    /// <remarks>
    /// 指定统计日（可选截止时点与堆号），从 stockpile 与 meter_stock 两路自动取数对齐后落库。
    /// 当日已对比过的堆会跳过，保证幂等。
    /// </remarks>
    [HttpPost("compare/run")]
    [Authorize(Roles = ApiRoles.Compare)]
    public async Task<ActionResult<ApiResponse<AutoCompareResultDto>>> RunAutoCompare(
        [FromBody] AutoCompareRequestDto request, CancellationToken cancellationToken)
    {
        var result = await _autoCompare.RunAsync(
            request.StatDate ?? DateTime.Today,
            request.CutoffAt,
            request.PileNo,
            cancellationToken);
        if (!result.Success)
        {
            return BadRequest(ApiResponse<AutoCompareResultDto>.Fail(result.Code, result.Message));
        }

        return Ok(ApiResponse<AutoCompareResultDto>.Ok(result.Data));
    }
}
