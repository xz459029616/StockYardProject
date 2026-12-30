using StockYard.Domain.Enums;

namespace StockYard.Domain.Entities;

/// <summary>
/// 系统用户。
/// </summary>
/// <remarks>
/// <para><strong>与岗位的关系</strong>：一个用户对应一个岗位（<see cref="JobRole"/>）。
/// 权限判断直接基于岗位，不做细粒度的权限表——料场的四个岗位边界清晰，
/// 过度设计权限反而增加维护成本。</para>
/// <para><strong>密码存储</strong>：只存 BCrypt 哈希，不存明文、不存可逆加密。
/// 字段名带 <c>Hash</c> 后缀，避免有人误以为这是可直接使用的密码。</para>
/// <para><strong>账号锁定</strong>：连续登录失败会累加 <see cref="FailedLoginCount"/>，
/// 达到阈值后锁定，防止现场账号被暴力尝试。</para>
/// </remarks>
public class SysUser
{
    /// <summary>自增主键。</summary>
    public long Id { get; private set; }

    /// <summary>登录账号（工号）。</summary>
    public string UserName { get; private set; }

    /// <summary>姓名。</summary>
    public string RealName { get; private set; }

    /// <summary>密码哈希（BCrypt）。</summary>
    public string PasswordHash { get; private set; }

    /// <summary>岗位角色。</summary>
    public JobRole Role { get; private set; }

    /// <summary>所属班组，可为空。</summary>
    public string? Shift { get; private set; }

    /// <summary>是否启用。停用后不能登录，但历史记录保留。</summary>
    public bool IsEnabled { get; private set; }

    /// <summary>连续登录失败次数。</summary>
    public int FailedLoginCount { get; private set; }

    /// <summary>锁定截止时间（UTC），未锁定时为 null。</summary>
    public DateTime? LockedUntil { get; private set; }

    /// <summary>最后登录时间（UTC）。</summary>
    public DateTime? LastLoginAt { get; private set; }

    /// <summary>创建时间（UTC）。</summary>
    public DateTime CreatedAt { get; private set; }

    /// <summary>EF Core 专用无参构造。</summary>
    private SysUser()
    {
        UserName = string.Empty;
        RealName = string.Empty;
        PasswordHash = string.Empty;
        Role = JobRole.Operator;
    }

    /// <summary>创建系统用户。</summary>
    /// <param name="userName">登录账号。</param>
    /// <param name="realName">姓名。</param>
    /// <param name="passwordHash">密码哈希（BCrypt）。</param>
    /// <param name="role">岗位角色。</param>
    /// <param name="shift">所属班组，可为空。</param>
    public SysUser(string userName, string realName, string passwordHash, JobRole role, string? shift = null)
    {
        if (string.IsNullOrWhiteSpace(userName))
        {
            throw new ArgumentException("登录账号不能为空。", nameof(userName));
        }

        if (string.IsNullOrWhiteSpace(realName))
        {
            throw new ArgumentException("姓名不能为空。", nameof(realName));
        }

        if (string.IsNullOrWhiteSpace(passwordHash))
        {
            throw new ArgumentException("密码哈希不能为空。", nameof(passwordHash));
        }

        Id = 0L;
        UserName = userName.Trim();
        RealName = realName.Trim();
        PasswordHash = passwordHash;
        Role = role;
        Shift = shift;
        IsEnabled = true;
        FailedLoginCount = 0;
        LockedUntil = null;
        LastLoginAt = null;
        CreatedAt = DateTime.Now;
    }

    /// <summary>
    /// 登录成功：记录时间并清零失败计数。
    /// </summary>
    /// <param name="loginAt">登录时间（UTC）。</param>
    public void RegisterLogin(DateTime loginAt)
    {
        LastLoginAt = loginAt;
        FailedLoginCount = 0;
        LockedUntil = null;
    }

    /// <summary>
    /// 登录失败：累加失败次数，超过阈值则锁定。
    /// </summary>
    /// <param name="now">当前时间（UTC）。</param>
    /// <param name="maxFailures">允许的最大连续失败次数。</param>
    /// <param name="lockMinutes">锁定时长（分钟）。</param>
    public void RegisterLoginFailure(DateTime now, int maxFailures, int lockMinutes)
    {
        FailedLoginCount++;

        if (FailedLoginCount >= maxFailures)
        {
            LockedUntil = now.AddMinutes(lockMinutes);
            FailedLoginCount = 0;
        }
    }

    /// <summary>
    /// 判断账号当前是否处于锁定状态。
    /// </summary>
    /// <param name="now">当前时间（UTC）。</param>
    /// <returns>锁定中返回 true。</returns>
    public bool IsLocked(DateTime now) => LockedUntil.HasValue && LockedUntil.Value > now;

    /// <summary>
    /// 修改密码。
    /// </summary>
    /// <param name="newPasswordHash">新的密码哈希（BCrypt）。</param>
    public void ChangePassword(string newPasswordHash)
    {
        if (string.IsNullOrWhiteSpace(newPasswordHash))
        {
            throw new ArgumentException("密码哈希不能为空。", nameof(newPasswordHash));
        }

        PasswordHash = newPasswordHash;
        // 改密后清空失败计数，避免用户刚改完密码仍被锁。
        FailedLoginCount = 0;
        LockedUntil = null;
    }

    /// <summary>启用或停用账号。</summary>
    /// <param name="enabled">是否启用。</param>
    public void SetEnabled(bool enabled) => IsEnabled = enabled;
}
