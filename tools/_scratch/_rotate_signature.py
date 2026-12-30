#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""生成旋转正朝向的版本（签字本身是横写的，照片是竖拍）"""
import os
from PIL import Image

OUT_DIR = r'C:\Users\StevenXu\WorkBuddy\2026-10-12-14-44\outputs'

src_trans = Image.open(os.path.join(OUT_DIR, '签名抠图_透明底.png'))
src_white = Image.open(os.path.join(OUT_DIR, '签名抠图_白底黑字.png'))
src_color = Image.open(os.path.join(OUT_DIR, '签名抠图_原色白底.png'))

# 顺时针 90°：原图字是逆时针横躺的，转正需顺时针
r_trans = src_trans.rotate(-90, expand=True)
r_white = src_white.rotate(-90, expand=True)
r_color = src_color.rotate(-90, expand=True)

r_trans.save(os.path.join(OUT_DIR, '签名_透明底_已转正.png'))
r_white.save(os.path.join(OUT_DIR, '签名_白底黑字_已转正.png'))
r_white.convert('RGB').save(os.path.join(OUT_DIR, '签名_白底黑字_已转正.jpg'), quality=95)
r_color.save(os.path.join(OUT_DIR, '签名_原色白底_已转正.png'))
print('已生成转正版本，尺寸:', r_trans.size)

# 转正后的对比图
w = r_trans.size[0] * 2 + 30
h = r_trans.size[1]
canvas = Image.new('RGB', (w, h), (245, 245, 243))
canvas.paste(r_white, (0, 0))
cd = Image.new('RGBA', r_trans.size, (238, 238, 238, 255))
for yy in range(0, r_trans.size[1], 14):
    for xx in range(0, r_trans.size[0], 14):
        if (xx // 14 + yy // 14) % 2 == 0:
            cd.paste((255, 255, 255, 255), (xx, yy, xx + 14, yy + 14))
cd.alpha_composite(r_trans)
canvas.paste(cd.convert('RGB'), (r_trans.size[0] + 30, 0))
canvas.save(os.path.join(OUT_DIR, '签名_转正对比.png'))
print('✓ 对比图')
