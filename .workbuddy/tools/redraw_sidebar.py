"""本地重绘侧边栏底板与 cebianBtn 图标：保持原尺寸/形状/alpha 轮廓，只换竹青国风配色。0 API 消耗。"""
import os
from PIL import Image, ImageDraw

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
RES = os.path.join(ROOT, 'Assets', 'AdSDK', 'Resources')

# 竹青国风配色
CREAM = (247, 243, 230)
CREAM2 = (238, 232, 213)
SAGE = (108, 140, 116)
SAGE_DK = (74, 106, 84)
SAGE_LT = (163, 187, 165)
INK = (58, 74, 62)


def redraw_panel():
    path = os.path.join(RES, '侧边栏底板.png')
    old = Image.open(path).convert('RGBA')
    w, h = old.size                      # 312 x 283
    alpha = old.getchannel('A')          # 保留原形状（含顶部标签凸起）

    base = Image.new('RGBA', (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(base)

    # 主体圆角矩形（宣纸米白）
    d.rounded_rectangle((2, 2, w - 3, h - 3), radius=14, fill=CREAM)
    # 顶部标签凸起（竹青）
    d.rounded_rectangle((w * 0.30, 0, w * 0.70, 22), radius=9, fill=SAGE)

    # 内描边
    d.rounded_rectangle((4, 4, w - 5, h - 5), radius=13, outline=SAGE, width=3)
    # 顶部标签内高光
    d.line((int(w * 0.34), 6, int(w * 0.66), 6), fill=SAGE_LT, width=2)

    # 角落淡竹叶装饰
    for (bx, by, flip) in [(18, h - 40, 1), (w - 18, h - 40, -1)]:
        pts = [(bx, by), (bx + 8 * flip, by - 22), (bx + 20 * flip, by - 30),
               (bx + 14 * flip, by - 14), (bx + 24 * flip, by - 6), (bx, by)]
        d.polygon(pts[:-1], fill=(SAGE_LT[0], SAGE_LT[1], SAGE_LT[2], 90))

    base.putalpha(alpha)
    base.save(path)
    print('[ok] 侧边栏底板 -> 竹青宣纸风格', (w, h))


def redraw_btn():
    path = os.path.join(RES, '侧边栏 (2).png')
    old = Image.open(path).convert('RGBA')
    w, h = old.size                      # 54 x 58
    alpha = old.getchannel('A')

    base = Image.new('RGBA', (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(base)
    # 圆形竹青按钮，带浅色描边
    d.ellipse((2, 2, w - 3, h - 3), fill=SAGE, outline=SAGE_LT, width=2)
    d.ellipse((5, 5, w - 6, h - 6), outline=SAGE_DK, width=1)
    # 三条米白横线（菜单语义）
    for i in range(3):
        yy = int(h * (0.34 + i * 0.16))
        d.rounded_rectangle((int(w * 0.26), yy, int(w * 0.74), yy + 3),
                            radius=2, fill=CREAM)
    base.putalpha(alpha)
    base.save(path)
    print('[ok] cebianBtn -> 竹青圆形菜单', (w, h))


if __name__ == '__main__':
    redraw_panel()
    redraw_btn()
