namespace StockYard.Infrastructure.Opc;

/// <summary>
/// OPC UA 连接配置项。
/// </summary>
/// <remarks>
/// <strong>填写说明：</strong>
/// <code>
/// "OpcUa": {
///   "Enabled": true,
///   "EndpointUrl": "opc.tcp://192.168.1.100:4840",
///   "ApplicationName": "StockYardCollector",
///   "ApplicationUri": "urn:stockyard:collector",
///   "SessionTimeout": 60000,
///   "SubscriptionIntervalMs": 500,
///   "CertificateStorePath": "pki/own"
/// }
/// </code>
/// 常用前缀：<c>opc.tcp://</c>（无证书加密）或 <c>opcs.tcp://</c>（启用证书）。
/// 主机名或 IP 必须与现场 OPC UA 服务器实际地址一致，端口通常为 4840。
/// </remarks>
public class OpcUaOptions
{
    /// <summary>配置节名称。</summary>
    public const string SectionName = "OpcUa";

    /// <summary>是否启用采集。关闭时不建立 OPC 连接，便于本地开发与联调。</summary>
    public bool Enabled { get; set; } = false;

    /// <summary>OPC UA 服务器地址。</summary>
    public string EndpointUrl { get; set; } = "opc.tcp://127.0.0.1:4840";

    /// <summary>客户端应用名，会在服务器端显示，便于运维识别客户端。</summary>
    public string ApplicationName { get; set; } = "StockYardCollector";

    /// <summary>客户端应用 URI，须全局唯一。</summary>
    public string ApplicationUri { get; set; } = "urn:stockyard:collector";

    /// <summary>会话超时（毫秒）。</summary>
    public int SessionTimeout { get; set; } = 60000;

    /// <summary>单次读写的操作超时（毫秒）。</summary>
    public int OperationTimeout { get; set; } = 5000;

    /// <summary>订阅发布周期（毫秒）。高频采集时该值决定数据实时性。</summary>
    public int SubscriptionIntervalMs { get; set; } = 500;

    /// <summary>断线重连间隔（秒）。</summary>
    public int ReconnectDelaySeconds { get; set; } = 5;

    /// <summary>证书存储目录（相对应用根目录）。</summary>
    public string CertificateStorePath { get; set; } = "pki/own";

    /// <summary>点位配置文件路径（相对应用根目录）。</summary>
    public string TagConfigPath { get; set; } = "OpcTag.xml";

    /// <summary>点位命名空间索引。</summary>
    public ushort NamespaceIndex { get; set; } = 2;
}
