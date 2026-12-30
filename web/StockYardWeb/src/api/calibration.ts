/**
 * 标定 API
 * 对应后端 CalibrationController 的 POST/GET /api/calibration
 *
 * 设计要点：后端 DTO 与页面视图模型不完全一致时，在 API 层做转换，
 * 而不是让页面到处做字段映射。页面只关心自己要展示的东西。
 */
import { get, post } from './request'
import type {
  CalibrationRequestDto,
  CalibrationResponseDto,
  CalibrationBatchResultDto,
  CalibrationHistoryDto,
  CalibrationDto,
  CalibrationSubmitResult,
  CalibrationQueueItem,
  PileBriefDto,
  PileDto
} from '@/types/business'
import type { PagedResult } from '@/types/api'
import { DeviationCauseLabel } from '@/types/business'

/**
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

  // S3.2：标定落库后服务端会尝试与待执行指令配对，并回填三项评价指标。
  // 后端此前已返回这些字段，但前端 DTO 没声明、页面也没展示，等于白白丢掉了闭环数据。
  const pairing: string[] = []
  if (resp.pairedOrderNo) {
    pairing.push(`指令 ${resp.pairedOrderNo}`)
    if (resp.pairedActualQty !== null && resp.pairedActualQty !== undefined) {
      pairing.push(`实际量 ${resp.pairedActualQty} t`)
    }
    if (resp.deviationRate !== null && resp.deviationRate !== undefined) {
      pairing.push(`偏差率 ${resp.deviationRate}%`)
    }
    if (resp.responseMinutes !== null && resp.responseMinutes !== undefined) {
      pairing.push(`响应 ${resp.responseMinutes} 分钟`)
    }
    if (resp.supershootRatio !== null && resp.supershootRatio !== undefined) {
      pairing.push(`超调 ${(Number(resp.supershootRatio) * 100).toFixed(2)}%`)
    }
    // 0（参数错）是合法值，不能用真值判断，否则会漏掉最常见的一类原因。
    if (resp.deviationCause !== null && resp.deviationCause !== undefined) {
      pairing.push(`原因 ${DeviationCauseLabel[resp.deviationCause] ?? '待定'}`)
    }
  }

  return {
    calibrated: true,
    posted: true,
    versionNo: resp.versionNo,
    calibVer: resp.versionNo,
    calibrationId: String(resp.recordId),
    message: `标定版本 ${resp.versionNo} 已入库`,
    pairingText: pairing.length > 0 ? `指令配对：${pairing.join('，')}` : undefined
  }
}

/**
 * 标定批量上报（POST /api/calibration/batch）。
 *
 * 后端逐条入库、单条失败跳过，整体仍返回 code=0。
 * 因此这里只负责原样返回结果，页面必须检查 submitted / accepted / duplicated / rejected，
 * 不能只看请求是否成功。
 */
export function submitCalibrationBatch(
  payload: CalibrationRequestDto[]
): Promise<CalibrationBatchResultDto> {
  return post<CalibrationBatchResultDto>('/calibration/batch', payload, { silent: true })
}

/** 标定历史分页查询（只读，只增不改的流水） */
export function listCalibrationHistory(params?: {
  pileNo?: string
  page?: number
  pageSize?: number
}): Promise<PagedResult<CalibrationHistoryDto>> {
  return get<PagedResult<CalibrationHistoryDto>>(
    '/calibration',
    params as Record<string, unknown>,
    { silent: true }
  )
}

/**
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
}

/** 料堆实体 → 简要视图 */
function toPileBrief(p: PileDto): PileBriefDto {
  return {
    pileNo: p.pileNo,
    pileType: p.pileType,
    volume: p.volume,
    tonnage: p.tonnage,
    calibVer: p.calibVer
  }
}

/**
 * 取指定料堆的最新一次标定记录。
 * 后端未提供"按堆号取最新标定"的专用接口，这里取历史第一页的第一条。
 */
export async function fetchLatestCalibration(
  pileNo: string
): Promise<CalibrationDto | null> {
  try {
    const page = await listCalibrationHistory({ pileNo, page: 1, pageSize: 1 })
    const item = page.items?.[0]
    if (!item) return null
    return {
      pileNo: item.pileNo,
      versionNo: item.versionNo,
      calibVer: item.versionNo,
      volume: item.volume,
      tonnage: item.tonnage,
      boundaryJson: item.boundaryJson ?? null,
      operatorId: item.operatorId ?? null,
      operator: item.operatorId ?? '',
      scanNo: item.scanNo ?? null,
      recheckFlag: item.recheckFlag,
      createdAt: item.createdAt,
      updatedAt: item.createdAt
    }
  } catch {
    return null
  }
}

/**
 * 重试入库（离线队列补传）。
 * 直接复用上报接口——服务端不区分"首次上报"与"补传"。
 */
export function retryPost(item: CalibrationQueueItem): Promise<CalibrationSubmitResult> {
  return submitCalibration(item.payload)
}

/* ---------- 兼容别名（供既有页面使用） ---------- */

/** @deprecated 请改用 listCalibrationHistory */
export const fetchCalibrationHistory = listCalibrationHistory
