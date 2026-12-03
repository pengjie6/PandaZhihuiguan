"""彻底换掉主界面熊猫、Boss 哥布林头像和战斗哥布林部件。

原则：
- 不动 .meta rect / pivot / spriteID，不碰动画；
- 只改 PNG 像素，原 alpha 轮廓做蒙版，保证分件拼装和点击区域不变；
- AI 生成图只做参考源，按语义区域贴回各 sprite rect，尺寸完全不变。
"""
import os
import sys
from PIL import Image, ImageEnhance, ImageOps, ImageDraw

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from atlas_util import parse_sheet

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
TEX = os.path.join(ROOT, 'Assets', 'Textures')
GEN = os.path.join(ROOT, '.workbuddy', 'gen')


# ---------- 通用工具 ----------

def load_gen(name, keep=0.94):
    """读取 AI 生成图，裁掉 Pollinations 右下角水印（底部 6%）。"""
    path = os.path.join(GEN, name)
    if not os.path.exists(path):
        raise FileNotFoundError(path)
    im = Image.open(path).convert('RGB')
    w, h = im.size
    return im.crop((0, 0, w, int(h * keep)))


def crop_norm(im, box):
    w, h = im.size
    l, t, r, b = box
    return im.crop((int(l * w), int(t * h), int(r * w), int(b * h)))


