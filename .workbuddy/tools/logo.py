# -*- coding: utf-8 -*-
"""合成「轻玩拾趣 · 静享时光」中文 logo（透明底，无水印）"""
import os
from PIL import Image, ImageDraw, ImageFont, ImageFilter

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
FONT = os.path.join(ROOT, 'Assets', 'AdSDK', 'Font', '汉仪蝶语体简 1.TTF')
OUT = os.path.join(ROOT, 'Assets', 'Textures', 'QingwanTitle.png')
PREVIEW = os.path.join(ROOT, '.workbuddy', 'gen', 'logo_preview.png')

W, H = 1200, 520
INK = (38, 66, 56)          # 墨绿
JADE = (74, 116, 96)        # 竹青
GOLD = (176, 146, 88)       # 淡金
CREAM = (252, 249, 240)

def spaced(draw, text, font, cx, y, gap, fill):
    widths = [draw.textlength(c, font=font) for c in text]
    total = sum(widths) + gap * (len(text) - 1)
    x = cx - total / 2
    for c, w in zip(text, widths):
        draw.text((x, y), c, font=font, fill=fill)
        x += w + gap
    return total

def main():
    img = Image.new('RGBA', (W, H), (0, 0, 0, 0))

    # 纸张底衬（圆角 + 柔和阴影），让 logo 能融进任何背景
    plate = Image.new('RGBA', (W, H), (0, 0, 0, 0))
    pd = ImageDraw.Draw(plate)
    pd.rounded_rectangle([40, 30, W - 40, H - 30], radius=90, fill=CREAM + (232,),
                         outline=(196, 214, 200, 210), width=6)
    alpha = plate.getchannel('A').filter(ImageFilter.GaussianBlur(18)).point(lambda x: int(x * 0.35))
    shadow = Image.new('RGBA', (W, H), (44, 74, 62, 255))
    shadow.putalpha(alpha)
    img = Image.alpha_composite(img, shadow)
    img = Image.alpha_composite(img, plate)

    d = ImageDraw.Draw(img)
    f_big = ImageFont.truetype(FONT, 168)
    f_small = ImageFont.truetype(FONT, 76)

    spaced(d, '轻玩拾趣', f_big, W / 2, 78, 26, INK)
    # 细分隔线 + 小点
    d.line([(W / 2 - 190, 300), (W / 2 - 46, 300)], fill=GOLD + (220,), width=4)
    d.line([(W / 2 + 46, 300), (W / 2 + 190, 300)], fill=GOLD + (220,), width=4)
    d.ellipse([W / 2 - 9, 291, W / 2 + 9, 309], fill=JADE + (235,))
    spaced(d, '静享时光', f_small, W / 2, 330, 30, JADE)

    img.save(OUT)
    img.save(PREVIEW)
    print('logo ->', OUT, img.size)

if __name__ == '__main__':
    main()
