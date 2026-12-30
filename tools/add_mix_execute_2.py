#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""实现批次切换执行：服务 + 控制器 + 前端接入"""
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


# ══════════════ 1) 应用服务：ExecuteSwitchAsync ══════════════
edit('src/StockYard.Application/Services/MixCheckAppService.cs', [
    ("""    /// <summary>
    /// 人工豁免批次切换。
    /// </summary>""",
     """    /// <summary>
    /// 执行批次切换。
    /// </summary>
    /// <param name="request">执行请求。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <remarks>
    /// <para><b>与校验（/switch）的区别</b>：校验只是"看一眼能不能切"，不改任何状态；
    /// 执行会真正落库切换事实。两者必须分开——
    /// 否则前端在"校验通过"后直接当成功处理，服务器上的批次状态从未改变。</para>
    ///
    /// <para><b>执行时重新裁决</b>：不信任前端传回的结论。
    /// 从校验到执行之间余料可能已经变化（操作员又加了料），
    /// 必须基于执行时刻的称重值重新判定，否则等于给了个绕过检查的后门。</para>
    /// </remarks>
    public async Task<Result<MixExecuteResultDto>> ExecuteSwitchAsync(
        MixExecuteRequestDto request,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.BatchNo))
        {
            return Result<MixExecuteResultDto>.Fail(ApiErrorCodes.MissingRequiredField, "批次号不能为空。");
        }

        var threshold = request.Threshold ?? _options.ResidueThresholdKg;
        if (threshold < 0m)
        {
            return Result<MixExecuteResultDto>.Fail(ApiErrorCodes.ValidationFailed, "残料阈值不能为负数。");
        }

        // 1) 执行前重新裁决
        var decision = BatchSwitchRule.Evaluate(request.HopperWeight, request.BeltQty, threshold);

        // 2) 余料超阈值：除非引用了已批准的豁免记录，否则拒绝执行
        if (!decision.Allowed)
        {
            long? waiveId = null;
            if (request.WaiveId.HasValue)
            {
                var waive = await _mixCheckRepository.GetByIdAsync(request.WaiveId.Value, cancellationToken);
                if (waive is not null && waive.Action == MixAction.Waive)
                {
                    waiveId = waive.Id;
                }
            }

            if (waiveId is null)
            {
                // 记录一条"清空"处置，作为后续追踪依据
                var blocked = new MixCheck(
                    request.BatchNo,
                    request.HopperWeight,
                    request.BeltQty,
                    decision.ResidueQty,
                    MixAction.Clear,
                    null,
                    null,
                    DateTime.UtcNow);

                await _mixCheckRepository.AddAsync(blocked, cancellationToken);
                await _unitOfWork.SaveChangesAsync(cancellationToken);

                _logger.LogInformation(
                    "批次切换被拒绝：BatchNo={BatchNo}, Residue={Residue}, Threshold={Threshold}",
                    request.BatchNo, decision.ResidueQty, threshold);

                return Result<MixExecuteResultDto>.Fail(
                    ApiErrorCodes.BusinessRuleViolation,
                    $"切换被拒绝：{decision.Reason}");
            }
        }

        // 3) 落一条"已切换"记录，作为切换事实的追溯依据
        var record = new MixCheck(
            request.BatchNo,
            request.HopperWeight,
            request.BeltQty,
            decision.ResidueQty,
            MixAction.Switch,
            null,
            null,
            DateTime.UtcNow);

        var recordId = await _mixCheckRepository.AddAsync(record, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "批次切换已执行：BatchNo={BatchNo}, Residue={Residue}, Threshold={Threshold}, RecordId={RecordId}",
            request.BatchNo, decision.ResidueQty, threshold, recordId);

        return Result<MixExecuteResultDto>.Ok(new MixExecuteResultDto
        {
            Success = true,
            BatchNo = request.BatchNo,
            ResidueQty = decision.ResidueQty,
            Threshold = threshold,
            ExecutedAt = record.CreatedAt,
            MixCheckId = recordId,
            Message = $"已切换至批次 {request.BatchNo}"
        });
    }

    /// <summary>
    /// 人工豁免批次切换。
    /// </summary>"""),
], '应用服务加 ExecuteSwitchAsync')

# ══════════════ 2) 控制器：加 /execute ══════════════
edit('src/StockYard.Api/Controllers/BusinessControllers.cs', [
    ("""    [HttpPost("waive")]""",
     """    /// <summary>
    /// 执行批次切换（A6/A7）。
    /// </summary>
    /// <param name="request">执行请求。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>执行结果。</returns>
    /// <remarks>
    /// 与 <c>POST /api/mixcheck/switch</c> 的区别：后者只是校验（不改状态），
    /// 本接口会真正执行切换并落库记录。执行时服务端会重新裁决余料，
    /// 不信任前端传回的校验结论。
    /// </remarks>
    [HttpPost("execute")]
    public async Task<ActionResult<ApiResponse<MixExecuteResultDto>>> Execute(
        [FromBody] MixExecuteRequestDto request,
        CancellationToken cancellationToken)
    {
        var result = await _service.ExecuteSwitchAsync(request, cancellationToken);
        if (!result.Success)
        {
            return BadRequest(ApiResponse<MixExecuteResultDto>.Fail(result.Code, result.Message));
        }

        return Ok(ApiResponse<MixExecuteResultDto>.Ok(result.Data));
    }

    [HttpPost("waive")]"""),
], '控制器加 /execute')
