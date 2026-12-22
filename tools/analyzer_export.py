"""python tools/analyzer_export.py <folder with the bakes> <analyzer or analyzer-radial>: writes the part's model and textures."""
import sys, os, json, math, struct, io
import numpy as np
from PIL import Image
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); import mu, bc
src, NAME = sys.argv[1:3]; RADIAL = NAME != 'analyzer'; dst = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'GameData', 'Relab', 'Parts', 'SampleAnalyzer'); os.makedirs(dst, exist_ok=True)
def pic(n): return np.asarray(Image.open(os.path.join(src, n + '.png')).convert('RGB')).astype('f') / 255
def dds(name, a, fmt, renorm=False):
    im = Image.fromarray((np.clip(a, 0, 1) * 255 + 0.5).astype('u1'), 'RGBA').transpose(Image.FLIP_TOP_BOTTOM); w = im.width; data = b''; n = 0 # the game reads rows from the bottom
    while True:
        b = io.BytesIO(); im.save(b, 'DDS', pixel_format=fmt); b = b.getvalue(); head = head if n else bytearray(b[:128]); data += bc.better(np.asarray(im), b[128:], fmt); n += 1
        if im.width == 1: break
        im = im.resize((im.width // 2,) * 2, Image.BOX)
    struct.pack_into('<I', head, 8, struct.unpack_from('<I', head, 8)[0] | 0x20000); struct.pack_into('<I', head, 28, n); struct.pack_into('<I', head, 108, 0x401008)
    open(os.path.join(dst, name + '.dds'), 'wb').write(bytes(head) + data); print(name, w, n, len(data))
# about 250 to 400 pixels per metre, as the parts of ReStock have: 1024 for the big one, 512 for the small one
def half(a):
    for _ in range(2 if RADIAL else 1): a = once(a)
    return a
def once(a): return a.reshape(a.shape[0] // 2, 2, a.shape[1] // 2, 2, -1).mean((1, 3))
color, ao, gloss, glow, nrm = pic('color'), pic('ao')[..., :1], pic('gloss')[..., :1], pic('glow'), pic('normal')
# light from the carousel should not be dimmed by the shade inside the window
shade = 0.30 + 0.70 * ao ** 0.8; lit = glow.max(-1, keepdims=True) > 0.02; shade = np.where(lit, 1, shade)
diff = half(np.concatenate([color * shade * np.where(gloss > 0.95, 0.60, np.where(lit, 0.70, 1)), gloss * (0.4 + 0.6 * ao)], -1)); dds(NAME, diff, 'DXT5')
n = half(nrm * 2 - 1); n /= np.maximum(1e-6, np.linalg.norm(n, axis=-1, keepdims=True)); y = n[..., 1:2] / 2 + 0.5; dds(NAME + '-n', np.concatenate([y, y, y, n[..., :1] / 2 + 0.5], -1), 'DXT5')
g = half(glow); dds(NAME + '-e', np.concatenate([g, np.ones_like(g[..., :1])], -1), 'DXT1')
# glass: almost clear in the middle, denser at the rim, with a soft slanted glare
k = np.linspace(-1, 1, 128, dtype='f'); gx, gy = np.meshgrid(k, -k); d = gx * 0.55 + gy; band = np.exp(-((d - 0.62) / 0.16) ** 2) * 0.16 + np.exp(-((d - 0.24) / 0.05) ** 2) * 0.09
rim = np.clip(np.maximum(np.abs(gx), np.abs(gy)), 0, 1) ** 6 * 0.10; a = 0.07 + band * np.clip(1.15 - gx * gx - gy * gy * 0.6, 0, 1) + rim; dds('analyzer-glass', np.stack([0.55 + a, 0.68 + a, 0.66 + a, a], -1), 'DXT5')

m = json.load(open(os.path.join(src, 'mesh.json')))
def mesh(d): return dict(verts=d['verts'], uv=d['uv'], normals=d['normals'], tangents=d['tangents'], tris=[d['tris']])
def node(name, pos=(0, 0, 0), **k): return dict(name=name, pos=pos, rot=(0, 0, 0, 1), scale=(1, 1, 1), kids=[], **k)
N = 24; ring = [(0.62 * math.cos(2 * math.pi * i / N), y, 0.62 * math.sin(2 * math.pi * i / N)) for y in (-0.25, 0.25) for i in range(N)]
hull = dict(verts=ring, tris=[sum(([i, N + i, (i + 1) % N, (i + 1) % N, N + i, N + (i + 1) % N] for i in range(N)), []) + sum(([0, i, i + 1] for i in range(1, N - 1)), []) + sum(([N, N + i + 1, N + i] for i in range(1, N - 1)), [])])
if RADIAL:
    c = [(x, y, z) for x in (-0.156, 0.156) for y in (-0.265, 0.265) for z in (-0.182, 0.0)]; hull = dict(verts=c, tris=[[0, 1, 3, 0, 3, 2, 4, 7, 5, 4, 6, 7, 0, 5, 1, 0, 4, 5, 2, 3, 7, 2, 7, 6, 0, 2, 6, 0, 6, 4, 1, 7, 3, 1, 5, 7]])
root = node('SampleAnalyzerRadial' if RADIAL else 'SampleAnalyzer'); root['kids'] = [node('Body', mesh=mesh(m['body']), mats=[0]), node('Rotor', tuple(m['pivot']), mesh=mesh(m['rotor']), mats=[0]), node('Glass', mesh=mesh(m['glass']), mats=[1]), node('Collider', collider=('mesh', 0, 1, hull))]
T = lambda i: (i, (1.0, 1.0, 0.0, 0.0)); tail = [('_Opacity', 3, (1.0,)), ('_RimFalloff', 3, (0.1,)), ('_RimColor', 0, (0, 0, 0, 0)), ('_TemperatureColor', 0, (0, 0, 0, 0)), ('_BurnColor', 0, (1, 1, 1, 1))]
mats = [dict(name=NAME, shader='KSP/Emissive/Bumped Specular', props=[('_MainTex', 4, T(0)), ('_BumpMap', 4, T(1)), ('_Color', 0, (1, 1, 1, 1)), ('_SpecColor', 0, (0.8, 0.8, 0.8, 1)), ('_Shininess', 3, (0.35,)), ('_EmissiveColor', 0, (0.8, 0.8, 0.8, 1)), ('_Emissive', 4, T(2))] + tail),
        dict(name='analyzer-glass', shader='KSP/Specular (Transparent)', props=[('_MainTex', 4, T(3)), ('_MainColor', 0, (1, 1, 1, 1)), ('_Color', 0, (1, 1, 1, 1)), ('_SpecColor', 0, (1, 1, 1, 1)), ('_Shininess', 3, (0.92,)), ('_Opacity', 3, (1.0,)), ('_Fresnel', 3, (0.6,))] + tail[1:])]
out = os.path.join(dst, NAME + '.mu'); mu.write(out, dict(title=NAME, root=root, materials=mats, textures=[(NAME + '.png', 0), (NAME + '-n.png', 1), (NAME + '-e.png', 0), ('analyzer-glass.png', 0)]))
# reads it back and checks which way the triangles face
r = mu.read(out); assert r['rest'] == 0 and len(r['root']['kids']) == 4
for k in r['root']['kids'][:3]:
    v, nn, t = np.array(k['mesh']['verts']), np.array(k['mesh']['normals']), np.array(k['mesh']['tris'][0]).reshape(-1, 3); c = np.cross(v[t[:, 1]] - v[t[:, 0]], v[t[:, 2]] - v[t[:, 0]]); print(k['name'], len(v), len(t), 'facing out %.3f' % ((c * nn[t[:, 0]]).sum(1) > 0).mean(), v.min(0).round(3), v.max(0).round(3)); assert len(v) < 65000
h = np.array(hull['verts'])[np.array(hull['tris'][0]).reshape(-1, 3)]; print('hull out %.2f' % ((np.cross(h[:, 1] - h[:, 0], h[:, 2] - h[:, 0]) * (h.mean(1) - np.mean(hull['verts'], 0))).sum(1) > 0).mean(), os.path.getsize(out))
