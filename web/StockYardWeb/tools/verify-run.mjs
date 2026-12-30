import puppeteer from 'puppeteer-core'
const b = await puppeteer.launch({
  executablePath: 'C:/Program Files/Google/Chrome/Application/chrome.exe',
  headless: 'new',
  args: ['--no-sandbox','--enable-unsafe-swiftshader','--use-gl=swiftshader','--no-proxy-server']
})
const p = await b.newPage()
await p.setViewport({width:1440,height:900})
const errs=[]; p.on('pageerror',e=>errs.push(String(e).slice(0,120)))
p.on('console',m=>{ if(m.type()==='error') errs.push('CONSOLE: '+m.text().slice(0,120)) })

// 走 127.0.0.1，验证用户最可能用的地址
await p.goto('http://127.0.0.1:5173/', {waitUntil:'networkidle2', timeout:60000})
await new Promise(r=>setTimeout(r,2500))
console.log('① 打开首页 →', p.url())
console.log('   标题:', await p.title())

// 登录
const inputs = await p.$$('input')
if (inputs.length >= 2) {
  await inputs[0].type('u1001')
  await inputs[1].type('Stock@2026')
  const btns = await p.$$('button')
  for (const btn of btns) {
    const t = await p.evaluate(el=>el.textContent.trim(), btn)
    if (t.includes('登')) { await btn.click(); break }
  }
  await new Promise(r=>setTimeout(r,3500))
  console.log('② 登录后 →', p.url())
}

// 访问看板
await p.goto('http://127.0.0.1:5173/dashboard', {waitUntil:'networkidle2', timeout:60000})
await new Promise(r=>setTimeout(r,3000))
const body = await p.evaluate(()=>document.body.innerText.slice(0,260).replace(/\n+/g,' | '))
console.log('③ 看板内容 →', body)
console.log()
console.log('页面错误:', errs.length ? errs.slice(0,3) : '无')
await b.close()
