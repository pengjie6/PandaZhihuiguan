# -*- coding: utf-8 -*-
"""
把 Pollinations 生成的三张关键场景图：
  1) 去掉右下角水印（裁掉底部条纹后拉伸回原尺寸）
  2) 按图集里的切图矩形贴进对应的大图（保持尺寸/切图坐标不变）
"""
import os
from PIL import Image

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
GEN = os.path.join(ROOT, '.workbuddy', 'gen')
TEX = os.path.join(ROOT, 'Assets', 'Textures')


def clean(path, crop_bottom=34):
    im = Image.open(path).convert('RGB')
    w, h = im.size
    im = im.crop((0, 0, w, h - crop_bottom)).resize((w, h), Image.LANCZOS)
    return im


def cover(im, tw, th):
    """等比缩放铺满后居中裁剪"""
    sw, sh = im.size
    s = max(tw / sw, th / sh)
    nw, nh = int(sw * s + 0.5), int(sh * s + 0.5)
    im = im.resize((nw, nh), Image.LANCZOS)
    left = (nw - tw) // 2
    top = (nh - th) // 2
    return im.crop((left, top, left + tw, top + th))


def paste_rect(atlas_path, art, rect):
    """rect 是 Unity 坐标 (x, y, w, h)，左下原点"""
    x, y, w, h = rect
    atlas = Image.open(atlas_path).convert('RGBA')
    W, H = atlas.size
    py = H - (y + h)
    piece = art.resize((w, h), Image.LANCZOS).convert('RGBA')
    region = atlas.crop((x, py, x + w, py + h))
    # 只替换原本不透明的像素，保住切图的镂空边缘
    mask = region.getchannel('A')
    piece.putalpha(mask)
    atlas.paste(piece, (x, py), piece)
    atlas.save(atlas_path)
    return atlas_path


if __name__ == '__main__':
    # 1. 启动图：正方形裁切（保留熊猫与石头），覆盖 SplashScreenFinal.jpg
    sp = clean(os.path.join(GEN, 'splash.png'))
    w, h = sp.size
    side = w
    top = int(h * 0.62) - side // 2
    top = max(0, min(h - side, top))
    sp = sp.crop((0, top, side, top + side)).resize((1024, 1024), Image.LANCZOS)
    sp.save(os.path.join(TEX, 'SplashScreenFinal.jpg'), quality=92)
    print('splash -> SplashScreenFinal.jpg 1024x1024')

    # 2. 主菜单背景：贴进 HomeScreenBackgroundTexture 的 HSBG 切图 (0,207,489,817)
    hb = clean(os.path.join(GEN, 'homebg.png'))
    art = cover(hb, 489, 817)
    paste_rect(os.path.join(TEX, 'HomeScreenBackgroundTexture.png'), art, (0, 207, 489, 817))
    print('homebg -> HomeScreenBackgroundTexture/HSBG 489x817')

    # 3. 商店/免费金币背景：ShopAndFreeCoinsBackground (0,0,768,1024)
    sb = clean(os.path.join(GEN, 'shopbg.png'))
    art = cover(sb, 768, 1024)
    paste_rect(os.path.join(TEX, 'ShopBackground.png'), art, (0, 0, 768, 1024))
    print('shopbg -> ShopBackground/ShopAndFreeCoinsBackground 768x1024')
