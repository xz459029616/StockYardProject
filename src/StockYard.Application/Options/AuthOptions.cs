namespace StockYard.Application.Options;

/// <summary>
/// 认证策略配置项。
/// </summary>
public sealed class AuthOptions
{
    /// <summary>配置节名称。</summary>
    public const string SectionName = "Auth";

    /// <summary>
    /// 允许的最大连续登录失败次数。达到后锁定账号。
    /// </summary>
    /// <remarks>
    /// 现场终端是共用的（可能几班人共用一台机器），阈值不宜过小，
    /// 否则正常输错一两次就会被锁，反而影响作业。默认 5 次。
    /// </remarks>
    public int MaxLoginFailures { get; set; } = 5;

    /// <summary>账号锁定时长（分钟）。</summary>
    public int LockoutMinutes { get; set; } = 15;

    /// <summary>密码最小长度。</summary>
    public int MinPasswordLength { get; set; } = 6;

    /// <summary>
    /// BCrypt 工作因子（cost）。值越大越安全但越慢。
    /// </summary>
    /// <remarks>
    /// 默认 11：单次哈希约 100 毫秒，兼顾安全与登录体验。
    /// 现场终端算力有限，不建议再往上调。
    /// </remarks>
    public int BcryptWorkFactor { get; set; } = 11;
}
