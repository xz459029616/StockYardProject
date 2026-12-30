import puppeteer from 'puppeteer-core'
const b = await puppeteer.launch({
  executablePath: 'C:/Program Files/Google/Chrome/Application/chrome.exe',
  headless: 'new',
  args: ['--no-sandbox','--enable-unsafe-swiftshader','--use-gl=swiftshader']
})
const p = await b.newPage()
await p.setViewport({width:1600,height:900})
await p.goto('http://127.0.0.1:4175/performance', {waitUntil:'networkidle2', timeout:60000})
await new Promise(r=>setTimeout(r,3000))
// 列出下拉选项文本与顺序
await p.click('.perf__toolbar .el-select')
await new Promise(r=>setTimeout(r,600))
const opts = await p.$$eval('.el-select-dropdown__item', els=>els.map(e=>e.textContent.trim()))
console.log('下拉选项:', JSON.stringify(opts))
await p.keyboard.press('Escape')
// 逐个选择并读实际点数
for (let i=0;i<opts.length;i++){
  await p.click('.perf__toolbar .el-select')
  await new Promise(r=>setTimeout(r,500))
  const o = await p.$$('.el-select-dropdown__item')
  if(o[i]) await o[i].click()
  await new Promise(r=>setTimeout(r,2500))
  const s = await p.evaluate(()=>{
    const r={};document.querySelectorAll('.perf__table tr').forEach(tr=>{const t=tr.querySelectorAll('td');if(t.length===2)r[t[0].textContent.trim()]=t[1].textContent.trim()});return r})
  console.log(`选项${i} ${opts[i]} -> 总点数 ${s['总点数']} 解析 ${s['解析耗时']} LOD ${s['LOD 比例']} 渲染 ${s['实际渲染']}`)
}
await b.close()
