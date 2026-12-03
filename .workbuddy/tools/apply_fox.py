"""把国风小狐狸贴回项目：
1) 主界面立绘 fox_standee -> 抠成透明 -> Assets/Resources/FoxStandee.png（供 FoxStandeeFix 运行时加载）
2) 加载页 splash_fox -> 裁水印 -> Assets/Textures/SplashScreenFinal.jpg
3) 头像：从狐狸立绘裁头部，贴回 TextureInterface2.png 的 PandaAvatar/Sensei 与 TextureInterface.png 的 CharacterFace
保留原图集 rect / alpha 蒙版 / .meta / 动画结构不变。"""
import os, sys
from PIL import Image, ImageFilter

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from rebrand_characters import load_gen, harmonize, find_rect, rect_box

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
GEN = os.path.join(ROOT, '.workbuddy', 'gen')
TEX = os.path.join(ROOT, 'Assets', 'Textures')
RES = os.path.join(ROOT, 'Assets', 'Resources')


def cutout_gradient(im, thresh=48, feather=0.7):
    """按每行左右边缘采样的背景色做色距抠图，适用于渐变纯色背景。"""
    im = im.convert('RGBA')
    w, h = im.size
    px = im.load()
    # 裁掉底部水印带（最后 6%）
    keep_h = int(h * 0.945)
    im = im.crop((0, 0, w, keep_h))
    w, h = im.size
    px = im.load()
    margin = 6
    out = Image.new('RGBA', (w, h), (0, 0, 0, 0))
    op = out.load()
    for y in range(h):
        # 每行左右边缘取背景参考色（多点平均，抗局部噪点）
        left = [px[margin, y], px[margin + 1, y], px[margin + 2, y]]
        right = [px[w - 1 - margin, y], px[w - 2 - margin, y], px[w - 3 - margin, y]]
        refs = left + right
        lr = sum(p[0] for p in refs) / len(refs)
        lg = sum(p[1] for p in refs) / len(refs)
        lb = sum(p[2] for p in refs) / len(refs)
        for x in range(w):
            r, g, b, a = px[x, y]
            d = ((r - lr) ** 2 + (g - lg) ** 2 + (b - lb) ** 2) ** 0.5
            if d < thresh:
                op[x, y] = (0, 0, 0, 0)
            else:
                # 边缘渐变透明，避免锯齿
                a2 = 255 if d > thresh * 1.6 else int(255 * (d - thresh) / (thresh * 0.6))
                op[x, y] = (r, g, b, a2)
    # 轻微羽化 alpha
    alpha = out.getchannel('A').filter(ImageFilter.GaussianBlur(feather))
    out.putalpha(alpha)
    return out


def apply_standee():
    src = load_gen('fox_standee.png', keep=1.0)
    cut = cutout_gradient(src, thresh=46, feather=0.7)
    # 去掉四周透明边，保留安全边距
    bbox = cut.getbbox()
    if bbox:
        pad = 8
        box = (max(0, bbox[0] - pad), max(0, bbox[1] - pad),
               min(cut.width, bbox[2] + pad), min(cut.height, bbox[3] + pad))
        cut = cut.crop(box)
    os.makedirs(RES, exist_ok=True)
    path = os.path.join(RES, 'FoxStandee.png')
    cut.save(path)
    print('[ok] FoxStandee.png', cut.size, '->', path)


def apply_splash():
    sp = load_gen('splash_fox.png', keep=1.0)
    w, h = sp.size
    keep_h = int(h * 0.945)  # 裁水印
    sp = sp.crop((0, 0, w, keep_h)).resize((1024, 1024), Image.LANCZOS)
    sp.save(os.path.join(TEX, 'SplashScreenFinal.jpg'), quality=93)
    print('[ok] SplashScreenFinal.jpg')


def fox_head(atlas_name, sprite_name, box_norm=(0.20, 0.005, 0.80, 0.36)):
    """从抠好的狐狸立绘裁完整头部（含耳朵），贴回指定 sprite 的 rect，保留原 alpha 圆角蒙版。"""
    standee = Image.open(os.path.join(RES, 'FoxStandee.png')).convert('RGBA')
    x, y, rw, rh = find_rect(atlas_name, sprite_name)
    l, t, r, b = box_norm
    head = standee.crop((int(l * standee.width), int(t * standee.height),
                         int(r * standee.width), int(b * standee.height)))
    # 取上方为正方形（头在立绘上部），保留完整耳朵+脸，不做中心 cover
    sw, sh = head.size
    s = min(sw, sh)
    head = head.crop((0, 0, s, s))
    head = harmonize(head, sat=0.95, bright=1.02).resize((rw, rh), Image.LANCZOS).convert('RGBA')

    path = os.path.join(TEX, atlas_name + '.png')
    atlas = Image.open(path).convert('RGBA')
    rect = rect_box(atlas, x, y, rw, rh)
    old = atlas.crop(rect)
    alpha = old.getchannel('A')  # 保留原头像框圆角/形状蒙版
    head.putalpha(alpha)
    atlas.alpha_composite(head, (rect[0], rect[1]))
    atlas.save(path)
    print('[ok] %s/%s 头像' % (atlas_name, sprite_name))


def apply_avatars():
    fox_head('TextureInterface2', 'PandaAvatar')
    fox_head('TextureInterface2', 'Sensei')
    fox_head('TextureInterface2', 'BossTutorial')
    fox_head('TextureInterface', 'CharacterFace')


if __name__ == '__main__':
    apply_standee()
    apply_splash()
    apply_avatars()
    print('完成：主界面/加载页/头像 已换为狐狸。')
