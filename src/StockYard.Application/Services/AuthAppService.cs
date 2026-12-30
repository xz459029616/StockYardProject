using System.Security.Claims;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using StockYard.Application.Common;
using StockYard.Application.Interfaces;
using StockYard.Application.Options;
using StockYard.Domain.Entities;
using StockYard.Domain.Enums;
using StockYard.Shared;
using System.IdentityModel.Tokens.Jwt;

namespace StockYard.Application.Services;

/// <summary>
/// 认证服务：登录校验、令牌签发、密码修改。
/// </summary>
/// <remarks>
/// <para><strong>安全要点</strong></para>
/// <list type="bullet">
///   <item>密码用 BCrypt 校验，<b>从不</b>把明文密码写进日志或异常消息。</item>
///   <item>连续失败达阈值后锁定账号，防止现场账号被暴力尝试。</item>
///   <item>登录失败时不区分"账号不存在"与"密码错误"——统一提示，
/// 否则可通过响应差异枚举出有效账号。</item>
/// </list>
/// <para><strong>为什么服务层直接签发 JWT？</strong>
/// 本项目只有一个服务端，不需要单点登录中心。放在应用层而不是 API 层，
/// 是为了让"认证"这件事有独立的可测试单元。</para>
/// </remarks>
public sealed class AuthAppService
{
    private readonly ISysUserRepository _userRepository;
    private readonly IOptions<JwtOptions> _jwtOptions;
    private readonly IOptions<AuthOptions> _authOptions;
    private readonly ILogger<AuthAppService> _logger;

    /// <summary>构造认证服务。</summary>
    /// <param name="userRepository">用户仓储。</param>
    /// <param name="jwtOptions">JWT 配置。</param>
    /// <param name="authOptions">认证策略配置。</param>
    /// <param name="logger">日志记录器。</param>
    public AuthAppService(
        ISysUserRepository userRepository,
        IOptions<JwtOptions> jwtOptions,
        IOptions<AuthOptions> authOptions,
        ILogger<AuthAppService> logger)
    {
        _userRepository = userRepository;
        _jwtOptions = jwtOptions;
        _authOptions = authOptions;
        _logger = logger;
    }

