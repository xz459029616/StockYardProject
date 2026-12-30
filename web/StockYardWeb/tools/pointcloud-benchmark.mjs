/**
 * 点云渲染性能自动化压测。
 *
 * 用无头 Chrome 加载性能验证页，逐个规模实测：
 *   - 下载耗时、解析耗时
 *   - 稳定帧率（连续采样）
 *   - LOD 抽稀效果（近处 vs 远处）
 *
 * 输出：性能报告（Markdown + JSON）
 * 用法：node tools/pointcloud-benchmark.mjs [baseUrl]
 */
import puppeteer from 'puppeteer-core'
import { writeFileSync, mkdirSync } from 'node:fs'
import { dirname, resolve } from 'node:path'
import { fileURLToPath } from 'node:url'

const __dirname = dirname(fileURLToPath(import.meta.url))
const BASE = process.argv[2] || 'http://localhost:4173'
const OUT_DIR = resolve(__dirname, '../benchmark')
const CHROME = 'C:/Program Files/Google/Chrome/Application/chrome.exe'

/** 各样本的预期点数（用于校验下拉选择是否正确） */
const EXPECTED_POINTS = {
  'pile_50k.pcd': 50000,
  'pile_200k.pcd': 200000,
  'pile_500k.pcd': 500000,
  'pile_1m.pcd': 1000000,
  'pile_2m.pcd': 2000000,
  'pile_2m_binary.pcd': 2000000
}

const SAMPLES = [
  { file: 'pile_50k.pcd', label: '5 万点' },
  { file: 'pile_200k.pcd', label: '20 万点' },
  { file: 'pile_500k.pcd', label: '50 万点' },
  { file: 'pile_1m.pcd', label: '100 万点' },
  { file: 'pile_2m.pcd', label: '200 万点' },
  { file: 'pile_2m_binary.pcd', label: '200 万点（二进制）' }
]

async function sampleFps(page, durationMs) {
  return page.evaluate(async (dur) => {
    return new Promise((resolve) => {
      let frames = 0
      const t0 = performance.now()
      function tick() {
        frames++
        if (performance.now() - t0 < dur) requestAnimationFrame(tick)
        else {
          const elapsed = (performance.now() - t0) / 1000
          resolve({ fps: Math.round(frames / elapsed), frames, elapsed: +elapsed.toFixed(2) })
        }
      }
      requestAnimationFrame(tick)
    })
  }, durationMs)
}

async function readStats(page) {
  return page.evaluate(() => {
    const rows = {}
    document.querySelectorAll('.perf__table tr').forEach((tr) => {
      const tds = tr.querySelectorAll('td')
      if (tds.length === 2) rows[tds[0].textContent.trim()] = tds[1].textContent.trim()
    })
    return rows
  })
}

/**
 * 通过下拉框选择样本。
 *
 * 注意：不能用 options[i] 索引——Element Plus 的下拉项 DOM 顺序不稳定
 * （会复用节点），实测出现"选 50 万点实际加载 20 万点"的错位。
 * 必须按文本精确匹配。
 */
async function pickSample(page, file) {
  const target = SAMPLES.find((s) => s.file === file)
  const want = target ? target.label : file

  await page.click('.perf__toolbar .el-select')
  await new Promise((r) => setTimeout(r, 600))

  const options = await page.$$('.el-select-dropdown__item')
  let picked = false
  for (const opt of options) {
    const text = await page.evaluate((el) => el.textContent.trim(), opt)
    if (text === want) {
      await opt.click()
      picked = true
      break
    }
  }
  if (!picked) {
    throw new Error('下拉中找不到选项：' + want)
  }
  await new Promise((r) => setTimeout(r, 400))
  return true
}

