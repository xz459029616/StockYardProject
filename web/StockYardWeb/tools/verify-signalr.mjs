import puppeteer from 'puppeteer-core'
const b = await puppeteer.launch({
  executablePath: 'C:/Program Files/Google/Chrome/Application/chrome.exe',
  headless: 'new',
  args: ['--no-sandbox','--no-proxy-server']
})
const p = await b.newPage()
await p.setViewport({width:1440,height:900})

// 记录 WebSocket 帧
const wsFrames = []
p.on('response', r => { if (r.url().includes('/hubs/')) console.log('  [hub]', r.status(), r.url().split('/hubs/')[1].slice(0,40)) })

await p.goto('http://127.0.0.1:5173/login', {waitUntil:'networkidle2', timeout:60000})
await new Promise(r=>setTimeout(r,2000))
const inputs = await p.$$('input.el-input__inner')
await inputs[0].click(); await inputs[0].type('u1001')
await inputs[1].click(); await inputs[1].type('Stock@2026')
for (const btn of await p.$$('button')) {
  const t = await p.evaluate(el=>el.textContent.trim(), btn)
  if (t.includes('登')) { await btn.click(); break }
}
await new Promise(r=>setTimeout(r,5000))

// 读页面上的连接状态
const state = await p.evaluate(()=>{
  const txt = document.body.innerText
  const m = txt.match(/实时连接已建立|轮询模式|连接失败|离线/)
  return m ? m[0] : '未找到状态标识'
})
console.log('  看板连接状态:', state)

// 触发一次后端预警推送（标定写入会触发物料预警刷新）
const api = await p.evaluate(async ()=>{
  const t = localStorage.getItem('stockyard_token')
  const r = await fetch('/api/calibration', {
    method:'POST',
    headers:{'Content-Type':'application/json','Authorization':'Bearer '+t},
    body: JSON.stringify({pileNo:'A-02', volume:9000.5, tonnage:13500.0, operatorId:'u1003'})
  })
  return r.status
})
console.log('  触发标定写入:', api)

await new Promise(r=>setTimeout(r,3000))
const after = await p.evaluate(()=>{
  const txt = document.body.innerText
  const m = txt.match(/实时连接已建立|轮询模式|连接失败|离线/)
  return m ? m[0] : '未知'
})
console.log('  推送后状态  :', after)
console.log('  hub 请求    :', wsFrames.length ? wsFrames.join(', ') : '见上方 [hub] 行')
await b.close()
