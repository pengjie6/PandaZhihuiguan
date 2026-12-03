# -*- coding: utf-8 -*-
"""
把项目里「用到的」所有图片统一重绘成「轻玩拾趣 · 静享时光」的清新国风色调。

为什么图集不上 AI 整图重画：
  Assets/Textures 下的大图都是 spriteSheet（一个 1024² 里切 15~148 个小图），
  Unity 靠 .meta 里的 rect 取图。整图 AI 重画必然让几百个 rect 错位，UI 直接崩。
  所以图集统一走「保结构换风格」：保留 alpha 与明度关系（文字对比度不变），
  改色相/饱和度、压掉塑料高光变哑光纸感，再叠宣纸纤维。

用法：
  python restyle.py             # 只输出到 .workbuddy/gen/preview 供检查
  python restyle.py --apply     # 覆盖原图（尺寸不变，导入设置不变）
"""
import os, sys, json, random
from PIL import Image, ImageChops, ImageFilter

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
PREVIEW = os.path.join(ROOT, '.workbuddy', 'gen', 'preview')


def H(deg):
    return int(deg * 255.0 / 360.0) % 256


def P(target, k=0.42, sat=0.5, paper=0.35, flat=0.7, lift=1.0):
    return dict(target=H(target), k=k, sat=sat, paper=paper, flat=flat, lift=lift)


PROFILES = {
    'TextureInterface':        P(152, 0.42, 0.48, 0.42, 0.85, 0.99),
    'TextureInterface2':       P(158, 0.42, 0.48, 0.40, 0.85, 0.99),
    'PandaCommanderTexture':   P(150, 0.35, 0.45, 0.22, 0.65, 1.00),
    'PandaHSTexture':          dict(target=H(145), k=0.45, sat=0.45, paper=0.10, flat=0.15, lift=0.99, protect=110),
    'PandaPlane':              dict(target=H(148), k=0.45, sat=0.45, paper=0.10, flat=0.15, lift=0.99, protect=110),
    'Loading':                 P(150, 0.40, 0.48, 0.38, 0.80, 1.00),
    'Controls':                P(150, 0.45, 0.40, 0.40, 0.80, 1.00),
    'NativeAds':               P(35,  0.40, 0.38, 0.36, 0.60, 1.00),
    'Lighting_bolt':           P(160, 0.30, 0.55, 0.12, 0.20, 1.00),
    'HomeScreenBackgroundTexture': P(155, 0.38, 0.40, 0.32, 0.45, 1.00),
    'ShopBackground':          P(33,  0.38, 0.42, 0.36, 0.55, 1.00),
    'TerrainCanyonTexture':    P(150, 0.45, 0.45, 0.34, 0.45, 1.00),
    'TerrainWoodTexture':      P(120, 0.45, 0.42, 0.36, 0.45, 1.00),
    'TerrainIceTexture':       P(200, 0.45, 0.35, 0.28, 0.45, 1.00),
    'TerrainWastelandTexture': P(38,  0.45, 0.40, 0.34, 0.45, 1.00),
    'Enemies':                 dict(target=H(272), k=0.38, sat=0.38, paper=0.10, flat=0.20, lift=1.00, protect=100),
    'BossPlane':               dict(target=H(280), k=0.38, sat=0.38, paper=0.10, flat=0.20, lift=1.00, protect=100),
    'BossShip':                dict(target=H(268), k=0.38, sat=0.38, paper=0.10, flat=0.20, lift=1.00, protect=100),
    'BossTank':                dict(target=H(276), k=0.38, sat=0.38, paper=0.10, flat=0.20, lift=1.00, protect=100),
    'ComicTexture1':           P(33,  0.35, 0.35, 0.42, 0.50, 1.00),
    'ComicTexture2':           P(33,  0.35, 0.35, 0.42, 0.50, 1.00),
    'Clouds':                  P(158, 0.35, 0.28, 0.14, 0.15, 1.00),
    'CloudsTransitionOld':     P(158, 0.35, 0.28, 0.14, 0.15, 1.00),
    'CloudsTransition':        P(158, 0.35, 0.28, 0.14, 0.15, 1.00),
    'CloudsTransitionTexture': P(158, 0.35, 0.28, 0.14, 0.15, 1.00),
    'BlueColorCameraFilter':   P(165, 0.20, 0.50, 0.00, 0.00, 1.00),
    'BrownColorCameraFilter':  P(35,  0.20, 0.45, 0.00, 0.00, 1.00),
    'NightColorCameraFilter':  P(215, 0.20, 0.45, 0.00, 0.00, 1.00),
    'arrow':                   P(150, 0.40, 0.45, 0.24, 0.40, 1.00),
    'BossSecretWeapon':        P(275, 0.40, 0.45, 0.18, 0.40, 1.00),
    'WaterWave':               P(180, 0.40, 0.40, 0.12, 0.10, 1.00),
    'WaterBubble':             P(180, 0.40, 0.40, 0.00, 0.10, 1.00),
    'WaterFoam':               P(180, 0.40, 0.40, 0.12, 0.10, 1.00),
    'RingExplosion':           P(45,  0.40, 0.50, 0.00, 0.10, 1.00),
    'LightningTeslaTexture':   P(170, 0.40, 0.55, 0.00, 0.10, 1.00),
    'JetpackLightning2':       P(170, 0.40, 0.55, 0.00, 0.10, 1.00),
}

