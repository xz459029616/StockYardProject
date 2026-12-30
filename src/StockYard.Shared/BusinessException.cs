namespace StockYard.Shared;

/// <summary>
/// 业务规则异常。携带稳定的错误码与可重试标记。
/// </summary>
/// <remarks>
/// <para>放在 <c>StockYard.Shared</c> 而不是 Api 层：应用层（如指令配对服务）
/// 需要抛出带错误码的业务异常，而 Shared 正是错误码 <c>ApiErrorCodes</c> 所在的地方——
/// 两者配套使用，属于跨层契约。</para>
///
/// <para>放在 Api 层会导致应用层无法使用（不能反向依赖 Api 层）。</para>
/// </remarks>
public sealed class BusinessException : Exception
{
    /// <summary>构造业务异常。</summary>
    /// <param name="code">业务错误码，取值见 <see cref="ApiErrorCodes"/>。</param>
    /// <param name="message">用户可读的错误说明。</param>
    /// <param name="retryable">
    /// 是否可重试。默认不可重试——业务规则不满足时重试无意义。
    /// 并发冲突这类"稍后重试可能就成功"的场景才设为 true。
    /// </param>
    public BusinessException(int code, string message, bool retryable = false)
        : base(message)
    {
        Code = code;
        Retryable = retryable;
    }

    /// <summary>业务错误码。</summary>
    public int Code { get; }

    /// <summary>是否可重试。</summary>
    public bool Retryable { get; }
}
