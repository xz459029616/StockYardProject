#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
前端第一批修复（数据丢失 / 谎报成功优先）：

F3 标定请求字段名全错 → 边界几何与操作人永远不入库
F4 submitCalibration 吞异常 → 弹"成功"、不入队、数据丢失
F5 离线队列重试无条件删数据 + 谎报成功
F2 toISOString 用 UTC → 本地 00:00–08:00 日期差一天
F7 "完工"写死实际量 0 且阻断自动配对
F15 切料堆不清空已拾取的边界 → B 堆带着 A 堆的边界提交
F16 fetchPileOptions 丢弃关键字 → 搜索框无效
"""
import io, os

ROOT = r'C:\Users\StevenXu\WorkBuddy\2026-10-12-14-44\outputs\StockYardPlatform\web\StockYardWeb\src'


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


# ============ F4：submitCalibration 不再吞异常 ============
edit('api/calibration.ts', [
    ('''/**
 * 标定上报。
 *
 * 关键约定：上报失败不得中断现场作业，由前端负责本地暂存与重传。
 * 返回结果区分"标定完成"与"入库完成"两个状态。
 */
export async function submitCalibration(
  payload: CalibrationRequestDto
): Promise<CalibrationSubmitResult> {
  try {
    const resp = await post<CalibrationResponseDto>('/calibration', payload, { silent: true })
    return {
      calibrated: true,
      posted: true,
      versionNo: resp.versionNo,
      calibVer: resp.versionNo,
      calibrationId: String(resp.recordId),
      message: `标定版本 ${resp.versionNo} 已入库`
    }
  } catch (e) {
    // 入库失败：标定本身已完成（界面已算出体积吨位），现场作业不中断。
    const message = e instanceof Error ? e.message : '入库失败'
    return {
      calibrated: true,
      posted: false,
      postError: message,
      message
    }
  }
}''',
     '''/**
 * 标定上报。
 *
 * <para><b>关键约定</b>：本函数<b>不吞异常</b>。</para>
 *
 * <para>之前这里把失败包成 <c>{ calibrated: true, posted: false }</c> 返回，
 * 调用方看到的就是"标定成功"，于是：弹绿色"标定提交成功"、
 * 永远不进 catch 分支、也永远不会写进本地队列——
 * 结果是<b>数据既没入库也没暂存，页面一刷新就没了</b>。</para>
 *
 * <para>现在失败直接抛出，由调用方决定"入队重传"还是"提示重试"。</para>
 */
export async function submitCalibration(
  payload: CalibrationRequestDto
): Promise<CalibrationSubmitResult> {
  const resp = await post<CalibrationResponseDto>('/calibration', payload, { silent: true })
  return {
    calibrated: true,
    posted: true,
    versionNo: resp.versionNo,
    calibVer: resp.versionNo,
    calibrationId: String(resp.recordId),
    message: `标定版本 ${resp.versionNo} 已入库`
  }
}'''),
    # F16：关键字过滤
    ('''/** 料堆下拉选项（由台账列表转换而来） */
export async function fetchPileOptions(_keyword?: string): Promise<PileBriefDto[]> {
  const { listStockpile } = await import('./pile')
  const piles = await listStockpile()
  return piles.map(toPileBrief)
}''',
     '''/**
 * 料堆下拉选项（由台账列表转换而来）。
 *
 * <para>关键字过滤在这里做——之前直接丢弃参数，
 * 导致标定页的"关键字（堆号/物料）"搜索框完全无效。</para>
 */
export async function fetchPileOptions(keyword?: string): Promise<PileBriefDto[]> {
  const { listStockpile } = await import('./pile')
  const piles = await listStockpile()
  const kw = keyword?.trim().toLowerCase()
  if (!kw) {
    return piles.map(toPileBrief)
  }
  return piles
    .filter(
      (p) =>
        p.pileNo.toLowerCase().includes(kw) ||
        (p.pileType ?? '').toLowerCase().includes(kw)
    )
    .map(toPileBrief)
}'''),
], 'api/calibration.ts')