    /// <summary>
    /// 登录。
    /// </summary>
    /// <param name="request">登录请求。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>登录结果；失败时返回带错误码的 Result。</returns>
    public async Task<Result<LoginResponseDto>> LoginAsync(
        LoginRequestDto request,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.UserName) || string.IsNullOrWhiteSpace(request.Password))
        {
            return Result<LoginResponseDto>.Fail(ApiErrorCodes.MissingRequiredField, "请输入账号与密码");
        }

        var now = DateTime.Now;
        var user = await _userRepository.GetByUserNameAsync(request.UserName.Trim(), cancellationToken);

        // 账号不存在与密码错误返回同样的提示，避免账号枚举。
        if (user is null)
        {
            _logger.LogWarning("登录失败：账号不存在 {UserName}", request.UserName);
            return Result<LoginResponseDto>.Fail(ApiErrorCodes.Unauthorized, "账号或密码错误");
        }

        if (!user.IsEnabled)
        {
            return Result<LoginResponseDto>.Fail(ApiErrorCodes.Forbidden, "账号已停用，请联系管理员");
        }

        if (user.IsLocked(now))
        {
            var remain = (int)Math.Ceiling((user.LockedUntil!.Value - now).TotalMinutes);
            return Result<LoginResponseDto>.Fail(ApiErrorCodes.Forbidden, $"账号已锁定，请 {remain} 分钟后重试");
        }

        if (!BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
        {
            user.RegisterLoginFailure(now, _authOptions.Value.MaxLoginFailures, _authOptions.Value.LockoutMinutes);
            await _userRepository.UpdateAsync(user, cancellationToken);

            _logger.LogWarning("登录失败：密码错误 {UserName}", user.UserName);
            return Result<LoginResponseDto>.Fail(ApiErrorCodes.Unauthorized, "账号或密码错误");
        }

        user.RegisterLogin(now);
        await _userRepository.UpdateAsync(user, cancellationToken);

        var token = IssueToken(user);
        _logger.LogInformation("登录成功：{UserName} 岗位 {Role}", user.UserName, user.Role);

        return Result<LoginResponseDto>.Ok(new LoginResponseDto
        {
            Token = token,
            ExpiresIn = _jwtOptions.Value.ExpireMinutes * 60,
            User = ToDto(user)
        });
    }

    /// <summary>
    /// 查询用户信息（供"当前用户"接口使用）。
    /// </summary>
    /// <param name="userId">用户主键。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>用户信息；用户不存在时返回 null。</returns>
    public async Task<UserInfoDto?> GetUserInfoAsync(long userId, CancellationToken cancellationToken = default)
    {
        var user = await _userRepository.GetByIdAsync(userId, cancellationToken);
        return user is null ? null : ToDto(user);
    }

    /// <summary>
    /// 默认「操作员」权限对应的岗位：人员1~4（1 调度 / 2 库存 / 3 标定操作 / 4 报表）。
    /// 修改本人密码与创建岗位账号均只向这四个岗位开放，不含管理员（9）与第三方账号（10/11）。
    /// </summary>
    public static bool IsOperatorPermission(JobRole role) => role is
        JobRole.Scheduler or JobRole.Inventory or JobRole.Operator or JobRole.Reporter;

    /// <summary>
    /// 修改自己的密码（仅岗位 1、2、3、4 的「操作员」默认权限可用）。
    /// </summary>
    /// <param name="userId">当前用户主键。</param>
    /// <param name="request">改密请求。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    public async Task<Result<bool>> ChangePasswordAsync(
        long userId,
        ChangePasswordRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var user = await _userRepository.GetByIdAsync(userId, cancellationToken);
        if (user is null)
        {
            return Result<bool>.Fail(ApiErrorCodes.NotFound, "用户不存在");
        }

        // 服务层兜底：与 [Authorize(Roles=...)] 同口径，防止新增调用方绕过控制器授权。
        if (!IsOperatorPermission(user.Role))
        {
            return Result<bool>.Fail(ApiErrorCodes.Forbidden, "仅岗位 1~4 的操作员权限允许修改密码");
        }

        if (string.IsNullOrWhiteSpace(request.OldPassword) || string.IsNullOrWhiteSpace(request.NewPassword))
        {
            return Result<bool>.Fail(ApiErrorCodes.MissingRequiredField, "请填写原密码与新密码");
        }

        var minLength = _authOptions.Value.MinPasswordLength;
        if (request.NewPassword.Length < minLength)
        {
            return Result<bool>.Fail(ApiErrorCodes.ValidationFailed, $"新密码长度不能少于 {minLength} 位");
        }

        if (request.OldPassword == request.NewPassword)
        {
            return Result<bool>.Fail(ApiErrorCodes.ValidationFailed, "新密码不能与原密码相同");
        }

        if (!BCrypt.Net.BCrypt.Verify(request.OldPassword, user.PasswordHash))
        {
            return Result<bool>.Fail(ApiErrorCodes.Unauthorized, "原密码错误");
        }

        user.ChangePassword(BCrypt.Net.BCrypt.HashPassword(request.NewPassword, _authOptions.Value.BcryptWorkFactor));
        await _userRepository.UpdateAsync(user, cancellationToken);

        _logger.LogInformation("用户修改密码：{UserName}", user.UserName);
        return Result<bool>.Ok(true);
    }

    /// <summary>
    /// 第三方接口账号名：其密码由第三方系统同步维护，管理员不得强制重置，避免断开接口。
    /// </summary>
    public const string ThirdPartyAccountName = "api_partner";

    /// <summary>
    /// 判断某用户是否允许被管理员强制重置密码。
    /// </summary>
    /// <remarks>
    /// 排除 api_partner 账号及第三方角色（10/11）——它们的密码由第三方系统维护，
    /// 强行改密会直接导致标定/皮带秤上报中断。
    /// </remarks>
    public static bool CanAdminResetPassword(SysUser target) =>
        !string.Equals(target.UserName, ThirdPartyAccountName, StringComparison.OrdinalIgnoreCase)
        && target.Role is not (JobRole.ThirdPartyReadOnly or JobRole.ThirdParty);

    /// <summary>
    /// 查询管理员可强制改密的用户列表（排除 api_partner 与第三方账号）。
    /// </summary>
    /// <param name="cancellationToken">取消令牌。</param>
    public async Task<Result<List<UserInfoDto>>> GetManageableUsersAsync(
        CancellationToken cancellationToken = default)
    {
        var users = await _userRepository.ListAsync(cancellationToken);
        var list = users.Where(CanAdminResetPassword)
            .OrderBy(u => u.Id)
            .Select(ToDto)
            .ToList();
        return Result<List<UserInfoDto>>.Ok(list);
    }

    /// <summary>
    /// 管理员修改自己或重置其他内部用户密码（无需原密码）。
    /// </summary>
    /// <remarks>
    /// <para>仅 Administrator(9) 可调用；下拉默认选中自己，也可选其他内部用户。
    /// api_partner 与第三方账号（10/11）禁止重置，避免断开第三方标定/皮带秤上报。</para>
    /// <para>只写 BCrypt 哈希，日志只记操作人与目标账号，不记录明文密码。</para>
    /// </remarks>
    /// <param name="adminUserId">当前管理员主键。</param>
    /// <param name="request">重置请求。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    public async Task<Result<bool>> AdminResetPasswordAsync(
        long adminUserId,
        AdminResetPasswordRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var admin = await _userRepository.GetByIdAsync(adminUserId, cancellationToken);
        if (admin is null || admin.Role != JobRole.Administrator)
        {
            return Result<bool>.Fail(ApiErrorCodes.Forbidden, "仅系统管理员可强制重置其他用户密码");
        }

        var target = await _userRepository.GetByIdAsync(request.UserId, cancellationToken);
        if (target is null)
        {
            return Result<bool>.Fail(ApiErrorCodes.NotFound, "目标用户不存在");
        }

        // 管理员下拉默认选中自己，因此允许修改自己的密码；仅排除第三方接口账号。
        if (!CanAdminResetPassword(target))
        {
            return Result<bool>.Fail(ApiErrorCodes.Forbidden, "api_partner 及第三方账号密码由第三方系统维护，不允许重置");
        }

        var password = request.NewPassword ?? string.Empty;
        var minLength = _authOptions.Value.MinPasswordLength;
        if (password.Length < minLength || password.Length > 64)
        {
            return Result<bool>.Fail(ApiErrorCodes.ValidationFailed, $"新密码长度需为 {minLength} ~ 64 位");
        }

        target.ChangePassword(BCrypt.Net.BCrypt.HashPassword(password, _authOptions.Value.BcryptWorkFactor));
        await _userRepository.UpdateAsync(target, cancellationToken);

        _logger.LogInformation("管理员强制重置密码：操作人 {Admin} → 目标 {Target}", admin.UserName, target.UserName);
        return Result<bool>.Ok(true);
    }

    /// <summary>
    /// 创建岗位账号（仅管理员可调用）。
    /// </summary>
    /// <remarks>
    /// <para>仅管理员（9）可创建；可创建 1、2、3、4 四个现场岗位账号，
    /// 禁止创建管理员（9）、第三方账号（10/11）及 api_partner 账号名，避免提权或冒充第三方接口账号。</para>
    /// <para>密码只以 BCrypt 哈希落库，日志不记录明文密码。</para>
    /// </remarks>
    /// <param name="adminUserId">当前管理员主键。</param>
    /// <param name="request">创建账号请求。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    public async Task<Result<UserInfoDto>> CreateAccountAsync(
        long adminUserId,
        CreateAccountRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var admin = await _userRepository.GetByIdAsync(adminUserId, cancellationToken);
        if (admin is null || admin.Role != JobRole.Administrator)
        {
            return Result<UserInfoDto>.Fail(ApiErrorCodes.Forbidden, "仅系统管理员可创建账号");
        }

        var userName = request.UserName?.Trim() ?? string.Empty;
        var realName = request.RealName?.Trim() ?? string.Empty;
        var password = request.Password ?? string.Empty;

        if (string.IsNullOrWhiteSpace(userName) || string.IsNullOrWhiteSpace(realName) || string.IsNullOrWhiteSpace(password))
        {
            return Result<UserInfoDto>.Fail(ApiErrorCodes.MissingRequiredField, "请填写账号、姓名与密码");
        }

        if (userName.Length < 2 || userName.Length > 32)
        {
            return Result<UserInfoDto>.Fail(ApiErrorCodes.ValidationFailed, "账号长度需为 2 ~ 32 个字符");
        }

        if (string.Equals(userName, ThirdPartyAccountName, StringComparison.OrdinalIgnoreCase))
        {
            return Result<UserInfoDto>.Fail(ApiErrorCodes.Forbidden, "api_partner 为第三方接口账号，不允许创建");
        }

        if (request.Role is not (JobRole.Scheduler or JobRole.Inventory or JobRole.Operator or JobRole.Reporter))
        {
            return Result<UserInfoDto>.Fail(ApiErrorCodes.ValidationFailed, "岗位角色只能是 1、2、3、4 之一");
        }

        var minLength = _authOptions.Value.MinPasswordLength;
        if (password.Length < minLength || password.Length > 64)
        {
            return Result<UserInfoDto>.Fail(ApiErrorCodes.ValidationFailed, $"密码长度需为 {minLength} ~ 64 位");
        }

        if (await _userRepository.GetByUserNameAsync(userName, cancellationToken) is not null)
        {
            return Result<UserInfoDto>.Fail(ApiErrorCodes.Conflict, "账号已存在，请更换账号名");
        }

        var passwordHash = BCrypt.Net.BCrypt.HashPassword(password, _authOptions.Value.BcryptWorkFactor);
        var user = new SysUser(userName, realName, passwordHash, request.Role, request.Shift?.Trim());
        await _userRepository.AddAsync(user, cancellationToken);

        _logger.LogInformation("创建账号：{UserName} 岗位 {Role}", user.UserName, user.Role);
        return Result<UserInfoDto>.Ok(ToDto(user));
    }

    /// <summary>
    /// 签发 JWT。
    /// </summary>
    /// <param name="user">用户实体。</param>
    /// <returns>令牌字符串。</returns>
    private string IssueToken(SysUser user)
    {
        var options = _jwtOptions.Value;
        var expires = DateTime.UtcNow.AddMinutes(options.ExpireMinutes);

        var claims = new List<System.Security.Claims.Claim>
        {
            new(JwtClaimTypes.Subject, user.Id.ToString()),
            new(JwtClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.UserName),
            new(ClaimTypes.GivenName, user.RealName),
            new(ClaimTypes.Role, user.Role.ToString()),
            new("shift", user.Shift ?? string.Empty)
        };

        var key = new SymmetricSecurityKey(System.Text.Encoding.UTF8.GetBytes(options.Key));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: options.Issuer,
            audience: options.Audience,
            claims: claims,
            notBefore: DateTime.UtcNow,
            expires: expires,
            signingCredentials: creds);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    /// <summary>将用户实体转换为 DTO。</summary>
    /// <param name="user">用户实体。</param>
    /// <returns>用户信息 DTO。</returns>
    private static UserInfoDto ToDto(SysUser user) => new()
    {
        Id = user.Id,
        UserName = user.UserName,
        RealName = user.RealName,
        Role = user.Role,
        RoleName = DescribeRole(user.Role),
        Shift = user.Shift,
        Roles = new List<string> { user.Role.ToString() }
    };

    /// <summary>岗位角色的中文名称。</summary>
    /// <param name="role">岗位角色。</param>
    /// <returns>中文名称。</returns>
    public static string DescribeRole(JobRole role) => role switch
    {
        JobRole.Scheduler => "调度员",
        JobRole.Inventory => "库存分析员",
        JobRole.Operator => "标定操作员",
        JobRole.Reporter => "报表员",
        JobRole.Administrator => "系统管理员",
        JobRole.ThirdPartyReadOnly => "第三方只读账号",
        JobRole.ThirdParty => "第三方系统账号",
        _ => role.ToString()
    };
}

/// <summary>JWT 声明类型名。</summary>
internal static class JwtClaimTypes
{
    /// <summary>主体（用户主键）。</summary>
    public const string Subject = "sub";

    /// <summary>唯一标识。</summary>
    public const string NameIdentifier = "nameid";
}
