namespace StockYard.Shared;

/// <summary>
/// 统一 API 响应包装。
/// </summary>
/// <typeparam name="T">数据类型。</typeparam>
/// <remarks>
/// 所有接口无论成功失败都返回该结构，前端只需判断 <see cref="Success"/> 与 <see cref="Code"/> 即可。
/// </remarks>
public class ApiResponse<T>
{
    /// <summary>
    /// 业务状态码。0 表示成功，非 0 见 <see cref="ApiErrorCodes"/>。
    /// </summary>
    public int Code { get; set; }

    /// <summary>提示信息，成功时为"OK"或业务提示，失败时为错误描述。</summary>
    public string Message { get; set; } = string.Empty;

    /// <summary>业务数据。失败时为 null。</summary>
    public T? Data { get; set; }

    /// <summary>是否成功。</summary>
    public bool Success { get; set; }

    /// <summary>链路追踪 ID，用于日志与前端问题定位。</summary>
    public string TraceId { get; set; } = string.Empty;

    /// <summary>创建一个成功响应。</summary>
    /// <param name="data">
    /// 业务数据。
    ///
    /// <para><b>参数允许为 null</b>：<see cref="Data"/> 本身就是 <c>T?</c>，
    /// 而调用方（如控制器）从 <c>Result&lt;T&gt;</c> 取到的 <c>Data</c> 也是 <c>T?</c>——
    /// 编译器无法证明它在 <c>Success == true</c> 时一定非空。
    /// 这里放宽参数类型，与属性的可空性保持一致，避免在每个调用点都写 <c>!</c> 强制解包
    /// （那会在真有 null 时变成运行时崩溃，而非编译期发现）。</para>
    /// </param>
    /// <param name="message">提示信息。</param>
    /// <param name="traceId">链路追踪 ID。</param>
    public static ApiResponse<T> Ok(T? data, string message = "OK", string traceId = "")
    {
        return new ApiResponse<T>
        {
            Code = ApiErrorCodes.Success,
            Message = message,
            Data = data,
            Success = true,
            TraceId = traceId
        };
    }

    /// <summary>创建一个失败响应。</summary>
    /// <param name="code">错误码。</param>
    /// <param name="message">错误描述。</param>
    /// <param name="traceId">链路追踪 ID。</param>
    public static ApiResponse<T> Fail(int code, string message, string traceId = "")
    {
        return new ApiResponse<T>
        {
            Code = code,
            Message = message,
            Data = default,
            Success = false,
            TraceId = traceId
        };
    }
}

/// <summary>
/// 统一 API 响应包装（无数据类型版本）。
/// </summary>
public class ApiResponse : ApiResponse<object>
{
    /// <summary>创建一个成功的无数据响应。</summary>
    /// <param name="message">提示信息。</param>
    /// <param name="traceId">链路追踪 ID。</param>
    public static ApiResponse OkEmpty(string message = "OK", string traceId = "")
    {
        return new ApiResponse
        {
            Code = ApiErrorCodes.Success,
            Message = message,
            Data = null,
            Success = true,
            TraceId = traceId
        };
    }

    /// <summary>创建一个失败的无数据响应。</summary>
    /// <param name="code">错误码。</param>
    /// <param name="message">错误描述。</param>
    /// <param name="traceId">链路追踪 ID。</param>
    public static ApiResponse FailEmpty(int code, string message, string traceId = "")
    {
        return new ApiResponse
        {
            Code = code,
            Message = message,
            Data = null,
            Success = false,
            TraceId = traceId
        };
    }
}
