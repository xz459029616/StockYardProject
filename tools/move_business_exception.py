#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
把 BusinessException 从 Api 层下沉到 Shared 层。

原因：应用层（配对服务）需要抛出带错误码与可重试标记的业务异常，
      而原定义在 StockYard.Api 的中间件文件里——应用层不能反向依赖 Api 层。
      它和 ApiErrorCodes 配套，都是跨层契约，本就该在 Shared。
"""
import io, os

ROOT = r'C:\Users\StevenXu\WorkBuddy\2026-10-12-14-44\outputs\StockYardPlatform'

SHARED = os.path.join(ROOT, 'src', 'StockYard.Shared', 'BusinessException.cs')
API_MW = os.path.join(ROOT, 'src', 'StockYard.Api', 'Middlewares', 'ExceptionMiddleware.cs')

# ══════════════ 1) 在 Shared 新建 BusinessException ══════════════
content = '''namespace StockYard.Shared;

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
'''
io.open(SHARED, 'w', encoding='utf-8').write(content)
print('✓ Shared/BusinessException.cs 已创建')

# ══════════════ 2) 从 Api 中间件里删掉本地定义 ══════════════
s = io.open(API_MW, encoding='utf-8').read()
old = '''
/// <summary>
/// 业务规则异常。应用层在规则不满足时抛出，携带稳定的错误码与可重试标记。
/// </summary>
public sealed class BusinessException : Exception
{
    /// <summary>构造业务异常。</summary>
    /// <param name="code">业务错误码，取值见 <see cref="ApiErrorCodes"/>。</param>
    /// <param name="message">用户可读的错误说明。</param>
    /// <param name="retryable">是否可重试。默认不可重试——业务规则不满足时重试无意义。</param>
    public BusinessException(int code, string message, bool retryable = false) : base(message)
    {
        Code = code;
        Retryable = retryable;
    }

    /// <summary>业务错误码。</summary>
    public int Code { get; }

    /// <summary>是否可重试。</summary>
    public bool Retryable { get; }
}
'''
assert old in s
s = s.replace(old, '')
io.open(API_MW, 'w', encoding='utf-8').write(s)
print('✓ Api 层本地定义已移除（改用 Shared）')
