import puppeteer from 'puppeteer-core'
const b = await puppeteer.launch({
  executablePath: 'C:/Program Files/Google/Chrome/Application/chrome.exe',
  headless: 'new',
  args: ['--no-sandbox','--enable-unsafe-swiftshader','--use-gl=swiftshader']
})
const p = await b.newPage()
await p.setViewport({width:1600,height:900})
const logs=[]
p.on('console', m=>logs.push(m.type()+': '+m.text().slice(0,160)))
p.on('pageerror', e=>logs.push('PAGEERROR: '+String(e).slice(0,200)))
await p.goto('http://127.0.0.1:4175/performance', {waitUntil:'networkidle2', timeout:60000})
await new Promise(r=>setTimeout(r,4000))
console.log('URL:', p.url())
console.log('BODY:', (await p.evaluate(()=>document.body.innerText)).slice(0,300).replace(/\n+/g,' | '))
console.log('--- console ---')
logs.slice(0,12).forEach(l=>console.log(l))
await b.close()
