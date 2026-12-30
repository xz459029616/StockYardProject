using StockYard.Shared;

namespace StockYard.Application.Interfaces;

/// <summary>
/// 智能作业 PLC 读写通道（Redis 读点位 + OPC 分发服务写点位）。
/// </summary>
public interface ISmartPlcGateway
{
    /// <summary>读取单个 PLC 点位值。</summary>
    /// <param name="machineNo">机号（2~5）。</param>
    /// <param name="tagName">点位名（不含 OPC 前缀）。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>点位值；不可达或不存在返回 null。</returns>
    Task<string?> ReadTagAsync(string machineNo, string tagName, CancellationToken cancellationToken = default);

    /// <summary>批量读取同一台大机的点位值。</summary>
    /// <param name="machineNo">机号。</param>
    /// <param name="tagNames">点位名列表。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>点位名 → 点位值字典。</returns>
    Task<IReadOnlyDictionary<string, string>> ReadTagsAsync(
        string machineNo,
        IEnumerable<string> tagNames,
        CancellationToken cancellationToken = default);

    /// <summary>向 PLC 写入点位。</summary>
    /// <param name="machineNo">机号。</param>
    /// <param name="tags">点位列表（地址含 OPC 前缀）。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>(是否成功, 失败原因)。</returns>
    Task<(bool Success, string? Error)> WriteAsync(
        string machineNo,
        IReadOnlyList<SmartPlcTagDto> tags,
        CancellationToken cancellationToken = default);

    /// <summary>Redis 是否可连通。</summary>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>是否可连通。</returns>
    Task<bool> CheckRedisAsync(CancellationToken cancellationToken = default);
}

/// <summary>
/// 智能作业料堆与历史记录数据提供者（第三方业务系统 + 离线默认数据）。
/// </summary>
public interface ISmartPileDataProvider
{
    /// <summary>获取全部料堆。</summary>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>(料堆列表, 数据来源标识)。</returns>
    Task<(IReadOnlyList<SmartPileDto> Piles, string Source)> GetPilesAsync(CancellationToken cancellationToken = default);

    /// <summary>获取指定料堆最近一次堆取料历史记录（按机号与作业类型筛选）。</summary>
    /// <param name="pileCode">料堆编号。</param>
    /// <param name="machineNo">机号（2~5）。</param>
    /// <param name="operationCode">作业代码：0 堆料、1 取料。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>历史记录；无或不可用时返回 null。</returns>
    Task<SmartHistoryRecordDto?> GetLatestRecordAsync(
        string pileCode,
        string machineNo,
        int operationCode,
        CancellationToken cancellationToken = default);

    /// <summary>获取指定料堆任意机号/模式的最新历史记录（原版 GetLastPileRecordByPileCode，调车参考用）。</summary>
    /// <param name="pileCode">料堆编号。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>历史记录；无或不可用时返回 null。</returns>
    Task<SmartHistoryRecordDto?> GetLastPileRecordAsync(
        string pileCode,
        CancellationToken cancellationToken = default);

    /// <summary>获取指定料堆的取料历史记录列表（按层号升序）。</summary>
    /// <param name="pileCode">料堆编号。</param>
    /// <param name="machineNo">机号。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>历史记录列表。</returns>
    Task<IReadOnlyList<SmartHistoryRecordDto>> GetLatestRecordsAsync(
        string pileCode,
        string machineNo,
        CancellationToken cancellationToken = default);

    /// <summary>判断料堆当前是否为单动模式（wcMs=0）。</summary>
    /// <param name="pileCode">料堆编号。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>是否单动模式。</returns>
    Task<bool> IsSingleModeAsync(string pileCode, CancellationToken cancellationToken = default);

    /// <summary>获取第三方料堆模型取料点数据。</summary>
    /// <param name="pileCode">料堆编号。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>三维点列表；不可用时返回空列表。</returns>
    Task<IReadOnlyList<SmartPoint3Dto>> GetReclaimingPointsAsync(
        string pileCode,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// 大机-料堆角度配置读取器。
/// </summary>
public interface ISmartMachineConfigProvider
{
    /// <summary>按机号、料条编码、物料类型查找配置。</summary>
    /// <param name="machineNo">机号。</param>
    /// <param name="pileCode">料条编码。</param>
    /// <param name="materialType">物料类型。</param>
    /// <returns>匹配配置；未找到返回 null。</returns>
    SmartMachineConfigDto? Find(int machineNo, string pileCode, string? materialType);

    /// <summary>按机号与料堆编号查找配置。</summary>
    /// <param name="machineNo">机号。</param>
    /// <param name="pileCode">料堆编号（如 A01）。</param>
    /// <returns>匹配配置；未找到返回 null。</returns>
    SmartMachineConfigDto? FindByPileCode(int machineNo, string pileCode);
}

/// <summary>
/// 生产模型同步服务：生产接口可用时下载最新 GLB 覆盖固定目录，不可用时保留初始默认模型。
/// </summary>
public interface ISmartModelSyncService
{
    /// <summary>执行一次生产模型同步。</summary>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>同步结果。</returns>
    Task<SmartModelSyncResultDto> SyncAsync(CancellationToken cancellationToken = default);
}