def cover(im, w, h):
    """等比裁中心，填满 w x h。"""
    sw, sh = im.size
    s = min(sw, sh)
    im = im.crop(((sw - s) // 2, (sh - s) // 2, (sw - s) // 2 + s, (sh - s) // 2 + s))
    return im.resize((w, h), Image.LANCZOS)


def harmonize(im, sat=0.86, bright=1.03, contrast=0.96):
    im = ImageEnhance.Color(im).enhance(sat)
    im = ImageEnhance.Brightness(im).enhance(bright)
    return ImageEnhance.Contrast(im).enhance(contrast)


def rect_box(atlas, x, y, w, h):
    top = atlas.height - int(y + h)
    return int(x), top, int(x + w), int(top + h)


def find_rect(atlas_name, sprite_name):
    rects = parse_sheet(os.path.join(TEX, atlas_name + '.png.meta'))
    for r in rects:
        if r[0] == sprite_name:
            return int(r[1]), int(r[2]), int(r[3]), int(r[4])
    raise KeyError('%s 中找不到 %s' % (atlas_name, sprite_name))


def paste_piece(atlas, atlas_name, name, piece, blend=1.0, clear=False):
    x, y, w, h = find_rect(atlas_name, name)
    box = rect_box(atlas, x, y, w, h)
    if clear:
        atlas.paste((0, 0, 0, 0), box)
        return
    old = atlas.crop(box)
    alpha = old.getchannel('A')
    src = cover(piece, w, h)
    src = harmonize(src)
    if blend < 1.0:
        src = Image.blend(old.convert('RGB'), src, blend)
    out = src.convert('RGBA')
    out.putalpha(alpha)
    atlas.alpha_composite(out, (box[0], box[1]))


def hue_variant(im, dh=0.0, sat=1.0, val=1.0):
    hsv = im.convert('HSV')
    ch = list(hsv.split())
    if dh:
        ch[0] = ch[0].point(lambda p: int((p / 255.0 + dh) % 1.0 * 255))
    if sat != 1.0:
        ch[1] = ch[1].point(lambda p: min(255, int(p * sat)))
    if val != 1.0:
        ch[2] = ch[2].point(lambda p: min(255, int(p * val)))
    return Image.merge('HSV', tuple(ch)).convert('RGB')


def tint_dark(im, target=(92, 124, 102), strength=0.75, threshold=110):
    """把生成图里的黑围巾染成竹青色；熊猫黑掌/黑眼斑不受此函数影响。"""
    im = im.convert('RGB')
    px = im.load()
    for yy in range(im.height):
        for xx in range(im.width):
            r, g, b = px[xx, yy]
            lum = 0.299 * r + 0.587 * g + 0.114 * b
            if lum < threshold:
                k = strength * (1.0 - lum / threshold)
                px[xx, yy] = (
                    int(r * (1 - k) + target[0] * k),
                    int(g * (1 - k) + target[1] * k),
                    int(b * (1 - k) + target[2] * k),
                )
    return im


# ---------- 1. 主界面熊猫全身 ----------

# 生成图里的语义区域（0-1 比例），按实际生成图微调
PANDA_SRC = {
    'Head':          (0.26, 0.08, 0.66, 0.31),
    'EarLeft':       (0.23, 0.06, 0.39, 0.18),
    'EarRight':      (0.57, 0.06, 0.72, 0.18),
    'MouthSmile':    (0.42, 0.22, 0.58, 0.29),
    'EyeBrowLeft':   (0.36, 0.15, 0.46, 0.20),
    'EyeBrowRight':  (0.53, 0.15, 0.63, 0.20),
    'EyeLeft':       (0.36, 0.17, 0.46, 0.25),
    'EyeRight':      (0.53, 0.17, 0.63, 0.25),
    'EyeGrayLeft':   (0.35, 0.16, 0.47, 0.26),
    'EyeGrayRight':  (0.52, 0.16, 0.64, 0.26),
    'EyeWhiteLeft':  (0.37, 0.18, 0.45, 0.24),
    'EyeWhiteRight': (0.54, 0.18, 0.62, 0.24),
    'Nose':          (0.45, 0.22, 0.55, 0.27),
    'GlassesLeft':   (0.35, 0.16, 0.47, 0.26),
    'GlassesRight':  (0.52, 0.16, 0.64, 0.26),
    'Hear':          (0.43, 0.26, 0.57, 0.33),
    'Body':          (0.21, 0.36, 0.78, 0.86),
    'JacketLeft':    (0.18, 0.38, 0.48, 0.84),
    'JacketRight':   (0.52, 0.38, 0.82, 0.84),
    'JacketFurLeft': (0.26, 0.28, 0.48, 0.43),
    'JacketFurRight':(0.52, 0.28, 0.74, 0.43),
    'ArmUpperLeft':  (0.16, 0.38, 0.38, 0.66),
    'ArmUpperRight': (0.62, 0.38, 0.84, 0.66),
    'ArmLowerLeft':  (0.20, 0.55, 0.44, 0.75),
    'ArmLowerRight': (0.60, 0.55, 0.84, 0.75),
    'HeandLeft':     (0.28, 0.61, 0.46, 0.74),
    'HeandRight':    (0.68, 0.61, 0.86, 0.74),
    'Hip':           (0.28, 0.72, 0.72, 0.88),
    'LegUpperLeft':  (0.28, 0.80, 0.47, 0.95),
    'LegUpperRight': (0.53, 0.80, 0.72, 0.95),
    'LegLowerLeft':  (0.28, 0.88, 0.47, 1.00),
    'LegLowerRight': (0.53, 0.88, 0.72, 1.00),
    'ShoeLeft':      (0.28, 0.92, 0.47, 1.00),
    'ShoeRight':     (0.53, 0.92, 0.72, 1.00),
    'MetalPlates':   (0.40, 0.55, 0.60, 0.70),
    'MetalPlatesHolder': (0.38, 0.54, 0.62, 0.70),
    'MetalRightLegBig':  (0.52, 0.62, 0.72, 0.80),
    'MetalRightLegSmall':(0.54, 0.64, 0.70, 0.78),
    'WhiteCircle':   (0.40, 0.14, 0.60, 0.28),
    'PandaHSShadow': (0.28, 0.95, 0.72, 1.00),
}
SCARF_PARTS = {'JacketFurLeft', 'JacketFurRight'}

CLEAR_PARTS = ['PandaLogo'] + ['PandaLogoGlow%d' % i for i in range(1, 8)]


def rebrand_panda_hs():
    path = os.path.join(TEX, 'PandaHSTexture.png')
    atlas = Image.open(path).convert('RGBA')
    gen = load_gen('hs_mascot.png')
    names = [r[0] for r in parse_sheet(os.path.join(TEX, 'PandaHSTexture.png.meta'))]
    done = 0
    for name in names:
        if name in CLEAR_PARTS:
            paste_piece(atlas, 'PandaHSTexture', name, None, clear=True)
            done += 1
        elif name in PANDA_SRC:
            piece = crop_norm(gen, PANDA_SRC[name])
            if name in SCARF_PARTS:
                piece = tint_dark(piece)
            paste_piece(atlas, 'PandaHSTexture', name, piece, blend=0.95)
            done += 1
    atlas.save(path)
    print('[ok] PandaHSTexture 换皮 %d/%d 个分件（徽章与高光已清空）' % (done, len(names)))


# ---------- 2. Boss / 哥布林头像 ----------

BOSS_VARIANTS = [
    (0.00, 1.00, 1.00, False),
    (0.09, 0.90, 1.03, True),
    (-0.07, 1.05, 0.98, False),
    (0.14, 0.86, 1.05, True),
    (-0.12, 0.95, 1.02, False),
    (0.05, 1.08, 0.96, True),
    (0.18, 0.88, 1.00, False),
    (-0.16, 1.00, 1.04, True),
    (0.11, 0.92, 0.97, False),
    (-0.04, 1.06, 1.02, True),
]


def rebrand_bosses():
    path = os.path.join(TEX, 'TextureInterface2.png')
    atlas = Image.open(path).convert('RGBA')
    # 用三视图小妖图的第一排（正面/侧面/背面）做 10 个头像变体，
    # 比另生成一张九宫格更稳定，也避免 flux 把九宫格画成万花筒。
    sheet = load_gen('goblin_enemy.png', keep=0.94)
    row = crop_norm(sheet, (0.00, 0.00, 1.00, 0.36))
    cells = [
        crop_norm(row, (0.00, 0.00, 0.34, 1.00)),
        crop_norm(row, (0.33, 0.00, 0.67, 1.00)),
        crop_norm(row, (0.66, 0.00, 1.00, 1.00)),
    ]
    targets = ['Boss%d' % i for i in range(1, 10)] + ['BossTutorial']
    for i, name in enumerate(targets):
        dh, sat, val, mirror = BOSS_VARIANTS[i % len(BOSS_VARIANTS)]
        src = cells[i % 3]
        if mirror:
            src = ImageOps.mirror(src)
        src = hue_variant(src, dh, sat, val)
        paste_piece(atlas, 'TextureInterface2', name, src, blend=0.90)
    atlas.save(path)
    print('[ok] TextureInterface2 已替换 %d 个 Boss/教程小妖头像' % len(targets))


# ---------- 3. 战斗哥布林部件 ----------

GOBLIN_HEAD = {'KamikazeHead', 'Enemies_115'}
GOBLIN_BODY = {'Enemies_125', 'Enemies_144', 'Enemies_108', 'Enemies_116',
               'KamikazeUpperBody', 'RocketKamikaze', 'Enemies_130', 'Enemies_131'}
SKIP_PARTS = {'RocketKamikazeHIT', 'MineAirHIT', 'Enemies_140', 'Enemies_142'}
FORCE_FULL = {'Rocket', 'RocketKamikaze', 'Enemies_137', 'Enemies_138', 'Enemies_141'}


def rebrand_enemies():
    path = os.path.join(TEX, 'Enemies.png')
    atlas = Image.open(path).convert('RGBA')
    gen = load_gen('goblin_enemy.png', keep=0.88)
    head = crop_norm(gen, (0.12, 0.00, 0.88, 0.36))
    body = crop_norm(gen, (0.16, 0.26, 0.84, 0.76))
    whole = gen
    names = [r[0] for r in parse_sheet(os.path.join(TEX, 'Enemies.png.meta'))]
    targets = [n for n in names if (n.startswith('Enemies_') or n.startswith('Kamikaze')
               or n.startswith('Rocket') or n.startswith('MineAir') or n == 'Chain')]
    done = 0
    for name in targets:
        if name in SKIP_PARTS:
            continue
        if name in GOBLIN_HEAD:
            piece, blend = head, 0.92
        elif name in GOBLIN_BODY:
            piece, blend = body, 0.85
        elif name in FORCE_FULL:
            piece, blend = whole, 1.00
        else:
            piece, blend = whole, 0.78
        paste_piece(atlas, 'Enemies', name, piece, blend=blend)
        done += 1
    atlas.save(path)
    print('[ok] Enemies 已重绘 %d 个哥布林/机械部件' % done)


# ---------- 4. 主界面播放按钮 ----------

def rebrand_play_button():
    path = os.path.join(TEX, 'TextureInterface.png')
    atlas = Image.open(path).convert('RGBA')
    x, y, w, h = find_rect('TextureInterface', 'ButtonPlay')
    box = rect_box(atlas, x, y, w, h)
    old = atlas.crop(box)
    alpha = old.getchannel('A')

    base = Image.new('RGB', (w, h), (240, 234, 214))
    px = base.load()
    cx, cy, radius = w / 2.0, h / 2.0, w / 2.0
    for yy in range(h):
        for xx in range(w):
            d = ((xx - cx) ** 2 + (yy - cy) ** 2) ** 0.5 / radius
            d = min(1.0, d)
            px[xx, yy] = (
                int(242 - d * 34),
                int(232 - d * 20),
                int(205 - d * 18),
            )
    d = ImageDraw.Draw(base)
    pad = int(w * 0.30)
    d.polygon([(pad, int(h * 0.24)), (w - pad, int(h * 0.50)), (pad, int(h * 0.76))],
              fill=(72, 104, 86))
    d.arc((int(w * 0.12), int(h * 0.12), int(w * 0.88), int(h * 0.88)),
          start=200, end=290, fill=(150, 168, 142), width=max(2, w // 40))

    out = base.convert('RGBA')
    out.putalpha(alpha)
    atlas.alpha_composite(out, (box[0], box[1]))
    atlas.save(path)
    print('[ok] TextureInterface ButtonPlay 已改为竹青播放键')


def main():
    rebrand_panda_hs()
    rebrand_bosses()
    rebrand_enemies()
    rebrand_play_button()
    print('全部完成；图集尺寸与 .meta 未改动。')


if __name__ == '__main__':
    main()
