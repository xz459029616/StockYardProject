import puppeteer from 'puppeteer-core'
const b = await puppeteer.launch({
  executablePath: 'C:/Program Files/Google/Chrome/Application/chrome.exe',
  headless: 'new', args: ['--no-sandbox','--enable-unsafe-swiftshader','--use-gl=swiftshader']
})
const p = await b.newPage()
await p.goto(process.argv[2] + '/performance', {waitUntil:'networkidle2', timeout:90000})
await new Promise(r=>setTimeout(r,4000))
const src = await p.evaluate(()=>{
  const v = window.__pointCloudViewer
  const m = v.points.material
  // 触发 onBeforeCompile 拿到底层 shader 源码
  let captured = null
  const orig = m.onBeforeCompile
  m.onBeforeCompile = (sh, r) => { orig.call(m, sh, r); captured = sh.vertexShader }
  m.needsUpdate = true
  return new Promise(res => setTimeout(()=>res(captured), 1500))
})
if (!src) { console.log('未捕获到 shader'); process.exit(0) }
const i = src.indexOf('gl_PointSize')
console.log('--- gl_PointSize 附近源码 ---')
console.log(JSON.stringify(src.slice(Math.max(0,i-120), i+260)))
