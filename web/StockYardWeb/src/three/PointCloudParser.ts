/**
 * 点云解析器 —— 支持 PCD（ASCII / binary）与 PLY（ascii / binary_little_endian）。
 *
 * 设计要点：
 * 1. **解析与渲染分离**：本文件只负责把点云文件读成 Float32Array，
 *    渲染交给 PointCloudViewer。两者独立演进、也便于单测。
 * 2. **渐进式加载**：大点云用分块回调，边读边显示，
 *    避免 2M 点一次性解析造成页面假死十几秒。
 * 3. **格式兼容**：现场扫描仪输出格式不统一（PCD/PLY、ascii/binary 都有），
 *    所以四种组合都要支持。
 */

/** 点云解析结果 */
export interface PointCloudData {
  /** 顶点坐标，每点 3 个 float（x,y,z） */
  positions: Float32Array
  /** 顶点颜色，每点 3 个 uint8（r,g,b），无颜色时为 null */
  colors: Uint8Array | null
  /** 点数 */
  count: number
  /** 包围盒最小值 [x,y,z] */
  min: [number, number, number]
  /** 包围盒最大值 [x,y,z] */
  max: [number, number, number]
}

/** 分块加载回调：报告解析进度 */
export type ProgressCallback = (progress: { loaded: number; total: number }) => void

/** 分块加载选项 */
export interface ParseOptions {
  /** 分块回调，用于展示进度 */
  onProgress?: ProgressCallback
  /** 目标分块大小（点数）。默认 20 万 */
  chunkSize?: number
}


/**
 * 读取 Blob 为 ArrayBuffer。
 *
 * <para><b>为什么要兼容两条路径</b>：<c>Blob.arrayBuffer()</c> 是较新的标准 API，
 * 部分旧版浏览器与测试环境（jsdom）没有实现。现场终端浏览器版本不可控，
 * 统一走 FileReader 更稳妥。</para>
 */
function readBlobAsArrayBuffer(blob: Blob): Promise<ArrayBuffer> {
  if (typeof blob.arrayBuffer === 'function') {
    return blob.arrayBuffer()
  }
  return new Promise((resolve, reject) => {
    const reader = new FileReader()
    reader.onload = () => resolve(reader.result as ArrayBuffer)
    reader.onerror = () => reject(reader.error ?? new Error('读取文件失败'))
    reader.readAsArrayBuffer(blob)
  })
}

