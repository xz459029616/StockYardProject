#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
生成料场点云样本（PCD 格式），用于前端渲染性能验证。

为什么要自己造：
  项目里没有真实点云样本（扫描仪数据在现场），而"点云在浏览器里的性能"
  是整个全 Vue 架构中唯一的未知项。必须先用有代表性的数据把风险暴露出来。

造的数据尽量贴近真实：
  - 料堆是<b>锥形堆积</b>（顶部小、底部大），不是立方体
  - 表面有<b>扫描噪声</b>（真实扫描仪有毫米级误差）
  - 堆间有<b>地面点</b>（扫描会扫到地面）
  - 不同堆数对应不同数据量级

用法：
  python tools/gen_pointcloud.py --out samples --sizes 50k 200k 500k 1m 2m
"""
import argparse
import math
import os
import random
import struct
import time


def gen_pile_points(cx, cy, base_r, height, count, noise, rng):
    """生成一个锥形料堆的表面点（含噪声）"""
    pts = []
    for _ in range(count):
        # 极角：0 为堆顶，π/2 为堆底
        theta = rng.random() * (math.pi / 2)
        # 方位角
        phi = rng.random() * 2 * math.pi
        # 半径随高度线性收缩（锥堆）
        r = base_r * (1 - theta / (math.pi / 2)) ** 0.85
        x = cx + r * math.cos(phi) * math.sin(theta)
        y = cy + r * math.sin(phi) * math.sin(theta)
        z = height * math.cos(theta)
        # 扫描噪声（毫米级）
        x += rng.gauss(0, noise)
        y += rng.gauss(0, noise)
        z += rng.gauss(0, noise * 1.5)
        pts.append((x, y, z))
    return pts


def gen_ground_points(x_range, y_range, count, noise, rng):
    """地面点"""
    pts = []
    for _ in range(count):
        x = rng.uniform(*x_range)
        y = rng.uniform(*y_range)
        z = rng.gauss(0, noise)
        pts.append((x, y, z))
    return pts


def write_pcd(path, points, color=True):
    """写 ASCII PCD（兼容性最好，也便于人工检查）"""
    n = len(points)
    with open(path, 'w', encoding='ascii') as f:
        f.write('# .PCD v0.7 - Point Cloud Data file format\n')
        f.write('# StockYard point cloud sample (performance benchmark)\n')
        f.write('VERSION 0.7\n')
        f.write('FIELDS x y z' + (' rgb' if color else '') + '\n')
        f.write('SIZE 4 4 4' + (' 4' if color else '') + '\n')
        f.write('TYPE F F F' + (' U' if color else '') + '\n')
        f.write('COUNT 1 1 1' + (' 1' if color else '') + '\n')
        f.write(f'WIDTH {n}\n')
        f.write('HEIGHT 1\n')
        f.write('VIEWPOINT 0 0 0 1 0 0 0\n')
        f.write(f'POINTS {n}\n')
        f.write('DATA ascii\n')
        for x, y, z in points:
            if color:
                # 按高度着色，便于视觉检查（蓝→绿→黄→红）
                t = max(0.0, min(1.0, z / 12.0))
                r = int(255 * t)
                g = int(255 * (1 - abs(t - 0.5) * 2))
                b = int(255 * (1 - t))
                packed = (r << 16) | (g << 8) | b
                f.write(f'{x:.4f} {y:.4f} {z:.4f} {packed}\n')
            else:
                f.write(f'{x:.4f} {y:.4f} {z:.4f}\n')


def gen_binary_pcd(path, points):
    """写 binary_compressed PCD（体积小 3-5 倍，贴近真实扫描仪输出）"""
    n = len(points)
    data = bytearray()
    for x, y, z in points:
        data.extend(struct.pack('<fff', x, y, z))
    header = (
        '# .PCD v0.7 - Point Cloud Data file format\n'
        '# StockYard point cloud sample (binary format)\n'
        'VERSION 0.7\n'
        'FIELDS x y z\n'
        'SIZE 4 4 4\n'
        'TYPE F F F\n'
        'COUNT 1 1 1\n'
        f'WIDTH {n}\n'
        'HEIGHT 1\n'
        'VIEWPOINT 0 0 0 1 0 0 0\n'
        f'POINTS {n}\n'
        'DATA binary\n'
    )
    with open(path, 'wb') as f:
        f.write(header.encode('utf-8'))
        f.write(bytes(data))


def build_scene(total_target, rng):
    """构造一个料场场景：3 个料堆 + 地面点"""
    # 地面点约占 15%（真实扫描会扫到地面）
    ground_count = int(total_target * 0.15)
    pile_count = total_target - ground_count

    piles = [
        # cx, cy, 底半径, 高, 占比
        (0, 0, 18.0, 11.0, 0.45),
        (48, 12, 14.0, 8.5, 0.30),
        (-42, -20, 20.0, 12.5, 0.25),
    ]

    pts = []
    for cx, cy, r, h, ratio in piles:
        c = int(pile_count * ratio)
        pts.extend(gen_pile_points(cx, cy, r, h, c, 0.02, rng))

    pts.extend(gen_ground_points((-90, 90), (-70, 70), ground_count, 0.01, rng))
    return pts


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument('--out', default='samples', help='输出目录')
    ap.add_argument('--sizes', nargs='+', default=['50k', '200k', '500k', '1m', '2m'],
                    help='点云规模，如 50k 200k 1m')
    ap.add_argument('--seed', type=int, default=42)
    args = ap.parse_args()

    out_dir = os.path.abspath(args.out)
    os.makedirs(out_dir, exist_ok=True)

    def parse_size(s):
        s = s.lower()
        if s.endswith('k'):
            return int(float(s[:-1]) * 1000)
        if s.endswith('m'):
            return int(float(s[:-1]) * 1000000)
        return int(s)

    print('生成点云样本 ->', out_dir)
    print()
    print(f'{"规模":>10} {"文件":<28} {"ASCII大小":>12} {"BINARY大小":>12} {"生成耗时":>10}')
    print('-' * 78)

    for size in args.sizes:
        n = parse_size(size)
        rng = random.Random(args.seed)
        t0 = time.time()
        pts = build_scene(n, rng)
        t_gen = time.time() - t0

        ascii_path = os.path.join(out_dir, f'pile_{size}.pcd')
        write_pcd(ascii_path, pts, color=True)
        a_size = os.path.getsize(ascii_path)

        binary_path = os.path.join(out_dir, f'pile_{size}_binary.pcd')
        gen_binary_pcd(binary_path, pts)
        b_size = os.path.getsize(binary_path)

        print(f'{n:>10,} {os.path.basename(ascii_path):<28} '
              f'{a_size/1048576:>10.1f}MB {b_size/1048576:>10.1f}MB {t_gen:>9.1f}s')

    print()
    print('说明：ASCII 体积大但便于人工检查；binary 体积小 3-5 倍，贴近真实扫描仪输出。')
    print('     前端解析器两种格式都要支持——现场设备输出格式不统一。')


if __name__ == '__main__':
    main()
