import os, time, json, hashlib, urllib.parse, urllib.request, sys

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
OUT = os.path.join(ROOT, '.workbuddy', 'gen')
os.makedirs(OUT, exist_ok=True)

BASE = 'https://image.pollinations.ai/prompt/'

NEG = ', no text, no letters, no words, no logo, no watermark, no signature'

QUEUE = [
    # name, width, height, prompt, seed
    ('paper', 512, 512,
     'seamless handmade rice paper texture, warm ivory cream, subtle natural fibers, soft grain, flat scan, evenly lit, tileable pattern', 101),
    ('wood', 512, 512,
     'seamless pale bamboo wood texture, light warm beige, fine vertical grain, flat scan, evenly lit, tileable pattern', 202),
    ('splash', 768, 1024,
     'vertical mobile game splash art, serene chinese ink wash garden at dawn, soft misty bamboo grove, cream paper background, a cute chubby panda cub sitting on a mossy stone holding a bamboo shoot, pastel sage green and warm beige palette, gentle watercolor, minimal, lots of soft empty space at the bottom' + NEG, 303),
    ('homebg', 768, 1024,
     'vertical mobile game menu background, tranquil chinese tea garden, layered distant mountains in soft ink wash, cream sky, drifting clouds, bamboo leaves framing the edges, pastel sage green and blush palette, large calm empty area in the middle for UI, watercolor paper texture' + NEG, 404),
    ('shopbg', 768, 1024,
     'vertical mobile game shop background, cozy wooden tea stall in a bamboo forest, warm beige and sage green, soft morning light, flat watercolor illustration, empty upper area for UI' + NEG, 505),
    ('comic', 768, 1024,
     'comic book page background, retro chinese rice paper texture, warm sepia cream, soft ink wash frame border, large empty panels area, flat scan' + NEG, 606),
    # 对话头像：方形头部特写，水墨竹林风，绿色圆角背景与图集其它头像一致
    ('avatar_hero', 512, 512,
     'square game avatar portrait, head and shoulders, a cute round chubby white panda cub called Tuan Tuan, gentle shy smile, small bamboo leaf on head, wearing a soft sage-green scarf, chinese ink wash watercolor style, sage green and warm beige palette, simple bamboo grove background, centered face, flat illustration, thick soft outline' + NEG, 707),
    ('avatar_sensei', 512, 512,
     'square game avatar portrait, head and shoulders, a wise elderly panda master with a long white beard and a small green bamboo hat, calm gentle smile, wearing a moss-green robe, soft watercolor illustration, sage green and warm beige palette, plain solid cream background, no decorative elements, no seal, no stamp, centered face, flat cartoon style, clean simple shapes' + NEG, 819),
    # 主界面熊猫全身：替换原军装/翅膀徽章，改成竹青休闲装
    ('hs_mascot', 768, 1024,
     'flat storybook watercolor illustration of a full body cartoon panda character, black and white panda with round black ears, black eye patches and white face, wearing a loose cream robe and a soft sage green scarf, standing upright, gentle smile, arms relaxed at sides, simple thick outline, plain warm cream background, centered composition, no human, no child, no photo, no military uniform, no badge, no armor, no text' + NEG, 1301),
    # Boss 头像：单个小妖头像，后续用不同裁切/色相做 10 个变体
    ('goblin_bosses', 768, 768,
     'one single cute round forest spirit portrait, head and shoulders, small curved horns, big shiny eyes, mischievous gentle smile, soft sage green and dusty beige watercolor, flat storybook illustration with thick outline, plain warm cream background, centered, no grid, no repeated faces, no borders, no text' + NEG, 1411),
    # 战斗敌人：小妖兵整体设计参考，用于原位贴回 Enemies 图集
    ('goblin_enemy', 768, 768,
     'flat game enemy design sheet, centered small cute ink-wash forest imp creature, round body, tiny horns, mischievous smile, simple arms legs and boots, muted clay gray and dusty plum palette with sage green accents, ONE character only, storybook watercolor, thick soft outline, plain warm cream background, front view, full body' + NEG, 1147),
]

def fetch(name, w, h, prompt, seed, tries=6):
    path = os.path.join(OUT, f'{name}.png')
    if os.path.exists(path) and os.path.getsize(path) > 20000:
        print(f'[skip] {name} 已存在', flush=True)
        return True
    url = BASE + urllib.parse.quote(prompt, safe='') + f'?width={w}&height={h}&seed={seed}&nologo=true&model=flux&enhance=false'
    for i in range(tries):
        try:
            req = urllib.request.Request(url, headers={'User-Agent': 'Mozilla/5.0'})
            with urllib.request.urlopen(req, timeout=180) as r:
                data = r.read()
            is_img = data[:8] == b'\x89PNG\r\n\x1a\n' or data[:2] == b'\xff\xd8'
            if is_img and len(data) > 20000:
                with open(path, 'wb') as f:
                    f.write(data)
                print(f'[ok] {name} {len(data)//1024}KB', flush=True)
                return True
            print(f'[retry {i+1}] {name} res={len(data)}B {data[:160]!r}', flush=True)
        except Exception as e:
            print(f'[retry {i+1}] {name} err={e}', flush=True)
        time.sleep(50)
    print(f'[FAIL] {name}', flush=True)
    return False

if __name__ == '__main__':
    only = sys.argv[1:] or None
    ok = 0
    for name, w, h, prompt, seed in QUEUE:
        if only and name not in only:
            continue
        if fetch(name, w, h, prompt, seed):
            ok += 1
        time.sleep(48)
    print(f'完成 {ok} 张 -> {OUT}', flush=True)
