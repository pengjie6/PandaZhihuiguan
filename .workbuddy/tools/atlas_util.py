import re, json, os, sys

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))

def parse_sheet(meta_path):
    """解析 .meta 里 spriteSheet 的切图矩形，返回 [(name, x, y, w, h), ...]（Unity 坐标，左下原点）"""
    with open(meta_path, encoding='utf-8', errors='ignore') as f:
        s = f.read()
    i = s.find('spriteSheet:')
    if i < 0:
        return []
    block = s[i:]
    parts = re.split(r'\n\s*-\s+serializedVersion:\s*2', block)
    out = []
    for chunk in parts[1:]:
        n = re.search(r'name:\s*(\S+)', chunk)
        x = re.search(r'\n\s*x:\s*(-?[\d.]+)', chunk)
        y = re.search(r'\n\s*y:\s*(-?[\d.]+)', chunk)
        w = re.search(r'\n\s*width:\s*([\d.]+)', chunk)
        h = re.search(r'\n\s*height:\s*([\d.]+)', chunk)
        if n and x and y and w and h:
            out.append((n.group(1), float(x.group(1)), float(y.group(1)), float(w.group(1)), float(h.group(1))))
    return out

if __name__ == '__main__':
    names = sys.argv[1:] or None
    res = {}
    texdir = os.path.join(ROOT, 'Assets', 'Textures')
    for fn in sorted(os.listdir(texdir)):
        if not fn.endswith('.png.meta') and not fn.endswith('.psd.meta'):
            continue
        base = os.path.splitext(fn[:-5])[0]
        if names and base not in names:
            continue
        rects = parse_sheet(os.path.join(texdir, fn))
        if not rects:
            continue
        rects = sorted(rects, key=lambda r: -(r[3] * r[4]))
        res[base] = rects
        print(f'== {base}  {len(rects)} 个')
        for r in rects[:5]:
            print(f'    {r[0][:30]:<32} {int(r[3])}x{int(r[4])} @({int(r[1])},{int(r[2])})')
    if '-j' in os.environ.get('OUT', ''):
        print(json.dumps(res))
