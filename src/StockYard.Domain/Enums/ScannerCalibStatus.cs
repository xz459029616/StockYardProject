namespace StockYard.Domain.Enums;

/// <summary>扫描仪标定任务：通知扫描仪阶段状态。</summary>
public enum ScannerTriggerStatus
{
    /// <summary>尚未通知。</summary>
    Pending = 0,

    /// <summary>已通知扫描仪，等待 20 分钟后抓取结果。</summary>
    Sent = 1,

    /// <summary>通知失败，等待重试。</summary>
    Failed = 2
}

/// <summary>扫描仪标定任务：第三方数据抓取阶段状态。</summary>
public enum ScannerFetchStatus
{
    /// <summary>尚未抓取。</summary>
    Pending = 0,

    /// <summary>已抓取并暂存原始数据。</summary>
    Fetched = 1,

    /// <summary>抓取失败，等待重试。</summary>
    Failed = 2
}

/// <summary>扫描仪标定任务：写入 calib_record 阶段状态。</summary>
public enum ScannerWriteStatus
{
    /// <summary>尚未写入。</summary>
    Pending = 0,

    /// <summary>已全部写入。</summary>
    Done = 1,

    /// <summary>部分或全部写入失败，等待重试。</summary>
    Failed = 2
}
