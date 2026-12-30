import puppeteer from 'puppeteer-core'
const OUT = 'C:/Users/StevenXu/WorkBuddy/2026-10-12-14-44/outputs'
const b = await puppeteer.launch({
  executablePath: 'C:/Program Files/Google/Chrome/Application/chrome.exe',
  headless: 'new',
  args: ['--no-sandbox','--no-proxy-server','--enable-unsafe-swiftshader','--use-gl=swiftshader']
})
const p = await b.newPage()
await p.setViewport({width:1440,height:900})
await p.goto('http://127.0.0.1:5173/login', {waitUntil:'networkidle2', timeout:60000})
await new Promise(r=>setTimeout(r,2000))
await p.screenshot({path: OUT+'/page-1-login.png'})

const inputs = await p.$$('input.el-input__inner')
await inputs[0].click(); await inputs[0].type('u1001')
await inputs[1].click(); await inputs[1].type('Stock@2026')
for (const btn of await p.$$('button')) {
  const t = await p.evaluate(el=>el.textContent.trim(), btn)
  if (t.includes('登')) { await btn.click(); break }
}
await new Promise(r=>setTimeout(r,4500))
await p.screenshot({path: OUT+'/page-2-dashboard.png'})

for (const [path,name] of [['pile','pile'],['calibration','calibration'],['mixcheck','mixcheck'],['workorder','workorder']]) {
  await p.goto('http://127.0.0.1:5173/'+path, {waitUntil:'networkidle2', timeout:60000})
  await new Promise(r=>setTimeout(r,2200))
  await p.screenshot({path: `${OUT}/page-${name}.png` })
}
console.log('截图完成')
await b.close()
