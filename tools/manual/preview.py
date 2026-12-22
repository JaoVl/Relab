"""Draws the manual pages without the game. python tools/manual/preview.py <dump.txt> <out.png> <font folder> <pictures folder>
The font folder has atlas.png (signed distance, 512 px) and glyphs.json, taken from the player's own copy of the game: they are not part of this repository."""
import sys, os, json, math, re
import numpy as np
from PIL import Image, ImageDraw
SS = 2; W, H = 1600 * SS, 1200 * SS
src, out, font, pics = sys.argv[1:5]; icons = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'GameData', 'Relab', 'Icons')
atlas = Image.open(os.path.join(font, 'atlas.png')).convert('L'); G = {int(k): v for k, v in json.load(open(os.path.join(font, 'glyphs.json'))).items()}
PT, LINE, ASC, DESC = 67, 54.438, 41.875, -12.562
def col(c, a=1): return tuple(int(round(max(0, min(1, x)) * 255)) for x in c[:3])
def width(s, size): return sum(G.get(ord(ch), G[63])[6] for ch in s) * size / PT
def wrap(s, size, w, on):
    if not on: return [s]
    lines = ['']
    for word in s.split(' '):
        t = (lines[-1] + ' ' + word) if lines[-1] else word
        if width(t, size) <= w or not lines[-1]: lines[-1] = t
        else: lines.append(word)
    return lines
def over(dst, mask, x, y, c, a): # mask = uint8 image, c = rgb
    m = mask.point(lambda v: int(v * a)) if a < 1 else mask; dst.paste(Image.new('RGB', mask.size, c), (int(round(x)), int(round(y))), m)
class Layer:
    def __init__(s, w, h, back, cx, cy, clip): s.im = back; s.cx, s.cy, s.w, s.h, s.clip = cx, cy, w, h, clip
