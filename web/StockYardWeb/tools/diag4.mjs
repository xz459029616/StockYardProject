import puppeteer from 'puppeteer-core'
const BASE = process.argv[2]
const b = await puppeteer.launch({
  executablePath: 'C:/Program Files/Google/Chrome/Application/chrome.exe',
  headless: 'new',
  args: ['--no-sandbox','--enable-unsafe-swiftshader','--use-gl=swiftshader']
})
const p = await b.newPage()
await p.setViewport({width:1600,height:900})
await p.goto(BASE + '/performance', {waitUntil:'networkidle2', timeout:90000})
await new Promise(r=>setTimeout(r,4000))
const d = await p.evaluate(()=>{
  const v=window.__pointCloudViewer
  return v ? v.getDiagnostics() : {err:'no viewer'}
})
console.log('shaderPatchApplied:', d.shaderPatchApplied)
console.log('maxPointPixels   :', d.maxPointPixels)
console.log('cameraDistance   :', d.cameraDistance)
console.log('drawRange        :', d.drawRange)
// 实测 gl_PointSize 上限是否生效：读渲染器实际用的 program
const probe = await p.evaluate(()=>{
  const v=window.__pointCloudViewer
  const r = v.renderer
  const gl = r.getContext()
  return {
    maxPointSize: gl.getParameter(gl.ALIASED_POINT_SIZE_RANGE),
    viewport: [gl.drawingBufferWidth, gl.drawingBufferHeight]
  }
})
console.log('GL 点尺寸范围    :', JSON.stringify(probe.maxPointSize))
console.log('视口             :', JSON.stringify(probe.viewport))
await b.close()
