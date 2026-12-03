"""重生成两个用户嫌丑的熊猫形象：加载页荷叶熊猫、主界面全身熊猫。
仅这两张走 Pollinations，其余本地绘制，控制 API 消耗。
"""
import os, time, urllib.parse, urllib.request, sys

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
OUT = os.path.join(ROOT, '.workbuddy', 'gen')
os.makedirs(OUT, exist_ok=True)
BASE = 'https://image.pollinations.ai/prompt/'
NEG = ', no text, no letters, no words, no logo, no watermark, no signature, no chinese characters'

QUEUE = [
    # 加载页熊猫：更圆润可爱、有表情，抱竹笋坐竹席，暖色水墨，避免之前那种写实呆萌荷叶造型
    ('splash_v2', 768, 1024,
     'vertical mobile game loading screen, an adorable chubby round panda cub with big shiny eyes and a happy smile, a tiny bamboo leaf on its head, hugging a fresh green bamboo shoot, sitting on a soft woven bamboo mat, warm cream and soft sage green chinese ink wash watercolor, gentle morning light, misty bamboo grove background, cozy storybook illustration, panda centered in the lower middle, lots of calm empty space at the top, cute and charming, not realistic fur' + NEG, 2303),
    # 主界面熊猫：全身站立、四肢分开便于切件，米色休闲连体衣+竹青滚边，避免黑白道袍
    ('hs_mascot_v2', 768, 1024,
     'flat storybook watercolor illustration of a full body cute chubby panda character, round black ears, big shiny friendly eyes with a cheerful smile, wearing a cozy cream-colored casual jumpsuit with sage green trim and a soft sage scarf, relaxed happy standing pose, arms slightly away from the body, legs apart, full figure visible from head to feet, thick soft outline, plain warm cream background, centered composition, no human, no child, no photo, no martial arts uniform, no black and white robe, no badge, no armor' + NEG, 2401),
]


def fetch(name, w, h, prompt, seed, tries=6):
    path = os.path.join(OUT, f'{name}.png')
    if os.path.exists(path) and os.path.getsize(path) > 20000:
        print(f'[skip] {name} exists', flush=True)
        return True
    url = BASE + urllib.parse.quote(prompt, safe='') + f'?width={w}&height={h}&seed={seed}&nologo=true&model=flux&enhance=false'
    for i in range(tries):
        try:
            req = urllib.request.Request(url, headers={'User-Agent': 'Mozilla/5.0'})
            with urllib.request.urlopen(req, timeout=180) as r:
                data = r.read()
            ok = data[:8] == b'\x89PNG\r\n\x1a\n' or data[:2] == b'\xff\xd8'
            if ok and len(data) > 20000:
                with open(path, 'wb') as f:
                    f.write(data)
                print(f'[ok] {name} {len(data)//1024}KB', flush=True)
                return True
            print(f'[retry {i+1}] {name} res={len(data)}B', flush=True)
        except Exception as e:
            print(f'[retry {i+1}] {name} err={e}', flush=True)
        time.sleep(45)
    print(f'[FAIL] {name}', flush=True)
    return False


if __name__ == '__main__':
    only = sys.argv[1:] or None
    for name, w, h, prompt, seed in QUEUE:
        if only and name not in only:
            continue
        fetch(name, w, h, prompt, seed)
        time.sleep(40)
    print('done', flush=True)
