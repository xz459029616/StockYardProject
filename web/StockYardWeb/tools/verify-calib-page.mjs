import puppeteer from 'puppeteer-core'
const b = await puppeteer.launch({
  executablePath: 'C:/Program Files/Google/Chrome/Application/chrome.exe',
  headless: 'new', args: ['--no-sandbox','--enable-unsafe-swiftshader','--use-gl=swiftshader']
})
const p = await b.newPage()
await p.setViewport({width:1600,height:900})
const errs=[]; p.on('pageerror',e=>errs.push(String(e).slice(0,140)))
// 标定页需要登录，先注入 token 绕过（开发验证用）
await p.goto(process.argv[2] + '/login', {waitUntil:'networkidle2', timeout:90000})
await p.evaluate(()=>{ localStorage.setItem('stockyard_token','dev-bypass'); localStorage.setItem('stockyard_user', JSON.stringify({id:1,userName:'u1003',realName:'标定员',role:3,roleName:'标定操作员',roles:['Operator']})) })
await p.goto(process.argv[2] + '/calibration', {waitUntil:'networkidle2', timeout:90000})
await new Promise(r=>setTimeout(r,2500))
// 点击"载入样例点云"
const clicked = await p.evaluate(()=>{
  const btns=[...document.querySelectorAll('button')]
  const t=btns.find(b=>b.textContent.includes('载入样例点云'))
  if(t){ t.click(); return true } return false
})
console.log('点击载入样例点云:', clicked)
await new Promise(r=>setTimeout(r,6000))
const info = await p.evaluate(()=>({
  hasCanvas: !!document.querySelector('.calibration__canvas canvas'),
  text: document.querySelector('.calibration__canvas')?.innerText?.slice(0,120),
  overlay: !!document.querySelector('.calibration__canvas-overlay')
}))
console.log('画布存在:', info.hasCanvas)
console.log('区域文本:', info.text?.replace(/\n+/g,' | '))
console.log('仍有遮罩:', info.overlay)
console.log('页面错误:', errs.length ? errs.slice(0,3) : '无')
await b.close()