FX = dict(target=None, k=0.15, sat=0.78, paper=0.0, flat=0.05, lift=1.0)


def dominant_hue(h, s):
    mask = s.point(lambda x: 255 if x > 110 else 0)
    only = Image.composite(h, Image.new('L', h.size, 0), mask)
    hist = only.histogram()
    best, bestv = 85, -1
    for i in range(1, 256):
        if hist[i] > bestv:
            bestv, best = hist[i], i
    return best


def paper_layer(size, seed, base=246, sigma=14):
    rnd = random.Random(seed)
    noise = Image.effect_noise(size, sigma)
    fibers = Image.new('L', size, 128)
    px = fibers.load()
    w, h = size
    for y in range(0, h, 3):
        v = 128 + rnd.randint(-7, 7)
        for x in range(w):
            px[x, y] = v
    fibers = fibers.filter(ImageFilter.GaussianBlur(1.2))
    mix = Image.blend(noise, fibers, 0.5).filter(ImageFilter.GaussianBlur(0.7))
    return mix.point(lambda x: max(0, min(255, int(base + (x - 128) * 0.26))))


def restyle(path, prof):
    im = Image.open(path).convert('RGBA')
    alpha = im.getchannel('A')
    rgb = im.convert('RGB')

    hsv = rgb.convert('HSV')
    h, s, v = hsv.split()

    dec = dominant_hue(h, s)
    k = prof['k']
    t = prof['target'] if prof['target'] is not None else dec
    h = h.point([int(((x - dec) * k + t) % 256) for x in range(256)])
    s = s.point([int(min(255, x * prof['sat'])) for x in range(256)])

    flat = prof.get('flat', 0.0)
    if flat > 0:
        v = v.point([int(max(0, min(255, 128 + (x - 128) * (1 - flat * 0.36) + flat * 12))) for x in range(256)])
    lift = prof.get('lift', 1.0)
    if lift != 1.0:
        v = v.point([min(255, int(255 * ((x / 255.0) ** lift))) for x in range(256)])

    out = Image.merge('HSV', (h, s, v)).convert('RGB')

    # 保白：低饱和区域（熊猫白毛、白字底、高光）保留原色，避免整张图发绿
    protect = prof.get('protect', 62)
    if protect > 0:
        low = s.point(lambda x: 255 if x < protect else 0).filter(ImageFilter.GaussianBlur(2))
        out = Image.composite(rgb, out, low)

    if prof['paper'] > 0:
        paper = paper_layer(out.size, abs(hash(path)) & 0xffff).convert('RGB')
        out = Image.blend(out, ImageChops.multiply(out, paper), prof['paper'])

    out = out.convert('RGBA')
    out.putalpha(alpha)
    return out


def main():
    mode = 'apply' if '--apply' in sys.argv else 'preview'
    if mode == 'preview':
        os.makedirs(PREVIEW, exist_ok=True)

    manifest = json.load(open(os.path.join(ROOT, 'Logs', 'ui_assets.json'), encoding='utf-8'))
    targets = [x['path'] for x in manifest['textures'] if x['kind'] == 'texture']

    done = 0
    for rel in targets:
        if not rel.startswith('Assets/'):
            continue
        p = os.path.join(ROOT, rel.replace('/', os.sep))
        if not os.path.exists(p):
            continue
        base = os.path.splitext(os.path.basename(p))[0]
        if p.lower().endswith('.psd'):
            print('[skip psd] ' + rel)
            continue

        prof = PROFILES.get(base, FX)
        orig_size = Image.open(p).size
        try:
            out = restyle(p, prof)
        except Exception as e:
            print('[skip] %s %s' % (rel, e))
            continue
        if out.size != orig_size:
            print('[warn] 尺寸变化 %s %s -> %s' % (rel, orig_size, out.size))

        if mode == 'preview':
            out.save(os.path.join(PREVIEW, base + '.png'))
        else:
            if p.lower().endswith(('.jpg', '.jpeg')):
                bg = Image.new('RGB', out.size, (250, 248, 242))
                bg.paste(out, (0, 0), out)
                bg.save(p, quality=92)
            else:
                out.save(p)
        done += 1

    print('%s 完成 %d 张' % (mode, done))


if __name__ == '__main__':
    main()
