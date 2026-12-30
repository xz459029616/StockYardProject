#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""核心业务链路端到端验证：登录 → 读 → 写 → 校验"""
import json, urllib.request, urllib.error

B = 'http://127.0.0.1:5000'
op = urllib.request.build_opener(urllib.request.ProxyHandler({}))


def req(m, p, body=None, token=None):
    h = {'Content-Type': 'application/json'}
    if token:
        h['Authorization'] = 'Bearer ' + token
    d = json.dumps(body).encode() if body is not None else None
    r = urllib.request.Request(B + p, data=d, headers=h, method=m)
    try:
        x = op.open(r, timeout=30)
        return x.status, x.read().decode('utf-8', 'ignore')
    except urllib.error.HTTPError as e:
        return e.code, e.read().decode('utf-8', 'ignore')
    except Exception as e:
        return 0, str(e)[:120]


def J(b):
    try:
        return json.loads(b)
    except Exception:
        return {}


ok = 0
fail = 0


def check(label, cond, detail=''):
    global ok, fail
    if cond:
        ok += 1
        print(f'  ✓ {label}  {detail}')
    else:
        fail += 1
        print(f'  ✗ {label}  {detail}')


print('=' * 62)
print('核心业务链路验证')
print('=' * 62)

# 1) 登录
s, b = req('POST', '/api/auth/login', {'userName': 'u1003', 'password': 'Stock@2026'})
d = J(b).get('data', {})
tok = d.get('token', '')
check('登录（标定岗位 u1003）', s == 200 and bool(tok),
      f"{d.get('user', {}).get('realName')} / {d.get('user', {}).get('roleName')}")

# 2) 认证保护：无 token 应 401
s, _ = req('GET', '/api/stockpile')
check('未带令牌访问被拒', s == 401, f'HTTP {s}')

# 3) 错误令牌应 401
s, _ = req('GET', '/api/stockpile', token='invalid.token.here')
check('无效令牌被拒', s == 401, f'HTTP {s}')

# 4) 台账查询
s, b = req('GET', '/api/stockpile', token=tok)
piles = J(b).get('data', [])
check('台账查询', s == 200 and len(piles) > 0, f'{len(piles)} 个料堆')

# 5) 标定上报（写）
s, b = req('POST', '/api/calibration',
           {'pileNo': 'A-01', 'volume': 13200.75, 'tonnage': 19500.5,
            'operatorId': 'u1003'}, token=tok)
d = J(b).get('data', {})
ver = d.get('versionNo', '')
check('标定上报（写入）', s == 200 and bool(ver), f'版本 {ver}')

# 6) 台账已更新（读回验证写入）
s, b = req('GET', '/api/stockpile?pileNo=A-01', token=tok)
rows = J(b).get('data', [])
hit = [p for p in rows if p.get('pileNo') == 'A-01']
new_vol = hit[0].get('volume') if hit else None
check('台账读回新值', bool(hit) and abs((new_vol or 0) - 13200.75) < 0.01,
      f'体积 {new_vol} m³，版本 {hit[0].get("calibVer") if hit else "-"}')

# 7) 标定流水只增不改
s, b = req('GET', '/api/calibration?pileNo=A-01', token=tok)
hist = J(b).get('data', {})
items = hist.get('items', []) if isinstance(hist, dict) else []
check('标定流水可查（只增不改）', s == 200 and len(items) >= 2,
      f'{len(items)} 条历史记录')

# 8) 版本号唯一性：同一堆重复标定应生成新版本
s, b = req('POST', '/api/calibration',
           {'pileNo': 'A-01', 'volume': 13300.0, 'tonnage': 19600.0,
            'operatorId': 'u1003'}, token=tok)
ver2 = J(b).get('data', {}).get('versionNo', '')
check('重复标定生成新版本号', s == 200 and ver2 and ver2 != ver,
      f'{ver} → {ver2}')

# 9) 防混料裁决（余料超阈值应拦截）
s, b = req('POST', '/api/mixcheck/switch',
           {'batchNo': 'B01', 'hopperWeight': 1300, 'beltQty': 1000}, token=tok)
d = J(b).get('data', {})
check('防混料：余料 300kg 拦截', s == 200 and d.get('allowed') is False,
      f'余料 {d.get("residueQty")}kg > 阈值 {d.get("threshold")}kg')

# 10) 防混料裁决（余料达标应放行）
s, b = req('POST', '/api/mixcheck/switch',
           {'batchNo': 'B02', 'hopperWeight': 1050, 'beltQty': 1000}, token=tok)
d = J(b).get('data', {})
check('防混料：余料 50kg 放行', s == 200 and d.get('allowed') is True,
      f'余料 {d.get("residueQty")}kg ≤ 阈值 {d.get("threshold")}kg')

# 11) 物料预警
s, b = req('GET', '/api/alert/material', token=tok)
alerts = J(b).get('data', [])
check('物料预警计算', s == 200 and len(alerts) > 0, f'{len(alerts)} 条预警')

# 12) 参数模板（增删改查）
s, b = req('GET', '/api/paramtemplate', token=tok)
tpl = J(b).get('data', {})
tpl_items = tpl.get('items', []) if isinstance(tpl, dict) else (tpl if isinstance(tpl, list) else [])
check('参数模板查询', s == 200, f'{len(tpl_items)} 条模板')

# 13) 作业指令列表
s, b = req('GET', '/api/workorder?page=1&pageSize=10', token=tok)
wo = J(b).get('data', {})
wo_items = wo.get('items', []) if isinstance(wo, dict) else []
check('作业指令查询', s == 200, f'{len(wo_items)} 条作业单')

# 14) 双库对比
s, b = req('GET', '/api/compare?page=1&pageSize=10', token=tok)
cmp_ = J(b).get('data', {})
cmp_items = cmp_.get('items', []) if isinstance(cmp_, dict) else []
check('双库对比查询', s == 200, f'{len(cmp_items)} 条对比记录')

# 15) 交接班
s, b = req('POST', '/api/handover',
           {'shiftFrom': 'Day', 'shiftTo': 'Night', 'receiverBy': 'u1002',
            'pendingItemsJson': '["未闭环料单 1 项"]'}, token=tok)
check('交接班提交（写入）', s == 200, f'HTTP {s}')

print()
print('=' * 62)
print(f'结果：{ok} 项通过，{fail} 项失败')
print('=' * 62)
raise SystemExit(1 if fail else 0)
