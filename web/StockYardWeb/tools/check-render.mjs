import puppeteer from 'puppeteer-core'
const b = await puppeteer.launch({
  executablePath: 'C:/Program Files/Google/Chrome/Application/chrome.exe',
  headless: 'new',
  args: ['--no-sandbox','--no-proxy-server','--enable-unsafe-swiftshader','--use-gl=swiftshader']
})
const p = await b.newPage()
await p.setViewport({width:1440,height:900})
await p.goto('http://127.0.0.1:5173/login', {waitUntil:'networkidle2', timeout:60000})
await new Promise(r=>setTimeout(r,3000))
const info = await p.evaluate(()=>({
  realInputs: document.querySelectorAll('input.el-input__inner').length,
  rawTags: document.querySelectorAll('el-input, el-form, el-button').length,
  buttons: document.querySelectorAll('button').length,
  labels: [...document.querySelectorAll('.el-form-item__label')].map(e=>e.textContent.trim())
}))
console.log('  Element Plus 真实输入框:', info.realInputs)
console.log('  未解析的自定义标签  :', info.rawTags)
console.log('  按钮数              :', info.buttons)
console.log('  表单标签            :', JSON.stringify(info.labels))
await p.screenshot({path:'C:/Users/StevenXu/WorkBuddy/2026-10-12-14-44/outputs/login-fixed.png'})
await b.close()
