import puppeteer from 'puppeteer-core'
const b = await puppeteer.launch({
  executablePath: 'C:/Program Files/Google/Chrome/Application/chrome.exe',
  headless: 'new',
  args: ['--no-sandbox','--no-proxy-server']
})
const p = await b.newPage()
await p.setViewport({width:1440,height:900})

// 记录所有 XHR
p.on('response', async (r) => {
  const u = r.url()
  if (u.includes('/api/')) {
    let body = ''
    try { body = (await r.text()).slice(0,220) } catch {}
    console.log(`  [${r.status()}] ${u.replace('http://127.0.0.1:5173','')}  ${body}`)
  }
})
p.on('console', m => { if(m.type()==='error') console.log('  CONSOLE-ERR:', m.text().slice(0,160)) })
p.on('pageerror', e => console.log('  PAGE-ERR:', String(e).slice(0,160)))

await p.goto('http://127.0.0.1:5173/login', {waitUntil:'networkidle2', timeout:60000})
await new Promise(r=>setTimeout(r,2000))

// 列出输入框
const meta = await p.$$eval('input', els => els.map((e,i)=>({i, type:e.type, ph:e.placeholder, name:e.name})))
console.log('输入框:', JSON.stringify(meta))

const inputs = await p.$$('input')
await inputs[0].type('u1001')
await inputs[1].type('Stock@2026')
console.log('\n提交登录:')
await p.keyboard.press('Enter')
await new Promise(r=>setTimeout(r,4000))
console.log('当前 URL:', p.url())
const ls = await p.evaluate(()=>Object.keys(localStorage).map(k=>k+'='+String(localStorage.getItem(k)).slice(0,40)))
console.log('localStorage:', ls)
await b.close()
