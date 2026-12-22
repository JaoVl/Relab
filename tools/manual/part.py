"""The 1.25 m part as a one-colour symbol, seen from the angle of the first picture. python tools/manual/part.py
Every pixel is traced back to the model of tools/analyzer.py: u, v = right and up on the page, in metres. The samples in the window are drawn by ManualPages.cs, because they turn."""
import os, numpy as np
from PIL import Image, ImageFilter
here = os.path.dirname(os.path.abspath(__file__)); K, D = 500, 4; rad = np.radians; a, e = rad(18), rad(16); sa, ca, se, ce = np.sin(a), np.cos(a), np.sin(e), np.cos(e)
w, h = int(1.32 * K) * D, int(0.88 * K) * D; u, v = np.meshgrid((np.arange(w) + 0.5) / (K * D) - 0.66, 0.44 - (np.arange(h) + 0.5) / (K * D)); m = np.zeros((h, w), bool)
def side(r, z0, z1): # the round side of a cylinder: angle around it (0 = front) and height
    t = np.arcsin(np.clip(u / r, -1, 1)); z = (v + r * np.cos(t) * se) / ce; return (np.abs(u) < r) & (z > z0) & (z < z1), t + a, z
def top(r, z): return (u / r) ** 2 + ((v - z * ce) / (r * se)) ** 2 < 1
def ring(r, z, half): # a circle on the lid, equally thick all around on the page
    y = v - z * ce; f = np.sqrt((u / r) ** 2 + (y / (r * se)) ** 2) + 1e-9; return np.abs(f - 1) * f / np.hypot(u / r ** 2, y / (r * se) ** 2) < half
def flat(turn, d): # a flat face looking away from the axis, at distance d: across and up on it
    b = a - rad(turn); x = (u + d * np.sin(b)) / np.cos(b); return x, (v + (x * np.sin(b) + d * np.cos(b)) * se) / ce
def plate(turn, wide, high, gap, low=0): # straight, so it leaves the curve of the drum
    global m; x, z = flat(turn, 0.575); z = z + low; m &= ~((np.abs(x) < wide + gap) & (np.abs(z) < high + gap)); m |= (np.abs(x) < wide) & (np.abs(z) < high)
def on_flat(turn, d, x, z): b = a - rad(turn); return x * np.cos(b) - d * np.sin(b), z * ce - (x * np.sin(b) + d * np.cos(b)) * se
def stroke(half, *q): # a line with round ends, on the page
    d = np.full(u.shape, 9.0)
    for (x0, y0), (x1, y1) in zip(q, q[1:]): k = np.clip(((u - x0) * (x1 - x0) + (v - y0) * (y1 - y0)) / ((x1 - x0) ** 2 + (y1 - y0) ** 2), 0, 1); d = np.minimum(d, np.hypot(u - x0 - k * (x1 - x0), v - y0 - k * (y1 - y0)))
    return d < half
m |= side(0.625, -0.25, -0.187)[0]
on, t, z = side(0.600, -0.150, 0.150); m &= ~side(0.600, -0.187, 0.187)[0]
m |= on & (np.abs(t - rad(45)) < rad(18.2)); m |= on & (t < rad(-26.8))                                                 # curved panels
m &= ~(on & (np.abs(t - rad(-46)) * 0.6 < 0.016) & (np.abs(z) < 0.090))                                                    # rail
# the flat plates: the side one, almost edge on, and the one of the carousel, with its three lights and the round window
plate(90, 0.225, 0.132, 0.012, 0.014); plate(0, 0.239, 0.160, 0.012)
x, z = flat(0, 0.577)
for n in (-1, 0, 1): m &= ~(np.hypot(x - 0.209, z - n * 0.042) < 0.0115)
x, z = flat(0, 0.615); r = np.hypot(x, z); m &= ~(r < 0.177); m |= (r < 0.161) & (r > 0.118)
# lid: the border, and the disc with its circle and eight ribs
m &= ~side(0.625, 0.173, 0.25)[0]; m |= side(0.625, 0.187, 0.25)[0]; m &= ~top(0.626, 0.25); m |= top(0.600, 0.25); m &= ~ring(0.520, 0.25, 0.007); m &= ~ring(0.180, 0.25, 0.005)
for n in range(8):
    b = 2 * np.pi * n / 8 + np.pi / 8; m &= ~stroke(0.0115, *((g * np.sin(b - a), 0.25 * ce - g * np.cos(b - a) * se) for g in (0.300, 0.425)))
m = np.asarray(Image.fromarray((m * 255).astype('u1')).filter(ImageFilter.GaussianBlur(9))) > 127                       # no sharp corners
# the name, cut out of the panel
on, t, z = side(0.600, -0.150, 0.150)
pic = np.asarray(Image.open(os.path.join(here, '..', 'analyzer', 'label.png')).convert('L'))[28:105, 24:320] < 110; wide = 0.315; tall = wide * pic.shape[0] / pic.shape[1]
x = ((t - rad(45)) * 0.6 / wide + 0.5) * pic.shape[1]; y = (0.5 - (z - 0.028) / tall) * pic.shape[0]; ok = on & (x >= 0) & (x < pic.shape[1]) & (y >= 0) & (y < pic.shape[0]); m[ok] &= ~pic[y[ok].astype(int), x[ok].astype(int)]
m &= ~(on & (np.abs(t - rad(45)) * 0.6 < wide / 2) & (np.abs(z + 0.058) < 0.009))
# the screen on the side plate, with the curve of the analysis
x, z = flat(90, 0.577); m &= ~((np.abs(x) < 0.160) & (np.abs(z + 0.014) < 0.092)); m |= stroke(0.0065, *(on_flat(90, 0.577, *g) for g in ((-0.110, -0.060), (-0.060, -0.060), (-0.010, 0.040), (0.045, -0.060), (0.110, -0.060))))
i = np.zeros((h // D, w // D, 4), 'u1'); i[..., :3] = 255; i[..., 3] = (m.reshape(h // D, D, w // D, D).mean((1, 3)) * 255).round(); f = os.path.join(here, '..', '..', 'GameData', 'Relab', 'PluginData', 'analyzer.png'); Image.fromarray(i).save(f, optimize=True)
print(i.shape, 'window at', round(-0.615 * sa, 4), round(-0.615 * ca * se, 4), 'axes', (round(ca, 3), round(-sa * se, 3)), (0, round(ce, 3)))
