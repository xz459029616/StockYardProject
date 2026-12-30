namespace StockYard.Application.Options;

/// <summary>
/// JWT 配置项。
/// </summary>
/// <remarks>
/// 放在 Application 层而非 API 层：认证服务需要签发令牌，必须能读到这份配置，
/// 而不能反向依赖宿主层。API 层通过 <c>Configure&lt;JwtOptions&gt;</c> 绑定同一个配置节。
/// </remarks>
public sealed class JwtOptions
{
    /// <summary>配置节名称。</summary>
    public const string SectionName = "Jwt";

    /// <summary>签名密钥。长度必须不少于 32 位，否则服务拒绝启动。</summary>
    public string Key { get; set; } = string.Empty;

    /// <summary>签发者。</summary>
    public string Issuer { get; set; } = "StockYard";

    /// <summary>受众。</summary>
    public string Audience { get; set; } = "StockYardClient";

    /// <summary>访问令牌有效期（分钟）。默认 24 小时（1440 分钟），与两套 appsettings 保持一致。</summary>
    /// <remarks>
    /// 这里同步提高兜底值，避免部署时漏带 appsettings 导致令牌悄悄回落到 2 小时，
    /// 第三方系统按 24 小时缓存令牌就会频繁 401。
    /// 需要临时调整可用环境变量覆盖：<c>Jwt__ExpireMinutes=1440</c>。
    /// </remarks>
    public int ExpireMinutes { get; set; } = 1440;
}
