"""把生成的新头像贴回 TextureInterface2.png 图集的 PandaAvatar / Sensei 两个矩形。
- 保留原 sprite 区域的 alpha 轮廓（圆角边框形状不变）
- 新图等比裁中心正方形后缩放填满，做柔和调色融入竹青主题
- 尺寸/坐标完全不变，不碰 .meta
"""
import os
from PIL import Image, ImageEnhance, ImageFilter

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
ATLAS = os.path.join(ROOT, "Assets", "Textures", "TextureInterface2.png")
GEN = os.path.join(ROOT, ".workbuddy", "gen")

# Unity rect -> PIL 区域（图集高 1024，y 从底部算）
SPRITES = [
    ("PandaAvatar", "avatar_hero.png",   1,   4, 91, 93),
    ("Sensei",      "avatar_sensei.png", 1,  99, 91, 92),
]

def center_cover(im, w, h):
    """等比裁中心正方形再缩放到 w x h"""
    im = im.convert("RGB")
    sw, sh = im.size
    s = min(sw, sh)
    left = (sw - s) // 2
    top = (sh - s) // 2
    im = im.crop((left, top, left + s, top + s))
    return im.resize((w, h), Image.LANCZOS)

def main():
    atlas = Image.open(ATLAS).convert("RGBA")
    H = atlas.height
    for name, genfile, x, y, w, h in SPRITES:
        gp = os.path.join(GEN, genfile)
        if not os.path.exists(gp):
            print(f"[skip] 找不到 {genfile}，跳过 {name}")
            continue
        # 原区域（含 alpha 轮廓）
        top = H - (y + h)
        box = (x, top, x + w, top + h)
        old = atlas.crop(box)
        old_alpha = old.getchannel("A")

        gen = Image.open(gp)
        # 去掉 Pollinations 水印：裁底部 6%（水印在右下角）
        gw, gh = gen.size
        gen = gen.crop((0, 0, gw, int(gh * 0.94)))
        face = center_cover(gen, w, h)
        # 轻微降饱和 + 提亮，贴近图集的水彩淡雅调
        face = ImageEnhance.Color(face).enhance(0.82)
        face = ImageEnhance.Brightness(face).enhance(1.06)
        face = ImageEnhance.Contrast(face).enhance(0.94)

        new = face.convert("RGBA")
        new.putalpha(old_alpha)  # 用原轮廓做蒙版，圆角边框结构保持
        atlas.alpha_composite(new, (x, top))
        print(f"[ok] {name} -> {box}")

    atlas.save(ATLAS)
    print("已保存", ATLAS)

if __name__ == "__main__":
    main()