root = Image.new('RGB', (W, H), (26, 24, 30)); layers = {'': (root, W / 2, H / 2, None)}
def rounded(w, h, r=18, line=0):
    m = Image.new('L', (int(w * SS) * 2, int(h * SS) * 2), 0); d = ImageDraw.Draw(m); R = min(r * SS * 2, m.height // 2); d.rounded_rectangle((0, 0, m.width - 1, m.height - 1), R, fill=255)
    if line: q = int(line * SS * 2); d.rounded_rectangle((q, q, m.width - 1 - q, m.height - 1 - q), R - q, fill=0)
    return m.resize((m.width // 2, m.height // 2), Image.LANCZOS)
def canvas(way): return layers[way]
warn = []
def paste(way, mask, x, y, c, a): # x, y = left top in page pixels; the card's own shape cuts what leaves it
    clip = layers[way][3]
    if clip is not None:
        full = Image.new('L', mask.size, 0); cm, cx, cy = clip; full.paste(cm, (int(round(cx - x)), int(round(cy - y)))); mask = Image.fromarray((np.asarray(mask, 'u2') * np.asarray(full, 'u2') // 255).astype('u1'))
    over(root, mask, x, y, c, a)
def stroke(way, pts, w, c, a, close=False):
    xs = [p[0] for p in pts]; ys = [p[1] for p in pts]; pad = w + 3; x0, y0 = math.floor(min(xs) - pad), math.floor(min(ys) - pad); x1, y1 = math.ceil(max(xs) + pad), math.ceil(max(ys) + pad); x0, y0, x1, y1 = max(x0, -50), max(y0, -50), min(x1, W + 50), min(y1, H + 50)
    if x1 <= x0 or y1 <= y0: return
    m = Image.new('L', ((x1 - x0) * 2, (y1 - y0) * 2), 0); d = ImageDraw.Draw(m); q = [((x - x0) * 2, (y - y0) * 2) for x, y in pts]
    if len(q) == 1: d.ellipse((q[0][0] - w * 2, q[0][1] - w * 2, q[0][0] + w * 2, q[0][1] + w * 2), fill=255)
    else:
        d.line(q, fill=255, width=max(1, int(round(w * 2))), joint='curve')
        if w > 5 * SS or len(q) == 2: # MapLines has round ends
            for e in (q[0], q[-1]): d.ellipse((e[0] - w, e[1] - w, e[0] + w, e[1] + w), fill=255)
    paste(way, m.resize((x1 - x0, y1 - y0), Image.BOX), x0, y0, c, a)
for row in open(src, encoding='utf-8-sig'):
    way, kind, c, n, text = row.rstrip('\n').split('\t'); c = [float(x) for x in c.split(',')]; n = [float(x) for x in n.split(',')]; _, cx, cy, _ = layers[way]; rgb, a = col(c), c[3]
    X = lambda x: cx + x * SS; Y = lambda y: cy - y * SS
    if kind in ('card', 'frame'):
        x, y, w, h = n; m = rounded(w, h, line=2.5 if kind == 'frame' else 0); paste(way, m, X(x) - m.width / 2, Y(y) - m.height / 2, rgb, a)
        if kind == 'card': layers[text] = (root, X(x), Y(y), (m, X(x) - m.width / 2, Y(y) - m.height / 2)); layers[text + '#'] = (w, h)
    elif kind == 'photo':
        f = os.path.join(pics, text); w, h = int(n[0] * SS), int(n[1] * SS); im = Image.open(f).convert('RGB').resize((w, h), Image.LANCZOS); cm, x, y = layers[way][3]; root.paste(im, (int(round(x)), int(round(y))), cm.resize((w, h)))
    elif kind == 'icon':
        x, y, w, h, turn = n; im = Image.open(os.path.join(icons, text + '.png')).convert('RGBA').getchannel('A').resize((max(1, int(w * SS)), max(1, int(h * SS))), Image.LANCZOS); im = im.rotate(turn, Image.BICUBIC, expand=True); paste(way, im, X(x) - im.width / 2, Y(y) - im.height / 2, rgb, a)
    elif kind == 'line': stroke(way, [(X(n[0]), Y(n[1])), (X(n[2]), Y(n[3]))], n[4] * SS, rgb, a)
    elif kind == 'dot': stroke(way, [(X(n[0]), Y(n[1]))], n[2] * SS, rgb, a)
    elif kind == 'arc': stroke(way, [(X(n[0] + n[2] * math.cos(n[3] + (n[4] - n[3]) * i / 120)), Y(n[1] + n[2] * math.sin(n[3] + (n[4] - n[3]) * i / 120))) for i in range(121)], n[5] * SS, rgb, a)
    elif kind == 'text':
        x, y, w, h, size, side = n; multi = h > size * 2; h = max(h, size * 1.35); s = size # same rules as Ui.Txt
        while True:
            lines = wrap(text, s, w, multi); tall = ((len(lines) - 1) * LINE + ASC - DESC) * s / PT
            if (tall <= h and max(width(l, s) for l in lines) <= w) or s <= size * 0.6: break
            s -= 0.5
        fits = tall <= h + 0.5 and max(width(l, s) for l in lines) <= w + 0.5
        if s < size * 0.93 or not fits: warn.append('%s %.0f -> %.0f%s  %s' % (os.path.basename(src), size, s, '' if fits else ' NAO CABE', text[:50]))
        top = y + h / 2 if multi else y + tall / 2; k = s / PT * SS
        for i, l in enumerate(lines):
            lw = width(l, s); px = X(x - w / 2 + (0 if side == 0 else (w - lw) / 2 if side == 1 else w - lw)); base = Y(top) + (ASC + i * LINE) * k
            for ch in l:
                g = G.get(ord(ch), G[63]); gx, gy, gw, gh, ox, oy, adv, _s = g
                if gw > 0 and ch not in ' \u00a0' and gy + gh < 512:
                    P = 6; box = (gx - P, gy - P, gx + gw + P, gy + gh + P); size_ = (max(1, int(round((gw + 2 * P) * k))), max(1, int(round((gh + 2 * P) * k)))); sd = np.asarray(atlas.resize(size_, Image.BICUBIC, box=[max(0, box[0]), max(0, box[1]), min(512, box[2]), min(512, box[3])]), 'f') / 255
                    m = np.clip((sd - 0.5) * 16 * k + 0.5, 0, 1); paste(way, Image.fromarray((m * 255).astype('u1')), px + (ox - P) * k, base - (oy + P) * k, rgb, a)
                px += adv * k
root.resize((1600, 1200), Image.LANCZOS).save(out); print('\n'.join(warn))
