using StockYard.Domain.Enums;

namespace StockYard.Domain.Entities;

/// <summary>
/// 扫描仪定时标定任务（本地队列）。
/// </summary>
/// <remarks>
/// <para>每条记录对应一次"通知扫描仪 → 等 20 分钟 → 抓第三方数据 → 写 calib_record"的完整流程。</para>
/// <para>本实体可更新状态（它是任务队列，不是审计流水）；真正的标定结果仍然只写入
/// <see cref="CalibrationRecord"/>，且只能通过 CalibrationAppService 新增，保持"只增不改"。</para>
/// </remarks>
public class ScannerCalibTask
{
    /// <summary>自增主键。</summary>
    public long Id { get; private set; }

    /// <summary>本轮任务批次号，形如 SCAN20261123100000，全局唯一。</summary>
    public string BatchNo { get; private set; }

    /// <summary>通知扫描仪的时间（UTC）。</summary>
    public DateTime TriggerAt { get; private set; }

    /// <summary>预计可抓取第三方数据的时间（UTC）。</summary>
    public DateTime FetchAt { get; private set; }

    /// <summary>通知阶段状态。</summary>
    public ScannerTriggerStatus TriggerStatus { get; private set; }

    /// <summary>抓取阶段状态。</summary>
    public ScannerFetchStatus FetchStatus { get; private set; }

    /// <summary>入库阶段状态。</summary>
    public ScannerWriteStatus WriteStatus { get; private set; }

    /// <summary>已尝试次数（含首次执行）。</summary>
    public int Attempts { get; private set; }

    /// <summary>第三方料堆列表原始 JSON，作为本地暂存数据。</summary>
    public string? PayloadJson { get; private set; }

    /// <summary>最近一次失败原因。</summary>
    public string? LastError { get; private set; }

    /// <summary>创建时间（UTC）。</summary>
    public DateTime CreatedAt { get; private set; }

    /// <summary>最后更新时间（UTC）。</summary>
    public DateTime UpdatedAt { get; private set; }

    private ScannerCalibTask()
    {
        BatchNo = string.Empty;
    }

    /// <summary>创建一轮定时标定任务。</summary>
    public ScannerCalibTask(string batchNo, DateTime triggerAt, DateTime fetchAt)
    {
        if (string.IsNullOrWhiteSpace(batchNo))
        {
            throw new ArgumentException("批次号不能为空。", nameof(batchNo));
        }

        BatchNo = batchNo;
        TriggerAt = triggerAt;
        FetchAt = fetchAt;
        TriggerStatus = ScannerTriggerStatus.Pending;
        FetchStatus = ScannerFetchStatus.Pending;
        WriteStatus = ScannerWriteStatus.Pending;
        Attempts = 0;
        CreatedAt = triggerAt;
        UpdatedAt = triggerAt;
    }

    /// <summary>标记通知扫描仪成功。</summary>
    public void MarkTriggered(DateTime at)
    {
        TriggerStatus = ScannerTriggerStatus.Sent;
        Attempts = 1;
        UpdatedAt = at;
        LastError = null;
    }

    /// <summary>重试通知成功（保留已有尝试次数）。</summary>
    public void MarkTriggerRetried(DateTime at)
    {
        TriggerStatus = ScannerTriggerStatus.Sent;
        LastError = null;
        UpdatedAt = at;
    }

    /// <summary>标记通知失败，保留在队列中等待重试。</summary>
    public void MarkTriggerFailed(string error, DateTime at)
    {
        TriggerStatus = ScannerTriggerStatus.Failed;
        Attempts = 1;
        LastError = Truncate(error);
        UpdatedAt = at;
    }

    /// <summary>标记第三方数据已抓取并暂存。</summary>
    public void MarkFetched(string payloadJson, DateTime at)
    {
        FetchStatus = ScannerFetchStatus.Fetched;
        PayloadJson = payloadJson;
        LastError = null;
        UpdatedAt = at;
    }

    /// <summary>标记抓取失败。</summary>
    public void MarkFetchFailed(string error, DateTime at)
    {
        FetchStatus = ScannerFetchStatus.Failed;
        Attempts++;
        LastError = Truncate(error);
        UpdatedAt = at;
    }

    /// <summary>标记全部写入 calib_record 完成。</summary>
    public void MarkWritten(DateTime at)
    {
        WriteStatus = ScannerWriteStatus.Done;
        LastError = null;
        UpdatedAt = at;
    }

    /// <summary>标记写入失败。</summary>
    public void MarkWriteFailed(string error, DateTime at)
    {
        WriteStatus = ScannerWriteStatus.Failed;
        Attempts++;
        LastError = Truncate(error);
        UpdatedAt = at;
    }

    /// <summary>开始一次重试：递增尝试次数。</summary>
    public void BeginRetry(DateTime at)
    {
        Attempts++;
        UpdatedAt = at;
    }

    private static string Truncate(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return "未知错误";
        }

        return value.Length <= 1024 ? value : value[..1024];
    }
}
