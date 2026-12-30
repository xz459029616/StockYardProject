import puppeteer from 'puppeteer-core'

const OUT = 'C:/Users/StevenXu/WorkBuddy/2026-10-12-14-44/outputs'

const b = await puppeteer.launch({
  executablePath: 'C:/Program Files/Google/Chrome/Application/chrome.exe',
  headless: 'new',
  args: ['--no-sandbox', '--no-proxy-server', '--enable-unsafe-swiftshader', '--use-gl=swiftshader']
})

const p = await b.newPage()
await p.setViewport({ width: 1440, height: 900 })

const errs = []
p.on('pageerror', (e) => errs.push(String(e).slice(0, 140)))
p.on('console', (m) => { if (m.type() === 'error') errs.push('CONSOLE: ' + m.text().slice(0, 140)) })

const api = []
p.on('response', (r) => {
  if (r.url().includes('/api/')) {
    api.push(`${r.status()} ${r.url().split('/api/')[1]?.split('?')[0]}`)
  }
})

// 登录
await p.goto('http://127.0.0.1:5173/login', { waitUntil: 'networkidle2', timeout: 60000 })
await new Promise((r) => setTimeout(r, 2000))
const inputs = await p.$$('input.el-input__inner')
await inputs[0].click(); await inputs[0].type('u1001')
await inputs[1].click(); await inputs[1].type('Stock@2026')
for (const btn of await p.$$('button')) {
  const t = await p.evaluate((el) => el.textContent.trim(), btn)
  if (t.includes('登')) { await btn.click(); break }
}
await new Promise((r) => setTimeout(r, 4000))
console.log('登录后 →', p.url())

const pages = [
  ['report', '日报', 'report-new'],
  ['handover', '交接班', 'handover-new'],
  ['workorder', '作业下发', 'workorder-new'],
  ['calibration', '标定', 'calibration-new']
]

for (const [path, name, shot] of pages) {
  await p.goto('http://127.0.0.1:5173/' + path, { waitUntil: 'networkidle2', timeout: 60000 })
  await new Promise((r) => setTimeout(r, 2600))
  const txt = await p.evaluate(() => document.body.innerText.replace(/\s+/g, ' ').slice(0, 260))
  const raw = await p.evaluate(() => document.querySelectorAll('el-table,el-card,el-button,el-input').length)
  console.log(`\n【${name}】未解析标签=${raw}`)
  console.log('  ' + txt)
  await p.screenshot({ path: `${OUT}/page-${shot}.png` })
}

console.log('\n接口调用:', api.join(', '))
console.log('页面错误:', errs.length ? errs.slice(0, 3) : '无')
await b.close()
