#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
改用字段级乐观并发检查，替代数据库 rowversion：

【为什么不�� rowversion】
SQLite 不支持 IsRowVersion()：迁移会被静默跳过（表里没这列，迁移历史也没记录），
而若强行启用，RowVersion 恒为空数组 → EF 每次都认为行变了 → 所有更新都误报冲突。
MySQL 支持，但两套行为不一致，开发期与生产期表现不同。

【改用字段级检查】
两个并发配对请求都会修改 ActualQty 与 PairedCalibVer，
比对"数据库里的值"与"本次读到的值"即可检测冲突：
  · 一致 → 没被别人改，正常更新
  · 不一致 → 已被并发修改，抛并发冲突（可重试）
跨 Provider 行为一致、无需改表结构与迁移。
"""
import io, os

ROOT = r'C:\Users\StevenXu\WorkBuddy\2026-10-12-14-44\outputs\StockYardPlatform'


def edit(rel, pairs, label):
    p = os.path.join(ROOT, rel.replace('/', os.sep))
    s = io.open(p, encoding='utf-8').read()
    hits = 0
    for a, b in pairs:
        if a in s:
            s = s.replace(a, b); hits += 1
        else:
            print(f'    ! 未匹配：{a[:70]}')
    io.open(p, 'w', encoding='utf-8').write(s)
    print(f'  ✓ {label}（{hits}/{len(pairs)}）')


# ══════════════ 1) 实体：去掉 RowVersion ══════════════
edit('src/StockYard.Domain/Entities/WorkOrder.cs', [
    ("""
    /// <summary>
    /// 乐观并发令牌（行版本）。
    /// </summary>
    /// <remarks>
    /// <para>两个标定请求同时作用于同一堆时，各自的上下文都会看到指令是"待执行"，
    /// 两边都能配对成功，后提交者会静默覆盖前者——真实产量凭空丢失。
    /// 加行版本后，并发冲突由 EF 抛出并被翻译成"可重试"的错误码。</para>
    /// </remarks>
    public byte[] RowVersion { get; private set; } = Array.Empty<byte>();""",
     ""),
], '实体去掉 RowVersion')

# ══════════════ 2) EF 配置：去掉 IsRowVersion ══════════════
edit('src/StockYard.Infrastructure/Persistence/Configurations/WorkOrderConfiguration.cs', [
    ("""
        // 乐观并发令牌：并发配对时冲突会被检测到，而不是静默覆盖
        builder.Property(x => x.RowVersion)
            .HasColumnName("row_version")
            .IsRowVersion();""",
     ""),
], 'EF 配置去掉 IsRowVersion')

# ══════════════ 3) 仓储：字段级乐观检查 ══════════════
edit('src/StockYard.Infrastructure/Persistence/Repositories/WorkOrderRepository.cs', [
    ("""        var tracked = await _dbContext.WorkOrders.FirstOrDefaultAsync(x => x.Id == workOrder.Id, cancellationToken);
        if (tracked == null)
        {
            _dbContext.WorkOrders.Update(workOrder);
        }
        else if (tracked.Status != workOrder.Status""",
     """        var tracked = await _dbContext.WorkOrders.FirstOrDefaultAsync(x => x.Id == workOrder.Id, cancellationToken);
        if (tracked == null)
        {
            _dbContext.WorkOrders.Update(workOrder);
        }
        else if (HasConcurrentChange(tracked, workOrder))
        {
            // 字段级乐观并发检查。
            //
            // <para>两个标定请求同时作用于同一堆时，各自的上下文都会看到指令是"待执行"，
            // 两边都能配对成功，后提交者会静默覆盖前者——真实产量凭空丢失
            // （实测出现过计划 50t、实际 4955t 的丢失）。</para>
            //
            // <para>比对的是"本次读到的值"与"数据库当前的值"：
            // 两个并发配对都会修改 ActualQty 与 PairedCalibVer，因此能检测到。</para>
            //
            // <para><b>为什么不用数据库 rowversion</b>：SQLite 不支持 <c>IsRowVersion()</c>，
            // 迁移会被静默跳过；强行启用则 RowVersion 恒为空数组，每次更新都误报冲突。
            // 字段级检查跨 Provider 行为一致，且不需要改表结构。</para>
            throw new BusinessException(
                ApiErrorCodes.ConcurrencyConflict,
                "该指令已被其它操作更新，请刷新后重试。",
                retryable: true);
        }
        else if (tracked.Status != workOrder.Status"""),
    ("""        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            // 并发冲突：另一请求已改过这条指令。
            // 翻译成明确的"并发冲突"错误码（可重试），
            // 而不是让异常冒泡成含义不明的 50001，也不是静默覆盖。
            throw new BusinessException(
                ApiErrorCodes.ConcurrencyConflict,
                "该指令已被其它操作更新，请刷新后重试。",
                retryable: true);
        }
    }""",
     """        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    /// <summary>
    /// 判断数据库中的指令是否已被其它请求修改过。
    /// </summary>
    /// <param name="tracked">数据库当前值（跟踪实体）。</param>
    /// <param name="workOrder">本次读到的值。</param>
    /// <returns>有并发修改返回 true。</returns>
    /// <remarks>
    /// 只比对会被配对/回填修改的字段：状态、实际量、配对版本。
    /// 这三者任一不同，都说明期间有别的请求改过这条指令。
    /// </remarks>
    private static bool HasConcurrentChange(WorkOrder tracked, WorkOrder workOrder)
    {
        return tracked.Status != workOrder.Status
            || tracked.ActualQty != workOrder.ActualQty
            || !string.Equals(tracked.PairedCalibVer, workOrder.PairedCalibVer, StringComparison.Ordinal);
    }"""),
], '仓储加字段级乐观检查')

# ══════════════ 4) 删除不适用的迁移 ══════════════
mig_dir = os.path.join(ROOT, 'src', 'StockYard.Infrastructure', 'Persistence', 'Migrations')
for f in os.listdir(mig_dir):
    if 'AddWorkOrderRowVersion' in f:
        os.remove(os.path.join(mig_dir, f))
        print(f'  ✓ 已删除迁移文件 {f}')
