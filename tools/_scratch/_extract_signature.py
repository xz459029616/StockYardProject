#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
手写签名抠图：去除背景，提取笔迹
思路：
  1. 灰度化
  2. Otsu 自适应阈值分离前景/背景
  3. 形态学处理去噪点
  4. 裁掉空白边，输出透明 PNG
  5. 同时输出白底版与黑字版（便于打印/插入文档）
"""
import os
import numpy as np
from PIL import Image, ImageFilter, ImageOps

SRC = r'C:\Users\StevenXu\Desktop\853d99cfa7b0936170d5c816e3fb6f51.jpg'
OUT_DIR = r'C:\Users\StevenXu\WorkBuddy\2026-10-12-14-44\outputs'
os.makedirs(OUT_DIR, exist_ok=True)

BASE = '签名抠图'


def otsu_threshold(gray):
    """Otsu 自动阈值"""
    hist, _ = np.histogram(gray, bins=256, range=(0, 256))
    total = gray.size
    sum_all = np.dot(np.arange(256), hist)
    sum_b = 0.0
    w_b = 0
    best_var = -1.0
    thr = 128
    for t in range(256):
        w_b += hist[t]
        if w_b == 0:
            continue
        w_f = total - w_b
        if w_f == 0:
            break
        sum_b += t * hist[t]
        m_b = sum_b / w_b
        m_f = (sum_all - sum_b) / w_f
        var = w_b * w_f * (m_b - m_f) ** 2
        if var > best_var:
            best_var = var
            thr = t
    return thr


def main():
    img = Image.open(SRC).convert('RGB')
    W, H = img.size
    print(f'原图尺寸: {W} x {H}')

    gray = ImageOps.grayscale(img)
    a = np.array(gray).astype(np.float32)

    # 局部背景估计（除以大核模糊图，抵消纸张阴影/光照不均）
    bg = np.array(gray.filter(ImageFilter.GaussianBlur(radius=12))).astype(np.float32)
    # 归一化：让笔迹（比背景暗）突出
    norm = np.clip(a - bg + 128, 0, 255).astype(np.uint8)

    thr = otsu_threshold(norm)
    print(f'Otsu 阈值: {thr}')

    # 笔迹是暗的 -> 低于阈值为前景
    mask = ((norm < thr) * 255).astype(np.uint8)
    m = Image.fromarray(mask, mode='L')

    # 去噪 + 补断笔
    m = m.filter(ImageFilter.MedianFilter(size=3))
    m = m.filter(ImageFilter.MaxFilter(size=3))   # 膨胀1px，补笔画断点
    m = m.filter(ImageFilter.MinFilter(size=3))   # 收缩1px，去毛刺

    # 形态学清理
    m = m.filter(ImageFilter.GaussianBlur(radius=0.6))
    m = m.point(lambda v: 255 if v > 120 else 0)

    # 裁剪到内容边界
    bbox = m.getbbox()
    if bbox:
        pad = 12
        bbox = (max(0, bbox[0] - pad), max(0, bbox[1] - pad),
                min(W, bbox[2] + pad), min(H, bbox[3] + pad))
        m = m.crop(bbox)
    print(f'裁剪后: {m.size}')

    # ---------- 输出1：透明背景（笔迹保留原色加深） ----------
    # 用原图的墨色作为笔迹颜色，alpha 取掩膜
    ink = np.array(img.crop(bbox)).astype(np.float32)
    # 估计墨色：取掩膜内的平均色（偏暗）
    alpha = np.array(m).astype(np.float32) / 255.0
    sel = alpha > 0.3
    if sel.sum() > 0:
        ink_mean = ink[sel].mean(axis=0)
        # 统一压暗作为标准墨色
        ink_color = tuple(int(v) for v in np.clip(ink_mean * 0.45, 0, 60))
    else:
        ink_color = (20, 20, 20)
    print(f'墨色: RGB{ink_color}')

    rgba = np.zeros((m.size[1], m.size[0], 4), dtype=np.uint8)
    rgba[:, :, 0] = ink_color[0]
    rgba[:, :, 1] = ink_color[1]
    rgba[:, :, 2] = ink_color[2]
    rgba[:, :, 3] = np.array(m).astype(np.uint8)
    out_trans = Image.fromarray(rgba, 'RGBA')
    p1 = os.path.join(OUT_DIR, f'{BASE}_透明底.png')
    out_trans.save(p1)
    print(f'✓ {p1}')

    # ---------- 输出2：白底黑字（打印/插文档用） ----------
    white = Image.new('RGB', m.size, 'white')
    black = Image.new('RGB', m.size, (0, 0, 0))
    out_white = Image.composite(black, white, m)
    p2 = os.path.join(OUT_DIR, f'{BASE}_白底黑字.png')
    out_white.save(p2)
    print(f'✓ {p2}')

    # ---------- 输出3：JPEG 白底（兼容性最好） ----------
    p3 = os.path.join(OUT_DIR, f'{BASE}_白底黑字.jpg')
    out_white.convert('RGB').save(p3, quality=95)
    print(f'✓ {p3}')

    # ---------- 输出4：保留原墨色 + 白底 ----------
    orig_crop = img.crop(bbox) if bbox else img
    ink_orig = Image.new('RGBA', m.size, (0, 0, 0, 0))
    ink_orig.paste(orig_crop, (0, 0), m)
    bgw = Image.new('RGB', m.size, 'white')
    bgw.paste(ink_orig, (0, 0), ink_orig)
    p4 = os.path.join(OUT_DIR, f'{BASE}_原色白底.png')
    bgw.save(p4)
    print(f'✓ {p4}')

    # ---------- 效果对比图 ----------
    cmp_w = m.size[0] * 3 + 40
    cmp_h = m.size[1] + 20
    canvas = Image.new('RGB', (cmp_w, cmp_h), (245, 245, 243))
    canvas.paste(img.crop(bbox) if bbox else img, (0, 0))
    canvas.paste(out_white, (m.size[0] + 20, 0))
    checker = Image.new('RGBA', m.size, (255, 255, 255, 255))
    cd = Image.new('RGBA', m.size, (230, 230, 230, 255))
    for yy in range(0, m.size[1], 12):
        for xx in range(0, m.size[0], 12):
            if (xx // 12 + yy // 12) % 2 == 0:
                cd.paste((255, 255, 255, 255), (xx, yy, xx + 12, yy + 12))
    cd.alpha_composite(out_trans)
    canvas.paste(cd.convert('RGB'), (m.size[0] * 2 + 40, 0))
    p5 = os.path.join(OUT_DIR, f'{BASE}_效果对比.png')
    canvas.save(p5)
    print(f'✓ {p5}')


if __name__ == '__main__':
    main()
