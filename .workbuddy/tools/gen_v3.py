"""重做两只熊猫：加载页 black-limb 熊猫 + 主界面真熊猫全身。
上一版问题：加载页四肢画成白色；主界面画成戴熊猫兜帽的狗脸胖熊。
本次 prompt 强制：真熊猫五官（黑眼斑/黑鼻/黑耳）+ 黑色四肢 + 不穿衣或简单国风背心。
"""
import os, time, urllib.parse, urllib.request, sys

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
OUT = os.path.join(ROOT, '.workbuddy', 'gen')
os.makedirs(OUT, exist_ok=True)
BASE = 'https://image.pollinations.ai/prompt/'
NEG = ', no text, no letters, no words, no logo, no watermark, no signature, no hood, no costume, no clothes covering body'

QUEUE = [
    # 加载页：抱竹笋坐石头，明确黑色四肢
    ('splash_v3', 768, 1024,
     'a real cute giant panda cub, black and white panda with black ears black eye patches black nose and BLACK FOUR LIMBS, white fluffy body, sitting on a mossy stone, holding a green bamboo shoot with both black paws, misty green bamboo forest, soft warm watercolor storybook illustration, adorable gentle smile, centered in lower middle, lots of calm empty space at top' + NEG, 3311),
    # 主界面：真熊猫全身站立，黑色四肢，简单竹青围巾，无兜帽无连体衣
    ('hs_mascot_v3', 768, 1024,
     'full body standing cute real giant panda, correct panda anatomy with round black ears black teardrop eye patches black nose and SOLID BLACK arms legs and feet, white cream fluffy body, wearing only a simple soft sage green scarf around neck, NO clothes NO jacket NO hood, friendly cheerful smile, arms relaxed slightly away from body, legs apart, plain warm cream background, centered full figure head to feet, flat storybook watercolor with thick soft outline' + NEG, 3401),
]


def fetch(name, w, h, prompt, seed, tries=8):
    path = os.path.join(OUT, f'{name}.png')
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
        time.sleep(40)
    print(f'[FAIL] {name}', flush=True)
    return False


if __name__ == '__main__':
    only = sys.argv[1:] or None
    for name, w, h, prompt, seed in QUEUE:
        if only and name not in only:
            continue
        fetch(name, w, h, prompt, seed)
        time.sleep(35)
    print('done', flush=True)
