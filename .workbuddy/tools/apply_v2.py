"""把新生成的两只熊猫贴回游戏资源，保持图集 rect / alpha / .meta / 场景完全不变。
- splash_v2.png -> SplashScreenFinal.jpg (1024x1024 整图)
- hs_mascot_v2.png -> PandaHSTexture.png 的 50 个分件（原 alpha 蒙版）
"""
import os, sys
from PIL import Image, ImageEnhance

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from rebrand_characters import load_gen, crop_norm, harmonize, rect_box, find_rect
from atlas_util import parse_sheet

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
TEX = os.path.join(ROOT, 'Assets', 'Textures')


def apply_splash():
    sp = load_gen('splash_v2.png', keep=0.94)   # 去水印
    w, h = sp.size
    side = w
    # 新图熊猫位置更高：从约 10% 高度处起裁，完整保留头部与耳朵
    top = int(h * 0.10)
    top = max(0, min(h - side, top))
    sp = sp.crop((0, top, side, top + side)).resize((1024, 1024), Image.LANCZOS)
    sp.save(os.path.join(TEX, 'SplashScreenFinal.jpg'), quality=92)
    print('[ok] splash_v2 -> SplashScreenFinal.jpg 1024x1024')


# 新全身熊猫图的语义区域（0-1 比例），按 hs_mascot_v2 实际构图对齐
PANDA_SRC_V2 = {
    'Head':          (0.26, 0.04, 0.74, 0.30),
    'EarLeft':       (0.36, 0.04, 0.48, 0.13),
    'EarRight':      (0.60, 0.04, 0.72, 0.13),
    'MouthSmile':    (0.44, 0.20, 0.56, 0.25),
    'EyeBrowLeft':   (0.39, 0.13, 0.47, 0.17),
    'EyeBrowRight':  (0.55, 0.13, 0.63, 0.17),
    'EyeLeft':       (0.39, 0.14, 0.47, 0.20),
    'EyeRight':      (0.55, 0.14, 0.63, 0.20),
    'EyeGrayLeft':   (0.38, 0.13, 0.48, 0.21),
    'EyeGrayRight':  (0.54, 0.13, 0.64, 0.21),
    'EyeWhiteLeft':  (0.40, 0.15, 0.46, 0.19),
    'EyeWhiteRight': (0.56, 0.15, 0.62, 0.19),
    'Nose':          (0.47, 0.18, 0.53, 0.22),
    'GlassesLeft':   (0.38, 0.13, 0.48, 0.21),
    'GlassesRight':  (0.54, 0.13, 0.64, 0.21),
    'Hear':          (0.46, 0.22, 0.54, 0.27),
    'Body':          (0.16, 0.32, 0.90, 0.86),
    'JacketLeft':    (0.16, 0.35, 0.50, 0.85),
    'JacketRight':   (0.50, 0.35, 0.90, 0.85),
    'JacketFurLeft': (0.30, 0.26, 0.50, 0.38),   # 围巾（新图本就是竹青色）
    'JacketFurRight':(0.50, 0.26, 0.72, 0.38),
    'ArmUpperLeft':  (0.10, 0.38, 0.30, 0.60),
    'ArmUpperRight': (0.70, 0.38, 0.92, 0.62),
    'ArmLowerLeft':  (0.10, 0.50, 0.28, 0.66),
    'ArmLowerRight': (0.72, 0.50, 0.92, 0.66),
    'HeandLeft':     (0.10, 0.52, 0.22, 0.64),
    'HeandRight':    (0.78, 0.54, 0.92, 0.66),
    'Hip':           (0.30, 0.76, 0.76, 0.88),
    'LegUpperLeft':  (0.28, 0.80, 0.50, 0.92),
    'LegUpperRight': (0.50, 0.80, 0.72, 0.92),
    'LegLowerLeft':  (0.28, 0.86, 0.50, 0.96),
    'LegLowerRight': (0.50, 0.86, 0.72, 0.96),
    'ShoeLeft':      (0.30, 0.88, 0.50, 0.97),
    'ShoeRight':     (0.52, 0.88, 0.72, 0.97),
    'MetalPlates':   (0.34, 0.44, 0.62, 0.60),
    'MetalPlatesHolder': (0.30, 0.42, 0.66, 0.60),
    'MetalRightLegBig':  (0.50, 0.80, 0.72, 0.92),
    'MetalRightLegSmall':(0.52, 0.82, 0.70, 0.90),
    'WhiteCircle':   (0.42, 0.15, 0.58, 0.27),
    'PandaHSShadow': (0.28, 0.94, 0.72, 1.00),
}
CLEAR_PARTS = ['PandaLogo'] + ['PandaLogoGlow%d' % i for i in range(1, 8)]


def cover(im, w, h):
    sw, sh = im.size
    s = min(sw, sh)
    im = im.crop(((sw - s)//2, (sh - s)//2, (sw - s)//2 + s, (sh - s)//2 + s))
    return im.resize((w, h), Image.LANCZOS)


def apply_panda():
    path = os.path.join(TEX, 'PandaHSTexture.png')
    atlas = Image.open(path).convert('RGBA')
    gen = load_gen('hs_mascot_v2.png', keep=0.94)
    names = [r[0] for r in parse_sheet(os.path.join(TEX, 'PandaHSTexture.png.meta'))]
    done = 0
    for name in names:
        x, y, w, h = find_rect('PandaHSTexture', name)
        box = rect_box(atlas, x, y, w, h)
        if name in CLEAR_PARTS:
            atlas.paste((0, 0, 0, 0), box)
            done += 1
            continue
        if name not in PANDA_SRC_V2:
            continue
        old = atlas.crop(box)
        alpha = old.getchannel('A')
        src = harmonize(cover(crop_norm(gen, PANDA_SRC_V2[name]), w, h))
        out = src.convert('RGBA')
        out.putalpha(alpha)
        atlas.alpha_composite(out, (box[0], box[1]))
        done += 1
    atlas.save(path)
    print('[ok] PandaHSTexture 换皮 %d/%d 个分件（徽章高光清空）' % (done, len(names)))


if __name__ == '__main__':
    apply_splash()
    apply_panda()
    print('全部完成；rect / alpha / .meta 未改动。')
