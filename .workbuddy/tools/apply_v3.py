"""贴回第三版熊猫：黑色四肢真熊猫。保持 rect / alpha / .meta / 场景完全不变。"""
import os, sys
from PIL import Image

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from rebrand_characters import load_gen, crop_norm, harmonize, rect_box, find_rect
from atlas_util import parse_sheet

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
TEX = os.path.join(ROOT, 'Assets', 'Textures')


def apply_splash():
    sp = load_gen('splash_v3.png', keep=0.94)
    w, h = sp.size
    side = w
    top = int(h * 0.13)
    top = max(0, min(h - side, top))
    sp = sp.crop((0, top, side, top + side)).resize((1024, 1024), Image.LANCZOS)
    sp.save(os.path.join(TEX, 'SplashScreenFinal.jpg'), quality=92)
    print('[ok] splash_v3 -> SplashScreenFinal.jpg')


# 按 hs_mascot_v3 实际构图校准（图 768x963 去水印后）
# 熊猫：头 y≈0.06-0.36，身体 y≈0.36-0.85，腿脚 y≈0.78-0.95
PANDA_SRC_V3 = {
    'Head':          (0.26, 0.05, 0.74, 0.37),
    'EarLeft':       (0.27, 0.05, 0.43, 0.16),
    'EarRight':      (0.57, 0.05, 0.73, 0.16),
    'MouthSmile':    (0.44, 0.28, 0.56, 0.34),
    'EyeBrowLeft':   (0.36, 0.19, 0.47, 0.24),
    'EyeBrowRight':  (0.53, 0.19, 0.64, 0.24),
    'EyeLeft':       (0.36, 0.20, 0.47, 0.29),
    'EyeRight':      (0.53, 0.20, 0.64, 0.29),
    'EyeGrayLeft':   (0.35, 0.19, 0.48, 0.30),
    'EyeGrayRight':  (0.52, 0.19, 0.65, 0.30),
    'EyeWhiteLeft':  (0.38, 0.21, 0.45, 0.27),
    'EyeWhiteRight': (0.55, 0.21, 0.62, 0.27),
    'Nose':          (0.46, 0.25, 0.54, 0.30),
    'GlassesLeft':   (0.35, 0.19, 0.48, 0.30),
    'GlassesRight':  (0.52, 0.19, 0.65, 0.30),
    'Hear':          (0.44, 0.30, 0.56, 0.36),
    'Body':          (0.16, 0.34, 0.84, 0.86),
    'JacketLeft':    (0.16, 0.38, 0.48, 0.84),
    'JacketRight':   (0.52, 0.38, 0.84, 0.84),
    'JacketFurLeft': (0.24, 0.33, 0.50, 0.55),   # 围巾左
    'JacketFurRight':(0.50, 0.33, 0.76, 0.55),   # 围巾右
    'ArmUpperLeft':  (0.10, 0.42, 0.34, 0.70),
    'ArmUpperRight': (0.66, 0.42, 0.90, 0.70),
    'ArmLowerLeft':  (0.12, 0.55, 0.36, 0.78),
    'ArmLowerRight': (0.64, 0.55, 0.88, 0.78),
    'HeandLeft':     (0.18, 0.62, 0.38, 0.76),   # 黑掌
    'HeandRight':    (0.62, 0.62, 0.82, 0.76),
    'Hip':           (0.26, 0.74, 0.74, 0.88),
    'LegUpperLeft':  (0.24, 0.78, 0.47, 0.94),
    'LegUpperRight': (0.53, 0.78, 0.76, 0.94),
    'LegLowerLeft':  (0.24, 0.86, 0.47, 0.99),
    'LegLowerRight': (0.53, 0.86, 0.76, 0.99),
    'ShoeLeft':      (0.28, 0.92, 0.48, 1.00),
    'ShoeRight':     (0.52, 0.92, 0.72, 1.00),
    'MetalPlates':   (0.34, 0.44, 0.62, 0.60),
    'MetalPlatesHolder': (0.30, 0.42, 0.66, 0.60),
    'MetalRightLegBig':  (0.52, 0.78, 0.74, 0.92),
    'MetalRightLegSmall':(0.54, 0.80, 0.72, 0.90),
    'WhiteCircle':   (0.42, 0.14, 0.58, 0.30),
    'PandaHSShadow': (0.28, 0.96, 0.72, 1.00),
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
    gen = load_gen('hs_mascot_v3.png', keep=0.94)
    names = [r[0] for r in parse_sheet(os.path.join(TEX, 'PandaHSTexture.png.meta'))]
    done = 0
    for name in names:
        x, y, w, h = find_rect('PandaHSTexture', name)
        box = rect_box(atlas, x, y, w, h)
        if name in CLEAR_PARTS:
            atlas.paste((0, 0, 0, 0), box)
            done += 1
            continue
        if name not in PANDA_SRC_V3:
            continue
        old = atlas.crop(box)
        alpha = old.getchannel('A')
        src = harmonize(cover(crop_norm(gen, PANDA_SRC_V3[name]), w, h), sat=0.92)
        out = src.convert('RGBA')
        out.putalpha(alpha)
        atlas.alpha_composite(out, (box[0], box[1]))
        done += 1
    atlas.save(path)
    print('[ok] PandaHSTexture 换皮 %d/%d 分件' % (done, len(names)))


if __name__ == '__main__':
    apply_splash()
    apply_panda()
    print('完成；rect / alpha / .meta 未改动。')
