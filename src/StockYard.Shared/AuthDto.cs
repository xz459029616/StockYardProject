using StockYard.Domain.Enums;

namespace StockYard.Shared;

/// <summary>
/// 登录请求 DTO。
/// </summary>
public class LoginRequestDto
{
    /// <summary>登录账号（工号）。</summary>
    public string UserName { get; set; } = string.Empty;

    /// <summary>明文密码，服务端校验后立即丢弃，不落库、不入日志。</summary>
    public string Password { get; set; } = string.Empty;
}

/// <summary>
/// 登录响应 DTO。
/// </summary>
public class LoginResponseDto
{
    /// <summary>JWT 访问令牌。</summary>
    public string Token { get; set; } = string.Empty;

    /// <summary>令牌有效期（秒），前端据此提前刷新。</summary>
    public int ExpiresIn { get; set; }

    /// <summary>用户信息。</summary>
    public UserInfoDto User { get; set; } = new();
}

/// <summary>
/// 用户信息 DTO。
/// </summary>
public class UserInfoDto
{
    /// <summary>用户主键。</summary>
    public long Id { get; set; }

    /// <summary>登录账号。</summary>
    public string UserName { get; set; } = string.Empty;

    /// <summary>姓名。</summary>
    public string RealName { get; set; } = string.Empty;

    /// <summary>岗位角色。</summary>
    public JobRole Role { get; set; }

    /// <summary>岗位角色名称（中文），前端菜单显示用。</summary>
    public string RoleName { get; set; } = string.Empty;

    /// <summary>所属班组。</summary>
    public string? Shift { get; set; }

    /// <summary>角色编码列表，与后端 <see cref="JobRole"/> 名称一致，供前端做角色判断。</summary>
    public List<string> Roles { get; set; } = new();
}

/// <summary>
/// 修改密码请求 DTO。
/// </summary>
public class ChangePasswordRequestDto
{
    /// <summary>原密码。</summary>
    public string OldPassword { get; set; } = string.Empty;

    /// <summary>新密码。</summary>
    public string NewPassword { get; set; } = string.Empty;
}

/// <summary>
/// 创建账号请求 DTO。
/// </summary>
/// <remarks>
/// 岗位角色仅允许 1、2、3、4 四个现场岗位（Scheduler/Inventory/Operator/Reporter），
/// 不允许创建管理员（9）或第三方系统账号（10/11），避免越权提权。
/// </remarks>
public class CreateAccountRequestDto
{
    /// <summary>登录账号（工号）。</summary>
    public string UserName { get; set; } = string.Empty;

    /// <summary>姓名。</summary>
    public string RealName { get; set; } = string.Empty;

    /// <summary>初始明文密码，服务端 BCrypt 哈希后落库，不落明文、不入日志。</summary>
    public string Password { get; set; } = string.Empty;

    /// <summary>岗位角色，仅允许 JobRole 1~4。</summary>
    public JobRole Role { get; set; }

    /// <summary>所属班组，可为空。</summary>
    public string? Shift { get; set; }
}

/// <summary>
/// 管理员强制重置其他用户密码请求 DTO。
/// </summary>
public class AdminResetPasswordRequestDto
{
    /// <summary>目标用户主键。</summary>
    public long UserId { get; set; }

    /// <summary>重置后的新密码（明文，服务端 BCrypt 哈希后落库，不落明文、不入日志）。</summary>
    public string NewPassword { get; set; } = string.Empty;
}
