#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
校验前后端 API 契约一致性 —— 以运行时 Swagger 为准。
比静态解析源码可靠：Swagger 是服务器实际暴露的路由，不会因解析规则差异误判。
用法：python tools/check_api_contract.py [后端地址]
"""
import io, os, re, sys, json, urllib.request

ROOT = r'C:\Users\StevenXu\WorkBuddy\2026-10-12-14-44\outputs\StockYardPlatform'
API_DIR = os.path.join(ROOT, 'web', 'StockYardWeb', 'src', 'api')
BASE = sys.argv[1] if len(sys.argv) > 1 else 'http://127.0.0.1:5220'


def load_swagger(base):
    op = urllib.request.build_opener(urllib.request.ProxyHandler({}))
    with op.open(base + '/swagger/v1/swagger.json', timeout=20) as r:
        return json.loads(r.read().decode('utf-8'))


def parse_frontend():
    calls = []
    for fn in sorted(os.listdir(API_DIR)):
        if not fn.endswith('.ts'):
            continue
        text = io.open(os.path.join(API_DIR, fn), encoding='utf-8').read()
        for mm in re.finditer(
            r'\b(get|post|put|del)\s*(?:<[^>]*>)?\s*\(\s*[`\'"]([^`\'"]+)[`\'"]', text):
            verb = {'get': 'GET', 'post': 'POST', 'put': 'PUT', 'del': 'DELETE'}[mm.group(1)]
            calls.append((verb, mm.group(2), fn))
    return calls


def normalize(route):
    """前端路径 → 后端路径形式"""
    route = route.split('?')[0].rstrip('/')
    if not route.startswith('/api'):
        route = '/api' + route
    # 把 ${encodeURIComponent(x)} 与 {id:long} 统一成 {p}
    route = re.sub(r'\$\{[^}]*\}', '{p}', route)
    route = re.sub(r'\{[^}]+\}', '{p}', route)
    return route


def main():
    print('=' * 70)
    print('前后端 API 契约一致性校验（以运行时 Swagger 为准）')
    print('=' * 70)

    try:
        sw = load_swagger(BASE)
    except Exception as e:
        print(f'[X] 无法获取 Swagger：{e}')
        print(f'    请先启动后端：dotnet run --project src/StockYard.Api')
        return 2

    be = set()
    for path, ops in sw.get('paths', {}).items():
        for verb in ops:
            if verb.upper() in ('GET', 'POST', 'PUT', 'DELETE'):
                be.add((verb.upper(), normalize(path)))

    fe = parse_frontend()
    print(f'后端实际路由 {len(be)} 条 / 前端调用 {len(fe)} 处\n')

    missing, used = [], set()
    for verb, route, fn in fe:
        norm = normalize(route)
        key = (verb, norm)
        if key in be:
            used.add(key)
            continue
        # 带参数路径：把后端的 {p} 也当作通配
        hit = any(
            bv == verb and (
                bp == norm or
                (bp.endswith('{p}') and norm.startswith(bp[:-4]))
            )
            for (bv, bp) in be
        )
        if hit:
            used.add(key)
        else:
            missing.append((verb, route, fn))

    print('--- 前端调用了但后端不存在的路径 ---')
    if missing:
        for verb, route, fn in missing:
            print(f'  [缺失] {verb:6} {route:38} ({fn})')
    else:
        print('  无 ✓')

    unused = sorted(be - used)
    print('\n--- 后端提供但前端尚未调用 ---')
    if unused:
        for verb, route in unused:
            print(f'  [未用] {verb:6} {route}')
    else:
        print('  无')

    print('\n' + '=' * 70)
    if missing:
        print(f'结论：✗ {len(missing)} 处不匹配，需修复')
        print('=' * 70)
        return 1
    print('结论：✓ 全部匹配')
    print('=' * 70)
    return 0


if __name__ == '__main__':
    sys.exit(main())
