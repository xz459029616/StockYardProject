using StockYard.Shared;

namespace StockYard.Application.Interfaces;

/// <summary>
/// 第三方业务系统客户端（原 WPF HttpHelper 的服务端实现）。
/// </summary>
public interface IThirdPartyCalibrationClient
{
    /// <summary>通知扫描仪更新标定模型（原 PUT /busStockUpdateTag/updateFlag/1）。</summary>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>是否通知成功及失败原因。</returns>
    Task<(bool Success, string? Error)> TriggerScanAsync(CancellationToken cancellationToken);

    /// <summary>查询第三方料堆列表（原 GET /operationSys/selectOperationPileVOList）。</summary>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>料堆列表或失败原因。</returns>
    Task<(IReadOnlyList<ThirdPartyPileDto>? Piles, string? Error)> GetPilesAsync(CancellationToken cancellationToken);
}
