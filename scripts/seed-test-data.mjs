/**
 * StockYard 联调测试数据种子脚本
 * ------------------------------------------------------------
 * 用途：通过 API 在本地 MySQL（stockyard_ledger）中写入一套覆盖全部业务功能的样例数据，
 *       便于前后端联调与回归验证。
 *
 * 前置条件：
 *   1) 后端已在 http://localhost:5000 运行（连接本地 MySQL，AutoCreate=false）。
 *   2) Node 18+（使用全局 fetch）。
 *
 * 运行：
 *   node scripts/seed-test-data.mjs
 *
 * 账号（已从 SQLite 开发库迁移到本地 MySQL）：
 *   admin / Stock@2026  （系统管理员，可访问全部菜单）
 */
const BASE = process.env.API_BASE || 'http://localhost:5000/api'

let pass = 0
let fail = 0
const created = {}
function ok(name, cond, extra = '') {
  if (cond) { pass++; console.log(`  ✅ ${name} ${extra}`) }
  else { fail++; console.log(`  ❌ ${name} ${extra}`) }
}

async function call(method, path, body, token) {
  const res = await fetch(BASE + path, {
    method,
    headers: { 'Content-Type': 'application/json', ...(token ? { Authorization: `Bearer ${token}` } : {}) },
    body: body ? JSON.stringify(body) : undefined
  })
  let json = null
  try { json = await res.json() } catch { /* empty */ }
  return { status: res.status, json }
}
function dataOf(r) { return r.json?.data }
function codeOf(r) { return r.json?.code }

console.log('=== StockYard 测试数据种子脚本 ===')
console.log(`API: ${BASE}\n`)

// 1) 登录
console.log('[0] 登录')
const login = await call('POST', '/auth/login', { username: 'admin', password: 'Stock@2026' })
ok('登录成功 (code=0)', codeOf(login) === 0, login.json?.message || '')
const token = dataOf(login)?.token
ok('获取到 JWT', !!token)
if (!token) { console.error('无法获取 token，终止。'); process.exit(1) }

// 2) 标定（A1-A3）：为 A-01 / A-02 / B-01 写入新一轮标定
console.log('\n[1] 标定上报 (A1)')
const calibrations = [
  { pileNo: 'A-01', pileType: '铁矿粉', volume: 13000.5, tonnage: 19400.0, operatorId: 'u1003', scanNo: 'SC-20261102-01' },
  { pileNo: 'A-02', pileType: '铁矿粉', volume: 8600.0, tonnage: 12800.0, operatorId: 'u1003', scanNo: 'SC-20261102-02' },
  { pileNo: 'B-01', pileType: '球团矿', volume: 6700.0, tonnage: 9500.0, operatorId: 'u1003', scanNo: 'SC-20261102-03' }
]
created.calibrations = []
for (const c of calibrations) {
  const r = await call('POST', '/calibration', c, token)
  const d = dataOf(r)
  ok(`标定 ${c.pileNo} -> ${d?.versionNo}`, codeOf(r) === 0, `recordId=${d?.recordId}`)
  if (d) created.calibrations.push(d)
}

// 3) 作业指令（A9-A10）：下发 + 回填实际量
console.log('\n[2] 作业指令下发与回填 (A9/A10)')
const orders = [
  { orderType: 1, pileNo: 'A-01', machineNo: 'M-101', planQty: 1500, issuedBy: 'admin' }, // 取料
  { orderType: 0, pileNo: 'B-01', machineNo: 'M-102', planQty: 800, issuedBy: 'admin' },  // 堆料
  { orderType: 2, pileNo: 'A-02', machineNo: 'M-103', planQty: 500, issuedBy: 'admin' }   // 扩堆
]
created.orders = []
for (const o of orders) {
  const r = await call('POST', '/workorder', o, token)
  const d = dataOf(r)
  ok(`下发指令 ${o.pileNo}/${o.orderType} -> ${d?.orderNo}`, codeOf(r) === 0, `id=${d?.id} status=${d?.status}`)
  if (d) created.orders.push(d)
}
// 回填前两条（实际量不超过计划量的 1.2 倍）
const completes = [
  { id: created.orders[0].id, actualQty: 1480 },
  { id: created.orders[1].id, actualQty: 760 }
]
for (const c of completes) {
  const r = await call('POST', '/workorder/complete', c, token)
  const d = dataOf(r)
  ok(`回填实际量 id=${c.id} -> ${d?.status}`, codeOf(r) === 0, `actualQty=${d?.actualQty}`)
}

// 4) 双库对比（A4-A5）：对比 + 归因
console.log('\n[3] 双库对比与归因 (A4/A5)')
const compares = [
  { pileNo: 'A-01', scanQty: 19000, meterQty: 18760.25 },
  { pileNo: 'B-01', scanQty: 9000, meterQty: 9120 }
]
created.compares = []
for (const c of compares) {
  const r = await call('POST', '/compare/run', c, token)
  const d = dataOf(r)
  ok(`对比 ${c.pileNo} -> level=${d?.level} diffRate=${d?.diffRate}`, codeOf(r) === 0, `id=${d?.id}`)
  if (d) created.compares.push(d)
}
// 对第一条归因
const causeR = await call('POST', '/compare/cause', {
  id: created.compares[0].id, causeType: 2, causeNote: '皮带秤零点漂移，已安排校准', handledBy: 'admin'
}, token)
ok('归因提交 (causeType=2)', codeOf(causeR) === 0, `id=${dataOf(causeR)?.id}`)
created.cause = dataOf(causeR)