/** 解析 PCD 文件 */
export async function parsePcd(
  file: Blob,
  options: ParseOptions = {}
): Promise<PointCloudData> {
  const buffer = await readBlobAsArrayBuffer(file)
  // 头部是 ASCII，DATA 之后可能是 binary，所以要定位 DATA 行的字节偏移
  const headerText = new TextDecoder('ascii').decode(
    new Uint8Array(buffer, 0, Math.min(buffer.byteLength, 1024 * 1024))
  )
  const dataIdx = headerText.search(/^DATA\s+(\w+)/m)
  if (dataIdx < 0) {
    throw new Error('PCD 文件格式错误：找不到 DATA 段')
  }

  const dataMatch = /^DATA\s+(\w+)/m.exec(headerText.slice(dataIdx, dataIdx + 64))
  const dataType = dataMatch ? dataMatch[1] : 'ascii'

  // DATA 行之后的字节偏移
  const dataByteOffset = findDataOffset(new Uint8Array(buffer, 0, Math.min(buffer.byteLength, 1024 * 1024)))

  const fields = getHeaderField(headerText, 'FIELDS')
  // PCD 标准的字段名是 <b>SIZE</b>（单数）。少数工具会输出 SIZES，这里两个都认。
  const sizes = getHeaderField(headerText, 'SIZE') ?? getHeaderField(headerText, 'SIZES')
  const types = getHeaderField(headerText, 'TYPE')
  const counts = getHeaderField(headerText, 'COUNT')
  const points = parseInt(getHeaderField(headerText, 'POINTS') ?? '0', 10)

  if (!fields) {
    throw new Error('PCD 文件格式错误：缺少 FIELDS')
  }

  // 头部关键字缺失必须显式报错。静默用默认值会让"文件读出来了但数据全是错的"，
  // 现场表现为点云画出来是乱的，极难排查。
  if (!sizes) {
    throw new Error('PCD 文件格式错误：缺少 SIZE 字段（各字段的字节长度）')
  }
  if (!types) {
    throw new Error('PCD 文件格式错误：缺少 TYPE 字段（各字段的数据类型）')
  }

  const fieldList = fields.trim().split(/\s+/)
  const sizeList = (sizes ?? '').trim().split(/\s+/).map((s) => parseInt(s, 10))
  const typeList = (types ?? '').trim().split(/\s+/).map((s) => s.toUpperCase())
  const countList = (counts ?? '1 1 1').trim().split(/\s+/).map((s) => parseInt(s, 10))

  // 计算每个字段的字节偏移
  const offsets: number[] = []
  let offset = 0
  for (let i = 0; i < fieldList.length; i++) {
    offsets.push(offset)
    // 注意：不能用 ?? 做默认值兜底——parseInt 失败得到的是 NaN，
    // 而 NaN ?? 4 仍然返回 NaN（?? 只在 null/undefined 时兜底），
    // 会让偏移量变成 NaN 并静默传播，读出一堆无意义的坐标。
    const size = Number.isFinite(sizeList[i]) ? sizeList[i] : 4
    const count = Number.isFinite(countList[i]) ? countList[i] : 1
    offset += size * count
  }
  const stride = offset

  const xi = fieldList.indexOf('x')
  const yi = fieldList.indexOf('y')
  const zi = fieldList.indexOf('z')
  if (xi < 0 || yi < 0 || zi < 0) {
    throw new Error('PCD 文件缺少 x/y/z 字段')
  }
  const rgbIndex = fieldList.indexOf('rgb')

  const positions = new Float32Array(points * 3)
  const colors = rgbIndex >= 0 ? new Uint8Array(points * 3) : null

  const min: [number, number, number] = [Infinity, Infinity, Infinity]
  const max: [number, number, number] = [-Infinity, -Infinity, -Infinity]

  const chunkSize = options.chunkSize ?? 200_000

  if (dataType === 'ascii') {
    const lines = headerText // 仅头部，实际内容另取
    void lines
    const content = await readAsciiBody(buffer, dataByteOffset)
    const all = content.split('\n')
    let idx = 0
    for (const line of all) {
      if (idx >= points) break
      const trimmed = line.trim()
      if (!trimmed) continue
      const parts = trimmed.split(/\s+/)
      const x = parseFloat(parts[xi])
      const y = parseFloat(parts[yi])
      const z = parseFloat(parts[zi])
      positions[idx * 3] = x
      positions[idx * 3 + 1] = y
      positions[idx * 3 + 2] = z
      if (colors && rgbIndex >= 0 && parts[rgbIndex]) {
        const packed = parseInt(parts[rgbIndex], 10)
        if (!Number.isNaN(packed)) {
          colors[idx * 3] = (packed >> 16) & 0xff
          colors[idx * 3 + 1] = (packed >> 8) & 0xff
          colors[idx * 3 + 2] = packed & 0xff
        }
      }
      updateBounds(min, max, x, y, z)
      idx++
      if (idx % chunkSize === 0) {
        options.onProgress?.({ loaded: idx, total: points })
        await yieldToBrowser()
      }
    }
    options.onProgress?.({ loaded: idx, total: points })
    return { positions, colors, count: idx, min, max }
  }

  // binary / binary_compressed
  const view = new DataView(buffer, dataByteOffset)

  for (let start = 0; start < points; start += chunkSize) {
    const end = Math.min(start + chunkSize, points)
    for (let i = start; i < end; i++) {
      const base = i * stride
      const x = readField(view, base + offsets[xi], typeList[xi], safeSize(sizeList, xi))
      const y = readField(view, base + offsets[yi], typeList[yi], safeSize(sizeList, yi))
      const z = readField(view, base + offsets[zi], typeList[zi], safeSize(sizeList, zi))
      positions[i * 3] = x
      positions[i * 3 + 1] = y
      positions[i * 3 + 2] = z
      if (colors && rgbIndex >= 0) {
        const packed = readField(view, base + offsets[rgbIndex], typeList[rgbIndex], safeSize(sizeList, rgbIndex))
        colors[i * 3] = (packed >> 16) & 0xff
        colors[i * 3 + 1] = (packed >> 8) & 0xff
        colors[i * 3 + 2] = packed & 0xff
      }
      updateBounds(min, max, x, y, z)
    }
    options.onProgress?.({ loaded: end, total: points })
    // 让出主线程，保证进度条能刷新
    await yieldToBrowser()
  }

  return { positions, colors, count: points, min, max }
}

