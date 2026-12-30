namespace StockYard.Shared;

/// <summary>
/// API 错误码常量与分级定义。
/// </summary>
/// <remarks>
/// <para><strong>错误码分段约定</strong>（便于日志统计与客户端快速路由）：</para>
/// <list type="bullet">
///   <item><c>0</c>：成功。</item>
///   <item><c>10xxx</c>：客户端请求错误（<strong>不可重试</strong>，重试无意义）。</item>
///   <item><c>20xxx</c>：业务规则拒绝（<strong>不可重试</strong>，需人工/前端修正输入）。</item>
///   <item><c>40xxx</c>：资源不存在（<strong>不可重试</strong>）。</item>
///   <item><c>30xxx</c>：网络与限流类瞬时故障（<strong>可重试</strong>）。</item>
///   <item><c>50xxx</c>：服务端内部故障（<strong>可重试</strong>，多为瞬时故障或依赖不可用）。</item>
/// </list>
/// <para><strong>可重试 / 不可重试的区分意义</strong>：前端与上位机据此决定是否自动重试。
/// 4xx 类的校验失败如果盲目重试，只会持续产生无效请求并加重服务端负担；
/// 而网络超时、502/503 这类瞬时故障重试是合理且必要的。</para>
/// </remarks>
public static class ApiErrorCodes
{
    /// <summary>成功。</summary>
    public const int Success = 0;

    /// <summary>
    /// 通用失败兜底码。用于未归类的失败场景（如前端在响应体缺失时使用的默认值）。
    /// </summary>
    /// <remarks>
    /// 服务端正常返回时不会使用此码——所有响应都会落到更具体的错误码上。
    /// 它的作用是给前端一个安全的初值，避免出现 <c>undefined</c>。
    /// </remarks>
    public const int Failed = 1000;

    // ---------------- 10xxx：客户端请求错误（不可重试） ----------------

    /// <summary>参数校验失败。不可重试：入参不符合约定，重试结果不变。</summary>
    public const int ValidationFailed = 10001;

    /// <summary>请求体无法解析。不可重试：报文格式错误。</summary>
    public const int BadRequest = 10002;

    /// <summary>
    /// 数据冲突。不可重试：状态已变更（如批次已切换、料堆已标定），需刷新后重新提交。
    /// </summary>
    public const int Conflict = 10007;

    /// <summary>缺少必填字段。不可重试。</summary>
    public const int MissingRequiredField = 10003;

    /// <summary>请求头缺少必要信息（如 TraceId）。不可重试。</summary>
    public const int MissingRequiredHeader = 10004;

    /// <summary>未认证（缺少或无效的 JWT）。不可重试：应先获取令牌。</summary>
    public const int Unauthorized = 10005;

    /// <summary>已认证但无权限。不可重试：应申请授权。</summary>
    public const int Forbidden = 10006;

    // ---------------- 20xxx：业务规则拒绝（不可重试） ----------------

    /// <summary>业务规则不满足。不可重试：需修改业务输入。</summary>
    public const int BusinessRuleViolation = 20001;

    /// <summary>标定版本号冲突（同一料堆同版本已存在）。不可重试。</summary>
    public const int VersionConflict = 20002;

    /// <summary>豁免操作缺少原因或操作人。不可重试。</summary>
    public const int WaiveInfoMissing = 20003;

    /// <summary>试图修改只增不改的标定流水。不可重试。</summary>
    public const int ImmutableRecordViolation = 20004;

    /// <summary>状态流转非法（如取消已完成的指令）。不可重试。</summary>
    public const int InvalidStateTransition = 20005;

    /// <summary>作业量超限（实际量超过计划量容差）。不可重试。</summary>
    public const int QuantityOutOfRange = 20006;

    /// <summary>
    /// 独立审批人校验失败（缺失，或与操作人为同一人）。不可重试（V3）。
    /// </summary>
    public const int ApprovalRequired = 20007;

    // ---------------- 30xxx：网络与限流（可重试） ----------------

    /// <summary>网络超时。可重试：瞬时故障，稍后重试即可。</summary>
    public const int NetworkTimeout = 30001;

    /// <summary>网关错误（上游 502）。可重试。</summary>
    public const int BadGateway = 30002;

    /// <summary>服务不可用（上游 503）。可重试。</summary>
    public const int ServiceUnavailable = 30003;

    /// <summary>请求过于频繁（429）。可重试：需退避后重试。</summary>
    public const int TooManyRequests = 30004;

    /// <summary>外部依赖（数据库/Redis/OPC UA）连接失败。可重试。</summary>
    public const int DependencyUnavailable = 30005;

    // ---------------- 40xxx：资源不存在（不可重试） ----------------

    /// <summary>资源不存在。不可重试。</summary>
    public const int NotFound = 40001;

    /// <summary>料堆不存在。不可重试。</summary>
    public const int PileNotFound = 40002;

    /// <summary>作业指令不存在。不可重试。</summary>
    public const int WorkOrderNotFound = 40003;

    /// <summary>OPC UA 节点不存在。不可重试。</summary>
    public const int OpcNodeNotFound = 40004;

    // ---------------- 50xxx：服务端内部故障（可重试） ----------------

    /// <summary>服务端内部异常。可重试：多为瞬时故障，记录日志后可重试。</summary>
    public const int InternalError = 50001;

    /// <summary>数据持久化失败。可重试：事务回滚后重试。</summary>
    public const int PersistenceFailure = 50002;

    /// <summary>并发冲突（唯一键冲突）。可重试：重新获取版本号后重试。</summary>
    public const int ConcurrencyConflict = 50003;

    /// <summary>未预期的错误类型。可重试。</summary>
    public const int UnknownError = 50099;

    /// <summary>
    /// 判断错误码是否为"可重试"类型。
    /// </summary>
    /// <param name="code">错误码。</param>
    /// <returns>true 表示可重试。</returns>
    public static bool IsRetryable(int code)
    {
        return code switch
        {
            NetworkTimeout => true,
            BadGateway => true,
            ServiceUnavailable => true,
            TooManyRequests => true,
            DependencyUnavailable => true,
            InternalError => true,
            PersistenceFailure => true,
            ConcurrencyConflict => true,
            UnknownError => true,
            _ => false
        };
    }

    /// <summary>
    /// 判断错误码是否为"不可重试"的客户端/业务错误。
    /// </summary>
    /// <param name="code">错误码。</param>
    /// <returns>true 表示不可重试。</returns>
    public static bool IsNonRetryable(int code)
    {
        return !IsRetryable(code) && code != Success;
    }
}
