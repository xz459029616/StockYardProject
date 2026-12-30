#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
1) 配对候选仓储方法语义调整：after → before（取"早于某时刻"的未完成指令）
2) 401/403 统一信封：ASP.NET 内置认证处理器不走 ExceptionMiddleware，
   要用 JwtBearerEvents.OnChallenge / OnForbidden 补上统一响应。
"""
import io, os

ROOT = r'C:\Users\StevenXu\WorkBuddy\2026-10-12-14-44\outputs\StockYardPlatform'


def edit(rel, pairs, label):
    p = os.path.join(ROOT, rel.replace('/', os.sep))
    s = io.open(p, encoding='utf-8').read()
    hits = 0
    for a, b in pairs:
        if a in s:
            s = s.replace(a, b, 1); hits += 1
        else:
            print(f'    ! 未匹配：{a[:70]}')
    io.open(p, 'w', encoding='utf-8').write(s)
    print(f'  ✓ {label}（{hits}/{len(pairs)}）')


# ============ 1) 仓储方法：GetOpenByPileAsync 语义改为 before ============
edit('src/StockYard.Application/Interfaces/IRepositories.cs', [
    ('''    /// <summary>
    /// 查询某料堆下处于待执行/执行中、且下发时间早于指定时刻的指令。
    /// </summary>
    /// <param name="pileNo">料堆编号。</param>
    /// <param name="after">时间下界（不含），用于取"下发之后"的指令。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>候选指令，按下发时间升序；无则返回空列表。</returns>
    /// <remarks>
    /// 指令-反馈配对（需求 S3.2.3）：标定发生后要找"这堆上还没配对的指令"。
    /// 限定 <c>after</c> 是为了避免把更早的、历史已完成的指令重新配对。
    /// </remarks>''',
     '''    /// <summary>
    /// 查询某料堆下处于待执行/执行中、且下发时间早于指定时刻的指令。
    /// </summary>
    /// <param name="pileNo">料堆编号。</param>
    /// <param name="before">时间上界（不含），取"下发时间早于此刻"的指令。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>候选指令，按下发时间升序；无则返回空列表。</returns>
    /// <remarks>
    /// 指令-反馈配对（需求 S3.2.3）：标定发生后要找"这堆上还没配对的指令"。
    /// <para><b>时间上界而不是下界</b>：业务时序是"指令先下、作业后标定"，
    /// 指令的下发时间必然早于作业前的基线标定，因此不能用增量区间筛候选。</para>
    /// </remarks>'''),
], '仓储接口语义')

edit('src/StockYard.Infrastructure/Persistence/Repositories/WorkOrderRepository.cs', [
    ('''    public async Task<List<WorkOrder>> GetOpenByPileAsync(
        string pileNo,
        DateTime after,
        CancellationToken cancellationToken = default)
    {
        // 指令-反馈配对（需求 S3.2.3）：标定发生后要找"这堆上还没配对的指令"。
        // 限定 after 是为了避免把更早的、历史已完成的指令重新配对。
        var utc = after.ToUniversalTime();

        return await _dbContext.WorkOrders
            .Where(x => x.PileNo == pileNo
                        && x.IssuedAt > utc
                        && (x.Status == WorkOrderStatus.Pending || x.Status == WorkOrderStatus.InProgress))
            .OrderBy(x => x.IssuedAt)
            .ToListAsync(cancellationToken);
    }''',
     '''    public async Task<List<WorkOrder>> GetOpenByPileAsync(
        string pileNo,
        DateTime before,
        CancellationToken cancellationToken = default)
    {
        // 指令-反馈配对（需求 S3.2.3）：标定发生后要找"这堆上还没配对的指令"。
        // 取"下发时间早于本次标定"的——业务时序是指令先下、作业后标定。
        var utc = before.ToUniversalTime();

        return await _dbContext.WorkOrders
            .Where(x => x.PileNo == pileNo
                        && x.IssuedAt <= utc
                        && (x.Status == WorkOrderStatus.Pending || x.Status == WorkOrderStatus.InProgress))
            .OrderBy(x => x.IssuedAt)
            .ToListAsync(cancellationToken);
    }'''),
], '仓储实现语义')

# ============ 2) 401/403 统一信封 ============
edit('src/StockYard.Api/Program.cs', [
    ('''                    options.Events = new JwtBearerEvents
                    {
                        OnMessageReceived = context =>''',
     '''                    options.Events = new JwtBearerEvents
                    {
                        // 认证失败（401）与授权失败（403）由 ASP.NET 内置处理器返回，
                        // <b>不经过</b> ExceptionMiddleware，因此响应体不是统一信封。
                        // 前端按 'code' in body 判断成败就会失效——
                        // 表现为"服务端拒绝了，前端却当成成功但数据为空"。
                        // 这里补上统一格式。
                        OnChallenge = async context =>
                        {
                            context.HandleResponse();
                            if (context.Response.HasStarted)
                            {
                                return;
                            }

                            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                            context.Response.ContentType = "application/json; charset=utf-8";
                            context.Response.Headers["X-Retryable"] = "false";

                            var payload = ApiResponse<object>.Fail(
                                ApiErrorCodes.Unauthorized,
                                "登录已失效，请重新登录。");
                            payload.TraceId = context.HttpContext.TraceIdentifier;
                            context.Response.Headers["X-Trace-Id"] = payload.TraceId;

                            await context.Response.WriteAsync(
                                JsonSerializer.Serialize(payload, ApiJsonOptions.Default));
                        },
                        OnForbidden = async context =>
                        {
                            if (context.Response.HasStarted)
                            {
                                return;
                            }

                            context.Response.StatusCode = StatusCodes.Status403Forbidden;
                            context.Response.ContentType = "application/json; charset=utf-8";
                            context.Response.Headers["X-Retryable"] = "false";

                            var payload = ApiResponse<object>.Fail(
                                ApiErrorCodes.Forbidden,
                                "当前岗位无权执行该操作。");
                            payload.TraceId = context.HttpContext.TraceIdentifier;
                            context.Response.Headers["X-Trace-Id"] = payload.TraceId;

                            await context.Response.WriteAsync(
                                JsonSerializer.Serialize(payload, ApiJsonOptions.Default));
                        },
                        OnMessageReceived = context =>'''),
], '401/403 统一信封')
