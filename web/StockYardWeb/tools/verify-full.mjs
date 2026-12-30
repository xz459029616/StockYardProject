import puppeteer from 'puppeteer-core'
const b = await puppeteer.launch({
  executablePath: 'C:/Program Files/Google/Chrome/Application/chrome.exe',
  headless: 'new',
  args: ['--no-sandbox','--no-proxy-server','--enable-unsafe-swiftshader','--use-gl=swiftshader']
})
const p = await b.newPage()
await p.setViewport({width:1440,height:900})
const errs=[]
p.on('pageerror',e=>errs.push(String(e).slice(0,140)))
p.on('console',m=>{ if(m.type()==='error') errs.push('CONSOLE: '+m.text().slice(0,140)) })

const api = []
p.on('response', r => { if (r.url().includes('/api/')) api.push(`${r.status()} ${r.url().split('/api/')[1]}`) })

// 1) 登录页
await p.goto('http://127.0.0.1:5173/login', {waitUntil:'networkidle2', timeout:60000})
await new Promise(r=>setTimeout(r,2500))
console.log('① 登录页  →', p.url())

// 2) 登录
const inputs = await p.$$('input.el-input__inner')
await inputs[0].click(); await inputs[0].type('u1001')
await inputs[1].click(); await inputs[1].type('Stock@2026')
const btns = await p.$$('button')
for (const btn of btns) {
  const t = await p.evaluate(el=>el.textContent.trim(), btn)
  if (t.includes('登')) { await btn.click(); break }
}
await new Promise(r=>setTimeout(r,4000))
console.log('② 登录后  →', p.url())
console.log('   token 已存:', await p.evaluate(()=>!!localStorage.getItem('stockyard_token')))

// 3) 逐页访问
for (const [path, name] of [['dashboard','看板'],['pile','料堆台账'],['calibration','标定'],['mixcheck','防混料'],['workorder','作业指令'],['compare','双库对比'],['handover','交接班'],['report','日报']]) {
  await p.goto('http://127.0.0.1:5173/'+path, {waitUntil:'networkidle2', timeout:60000})
  await new Promise(r=>setTimeout(r,1800))
  const txt = await p.evaluate(()=>document.body.innerText.replace(/\s+/g,' ').slice(0,70))
  const rawTags = await p.evaluate(()=>document.querySelectorAll('el-table,el-card,el-button,el-input,el-select').length)
  console.log(`③ ${name.padEnd(5)} ${path.padEnd(12)} 未解析标签=${rawTags}  ${txt}`)
}
await p.screenshot({path:'C:/Users/StevenXu/WorkBuddy/2026-10-12-14-44/outputs/dashboard-ok.png'})
console.log()
console.log('接口调用:', api.slice(0,10).join(', '))
console.log('页面错误:', errs.length ? errs.slice(0,3) : '无')
await b.close()
