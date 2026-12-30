namespace StockYard.Application.Options;

/// <summary>
/// 扫描仪定时标定配置。
/// </summary>
/// <remarks>
/// 原 WPF 由操作员点击"标定刷新"通知扫描仪；现在改为服务端整点自动执行。
/// BaseUrl 与 Token 来自原 WPF 的 BusinessServerHost / TokenHelper.token，
/// 未配置时后台服务只记录警告，不会向外部系统发请求。
/// </remarks>
public class ScannerCalibrationOptions
{
    /// <summary>配置节名称。</summary>
    public const string SectionName = "ScannerCalibration";

    /// <summary>是否启用定时任务。</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>第三方服务根地址，例如 http://10.0.0.1:8080。</summary>
    public string BaseUrl { get; set; } = string.Empty;

    /// <summary>
    /// 固定访问令牌（原 TokenHelper.token）。
    /// </summary>
    /// <remarks>作为兜底：自动登录失败时若此项非空，仍用它请求第三方。</remarks>
    public string Token { get; set; } = string.Empty;

    /// <summary>权限服务器地址（原 WPF App.config 的 BaseServerHost）。</summary>
    public string BaseServerHost { get; set; } = string.Empty;

    /// <summary>免登录账号（原 loginname）。</summary>
    public string LoginName { get; set; } = string.Empty;

    /// <summary>免登录明文密码（原 loginpassword，服务端按 WPF AES 规则加密后提交）。</summary>
    public string LoginPassword { get; set; } = string.Empty;

    /// <summary>令牌获取路径。</summary>
    public string TokenPath { get; set; } = "/auth/oauth2/token?grant_type=password";

    /// <summary>oauth2 scope，默认 server。</summary>
    public string Scope { get; set; } = "server";

    /// <summary>令牌接口 Basic 认证串（原代码固定 dGVzdDp0ZXN0）。</summary>
    public string BasicAuthorization { get; set; } = "dGVzdDp0ZXN0";

    /// <summary>密码 AES 密钥（原代码固定值）。</summary>
    public string AesKey { get; set; } = "pigxpigxpigxpigx";

    /// <summary>密码 AES IV（原代码固定值）。</summary>
    public string AesIv { get; set; } = "pigxpigxpigxpigx";

    /// <summary>Token 定时刷新间隔（小时），默认 11。</summary>
    public int TokenRefreshHours { get; set; } = 11;

    /// <summary>令牌请求头方案，默认 Bearer。</summary>
    public string TokenScheme { get; set; } = "Bearer";

    /// <summary>通知扫描仪更新标定模型的路径。</summary>
    public string TriggerPath { get; set; } = "/busStockUpdateTag/updateFlag/1";

    /// <summary>查询料堆列表的路径。</summary>
    public string PileListPath { get; set; } = "/operationSys/selectOperationPileVOList";

    /// <summary>通知后等待多少分钟才能取到第三方数据，默认 20。</summary>
    public int FetchDelayMinutes { get; set; } = 20;

    /// <summary>整点触发的分钟数，默认 0。</summary>
    public int TriggerMinute { get; set; } = 0;

    /// <summary>最大尝试次数，超过后任务停留在队列中等待人工处理。</summary>
    public int MaxAttempts { get; set; } = 5;

    /// <summary>重试退避基数（分钟），第 N 次重试等待 base * 2^(N-1)。</summary>
    public int RetryBaseMinutes { get; set; } = 5;

    /// <summary>自动写入标定时使用的操作人工号。</summary>
    public string OperatorId { get; set; } = "SYSTEM";

    /// <summary>是否具备自动登录所需的全部配置。</summary>
    public bool CanAutoLogin =>
        !string.IsNullOrWhiteSpace(BaseServerHost)
        && !string.IsNullOrWhiteSpace(LoginName)
        && !string.IsNullOrWhiteSpace(LoginPassword);

    /// <summary>配置是否完整：有业务地址，且 Token 或自动登录配置至少具备其一。</summary>
    public bool IsConfigured =>
        !string.IsNullOrWhiteSpace(BaseUrl)
        && (!string.IsNullOrWhiteSpace(Token) || CanAutoLogin);
}
