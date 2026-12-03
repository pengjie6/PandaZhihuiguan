"""保形状换色：从原始熊猫分件恢复，只改颜色，不动任何形状/alpha/rect。
军绿 -> 竹青，深蓝/紫 -> 墨绿炭灰，白毛 -> 暖米白，黑掌黑耳保留，翅膀徽章清空。
拼装造型与原版完全一致（有模有样），只是配色换成国风。纯 PIL 实现，无 numpy 依赖。
"""
import os, sys
from PIL import Image, ImageDraw, ImageFont

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from atlas_util import parse_sheet

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
TEX = os.path.join(ROOT, 'Assets', 'Textures')
ORIG = os.path.join(ROOT, '.workbuddy', 'backup', 'characters-20261126', 'PandaHSTexture.png')

CREAM_LO = (228, 224, 210); CREAM_HI = (252, 249, 240)
BAMBOO_LO = (70, 104, 82); BAMBOO_HI = (150, 176, 150)
INK_LO = (46, 62, 54); INK_HI = (112, 128, 114)


def lerp(c1, c2, t):
    t = 0.0 if t < 0 else (1.0 if t > 1 else t)
    return tuple(int(c1[i] + (c2[i] - c1[i]) * t) for i in range(3))


def classify(r, g, b):
    mx = max(r, g, b); mn = min(r, g, b)
    lum = (0.299 * r + 0.587 * g + 0.114 * b) / 255.0
    sat = (mx - mn) / (mx + 1.0)
    # 真黑/深灰：色度很低（r≈g≈b），保留（黑耳、黑掌、眼斑、描边）
    if sat < 0.14 and lum < 0.42:
        return 'keep', 0
    # 白/浅灰毛：色度低且亮 -> 暖米白
    if sat < 0.17 and lum > 0.62:
        return 'cream', (lum - 0.60) / 0.40
    # 绿色系（军绿衣、绿鞋、绿边）-> 竹青，不论明暗
    if g >= r and g >= b - 2 and sat > 0.13:
        return 'bamboo', (lum - 0.18) / 0.55
    # 蓝/紫系（深蓝裤、紫护腕、紫腰带）-> 墨绿炭灰，不论明暗
    if (b > r + 4) or (r > b + 4 and b > g + 4):
        return 'ink', (lum - 0.12) / 0.62
    # 中性灰（金属件）轻微暖化
    if sat <= 0.14:
        return 'gray', 0
    return 'keep', 0


def main():
    orig = Image.open(ORIG).convert('RGBA')
    px = orig.load()
    w, h = orig.size
    lookup = {}
    for y in range(h):
        for x in range(w):
            r, g, b, a = px[x, y]
            if a < 8:
                continue
            key = (r, g, b)
            res = lookup.get(key)
            if res is None:
                kind, t = classify(r, g, b)
                if kind == 'cream':
                    res = lerp(CREAM_LO, CREAM_HI, t)
                elif kind == 'bamboo':
                    res = lerp(BAMBOO_LO, BAMBOO_HI, t)
                elif kind == 'ink':
                    res = lerp(INK_LO, INK_HI, t)
                elif kind == 'gray':
                    res = (min(255, r + 6), g, max(0, b - 4))
                else:
                    res = (r, g, b)
                lookup[key] = res
            px[x, y] = (res[0], res[1], res[2], a)

    # 清空翅膀徽章与高光
    meta = os.path.join(TEX, 'PandaHSTexture.png.meta')
    for name, x, y, rw, rh in parse_sheet(meta):
        if name == 'PandaLogo' or name.startswith('PandaLogoGlow'):
            x, y, rw, rh = int(x), int(y), int(rw), int(rh)
            top = h - (y + rh)
            orig.paste((0, 0, 0, 0), (x, top, x + rw, top + rh))

    out_path = os.path.join(TEX, 'PandaHSTexture.png')
    orig.save(out_path)
    print('[ok] 保形换色完成，查表', len(lookup), '色 ->', out_path)

    # 预览
    rects = parse_sheet(meta)
    sel = list(rects)
    cols = 8; cell = 130; rows = (len(sel) + cols - 1) // cols
    canvas = Image.new('RGB', (cols * cell, rows * (cell + 20)), (248, 248, 248))
    d = ImageDraw.Draw(canvas)
    try: font = ImageFont.truetype('C:/Windows/Fonts/consola.ttf', 11)
    except: font = ImageFont.load_default()
    for i, (nm, x, y, rw, rh) in enumerate(sel):
        x, y, rw, rh = int(x), int(y), int(rw), int(rh)
        top = h - (y + rh)
        crop = orig.crop((x, top, x + rw, top + rh)); crop.thumbnail((cell - 8, cell - 8), Image.LANCZOS)
        cx = (i % cols) * cell + (cell - crop.width) // 2
        cy = (i // cols) * (cell + 20) + (cell - crop.height) // 2
        canvas.paste(crop, (cx, cy), crop)
        d.text(((i % cols) * cell + 2, (i // cols) * (cell + 20) + cell + 2), nm[:20], fill=(10, 10, 10), font=font)
    prev = os.path.join(ROOT, '.workbuddy', 'tmp', 'panda_recolour_parts.png')
    canvas.save(prev)
    print('[ok] 预览 ->', prev)


if __name__ == '__main__':
    main()
