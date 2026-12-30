import puppeteer from 'puppeteer-core'
const b = await puppeteer.launch({
  executablePath: 'C:/Program Files/Google/Chrome/Application/chrome.exe',
  headless: 'new',
  args: ['--no-sandbox','--no-proxy-server','--enable-unsafe-swiftshader','--use-gl=swiftshader']
})
const p = await b.newPage()
await p.setViewport({width:1440,height:900})
await p.goto(process.argv[2], {waitUntil:'networkidle2', timeout:60000})
await new Promise(r=>setTimeout(r,3000))
await p.screenshot({path: process.argv[3], fullPage: false})
const info = await p.evaluate(()=>({
  inputs: document.querySelectorAll('input').length,
  elInputs: document.querySelectorAll('.el-input__inner').length,
  buttons: document.querySelectorAll('button').length,
  html: (document.querySelector('.login')||document.querySelector('#app')).innerHTML.slice(0,600)
}))
console.log(JSON.stringify(info, null, 1))
await b.close()