/** 解析 PLY 文件 */
export async function parsePly(
  file: Blob,
  options: ParseOptions = {}
): Promise<PointCloudData> {
  const buffer = await readBlobAsArrayBuffer(file)
  const head = new TextDecoder('ascii').decode(
    new Uint8Array(buffer, 0, Math.min(buffer.byteLength, 64 * 1024))
  )
  if (!head.startsWith('ply')) {
    throw new Error('PLY 文件格式错误：缺少 ply 头')
  }

  const endHeader = head.indexOf('end_header')
  if (endHeader < 0) {
    throw new Error('PLY 文件格式错误：找不到 end_header')
  }
  const headerEnd = head.indexOf('\n', endHeader) + 1

  const numVertex = parseInt(/element vertex (\d+)/.exec(head)?.[1] ?? '0', 10)
  const format = /format (\w+)/.exec(head)?.[1] ?? 'ascii'
  const hasColor = head.includes('property uchar red')

  const positions = new Float32Array(numVertex * 3)
  const colors = hasColor ? new Uint8Array(numVertex * 3) : null
  const min: [number, number, number] = [Infinity, Infinity, Infinity]
  const max: [number, number, number] = [-Infinity, -Infinity, -Infinity]

  if (format === 'ascii') {
    const body = await readAsciiBody(buffer, headerEnd)
    let idx = 0
    for (const line of body.split('\n')) {
      if (idx >= numVertex) break
      const t = line.trim()
      if (!t) continue
      const p = t.split(/\s+/)
      const x = parseFloat(p[0])
      const y = parseFloat(p[1])
      const z = parseFloat(p[2])
      positions[idx * 3] = x
      positions[idx * 3 + 1] = y
      positions[idx * 3 + 2] = z
      if (colors && p.length >= 6) {
        colors[idx * 3] = parseInt(p[3], 10)
        colors[idx * 3 + 1] = parseInt(p[4], 10)
        colors[idx * 3 + 2] = parseInt(p[5], 10)
      }
      updateBounds(min, max, x, y, z)
      idx++
    }
    options.onProgress?.({ loaded: idx, total: numVertex })
    return { positions, colors, count: idx, min, max }
  }

  // binary_little_endian：float x,y,z + uchar r,g,b
  const view = new DataView(buffer, headerEnd)
  const stride = hasColor ? 15 : 12
  const chunkSize = options.chunkSize ?? 200_000

  for (let start = 0; start < numVertex; start += chunkSize) {
    const end = Math.min(start + chunkSize, numVertex)
    for (let i = start; i < end; i++) {
      const base = i * stride
      const x = view.getFloat32(base, true)
      const y = view.getFloat32(base + 4, true)
      const z = view.getFloat32(base + 8, true)
      positions[i * 3] = x
      positions[i * 3 + 1] = y
      positions[i * 3 + 2] = z
      if (colors) {
        colors[i * 3] = view.getUint8(base + 12)
        colors[i * 3 + 1] = view.getUint8(base + 13)
        colors[i * 3 + 2] = view.getUint8(base + 14)
      }
      updateBounds(min, max, x, y, z)
    }
    options.onProgress?.({ loaded: end, total: numVertex })
    await yieldToBrowser()
  }

  return { positions, colors, count: numVertex, min, max }
}

/** 按文件名后缀自动选择解析器 */
export async function parsePointCloud(
  file: Blob,
  fileName: string,
  options: ParseOptions = {}
): Promise<PointCloudData> {
  const lower = fileName.toLowerCase()
  if (lower.endsWith('.ply')) {
    return parsePly(file, options)
  }
  return parsePcd(file, options)
}