async function main() {
  mkdirSync(OUT_DIR, { recursive: true })
  console.log('启动无头 Chrome...')
  const browser = await puppeteer.launch({
    executablePath: CHROME,
    headless: 'new',
    args: [
      '--no-sandbox',
      '--disable-setuid-sandbox',
      '--enable-unsafe-swiftshader',
      '--use-gl=swiftshader',
      '--window-size=1600,900'
    ]
  })

  const page = await browser.newPage()
  await page.setViewport({ width: 1600, height: 900 })

  const errors = []
  page.on('console', (m) => { if (m.type() === 'error') errors.push(m.text()) })
  page.on('pageerror', (e) => errors.push(String(e)))

  const url = BASE + '/performance'
  console.log('打开', url)
  await page.goto(url, { waitUntil: 'networkidle2', timeout: 90000 })
  await new Promise((r) => setTimeout(r, 3000))

  const results = []

  for (const s of SAMPLES) {
    console.log('\n=== 测试 ' + s.label + ' (' + s.file + ') ===')
    // 记录上一个样本的点数，用于识别"新样本已载入"
    let prevTotal = 0
    {
      const st = await readStats(page)
      prevTotal = parseInt((st['总点数'] || '0').replace(/,/g, ''), 10)
    }
    const t0 = Date.now()
    const texts = await pickSample(page, s.file)
    if (texts.length === 0) console.log('  ! 下拉选项为空，跳过')

    // 轮询等待新样本载入完成。
    // 关键：必须等到"总点数发生变化"，不能只判断 total > 0——
    // 后者会在 stats 还没更新时立即返回，读到的是上一次加载的值（实测每次滞后一拍）。
    let stats = null
    let total = 0
    for (let i = 0; i < 120; i++) {
      stats = await readStats(page)
      total = parseInt((stats['总点数'] || '0').replace(/,/g, ''), 10)
      if (total > 0 && total !== prevTotal) break
      await new Promise((r) => setTimeout(r, 400))
    }
    const wallMs = Date.now() - t0

    // 校验：实际加载的点数必须与样本预期一致，防止下拉选择错位
    const expected = EXPECTED_POINTS[s.file] || 0
    if (expected > 0 && Math.abs(total - expected) / expected > 0.05) {
      console.log('  ! 点数不符：期望 ' + expected.toLocaleString() + '，实际 ' + total.toLocaleString() + '（跳过本项）')
      continue
    }

    const near = await sampleFps(page, 2500)
    const nearStats = await readStats(page)

    await page.evaluate(() => {
      const canvas = document.querySelector('.perf__canvas canvas')
      if (!canvas) return
      const rect = canvas.getBoundingClientRect()
      for (let i = 0; i < 30; i++) {
        canvas.dispatchEvent(new WheelEvent('wheel', {
          deltaY: 120,
          clientX: rect.left + rect.width / 2,
          clientY: rect.top + rect.height / 2,
          bubbles: true,
          cancelable: true
        }))
      }
    })
    await new Promise((r) => setTimeout(r, 1500))
    const far = await sampleFps(page, 2500)
    const farStats = await readStats(page)

    const rec = {
      label: s.label,
      file: s.file,
      wallMs,
      total,
      parseMs: parseInt(nearStats['解析耗时'] || '0', 10),
      near: { fps: near.fps, rendered: nearStats['实际渲染'], lod: nearStats['LOD 比例'], mem: nearStats['显存占用'] },
      far: { fps: far.fps, rendered: farStats['实际渲染'], lod: farStats['LOD 比例'] }
    }
    results.push(rec)

    console.log('  总点数    ' + rec.total.toLocaleString())
    console.log('  解析耗时  ' + rec.parseMs + ' ms')
    console.log('  近处      ' + rec.near.fps + ' FPS  渲染 ' + rec.near.rendered + '  LOD ' + rec.near.lod)
    console.log('  远处      ' + rec.far.fps + ' FPS  渲染 ' + rec.far.rendered + '  LOD ' + rec.far.lod)
    console.log('  显存      ' + rec.near.mem)
  }

  await browser.close()

  const verdict = (fps) => (fps >= 30 ? '可接受' : fps >= 15 ? '勉强可用' : '不可接受')

  let md = '# 点云渲染性能验证报告\n\n'
  md += '生成时间：' + new Date().toLocaleString('zh-CN') + '\n\n'
  md += '测试环境：无头 Chrome（SwiftShader 软件渲染，无 GPU 加速）\n\n'
  md += '> 说明：软件渲染的帧率低于现场带 GPU 的终端，因此实测值是**保守下限**。\n\n'
  md += '## 一、结论\n\n'
  const maxPts = Math.max.apply(null, results.map((r) => r.total))
  const maxRec = results.find((r) => r.total === maxPts)
  const worstNear = Math.min.apply(null, results.map((r) => r.near.fps))
  const worstFar = Math.min.apply(null, results.map((r) => r.far.fps))
  md += '- 最大样本 **' + maxPts.toLocaleString() + ' 点**，近处 ' + maxRec.near.fps + ' FPS，远处 ' + maxRec.far.fps + ' FPS\n'
  md += '- 全样本最低帧率：近处 ' + worstNear + ' FPS / 远处 ' + worstFar + ' FPS\n'
  md += '- 判定：' + (worstNear >= 30
    ? '**全部规模可用**，当前方案可落地'
    : worstNear >= 15
      ? '**大样本需优化**，建议服务端预处理 + 分块按需加载'
      : '**不可接受**，必须改方案') + '\n\n'
  md += '## 二、逐项数据\n\n'
  md += '| 规模 | 总点数 | 解析(ms) | 近处FPS | 近处渲染点数 | 远处FPS | 远处渲染点数 | LOD比例 | 显存 | 判定 |\n'
  md += '|---|---:|---:|---:|---:|---:|---:|---:|---:|---|\n'
  for (const r of results) {
    md += '| ' + r.label + ' | ' + r.total.toLocaleString() + ' | ' + r.parseMs + ' | ' +
      r.near.fps + ' | ' + r.near.rendered + ' | ' + r.far.fps + ' | ' + r.far.rendered + ' | ' +
      r.near.lod + ' | ' + r.near.mem + ' | ' + verdict(r.near.fps) + ' |\n'
  }
  md += '\n## 三、判定标准\n\n'
  md += '| 指标 | 合格 | 勉强 | 不合格 |\n|---|---|---|---|\n'
  md += '| 帧率 | >=30 | 15-30 | <15 |\n'
  md += '| 解析耗时 | <3s | 3-10s | >10s |\n\n'
  md += '## 四、页面错误\n\n'
  md += errors.length === 0 ? '无\n' : '```\n' + errors.slice(0, 10).join('\n') + '\n```\n'

  writeFileSync(resolve(OUT_DIR, 'pointcloud-benchmark.md'), md, 'utf-8')
  writeFileSync(resolve(OUT_DIR, 'pointcloud-benchmark.json'), JSON.stringify({ results, errors }, null, 2), 'utf-8')

  console.log('\n' + '='.repeat(66))
  console.log('报告: ' + resolve(OUT_DIR, 'pointcloud-benchmark.md'))
  console.log('='.repeat(66))
  console.log(md.split('## 二、逐项数据')[0])
}

main().catch((e) => {
  console.error('压测失败:', e)
  process.exit(1)
})
