namespace StockYard.Application.Interfaces;

/// <summary>
/// 第三方权限服务器 Token 提供器（全局单例）。
/// </summary>
public interface IThirdPartyTokenProvider
{
    /// <summary>获取当前可用 Token；缓存失效时自动刷新。</summary>
    /// <returns>Token；获取失败返回 null，不抛异常。</returns>
    Task<string?> GetTokenAsync(CancellationToken cancellationToken = default);

    /// <summary>强制刷新一次 Token，供 11 小时定时服务调用。</summary>
    /// <returns>是否刷新成功。</returns>
    Task<bool> RefreshAsync(CancellationToken cancellationToken = default);
}
