using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StockYard.Api.Authorization;
using StockYard.Application.Services;
using StockYard.Shared;

namespace StockYard.Api.Controllers;

/// <summary>
/// 认证接口。
/// </summary>
/// <remarks>
/// 登录接口<b>不做统一响应包装</b>——由响应包装中间件统一处理，此处只返回业务对象。
/// </remarks>
[ApiController]
[Route("api/auth")]
[Produces("application/json")]
public sealed class AuthController : ControllerBase
{
    private readonly AuthAppService _service;

    /// <summary>构造认证控制器。</summary>
    /// <param name="service">认证服务。</param>
    public AuthController(AuthAppService service)
    {
        _service = service;
    }

    /// <summary>
    /// 登录。返回 JWT 令牌与用户信息。
    /// </summary>
    /// <remarks>
    /// 登录失败时统一返回"账号或密码错误"，不区分账号是否存在，
    /// 避免通过响应差异枚举出有效账号。
    /// </remarks>
    /// <param name="request">登录请求。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponse<LoginResponseDto>>> Login(
        [FromBody] LoginRequestDto request,
        CancellationToken cancellationToken)
    {
        var result = await _service.LoginAsync(request, cancellationToken);
        if (!result.Success)
        {
            // 登录失败返回 401，前端据此跳转登录页。
            return Unauthorized(ApiResponse<LoginResponseDto>.Fail(result.Code, result.Message));
        }

        return Ok(ApiResponse<LoginResponseDto>.Ok(result.Data));
    }

    /// <summary>
    /// 获取当前登录用户信息。
    /// </summary>
    /// <param name="cancellationToken">取消令牌。</param>
    [HttpGet("me")]
    [Authorize]
    public async Task<ActionResult<ApiResponse<UserInfoDto>>> GetCurrentUser(CancellationToken cancellationToken)
    {
        var userId = CurrentUserId();
        if (userId is null)
        {
            return Unauthorized(ApiResponse<UserInfoDto>.Fail(ApiErrorCodes.Unauthorized, "登录状态无效"));
        }

        var user = await _service.GetUserInfoAsync(userId.Value, cancellationToken);
        if (user is null)
        {
            return NotFound(ApiResponse<UserInfoDto>.Fail(ApiErrorCodes.NotFound, "用户不存在"));
        }

        return Ok(ApiResponse<UserInfoDto>.Ok(user));
    }

    /// <summary>
    /// 修改当前用户密码（仅岗位 1、2、3、4 的「操作员」默认权限可用）。
    /// </summary>
    /// <param name="request">改密请求。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    [HttpPost("change-password")]
    [Authorize(Roles = ApiRoles.OperatorPermission)]
    public async Task<ActionResult<ApiResponse<bool>>> ChangePassword(
        [FromBody] ChangePasswordRequestDto request,
        CancellationToken cancellationToken)
    {
        var userId = CurrentUserId();
        if (userId is null)
        {
            return Unauthorized(ApiResponse<bool>.Fail(ApiErrorCodes.Unauthorized, "登录状态无效"));
        }

        var result = await _service.ChangePasswordAsync(userId.Value, request, cancellationToken);
        if (!result.Success)
        {
            return BadRequest(ApiResponse<bool>.Fail(result.Code, result.Message));
        }

        return Ok(ApiResponse<bool>.Ok(result.Data));
    }

    /// <summary>
    /// 创建岗位账号（仅管理员可用，角色仅允许 1、2、3、4，不含 api_partner）。
    /// </summary>
    /// <param name="request">创建账号请求。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    [HttpPost("create-account")]
    [Authorize(Roles = ApiRoles.AccountManagement)]
    public async Task<ActionResult<ApiResponse<UserInfoDto>>> CreateAccount(
        [FromBody] CreateAccountRequestDto request,
        CancellationToken cancellationToken)
    {
        var userId = CurrentUserId();
        if (userId is null)
        {
            return Unauthorized(ApiResponse<UserInfoDto>.Fail(ApiErrorCodes.Unauthorized, "登录状态无效"));
        }

        var result = await _service.CreateAccountAsync(userId.Value, request, cancellationToken);
        if (!result.Success)
        {
            return BadRequest(ApiResponse<UserInfoDto>.Fail(result.Code, result.Message));
        }

        return Ok(ApiResponse<UserInfoDto>.Ok(result.Data));
    }

    /// <summary>
    /// 查询管理员可强制改密的用户列表（排除 api_partner 与第三方账号）。
    /// </summary>
    [HttpGet("manageable-users")]
    [Authorize(Roles = ApiRoles.SystemAdmin)]
    public async Task<ActionResult<ApiResponse<List<UserInfoDto>>>> GetManageableUsers(
        CancellationToken cancellationToken)
    {
        var result = await _service.GetManageableUsersAsync(cancellationToken);
        return Ok(ApiResponse<List<UserInfoDto>>.Ok(result.Data));
    }

    /// <summary>
    /// 管理员修改自己或重置其他内部用户密码（排除 api_partner 与第三方账号）。
    /// </summary>
    [HttpPost("admin-reset-password")]
    [Authorize(Roles = ApiRoles.SystemAdmin)]
    public async Task<ActionResult<ApiResponse<bool>>> AdminResetPassword(
        [FromBody] AdminResetPasswordRequestDto request,
        CancellationToken cancellationToken)
    {
        var userId = CurrentUserId();
        if (userId is null)
        {
            return Unauthorized(ApiResponse<bool>.Fail(ApiErrorCodes.Unauthorized, "登录状态无效"));
        }

        var result = await _service.AdminResetPasswordAsync(userId.Value, request, cancellationToken);
        if (!result.Success)
        {
            return BadRequest(ApiResponse<bool>.Fail(result.Code, result.Message));
        }

        return Ok(ApiResponse<bool>.Ok(result.Data));
    }

    /// <summary>
    /// 从 JWT 声明中取出当前用户主键。
    /// </summary>
    /// <returns>用户主键；令牌无效时返回 null。</returns>
    private long? CurrentUserId()
    {
        var raw = User.FindFirst("sub")?.Value ?? User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        return long.TryParse(raw, out var id) ? id : null;
    }
}
