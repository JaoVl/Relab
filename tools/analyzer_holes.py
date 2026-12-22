"""python tools/analyzer_holes.py <model.mu>...: looks at the part from all around, as the game draws it, and counts where the first thing in the way
is the back of a face. The game does not draw backs, so there one sees through the part."""
import sys, os, math
import numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); import mu
def look(path, views=110, side=62):
    tri = []
    for k in mu.read(path)['root']['kids']:
        if k['name'] in ('Body', 'Rotor'): v = np.array(k['mesh']['verts'], 'f') + np.array(k['pos'], 'f'); tri.append(v[np.array(k['mesh']['tris'][0]).reshape(-1, 3)])
    t = np.concatenate(tri); mid = (t.min((0, 1)) + t.max((0, 1))) / 2; t = t - mid; size = np.linalg.norm(t, axis=-1).max(); bad = total = 0; spots = []; rnd = np.random.default_rng(1)
    for i in range(views):
        z = 1 - (2 * i + 1) / views; a = i * 2.39996; d = -np.array([math.sqrt(1 - z * z) * math.cos(a), z, math.sqrt(1 - z * z) * math.sin(a)]); u = np.cross(d, [0, 1, 0.01]); u /= np.linalg.norm(u); w = np.cross(u, d)
        g = (rnd.random((side * side, 2)) * 2 - 1) * size; p = np.stack([t @ u, t @ w], -1); depth = t @ d; best = np.full(len(g), np.inf); back = np.zeros(len(g), bool)
        e1, e2 = p[:, 1] - p[:, 0], p[:, 2] - p[:, 0]; det = e1[:, 0] * e2[:, 1] - e1[:, 1] * e2[:, 0]
        for j in np.nonzero(np.abs(det) > 1e-9)[0]:
            q = g - p[j, 0]; b = (q[:, 0] * e2[j, 1] - q[:, 1] * e2[j, 0]) / det[j]; c = (e1[j, 0] * q[:, 1] - e1[j, 1] * q[:, 0]) / det[j]; h = depth[j, 0] + b * (depth[j, 1] - depth[j, 0]) + c * (depth[j, 2] - depth[j, 0]); on = (b >= 0) & (c >= 0) & (b + c <= 1) & (h < best - 1e-5)
            best[on] = h[on]; back[on] = np.dot(np.cross(t[j, 1] - t[j, 0], t[j, 2] - t[j, 0]), d) > 0
        hit = np.isfinite(best); bad += (hit & back).sum(); total += hit.sum(); spots += [(g[k, 0] * u + g[k, 1] * w + best[k] * d + mid).round(2) for k in np.nonzero(hit & back)[0]]
    print(os.path.basename(path), 'see-through: %d of %d (%.3f %%)' % (bad, total, 100 * bad / total)); s = np.array(spots)
    if len(s): v, n = np.unique(np.stack([np.hypot(s[:, 0], s[:, 2]).round(2), np.abs(s[:, 1])], -1), axis=0, return_counts=True); print('  radius, height, times:', [(float(v[i, 0]), float(v[i, 1]), int(n[i])) for i in np.argsort(-n)[:12]])
for p in sys.argv[1:]: look(p)
