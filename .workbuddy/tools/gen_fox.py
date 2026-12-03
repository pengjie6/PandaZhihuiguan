"""生成国风小狐狸三张图：主界面立绘(绿幕便于抠图)、加载页、头像。
用与 gen_v3.py 相同的 Pollinations 免费接口。"""
import os, time, urllib.parse, urllib.request, sys

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
OUT = os.path.join(ROOT, '.workbuddy', 'gen')
os.makedirs(OUT, exist_ok=True)
BASE = 'https://image.pollinations.ai/prompt/'
NEG = ', no text, no letters, no words, no logo, no watermark, no signature, no chinese characters'

QUEUE = [
    # 主界面全身立绘：绿幕纯色背景便于抠成透明，正面站立、四肢分开
    ('fox_standee', 768, 1024,
     'full body standing cute chinese style little fox character, cream white and pale ginger fur, big fluffy tail, pointed fox ears, round friendly face with bright eyes, wearing a simple soft sage green scarf, FRONT VIEW facing camera, arms and legs clearly separated and relaxed at sides, standing upright, character occupies center 80 percent with generous solid background margin on all sides and especially below the feet, flat storybook watercolor illustration with thick soft outline, on a FLAT PURE UNIFORM CHROMA GREEN background (#00FF00), completely plain green screen background' + NEG, 7701),
    # 加载页：竹林抱竹笋，不需透明
    ('splash_fox', 768, 1024,
     'a cute chinese style little fox cub, cream white and pale ginger fur, fluffy tail, holding a green bamboo shoot with both front paws, sitting on a mossy stone, misty green bamboo forest, soft warm watercolor storybook illustration, adorable gentle smile, centered in lower middle, lots of calm empty space at top, no panda' + NEG, 7702),
    # 头像：正面头肩，绿幕便于抠图
    ('avatar_fox', 512, 512,
     'close up head and shoulders portrait of a cute chinese style little fox, cream white and pale ginger fur, pointed ears, big bright friendly eyes, small smile, wearing a soft sage green scarf, centered face, plain FLAT PURE UNIFORM CHROMA GREEN background (#00FF00), flat storybook watercolor with thick soft outline, no panda' + NEG, 7703),
]


def fetch(name, w, h, prompt, seed, tries=10):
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
        time.sleep(35)
    print(f'[FAIL] {name}', flush=True)
    return False


if __name__ == '__main__':
    only = sys.argv[1:] or None
    for name, w, h, prompt, seed in QUEUE:
        if only and name not in only:
            continue
        fetch(name, w, h, prompt, seed)
        time.sleep(30)
    print('done', flush=True)
