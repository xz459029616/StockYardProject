import { describe, it, expect } from 'vitest'
import { parsePointCloud } from '@/three/PointCloudParser'

/**
 * 点云解析器测试。
 *
 * <para>重点验证<b>字节级 DATA 定位</b>：PCD 头部允许出现中文注释，
 * 若用字符索引定位数据区，非 ASCII 字节会让偏移算错、整个点云读取错乱。
 * 这类问题不会报错，只会静默画出错误的点——必须用测试锁住。</para>
 */
describe('点云解析器', () => {
  /** 构造 PCD 二进制文件内容 */
  function makeBinaryPcd(points: number[][], comment = ''): Blob {
    const header =
      '# .PCD v0.7 - Point Cloud Data file format\n' +
      comment +
      'VERSION 0.7\nFIELDS x y z\nSIZE 4 4 4\nTYPE F F F\nCOUNT 1 1 1\n' +
      `WIDTH ${points.length}\nHEIGHT 1\nVIEWPOINT 0 0 0 1 0 0 0\n` +
      `POINTS ${points.length}\nDATA binary\n`

    const headerBytes = new TextEncoder().encode(header)
    const body = new Uint8Array(points.length * 12)
    const view = new DataView(body.buffer)
    points.forEach((p, i) => {
      view.setFloat32(i * 12, p[0], true)
      view.setFloat32(i * 12 + 4, p[1], true)
      view.setFloat32(i * 12 + 8, p[2], true)
    })

    const all = new Uint8Array(headerBytes.length + body.length)
    all.set(headerBytes, 0)
    all.set(body, headerBytes.length)
    return new Blob([all])
  }

  it('解析标准 binary PCD', async () => {
    const pts = [[1, 2, 3], [4, 5, 6], [7, 8, 9]]
    const data = await parsePointCloud(makeBinaryPcd(pts), 'test.pcd')

    expect(data.count).toBe(3)
    // positions 是扁平的 [x0,y0,z0, x1,y1,z1, x2,y2,z2]
    expect(data.positions[0]).toBeCloseTo(1) // 点0.x
    expect(data.positions[1]).toBeCloseTo(2) // 点0.y
    expect(data.positions[4]).toBeCloseTo(5) // 点1.y
    expect(data.positions[8]).toBeCloseTo(9) // 点2.x
  })

  it('头部含中文注释时数据区偏移仍正确', async () => {
    // 这是最容易出错的地方：中文注释占 3 字节/字符，
    // 用字符索引定位会偏移 (字节数 - 字符数) 个字节。
    const pts = [[1.5, 2.5, 3.5], [4.5, 5.5, 6.5]]
    const data = await parsePointCloud(
      makeBinaryPcd(pts, '# 智能料场点云样本（含中文注释）\n'),
      'test.pcd'
    )

    expect(data.count).toBe(2)
    // positions 是扁平的 [x0,y0,z0, x1,y1,z1]
    expect(data.positions[0]).toBeCloseTo(1.5) // 点0.x
    expect(data.positions[1]).toBeCloseTo(2.5) // 点0.y
    expect(data.positions[3]).toBeCloseTo(4.5) // 点1.x
    expect(data.positions[4]).toBeCloseTo(5.5) // 点1.y
    expect(data.positions[5]).toBeCloseTo(6.5) // 点1.z
  })

  it('计算包围盒', async () => {
    const pts = [[0, 0, 0], [10, 20, 30]]
    const data = await parsePointCloud(makeBinaryPcd(pts), 'test.pcd')

    expect(data.min).toEqual([0, 0, 0])
    expect(data.max).toEqual([10, 20, 30])
  })

  it('空文件抛出明确错误', async () => {
    await expect(parsePointCloud(new Blob(['garbage']), 'x.pcd')).rejects.toThrow()
  })
})