/**
 * 读取 PCD 头部字段。
 *
 * <para>头部各关键字（FIELDS/SIZE/TYPE/COUNT/POINTS/WIDTH）都在<b>纯 ASCII 行</b>上，
 * 所以按行解析是安全的——只有 DATA 行的<b>偏移</b>必须用字节级计算
 * （见 findDataOffset 的说明）。</para>
 */
function getHeaderField(header: string, name: string): string | undefined {
  const m = new RegExp(`^${name}\\s+(.+)$`, 'm').exec(header)
  return m ? m[1].trim() : undefined
}

/**
 * 定位 DATA 段之后的<b>字节</b>偏移。
 *
 * <para><strong>必须用字节级查找，不能用字符串索引</strong>：PCD 头部允许出现中文注释，
 * 而非 ASCII 字节在解码后会变成替换字符（U+FFFD），导致
 * "字符串索引 ≠ 字节索引"，数据区偏移算错、整个二进制点云读取错乱。
 * 实测中带中文注释的 binary PCD 会渲染出完全错误的点云。</para>
 *
 * <para>同理，BOM（EF BB BF）也会占用 3 个字节，同样只能按字节处理。</para>
 */
function findDataOffset(bytes: Uint8Array): number {
  // 逐字节搜索 "DATA" 关键字
  const needle = [0x44, 0x41, 0x54, 0x41] // "DATA"
  let dataStart = -1

  for (let i = 0; i < bytes.length - needle.length; i++) {
    if (
      bytes[i] === needle[0] &&
      bytes[i + 1] === needle[1] &&
      bytes[i + 2] === needle[2] &&
      bytes[i + 3] === needle[3]
    ) {
      // 确认是行首（前面是换行或文件开始），避免误匹配 "MYDATA" 之类
      const prev = i > 0 ? bytes[i - 1] : 0x0a
      if (prev === 0x0a || prev === 0x0d || i === 0) {
        dataStart = i
        break
      }
    }
  }

  if (dataStart < 0) {
    throw new Error('找不到 DATA 段')
  }

  // 跳过 "DATA" 后的空白与数据类型token，直到行尾
  let offset = dataStart + needle.length
  while (offset < bytes.length && bytes[offset] !== 0x0a && bytes[offset] !== 0x0d) {
    offset++
  }
  // 跳过换行符
  while (offset < bytes.length && (bytes[offset] === 0x0a || bytes[offset] === 0x0d)) {
    offset++
  }
  return offset
}

/** 读取 ASCII 格式的数据体 */
async function readAsciiBody(buffer: ArrayBuffer, offset: number): Promise<string> {
  const bytes = new Uint8Array(buffer, offset)
  return new TextDecoder('ascii').decode(bytes)
}

/**
 * 安全取字段字节长度。
 *
 * <para>parseInt 失败得到 NaN，而 NaN ?? 4 仍返回 NaN——
 * 偏移量一旦变成 NaN 会静默传播，读出一堆无意义的坐标且不报错。</para>
 */
function safeSize(sizeList: number[], index: number): number {
  const size = sizeList[index]
  return Number.isFinite(size) ? size : 4
}

/** 按字段类型与长度读取数值 */
function readField(
  view: DataView,
  offset: number,
  type: string,
  size: number
): number {
  switch (type) {
    case 'F':
      return size === 8 ? view.getFloat64(offset, true) : view.getFloat32(offset, true)
    case 'U':
      return size === 1 ? view.getUint8(offset) : view.getUint16(offset, true)
    case 'I':
      return size === 1 ? view.getInt8(offset) : view.getInt32(offset, true)
    default:
      return 0
  }
}

/** 更新包围盒 */
function updateBounds(
  min: [number, number, number],
  max: [number, number, number],
  x: number,
  y: number,
  z: number
): void {
  if (x < min[0]) min[0] = x
  if (y < min[1]) min[1] = y
  if (z < min[2]) min[2] = z
  if (x > max[0]) max[0] = x
  if (y > max[1]) max[1] = y
  if (z > max[2]) max[2] = z
}

/** 让出主线程，使进度条能刷新 */
function yieldToBrowser(): Promise<void> {
  return new Promise((resolve) => setTimeout(resolve, 0))
}
