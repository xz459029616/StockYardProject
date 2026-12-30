using System.Text.Json;
using StockYard.Shared;

namespace StockYard.Api.Middlewares;

/// <summary>
/// 全局异常处理中间件。将任何未捕获异常转换为统一的 <see cref="ApiResponse{T}"/> 结构。
/// </summary>
/// <remarks>
/// <para><strong>错误码分级</strong>是本中间件的核心职责：前端据此决定"是否重试"。</para>
/// <list type="bullet">
///   <item>可重试（30xxx / 5xx）：网络超时、服务暂不可用。前端应提供"重试"按钮。</item>
///   <item>不可重试（10xxx / 20xxx）：数据非法、业务规则不满足。前端应定位到具体字段，
///   若弹通用提示会导致用户反复提交同样的错误请求。</item>
/// </list>
/// <para>日志中记录完整堆栈，响应体中只返回安全的用户可读信息，不泄漏内部实现细节。</para>
/// </remarks>
public sealed class ExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionMiddleware> _logger;

    /// <summary>构造异常处理中间件。</summary>
    public ExceptionMiddleware(RequestDelegate next, ILogger<ExceptionMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    /// <summary>执行中间件。</summary>
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
            // 客户端主动断开（如关闭页面、导航取消），属于正常情形，仅记调试日志。
            _logger.LogDebug("请求被客户端取消：{Path}", context.Request.Path);
        }
        catch (BusinessException ex)
        {
            // 业务异常：由应用层主动抛出，携带可重试标记与业务码。
            _logger.LogWarning(ex, "业务规则校验失败：{Code} {Message}", ex.Code, ex.Message);
            await WriteAsync(context, ex.Code, ex.Message, ex.Retryable);
        }
        catch (Exception ex)
        {
            // 未预期异常：一律按可重试处理，避免前端因偶发故障丢失操作。
            _logger.LogError(ex, "未处理异常：{Path} {Method}", context.Request.Path, context.Request.Method);
            await WriteAsync(context, ApiErrorCodes.InternalError, "服务器内部错误，请稍后重试", retryable: true);
        }
    }

    private static async Task WriteAsync(HttpContext context, int code, string message, bool retryable)
    {
        if (context.Response.HasStarted)
        {
            // 响应已开始发送，无法再改写状态码，只能放弃包装。
            return;
        }

        var traceId = context.TraceIdentifier;
        var payload = ApiResponse<object>.Fail(code, message);
        payload.TraceId = traceId;

        context.Response.Clear();
        context.Response.StatusCode = StatusCodes.Status200OK;
        context.Response.ContentType = "application/json; charset=utf-8";
        context.Response.Headers["X-Trace-Id"] = traceId;
        // 明确告知前端该错误是否可重试，前端据此决定按钮行为。
        context.Response.Headers["X-Retryable"] = retryable ? "true" : "false";

        await context.Response.WriteAsync(JsonSerializer.Serialize(payload, ApiJsonOptions.Default));
    }
}
