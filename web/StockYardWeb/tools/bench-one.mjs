import puppeteer from 'puppeteer-core'
const BASE = process.argv[2]
const FILE = process.argv[3]
const LABEL = process.argv[4]
const b = await puppeteer.launch({
  executablePath: 'C:/Program Files/Google/Chrome/Application/chrome.exe',
  headless: 'new',
  args: ['--no-sandbox','--enable-unsafe-swiftshader','--use-gl=swiftshader','--js-flags=--max-old-space-size=4096']
})
const p = await b.newPage()
await p.setViewport({width:1600,height:900})
await p.goto(BASE + '/performance', {waitUntil:'networkidle2', timeout:90000})
await new Promise(r=>setTimeout(r,3500))
const prev = await p.evaluate(()=>{
  const r={};document.querySelectorAll('.perf__table tr').forEach(tr=>{const t=tr.querySelectorAll('td');if(t.length===2)r[t[0].textContent.trim()]=t[1].textContent.trim()});return r})
const prevTotal = parseInt((prev['总点数']||'0').replace(/,/g,''),10)
// 选择样本（按文本匹配）
await p.click('.perf__toolbar .el-select')
await new Promise(r=>setTimeout(r,700))
const opts = await p.$$('.el-select-dropdown__item')
for (const o of opts) {
  const t = await p.evaluate(el=>el.textContent.trim(), o)
  if (t === LABEL) { await o.click(); break }
}
await new Promise(r=>setTimeout(r,500))
// 等点数变化
let st=prev, total=prevTotal
for (let i=0;i<150;i++){
  st = await p.evaluate(()=>{
    const r={};document.querySelectorAll('.perf__table tr').forEach(tr=>{const t=tr.querySelectorAll('td');if(t.length===2)r[t[0].textContent.trim()]=t[1].textContent.trim()});return r})
  total = parseInt((st['总点数']||'0').replace(/,/g,''),10)
  if (total !== prevTotal && total > 0) break
  await new Promise(r=>setTimeout(r,400))
}
// 预热：等着色器编译与 GPU buffer 上传完成后再采样。
// 不预热会测出"假低帧率"：binary 格式解析快（660ms），刚解析完立刻采样时
// 着色器还在编译，测出 2 FPS；等预热完成同样是 60 FPS。
await new Promise(r=>setTimeout(r,3000))
// 采样帧率
const fps = await p.evaluate(async ()=>new Promise(res=>{
  let f=0; const t0=performance.now()
  function tick(){ f++; performance.now()-t0<2500 ? requestAnimationFrame(tick) : res(Math.round(f/((performance.now()-t0)/1000))) }
  requestAnimationFrame(tick)
}))
const near = {...st}
// 拉远
await p.evaluate(()=>{
  const c=document.querySelector('.perf__canvas canvas'); if(!c) return
  const r=c.getBoundingClientRect()
  for(let i=0;i<30;i++) c.dispatchEvent(new WheelEvent('wheel',{deltaY:120,clientX:r.left+r.width/2,clientY:r.top+r.height/2,bubbles:true,cancelable:true}))
})
await new Promise(r=>setTimeout(r,1500))
await new Promise(r=>setTimeout(r,2000))
const farFps = await p.evaluate(async ()=>new Promise(res=>{
  let f=0; const t0=performance.now()
  function tick(){ f++; performance.now()-t0<2500 ? requestAnimationFrame(tick) : res(Math.round(f/((performance.now()-t0)/1000))) }
  requestAnimationFrame(tick)
}))
const far = await p.evaluate(()=>{
  const r={};document.querySelectorAll('.perf__table tr').forEach(tr=>{const t=tr.querySelectorAll('td');if(t.length===2)r[t[0].textContent.trim()]=t[1].textContent.trim()});return r})
console.log(JSON.stringify({file:FILE,label:LABEL,total,parseMs:near['解析耗时'],nearFps:fps,nearRendered:near['实际渲染'],nearLod:near['LOD 比例'],mem:near['显存占用'],farFps,farRendered:far['实际渲染'],farLod:far['LOD 比例']}))
await b.close()
