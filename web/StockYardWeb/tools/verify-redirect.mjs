import puppeteer from 'puppeteer-core'
const b = await puppeteer.launch({
  executablePath: 'C:/Program Files/Google/Chrome/Application/chrome.exe',
  headless: 'new',
  args: ['--no-sandbox','--no-proxy-server']
})
const p = await b.newPage()
await p.setViewport({width:1440,height:900})
p.on('pageerror', e=>console.log('  PAGE-ERR:', String(e).slice(0,200)))
p.on('console', m=>{ if(m.type()==='error') console.log('  CONSOLE-ERR:', m.text().slice(0,200)) })
await p.evaluateOnNewDocument(() => {
  window.__rejections = []
  window.addEventListener('unhandledrejection', e => {
    window.__rejections.push(String(e.reason && e.reason.message || e.reason).slice(0,200))
  })
})
await p.goto('http://127.0.0.1:5173/login', {waitUntil:'networkidle2', timeout:60000})
await new Promise(r=>setTimeout(r,2000))
const inputs = await p.$$('input.el-input__inner')
await inputs[0].click(); await inputs[0].type('u1001')
await inputs[1].click(); await inputs[1].type('Stock@2026')
const btns = await p.$$('button')
for (const btn of btns) {
  const t = await p.evaluate(el=>el.textContent.trim(), btn)
  if (t.includes('登')) { await btn.click(); break }
}
for (const wait of [1000, 2000, 3000]) {
  await new Promise(r=>setTimeout(r,wait))
  console.log(`  ${wait}ms 后 URL =`, p.url())
}
const rej = await p.evaluate(()=>window.__rejections)
console.log('  未处理的 Promise 拒绝:', rej.length ? rej : '无')
const msg = await p.evaluate(()=>document.body.innerText.slice(0,150).replace(/\n+/g,' | '))
console.log('  页面文本:', msg)
await b.close()
