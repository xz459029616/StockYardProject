using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StockYard.Application.Services;
using StockYard.Shared;

namespace StockYard.Api.Controllers;

/// <summary>
/// 岗位工作台接口（任务 S3.5 / REQ-028、REQ-029）。
/// </summary>
[ApiController]
[Route("api/workbench")]
[Produces("application/json")]
[Authorize]
public sealed class WorkbenchController : ControllerBase
{
    private readonly WorkbenchService _service;

    public WorkbenchController(WorkbenchService service) => _service = service;

    /// <summary>
    /// 当前登录人的岗位工作台：四岗位各看各的模块，底层统一读同一份台账。
    /// 工号从 JWT 解析（claim sub），前端无法伪造，保证操作人身份贯通。
    /// </summary>
    [HttpGet("me")]
    public async Task<ActionResult<ApiResponse<WorkbenchDto>>> GetMine(CancellationToken cancellationToken)
    {
        var userName = User.FindFirst("sub")?.Value
                       ?? User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;

        if (string.IsNullOrWhiteSpace(userName))
        {
            return Unauthorized(ApiResponse<WorkbenchDto>.Fail(ApiErrorCodes.Unauthorized, "登录身份无效。"));
        }

        var result = await _service.GetAsync(userName, cancellationToken);
        return result.Success
            ? Ok(ApiResponse<WorkbenchDto>.Ok(result.Data!))
            : BadRequest(ApiResponse<WorkbenchDto>.Fail(result.Code, result.Message));
    }
}
