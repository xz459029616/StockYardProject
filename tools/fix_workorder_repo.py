#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
修 WorkOrderRepository.UpdateAsync 的三个问题：

1. **重挂载丢字段**：走 `tracked.Complete(...)` 分支时，只写 ActualQty/Status/FinishedAt，
   配对产生的 6 个新字段（DeviationRate/ResponseMinutes/SupershootRatio/
   DeviationCause/PairedCalibVer/PairedCalibAt）全部丢失，
   而日志照样打印"配对成功"。

2. **直接赋 Status**：注释写"状态变更必须走领域方法"，但 else 分支恰恰直接赋值。

3. **并发冲突不翻译**：DbUpdateConcurrencyException 冒泡成 50001（含义不明的可重试），
   而不是明确的"并发冲突"错误码。
"""
import io, os

ROOT = r'C:\Users\StevenXu\WorkBuddy\2026-10-12-14-44\outputs\StockYardPlatform'
P = os.path.join(ROOT, 'src', 'StockYard.Infrastructure', 'Persistence', 'Repositories', 'WorkOrderRepository.cs')

s = io.open(P, encoding='utf-8').read()

old = """    public async Task UpdateAsync(WorkOrder workOrder, CancellationToken cancellationToken = default)
    {
        var tracked = await _dbContext.WorkOrders.FirstOrDefaultAsync(x => x.Id == workOrder.Id, cancellationToken);
        if (tracked == null)
        {
            _dbContext.WorkOrders.Update(workOrder);
        }
        else if (tracked.Status != workOrder.Status || tracked.ActualQty != workOrder.ActualQty)
        {
            // 状态变更必须走领域方法，不能直接赋值——只读属性正是为了强制走业务校验。
            if (workOrder.Status == WorkOrderStatus.Completed)
            {
                tracked.Complete(workOrder.ActualQty, workOrder.FinishedAt ?? DateTime.UtcNow);
            }
            else if (workOrder.Status == WorkOrderStatus.InProgress)
            {
                tracked.MarkInProgress(workOrder.IssuedAt);
            }
            else if (workOrder.Status == WorkOrderStatus.Cancelled)
            {
                tracked.Cancel();
            }
            else
            {
                _dbContext.Entry(tracked).Property(w => w.Status).CurrentValue = workOrder.Status;
            }
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
    }"""

new = """    public async Task UpdateAsync(WorkOrder workOrder, CancellationToken cancellationToken = default)
    {
        var tracked = await _dbContext.WorkOrders.FirstOrDefaultAsync(x => x.Id == workOrder.Id, cancellationToken);
        if (tracked == null)
        {
            _dbContext.WorkOrders.Update(workOrder);
        }
        else if (tracked.Status != workOrder.Status
                 || tracked.ActualQty != workOrder.ActualQty
                 || tracked.PairedCalibVer != workOrder.PairedCalibVer)
        {
            // 状态变更必须走领域方法，不能直接赋值——只读属性正是为了强制走业务校验。
            if (workOrder.Status == WorkOrderStatus.Completed)
            {
                // 配对完成的指令要保留全部配对信息（偏差率/响应时间/超调幅度/
                // 偏差原因/配对版本），只调 Complete() 会把它们全丢掉。
                if (!string.IsNullOrWhiteSpace(workOrder.PairedCalibVer))
                {
                    tracked.ApplyPairing(
                        workOrder.ActualQty,
                        workOrder.FinishedAt ?? DateTime.UtcNow,
                        workOrder.PairedCalibVer,
                        workOrder.PairedCalibAt ?? workOrder.FinishedAt ?? DateTime.UtcNow,
                        workOrder.DeviationCause);
                }
                else
                {
                    tracked.Complete(workOrder.ActualQty, workOrder.FinishedAt ?? DateTime.UtcNow);
                }
            }
            else if (workOrder.Status == WorkOrderStatus.InProgress)
            {
                tracked.MarkInProgress(workOrder.IssuedAt);
            }
            else if (workOrder.Status == WorkOrderStatus.Cancelled)
            {
                tracked.Cancel();
            }
            else
            {
                // 没有状态迁移的普通更新：整体覆盖字段，
                // 避免"只改 Status 不改其它字段"造成的数据不一致。
                _dbContext.Entry(tracked).CurrentValues.SetValues(workOrder);
            }
        }

        try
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
    }"""
assert old in s
s = s.replace(old, new)

# 补 using
if 'using StockYard.Shared;' not in s:
    s = s.replace('using StockYard.Domain.Enums;',
                  'using StockYard.Domain.Enums;\nusing StockYard.Shared;')

io.open(P, 'w', encoding='utf-8').write(s)
print('✓ WorkOrderRepository.UpdateAsync 已修复（保留配对字段 + 并发翻译）')
