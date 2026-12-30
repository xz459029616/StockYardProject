import puppeteer from 'puppeteer-core'
const BASE = process.argv[2], LABEL = process.argv[3]
const b = await puppeteer.launch({
  executablePath: 'C:/Program Files/Google/Chrome/Application/chrome.exe',
  headless: 'new',
  args: ['--no-sandbox','--enable-unsafe-swiftshader','--use-gl=swiftshader']
})
const p = await b.newPage()
await p.setViewport({width:1600,height:900})
await p.goto(BASE + '/performance', {waitUntil:'networkidle2', timeout:90000})
await new Promise(r=>setTimeout(r,3500))
await p.click('.perf__toolbar .el-select')
await new Promise(r=>setTimeout(r,700))
const opts = await p.$$('.el-select-dropdown__item')
for (const o of opts) { const t=await p.evaluate(el=>el.textContent.trim(),o); if(t===LABEL){await o.click();break} }
await new Promise(r=>setTimeout(r,1000))
console.log('连续采样（每 2s 一段，每段 2s）：')
for (let i=0;i<6;i++){
  const fps = await p.evaluate(async ()=>new Promise(res=>{
    let f=0; const t0=performance.now()
    function tick(){ f++; performance.now()-t0<2000 ? requestAnimationFrame(tick) : res(Math.round(f/((performance.now()-t0)/1000))) }
    requestAnimationFrame(tick)
  }))
  const d = await p.evaluate(()=>{
    const v=window.__pointCloudViewer
    const s=v?v.getStats():{}
    const g=v?v.getDiagnostics():{}
    return {rendered:s.renderedPoints, total:s.totalPoints, lod:s.lodRatio, calls:g.rendererInfo?.calls, pts:g.rendererInfo?.points}
  })
  console.log(`  第${i+1}段: ${fps} FPS  渲染${d.rendered} 总数${d.total} LOD${(d.lod*100).toFixed(1)}% calls${d.calls} pts${d.pts}`)
}
await b.close()
