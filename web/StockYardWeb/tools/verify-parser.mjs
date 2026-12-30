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
await new Promise(r=>setTimeout(r,3000))
// 在页面里直接调用解析器，绕过下拉框
for (const f of ['pile_2m_binary.pcd','pile_2m_binary_cn.pcd','pile_2m.pcd']) {
  const r = await p.evaluate(async (file) => {
    const mod = await import('/assets/' + '')  // 占位，实际用页面内函数
    return null
  }, f)
}
// 改为：抓取网络请求与页面报错
const errors = []
p.on('pageerror', e=>errors.push(String(e)))
console.log('页面加载完成，检查样本可达性：')
for (const f of ['pile_2m_binary.pcd','pile_2m_binary_cn.pcd','pile_2m.pcd']) {
  const resp = await p.evaluate(async (file) => {
    const r = await fetch('/samples/' + file, {method:'HEAD'})
    return r.status + ' ' + (r.headers.get('content-length')||'?')
  }, f)
  console.log('  ' + f + ' -> ' + resp)
}
await b.close()
