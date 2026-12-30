using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StockYard.Api.Authorization;
using StockYard.Application.Services;
using StockYard.Shared;

namespace StockYard.Api.Controllers;

/// <summary>
/// 标定相关接口（A1 / A2 / A3）。
/// </summary>
/// <remarks>
/// <para><strong>核心判据</strong>：本组接口构成项目唯一成功标准——标定数据当天进入台账并被他人看到。</para>
/// <para><strong>写入方向单向</strong>：标定上报接口只写不读台账，台账故障时现场作业不受影响，
/// 由前端负责本地暂存与重传。</para>
/// </remarks>
[ApiController]
[Route("api")]
[Produces("application/json")]
[Authorize]
public sealed class CalibrationController : ControllerBase
{
    private readonly CalibrationAppService _service;
    private readonly StockpileQueryService _stockpileQuery;
    private readonly PileTypeUpdateService _pileTypeUpdate;
    private readonly ILogger<CalibrationController> _logger;

    /// <summary>构造标定控制器。</summary>
    public CalibrationController(
        CalibrationAppService service,
        StockpileQueryService stockpileQuery,
        PileTypeUpdateService pileTypeUpdate,
        ILogger<CalibrationController> logger)
    {
        _service = service;
        _stockpileQuery = stockpileQuery;
        _pileTypeUpdate = pileTypeUpdate;
        _logger = logger;
    }

    /// <summary>
    /// 标定上报（A1）。写入标定流水并更新料堆当前状态，返回服务端生成的版本号。
    /// </summary>
    /// <remarks>
    /// 标定流水只增不改，版本号由服务端统一分配，前端不得自行拼接。
    /// </remarks>
    /// <param name="request">标定请求。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    [HttpPost("calibration")]
    [Authorize(Roles = ApiRoles.Calibration)]
    public async Task<ActionResult<ApiResponse<CalibrationResponseDto>>> Create(
        [FromBody] CalibrationRequestDto request,
        CancellationToken cancellationToken)
    {
        var result = await _service.CreateAsync(request, cancellationToken);
        if (!result.Success)
        {
            return BadRequest(ApiResponse<CalibrationResponseDto>.Fail(result.Code, result.Message));
        }

        _logger.LogInformation(
            "标定已入库：堆号 {PileNo} 版本 {VersionNo} 体积 {Volume} 吨位 {Tonnage}",
            request.PileNo, result.Data!.VersionNo, request.Volume, request.Tonnage);

        return Ok(ApiResponse<CalibrationResponseDto>.Ok(result.Data));
    }

    /// <summary>
    /// 标定批量上报（A1 补充）：一次提交多条，逐条入库，单条失败不影响整批。
    /// </summary>
    /// <remarks>
    /// <para>每条记录可用 <c>scanNo</c>（扫描单号/批次号）标识来源；同堆同扫描单号已入库时按幂等跳过，
    /// 第三方重传同一批数据不会产生重复流水。</para>
    /// <para><b>调用方必须检查响应里的 accepted / duplicated / rejected 计数</b>——
    /// 与计量秤批量上报一致，整体返回 code=0 不代表每条都成功。</para>
    /// <para>成功条目会返回服务端生成的版本号（versionNo），语义与单条上报完全一致。</para>
    /// </remarks>
    /// <param name="requests">标定请求列表，最多 500 条。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    [HttpPost("calibration/batch")]
    [Authorize(Roles = ApiRoles.Calibration)]
    public async Task<ActionResult<ApiResponse<CalibrationBatchResultDto>>> CreateBatch(
        [FromBody] List<CalibrationRequestDto> requests,
        CancellationToken cancellationToken)
    {
        var result = await _service.CreateBatchAsync(requests, cancellationToken);
        if (!result.Success)
        {
            return BadRequest(ApiResponse<CalibrationBatchResultDto>.Fail(result.Code, result.Message));
        }

        _logger.LogInformation(
            "批量标定上报：提交 {Submitted}，成功 {Accepted}，重复 {Duplicated}，失败 {Rejected}",
            result.Data!.Submitted, result.Data.Accepted, result.Data.Duplicated, result.Data.Rejected);

        return Ok(ApiResponse<CalibrationBatchResultDto>.Ok(result.Data));
    }

    /// <summary>
    /// 标定历史查询（A3）。分页返回，只读。
    /// </summary>
    /// <param name="pileNo">堆号，为空则查全部。</param>
    /// <param name="page">页码，从 1 开始。</param>
    /// <param name="pageSize">每页条数。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    [HttpGet("calibration")]
    public async Task<ActionResult<ApiResponse<PagedResult<CalibrationHistoryDto>>>> GetHistory(
        [FromQuery] string? pileNo,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var result = await _service.GetHistoryAsync(pileNo, page, pageSize, cancellationToken);
        if (!result.Success)
        {
            return BadRequest(ApiResponse<PagedResult<CalibrationHistoryDto>>.Fail(result.Code, result.Message));
        }

        return Ok(ApiResponse<PagedResult<CalibrationHistoryDto>>.Ok(result.Data));
    }

    /// <summary>
    /// 料堆当前状态查询（A2）。响应必须携带标定版本号，供报表追溯。
    /// </summary>
    /// <param name="pileNo">堆号，为空则查全部。</param>
    /// <param name="pileType">料种筛选，可为空。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    [HttpGet("stockpile")]
    public async Task<ActionResult<ApiResponse<IReadOnlyList<PileDto>>>> GetStockpile(
        [FromQuery] string? pileNo,
        [FromQuery] string? pileType,
        CancellationToken cancellationToken = default)
    {
        var data = await _stockpileQuery.ListAsync(pileNo, pileType, cancellationToken);
        return Ok(ApiResponse<IReadOnlyList<PileDto>>.Ok(data));
    }

    /// <summary>
    /// 更新料堆料种（把 UNKNOWN 补录为实际物料名称）。
    /// </summary>
    /// <remarks>
    /// 第三方标定未传 pileType 时料堆以 UNKNOWN 建堆，看板/报表/双库对比的"物料"列会显示 UNKNOWN。
    /// 现场核实后可用本接口补录；只改 pile_type，不影响吨位、体积、标定版本与标定流水。
    /// </remarks>
    [HttpPut("stockpile/{pileNo}/pile-type")]
    [Authorize(Roles = "Administrator,Inventory")]
    public async Task<ActionResult<ApiResponse<PileDto>>> UpdatePileType(
        string pileNo,
        [FromBody] UpdatePileTypeRequest request,
        CancellationToken cancellationToken = default)
    {
        var result = await _pileTypeUpdate.UpdateAsync(pileNo, request.PileType, cancellationToken);
        if (!result.Success)
        {
            return BadRequest(ApiResponse<PileDto>.Fail(result.Code, result.Message));
        }

        _logger.LogInformation("料堆料种已更新：PileNo={PileNo}, PileType={PileType}", pileNo, request.PileType);
        return Ok(ApiResponse<PileDto>.Ok(result.Data));
    }
}

/// <summary>更新料种请求。</summary>
public sealed class UpdatePileTypeRequest
{
    /// <summary>新料种名称（不能为空或 UNKNOWN）。</summary>
    public string PileType { get; set; } = string.Empty;
}
