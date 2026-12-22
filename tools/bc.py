"""Colours of DXT blocks. A block of 4 x 4 pixels has two colours and two steps between them; Pillow picks them poorly, which leaves
specks along sharp drawings. This tries every pair of colours of the block, keeps the best one and then refines it."""
import numpy as np
W = np.array([0.30, 0.59, 0.11], 'f') ** 0.5; STEP = np.array([[1, 0], [0, 1], [2 / 3, 1 / 3], [1 / 3, 2 / 3]], 'f'); A, B = np.triu_indices(16, 1); LV = np.array([31, 63, 31], 'f')
def snap(c): return np.round(np.clip(c, 0, 1) * LV) / LV
def fit(px, a, b):
    """px (n, 16, 3), a and b (n, k, 3): error and step of each pixel, for each pair"""
    pal = np.einsum('sc,cnkd->nksd', STEP, np.stack([a, b])); d = (((px[:, None, :, None] - pal[:, :, None]) * W) ** 2).sum(-1); return d.min(-1).sum(-1), d.argmin(-1)
def colours(px):
    n = len(px); at = np.arange(n); a, b = snap(px[:, A]), snap(px[:, B]); e, s = fit(px, a, b); k = e.argmin(1); a, b, e, s = a[at, k], b[at, k], e[at, k], s[at, k]
    for _ in range(4):
        w = STEP[s]; m = np.einsum('npi,npj->nij', w, w) + np.eye(2, dtype='f') * 1e-4; c = snap(np.linalg.solve(m, np.einsum('npi,npd->nid', w, px))); e2, s2 = fit(px, c[:, :1], c[:, 1:]); up = e2[:, 0] < e - 1e-7
        a, b, e, s = np.where(up[:, None], c[:, 0], a), np.where(up[:, None], c[:, 1], b), np.where(up, e2[:, 0], e), np.where(up[:, None], s2[:, 0], s)
    return a, b, s
def better(im, data, fmt):
    h, w = im.shape[:2]
    if h < 4: return data
    px = im[..., :3].astype('f').reshape(h // 4, 4, w // 4, 4, 3).transpose(0, 2, 1, 3, 4).reshape(-1, 16, 3) / 255; one, back = np.unique((px * 255).astype('u1').reshape(len(px), -1), axis=0, return_inverse=True); one = one.reshape(-1, 16, 3).astype('f') / 255
    r = [colours(one[i:i + 2048]) for i in range(0, len(one), 2048)]; a, b, s = (np.concatenate(q) for q in zip(*r))
    c = [(np.round(q * LV).astype('u4') * np.array([2048, 32, 1], 'u4')).sum(1) for q in (a, b)]; s = s.astype('u4')
    # the first colour must be the greater one, or the block means something else
    turn = c[0] < c[1]; c0, c1 = np.where(turn, c[1], c[0]), np.where(turn, c[0], c[1]); s = np.where(turn[:, None], s ^ 1, s); s[c0 == c1] = 0
    out = np.zeros((len(one), 2), 'u4'); out[:, 0] = c0 | c1 << 16; out[:, 1] = (s << (2 * np.arange(16, dtype='u4'))).sum(1); d = np.frombuffer(data, '<u4').reshape(len(px), -1).copy(); d[:, -2:] = out[back.ravel()]; return d.astype('<u4').tobytes()
