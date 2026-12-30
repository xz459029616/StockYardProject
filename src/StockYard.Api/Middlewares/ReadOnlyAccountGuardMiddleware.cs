using System.Security.Claims;
using System.Text.Json;
using StockYard.Shared;

namespace StockYard.Api.Middlewares;

/// <summary>
/// 第三方只读账号兜底拦截：该角色只能发起 GET / HEAD / OPTIONS 请求。
/// </summary>
/// <remarks>
/// <para>为什么在 <c>[Authorize(Roles=...)]</c> 之外还要加这一层：
/// 写操作逐个标注难免有遗漏，而「只读账号」是一条安全承诺，
/// 不能依赖「我标全了」来保证。放在授权之后统一按 HTTP 方法拦截，
/// 新增写接口即使忘了标角色也拦得住。</para>
/// <para>必须注册在 <c>UseAuthentication()</c> 与 <c>UseAuthorization()</c> 之后，
/// 否则 <c>HttpContext.User</c> 里还没有角色声明。</para>
/// <para>本中间件只认角色名 <c>ThirdPartyReadOnly</c>（10）。
/// 第三方全权限账号 <c>ThirdParty</c>（11）角色名不同，完全不受限制；
/// 需要把某个第三方账号降级为只读时，把它的 role 改成 10 即可。</para>
/// </remarks>
public sealed class ReadOnlyAccountGuardMiddleware
{
    /// <summary>只读角色名，与 <c>JobRole.ThirdPartyReadOnly</c> 保持一致。</summary>
    public const string ReadOnlyRole = "ThirdPartyReadOnly";

    private readonly RequestDelegate _next;

    /// <summary>构造中间件。</summary>
    /// <param name="next">管道下一个处理者。</param>
    public ReadOnlyAccountGuardMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    /// <summary>处理请求。</summary>
    /// <param name="context">HTTP 上下文。</param>
    public async Task InvokeAsync(HttpContext context)
    {
        var isReadOnly = context.User?.Identity?.IsAuthenticated == true
                         && context.User.Claims.Any(c =>
                             (c.Type == ClaimTypes.Role || c.Type == "role")
                             && string.Equals(c.Value, ReadOnlyRole, StringComparison.Ordinal));

        if (isReadOnly && !IsAllowed(context.Request))
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            context.Response.ContentType = "application/json; charset=utf-8";
            context.Response.Headers["X-Retryable"] = "false";

            var payload = ApiResponse<object>.Fail(
                ApiErrorCodes.Forbidden,
                "只读接口账号不允许执行写操作，请联系管理员。");
            payload.TraceId = context.TraceIdentifier;
            context.Response.Headers["X-Trace-Id"] = payload.TraceId;

            await context.Response.WriteAsync(
                JsonSerializer.Serialize(payload, ApiJsonOptions.Default));
            return;
        }

        await _next(context);
    }

    /// <summary>判断该请求是否属于只读账号允许的范围。</summary>
    /// <param name="request">HTTP 请求。</param>
    /// <returns>允许返回 true。</returns>
    private static bool IsAllowed(HttpRequest request)
    {
        return HttpMethods.IsGet(request.Method)
            || HttpMethods.IsHead(request.Method)
            || HttpMethods.IsOptions(request.Method);
    }
}
