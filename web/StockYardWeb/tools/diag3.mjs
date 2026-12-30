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
await new Promise(r=>setTimeout(r,3500))
for (const [file,label] of [['pile_2m.pcd','200 万点'],['pile_2m_binary.pcd','200 万点（二进制）']]) {
  await p.click('.perf__toolbar .el-select')
  await new Promise(r=>setTimeout(r,700))
  const opts = await p.$$('.el-select-dropdown__item')
  for (const o of opts) { const t = await p.evaluate(el=>el.textContent.trim(), o); if (t===label){ await o.click(); break } }
  await new Promise(r=>setTimeout(r,4000))
  const d = await p.evaluate(()=>{
    const v = window.__pointCloudViewer
    return v ? v.getDiagnostics() : {err:'no viewer'}
  })
  console.log('\n=== ' + label + ' ===')
  console.log(JSON.stringify(d, null, 1))
}
await b.close()
