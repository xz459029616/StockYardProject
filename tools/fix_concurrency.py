#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
为作业指令加乐观并发锁：

问题：两个标定请求同时到达同一堆时，各自的 DbContext 都看到指令是 Pending，
      两边都会 ApplyPairing 成功，后提交者静默覆盖前者——
      实测出现过"计划 50t、实际 4955t"的丢失（真实的 60t 产量凭空消失），
      且 PairedCalibVer 指向错误的标定版本。

方案：work_order 表加 rowversion 乐观并发令牌，
      并发冲突由 EF 抛 DbUpdateConcurrencyException，
      在应用层翻译成 ApiErrorCodes.ConcurrencyConflict（可重试）。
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


# ══════════════ 1) 实体：加并发令牌 ══════════════
edit('src/StockYard.Domain/Entities/WorkOrder.cs', [
    ("""    /// <summary>配对到的标定时间，未配对时为 null。</summary>
    public DateTime? PairedCalibAt { get; private set; }""",
     """    /// <summary>配对到的标定时间，未配对时为 null。</summary>
    public DateTime? PairedCalibAt { get; private set; }

    /// <summary>
    /// 乐观并发令牌（行版本）。
    /// </summary>
    /// <remarks>
    /// <para>两个标定请求同时作用于同一堆时，各自的上下文都会看到指令是"待执行"，
    /// 两边都能配对成功，后提交者会静默覆盖前者——真实产量凭空丢失。
    /// 加行版本后，并发冲突由 EF 抛出并被翻译成"可重试"的错误码。</para>
    /// </remarks>
    public byte[] RowVersion { get; private set; } = Array.Empty<byte>();"""),
], 'WorkOrder 加并发令牌')

# ══════════════ 2) EF 配置：IsRowVersion ══════════════
edit('src/StockYard.Infrastructure/Persistence/Configurations/WorkOrderConfiguration.cs', [
    ("""        builder.Property(x => x.PairedCalibAt).HasColumnName("paired_calib_at").HasColumnType("datetime(3)");""",
     """        builder.Property(x => x.PairedCalibAt).HasColumnName("paired_calib_at").HasColumnType("datetime(3)");

        // 乐观并发令牌：并发配对时冲突会被检测到，而不是静默覆盖
        builder.Property(x => x.RowVersion)
            .HasColumnName("row_version")
            .IsRowVersion();"""),
], 'EF 配置加 IsRowVersion')

# ══════════════ 3) 配对服务：翻译并发冲突 ══════════════
edit('src/StockYard.Application/Services/WorkOrderPairingService.cs', [
    ("""        await _workOrderRepository.UpdateAsync(order, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);""",
     """        await _workOrderRepository.UpdateAsync(order, cancellationToken);

        try
        {
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            // 并发冲突：另一���请求已经配对了这条指令（或改了它的状态）。
            // 翻译成"可重试"的业务错误码，而不是让 DbUpdateException 冒泡成
            // 50001（可重试但含义不明），也不是静默覆盖。
            _logger.LogWarning(ex, "指令 {OrderNo} 配对时发生并发冲突。", order.OrderNo);
            throw new BusinessException(
                ApiErrorCodes.ConcurrencyConflict,
                $"指令 {order.OrderNo} 已被其它请求更新，请重试。",
                retryable: true);
        }"""),
], '配对服务翻译并发冲突')

# ══════════════ 4) 配对服务引用 BusinessException ══════════════
edit('src/StockYard.Application/Services/WorkOrderPairingService.cs', [
    ("using Microsoft.Extensions.Logging;",
     "using Microsoft.EntityFrameworkCore;\nusing Microsoft.Extensions.Logging;"),
], '补 EF using')

print()
print('提示：BusinessException 定义在 StockYard.Api 层，应用层不能直接引用，')
print('      需要把它下沉到 Shared 或 Application 层。')
