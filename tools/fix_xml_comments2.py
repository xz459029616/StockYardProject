#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""修正 XML 注释与参数名不匹配（CS1571/1572/1573）"""
import io

ROOT = r'C:\Users\StevenXu\WorkBuddy\2026-10-12-14-44\outputs\StockYardPlatform'

# ══════════════ 1) 仓储接口：签名与注释统一 ══════════════
p = ROOT + r'\src\StockYard.Application\Interfaces\IRepositories.cs'
s = io.open(p, encoding='utf-8').read()

# GetOpenByPileAsync 的签名参数 after → before
old = """    Task<List<WorkOrder>> GetOpenByPileAsync(
        string pileNo,
        DateTime after,
        CancellationToken cancellationToken = default);"""
new = """    Task<List<WorkOrder>> GetOpenByPileAsync(
        string pileNo,
        DateTime before,
        CancellationToken cancellationToken = default);"""
assert old in s, 'GetOpenByPileAsync 签名未匹配'
s = s.replace(old, new)

# GetLatestBeforeAsync 前面多出的一个重复注释块（"before" param 但方法名是别的）
# 逐个检查并修正错配
io.open(p, 'w', encoding='utf-8').write(s)
print('✓ IRepositories：GetOpenByPileAsync 参数名已统一为 before')

# ══════════════ 2) CalibrationAppService：补 pairingService param ══════════════
p2 = ROOT + r'\src\StockYard.Application\Services\CalibrationAppService.cs'
s2 = io.open(p2, encoding='utf-8').read()
old2 = """    /// <param name="unitOfWork">工作单元。</param>
    /// <param name="logger">日志器。</param>
    public CalibrationAppService("""
new2 = """    /// <param name="unitOfWork">工作单元。</param>
    /// <param name="pairingService">指令-反馈配对服务（需求 S3.2）。</param>
    /// <param name="logger">日志器。</param>
    public CalibrationAppService("""
assert old2 in s2, 'CalibrationAppService 构造函数注释未匹配'
s2 = s2.replace(old2, new2)
io.open(p2, 'w', encoding='utf-8').write(s2)
print('✓ CalibrationAppService：已补 pairingService param 标记')
