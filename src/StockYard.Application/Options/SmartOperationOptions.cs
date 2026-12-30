namespace StockYard.Application.Options;

/// <summary>
/// 智能作业（3D 可视化料场）配置。
/// </summary>
/// <remarks>
/// <para>原 LglcThreeJSViewer 将地址、密码硬编码在 App.config 中；移植后全部改为强类型配置，
/// 默认值不指向任何生产内网地址，现场按实际环境覆盖即可。</para>
/// <para>Simulation=true 时不访问真实 PLC 分发服务，仅记录点位并视为下发成功，
/// 便于前期基于初始 GLB 模型联调 3D 点击与自动定位流程。</para>
/// </remarks>
public sealed class SmartOperationOptions
{
    /// <summary>配置节名称。</summary>
    public const string SectionName = "SmartOperation";

    /// <summary>是否启用 Redis PLC 信号轮询。</summary>
    public bool Enabled { get; set; } = false;

    /// <summary>信号轮询间隔（毫秒）。</summary>
    public int SignalPollIntervalMs { get; set; } = 1500;

    /// <summary>仿真模式：不写真实 PLC。</summary>
    public bool Simulation { get; set; } = true;

    /// <summary>Redis 连接串（存放 PLC 同步点位）。</summary>
    public string RedisConnectionString { get; set; } = string.Empty;

    /// <summary>Redis 数据库编号。</summary>
    public int RedisDatabase { get; set; } = 2;

    /// <summary>OPC 分发服务地址，如 http://192.168.1.91:6063。</summary>
    public string PlcDistributionUrl { get; set; } = string.Empty;

    /// <summary>第三方业务服务地址，如 http://192.168.1.83:6060。</summary>
    public string BusinessServerHost { get; set; } = string.Empty;

    /// <summary>大机号 → OPC 节点前缀映射（如 2 → LGLC_B_150012.PLC.）。</summary>
    public Dictionary<string, string> MachinePrefixes { get; set; } = new();

    /// <summary>
    /// 模型固定存储目录（相对路径以解决方案根为基准，也可配置绝对路径）。
    /// 统一指向 web/StockYardWeb/public/storagemodels，开发与部署共用同一份文件。
    /// </summary>
    public string ModelStoragePath { get; set; } = "web/StockYardWeb/public/storagemodels";

    /// <summary>
    /// 生产模型下载基础地址（如 <c>http://生产服务/models</c> 或 MinIO 对象前缀 <c>http://minio:9000/bucket</c>）。
    /// 留空时仅使用项目自带初始 GLB 模型；配置后定期同步并通过白名单校验原子覆盖固定目录。
    /// </summary>
    public string ModelSourceBaseUrl { get; set; } = string.Empty;

    /// <summary>生产模型自动同步间隔（分钟，最小 1）。</summary>
    public int ModelSyncIntervalMinutes { get; set; } = 30;

    /// <summary>料场总长度（米），用于把实际米数映射到模型坐标。</summary>
    public double StockyardLengthMeters { get; set; } = 500;

    /// <summary>PLC 选择料位号的最小值。</summary>
    public int PositionMin { get; set; } = 1;

    /// <summary>PLC 选择料位号的最大值。</summary>
    public int PositionMax { get; set; } = 30;

    /// <summary>上半区最大料位号（1~15 对应第一料条，16~30 对应第二料条）。</summary>
    public int UpperRegionMax { get; set; } = 15;

    /// <summary>获取指定机号的 OPC 前缀。</summary>
    /// <param name="machineNo">机号。</param>
    /// <returns>前缀；未配置返回 null。</returns>
    public string? GetPrefix(string machineNo)
    {
        return MachinePrefixes.TryGetValue(machineNo, out var prefix) && !string.IsNullOrWhiteSpace(prefix)
            ? prefix
            : null;
    }
}