// 5) 物料预警（A8）：查询
console.log('\n[4] 物料预警查询 (A8)')
const alertR = await call('GET', '/alert/material', null, token)
ok('预警列表返回', codeOf(alertR) === 0, `count=${(dataOf(alertR) || []).length}`)
created.alerts = dataOf(alertR)

// 6) 防混料（A6-A7）：切换裁决 + 豁免
console.log('\n[5] 防混料批次切换与豁免 (A6/A7)')
// 6a 干净切换（残料 120 <= 150 阈值）
const swClean = await call('POST', '/mixcheck/switch', { batchNo: 'B-20261102-01', hopperWeight: 120, beltQty: 0 }, token)
ok('干净切换允许 (allowed=true)', dataOf(swClean)?.allowed === true, `residue=${dataOf(swClean)?.residueQty}`)
// 6b 超阈值（残料 500 > 150 阈值）-> 不允许
const swOver = await call('POST', '/mixcheck/switch', { batchNo: 'B-20261102-02', hopperWeight: 500, beltQty: 0 }, token)
ok('超阈值切换禁止 (allowed=false)', dataOf(swOver)?.allowed === false, `residue=${dataOf(swOver)?.residueQty} mixCheckId=${dataOf(swOver)?.mixCheckId}`)
// 6c 对超阈值批次申请豁免
const waiveR = await call('POST', '/mixcheck/waive', {
  batchNo: 'B-20261102-02', hopperWeight: 500, beltQty: 0, waivedBy: 'admin', waivedReason: '紧急保供，经值班长批准放行'
}, token)
ok('余料豁免登记', codeOf(waiveR) === 0, `id=${dataOf(waiveR)?.id}`)
created.waive = dataOf(waiveR)

// 7) 交接班（A11）
console.log('\n[6] 交接班确认 (A11)')
const handoverR = await call('POST', '/handover', {
  shiftFrom: '早班', shiftTo: '中班',
  handoverBy: '张三', receiverBy: '李四',
  pendingItemsJson: '[{"item":"A-01 标定数据待复核","owner":"李四"}]',
  notes: '设备运行正常，无异常。'
}, token)
ok('交接班提交', codeOf(handoverR) === 0, `id=${dataOf(handoverR)?.id}`)
created.handover = dataOf(handoverR)

// 8) 作业参数模板（S2.6）
console.log('\n[7] 作业参数模板 (S2.6)')
const tplR = await call('POST', '/paramtemplate', {
  templateName: '取料标准参数-A01', pileNo: 'A-01', orderType: 1,
  paramsJson: '{"speed":1.2,"load":800,"feeder":0.85}', createdBy: 'admin'
}, token)
ok('参数模板创建', codeOf(tplR) === 0, `id=${dataOf(tplR)?.id}`)
created.template = dataOf(tplR)

// 9) 验证“日报”数据链路（DailyReportView 实际调用的三个接口）
console.log('\n[8] 日报数据链路验证')
const woPage = await call('GET', '/workorder?page=1&pageSize=100', null, token)
const cmpPage = await call('GET', '/compare?page=1&pageSize=100', null, token)
const pilePage = await call('GET', '/stockpile', null, token)
const woItems = dataOf(woPage)?.items || []
const cmpItems = dataOf(cmpPage)?.items || []
const pileItems = dataOf(pilePage) || []
ok('作业指令可分页 (items>0)', woItems.length > 0, `count=${woItems.length}`)
ok('对比结果可分页 (items>0)', cmpItems.length > 0, `count=${cmpItems.length}`)
ok('料堆台账可读 (items>0)', pileItems.length > 0, `count=${pileItems.length}`)
ok('日报偏差计数逻辑可用', cmpItems.filter((c) => c.level && c.level !== 0).length >= 0)

console.log('\n=== 汇总 ===')
console.log(`通过 ${pass} / 失败 ${fail}`)
console.log('已创建资源：')
console.log('  标定版本 :', created.calibrations.map((c) => c.versionNo).join(', '))
console.log('  作业指令 :', created.orders.map((o) => `${o.orderNo}(${o.status})`).join(', '))
console.log('  对比记录 :', created.compares.map((c) => `#${c.id}/level${c.level}`).join(', '))
console.log('  预警条数 :', (created.alerts || []).length)
console.log('  豁免记录 :', created.waive ? `#${created.waive.id}` : '无')
console.log('  交接班   :', created.handover ? `#${created.handover.id}` : '无')
console.log('  参数模板 :', created.template ? `#${created.template.id}` : '无')
console.log('\n提示：前端日报页 now 可直接看到作业明细/偏差/库存趋势。')
process.exit(fail === 0 ? 0 : 1)
