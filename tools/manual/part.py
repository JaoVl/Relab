"""The 1.25 m part as a one-colour symbol, seen from the angle of the first picture. python tools/manual/part.py
Every pixel is traced back to the drum: u, v = right and up on the page, in metres. The samples in the window are drawn by ManualPages.cs, because they turn."""
import os, numpy as np
from PIL import Image
here = os.path.dirname(os.path.abspath(__file__)); K, D = 500, 4; a, e = np.radians(18), np.radians(16); sa, ca, se, ce = np.sin(a), np.cos(a), np.sin(e), np.cos(e)
w, h = int(1.32 * K) * D, int(0.88 * K) * D; u, v = np.meshgrid((np.arange(w) + 0.5) / (K * D) - 0.66, 0.44 - (np.arange(h) + 0.5) / (K * D)); m = np.zeros((h, w), bool)
def side(r, z0, z1): # the round side of a cylinder: angle around it (0 = front) and height
    t = np.arcsin(np.clip(u / r, -1, 1)); z = (v + r * np.cos(t) * se) / ce; return (np.abs(u) < r) & (z > z0) & (z < z1), t + a, z
def top(r, z): return (u / r) ** 2 + ((v - z * ce) / (r * se)) ** 2 < 1
m |= side(0.625, -0.25, -0.187)[0]
on, t, z = side(0.600, -0.163, 0.163); m &= ~side(0.600, -0.187, 0.187)[0]; m |= on; near = lambda deg, half: np.abs(t - np.radians(deg)) * 0.6 < half
for g in (-65, -25, 25, 65): m &= ~(on & near(g, 0.011))
m &= ~(on & near(-44, 0.017) & (np.abs(z) < 0.095))                                    # rail
m &= ~(on & (t > np.radians(74)) & (t < np.radians(98)) & (z > -0.06) & (z < 0.115))   # screen
# the name, cut out of the plate
pic = np.asarray(Image.open(os.path.join(here, '..', 'analyzer', 'label.png')).convert('L'))[28:105, 24:320] < 110; wide = 0.350; tall = wide * pic.shape[0] / pic.shape[1]
x = ((t - np.radians(45)) * 0.6 / wide + 0.5) * pic.shape[1]; y = (0.5 - (z - 0.028) / tall) * pic.shape[0]; ok = on & (x >= 0) & (x < pic.shape[1]) & (y >= 0) & (y < pic.shape[0]); m[ok] &= ~pic[y[ok].astype(int), x[ok].astype(int)]
m &= ~(on & near(45, wide / 2) & (np.abs(z + 0.062) < 0.009))
# window, on a flat plate in front
px = (u + 0.615 * sa) / ca; pz = (v + px * sa * se + 0.615 * ca * se) / ce; r = np.hypot(px, pz); m &= ~(r < 0.190); m |= (r < 0.168) & (r > 0.118)
# lid
m &= ~side(0.625, 0.163, 0.25)[0]; m |= side(0.625, 0.187, 0.25)[0]; m &= ~top(0.626, 0.25); m |= top(0.600, 0.25) & ~(top(0.470, 0.25) & ~top(0.440, 0.25))
i = np.zeros((h // D, w // D, 4), 'u1'); i[..., :3] = 255; i[..., 3] = (m.reshape(h // D, D, w // D, D).mean((1, 3)) * 255).round(); f = os.path.join(here, '..', '..', 'GameData', 'Relab', 'Icons', 'analyzer.png'); Image.fromarray(i).save(f, optimize=True)
print(i.shape, 'window at', round(-0.615 * sa, 4), round(-0.615 * ca * se, 4), 'axes', (round(ca, 3), round(-sa * se, 3)), (0, round(ce, 3)))
