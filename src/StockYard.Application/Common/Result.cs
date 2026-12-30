namespace StockYard.Application.Common;

/// <summary>
/// 领域操作结果（无返回值）。
/// </summary>
/// <remarks>
/// 应用层不直接抛异常给 API，而是返回领域结果，由 API 层翻译成统一响应。
/// 这样可以区分"业务上被拒绝"与"系统故障"，前者不可重试，后者可重试。
/// </remarks>
public class Result
{
    /// <summary>是否成功。</summary>
    public bool Success { get; protected init; }

    /// <summary>错误码，见 <c>ApiErrorCodes</c>。</summary>
    public int Code { get; protected init; }

    /// <summary>错误描述。</summary>
    public string Message { get; protected init; } = string.Empty;

    /// <summary>创建一个成功结果。</summary>
    public static Result Ok()
    {
        return new Result { Success = true, Code = 0, Message = "OK" };
    }

    /// <summary>创建一个失败结果。</summary>
    /// <param name="code">错误码。</param>
    /// <param name="message">错误描述。</param>
    public static Result Fail(int code, string message)
    {
        return new Result { Success = false, Code = code, Message = message };
    }
}

/// <summary>
/// 领域操作结果（带返回值）。
/// </summary>
/// <typeparam name="T">成功时返回的数据类型。</typeparam>
public class Result<T> : Result
{
    /// <summary>成功时的数据。</summary>
    public T? Data { get; private init; }

    /// <summary>创建一个成功结果。</summary>
    /// <param name="data">数据。</param>
    /// <param name="message">提示信息。</param>
    public static Result<T> Ok(T data, string message = "OK")
    {
        return new Result<T> { Success = true, Code = 0, Message = message, Data = data };
    }

    /// <summary>创建一个失败结果。</summary>
    /// <param name="code">错误码。</param>
    /// <param name="message">错误描述。</param>
    public static new Result<T> Fail(int code, string message)
    {
        return new Result<T> { Success = false, Code = code, Message = message, Data = default };
    }
}
