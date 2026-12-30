using System.Text.Json;
using StockYard.Shared;

namespace StockYard.Api.Middlewares;

/// <summary>
/// 统一响应包装中间件。将控制器返回的裸对象包装为 <see cref="ApiResponse{T}"/>。
/// </summary>
/// <remarks>
/// 这样前端只需一套解析逻辑：无论控制器返回什么形状，响应体结构恒定。
/// 若控制器已自行返回 <see cref="ApiResponse{T}"/>，则不再二次包装。
/// </remarks>
public sealed class ResponseWrapperMiddleware
{
    /// <summary>
    /// JSON 序列化选项（静态复用）。
    /// </summary>
    /// <remarks>
    /// 每次请求都 new 一个 <see cref="JsonSerializerOptions"/> 会带来不必要的开销与 GC 压力
    /// （CA1869）。该对象线程安全且构造后不再修改，可以安全复用。
    /// </remarks>
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };
    private readonly RequestDelegate _next;
    private readonly ILogger<ResponseWrapperMiddleware> _logger;

    /// <summary>构造响应包装中间件。</summary>
    public ResponseWrapperMiddleware(RequestDelegate next, ILogger<ResponseWrapperMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    /// <summary>执行中间件。</summary>
    public async Task InvokeAsync(HttpContext context)
    {
        var originalBody = context.Response.Body;
        using var buffer = new MemoryStream();
        context.Response.Body = buffer;

        try
        {
            await _next(context);

            buffer.Position = 0;
            if (buffer.Length == 0 || context.Response.ContentType?.Contains("text/event-stream") == true)
            {
                // 空响应或 SSE 流，直接透传。
                await buffer.CopyToAsync(originalBody);
                return;
            }

            // Swagger 与静态资源不参与统一包装：它们有自己的文档格式，
            // 被二次包装会导致前端或浏览器解析失败。
            var path = context.Request.Path.Value ?? string.Empty;
            if (path.StartsWith("/swagger", StringComparison.OrdinalIgnoreCase)
                || path.StartsWith("/hubs", StringComparison.OrdinalIgnoreCase))
            {
                await buffer.CopyToAsync(originalBody);
                return;
            }

            var raw = await new StreamReader(buffer).ReadToEndAsync();
            context.Response.Body = originalBody;
            context.Response.ContentType = "application/json; charset=utf-8";

            // 已是统一结构则原样输出，避免二次包装。
            if (raw.TrimStart().StartsWith("{\"code\"", StringComparison.OrdinalIgnoreCase))
            {
                await context.Response.WriteAsync(raw);
                return;
            }

            var options = JsonOptions;
            using var document = JsonDocument.Parse(raw);
            var data = document.RootElement.Clone();

            var response = ApiResponse<JsonElement>.Ok(data);
            response.TraceId = context.TraceIdentifier;
            context.Response.Headers["X-Trace-Id"] = context.TraceIdentifier;

            await context.Response.WriteAsync(JsonSerializer.Serialize(response, options));
        }
        finally
        {
            context.Response.Body = originalBody;
        }
    }
}

/// <summary>
/// 链路追踪标识中间件。为每个请求附加唯一 TraceId，贯穿日志与响应，便于按 traceId 追查一条业务全链路。
/// </summary>
public sealed class TraceIdMiddleware
{
    private readonly RequestDelegate _next;

    /// <summary>构造追踪中间件。</summary>
    public TraceIdMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    /// <summary>执行中间件。</summary>
    public async Task InvokeAsync(HttpContext context)
    {
        // 优先采用上游（网关/负载均衡）传入的追踪标识，保证跨服务链路连续。
        var traceId = context.Request.Headers.TryGetValue("X-Trace-Id", out var incoming) &&
                      !string.IsNullOrWhiteSpace(incoming.ToString())
            ? incoming.ToString()
            : context.TraceIdentifier;

        context.Items["TraceId"] = traceId;
        context.Response.Headers["X-Trace-Id"] = traceId;

        using (Serilog.Context.LogContext.PushProperty("TraceId", traceId))
        {
            await _next(context);
        }
    }
}
