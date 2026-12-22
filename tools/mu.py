"""Reads and writes KSP .mu models. Object: dict(name, pos, rot, scale, tag, layer, mesh, mats, collider, kids)."""
import struct, io

class R:
    def __init__(s, b): s.f = io.BytesIO(b)
    def i(s): return struct.unpack('<i', s.f.read(4))[0]
    def b(s): return s.f.read(1)[0]
    def fl(s, n): return struct.unpack('<%df' % n, s.f.read(4 * n))
    def st(s):
        n = sh = 0
        while True:
            c = s.b(); n |= (c & 127) << sh; sh += 7
            if c < 128: return s.f.read(n).decode()

def read(path):
    r = R(open(path, 'rb').read()); assert r.i() == 76543; m = dict(version=r.i(), title=r.st()); mats = m['materials'] = []; tex = m['textures'] = []; V = m['version']
    def mesh():
        assert r.i() == 13; n, subs = r.i(), r.i(); d = dict(subs=subs, tris=[])
        while True:
            k = r.i()
            if k == 22: return d
            if k == 14: d['verts'] = [r.fl(3) for _ in range(n)]
            elif k in (15, 16): d['uv' if k == 15 else 'uv2'] = [r.fl(2) for _ in range(n)]
            elif k == 17: d['normals'] = [r.fl(3) for _ in range(n)]
            elif k == 18: d['tangents'] = [r.fl(4) for _ in range(n)]
            elif k == 19: c = r.i(); d['tris'].append(struct.unpack('<%di' % c, r.f.read(4 * c)))
            elif k == 35: d['colors'] = [r.f.read(4) for _ in range(n)]
            else: raise ValueError('mesh %d' % k)
    def obj():
        o = dict(name=r.st(), pos=r.fl(3), rot=r.fl(4), scale=r.fl(3), kids=[])
        while True:
            b = r.f.read(4)
            if not b: return o
            k = struct.unpack('<i', b)[0]
            if k == 0: o['kids'].append(obj())
            elif k == 1: return o
            elif k == 24: o['tag'] = r.st(); o['layer'] = r.i()
            elif k == 7: o['mesh'] = mesh()
            elif k == 8:
                o['shadow'] = (r.b(), r.b()) if V >= 1 else None; o['mats'] = [r.i() for _ in range(r.i())]
            elif k == 25: o['collider'] = ('mesh', r.b(), r.b(), mesh())
            elif k == 26: o['collider'] = ('sphere', r.b(), r.fl(4))
            elif k == 27: o['collider'] = ('capsule', r.b(), r.fl(2), r.i(), r.fl(3))
            elif k == 28: o['collider'] = ('box', r.b(), r.fl(6))
            elif k == 10:
                for _ in range(r.i()):
                    a = dict(name=r.st(), shader=r.st(), props=[]); assert V >= 4
                    for _ in range(r.i()):
                        n, t = r.st(), r.i(); a['props'].append((n, t, r.fl(4) if t < 2 else r.fl(1) if t < 4 else (r.i(), r.fl(4))))
                    mats.append(a)
            elif k == 12:
                for _ in range(r.i()): tex.append((r.st(), r.i()))
            else: raise ValueError('object %d at %d' % (k, r.f.tell()))
    m['root'] = obj(); m['rest'] = len(r.f.read()); return m

def write(path, m):
    o = io.BytesIO(); i = lambda *v: o.write(struct.pack('<%di' % len(v), *v)); fl = lambda v: o.write(struct.pack('<%df' % len(v), *v)); by = lambda *v: o.write(bytes(v))
    def st(s):
        b = s.encode(); n = len(b)
        while n > 127: by(n & 127 | 128); n >>= 7
        by(n); o.write(b)
    def mesh(d):
        i(13, len(d['verts']), len(d['tris']))
        for k, n in ((14, 'verts'), (15, 'uv'), (17, 'normals'), (18, 'tangents')):
            if n in d:
                i(k)
                for v in d[n]: fl(v)
        for t in d['tris']: i(19, len(t)); i(*t)
        i(22)
    def obj(a, root=False):
        st(a['name']); fl(a['pos']); fl(a['rot']); fl(a['scale']); i(24); st(a.get('tag', 'Untagged')); i(a.get('layer', 0))
        if 'collider' in a: i(25); by(0, 1); mesh(a['collider'][3])
        if 'mesh' in a: i(7); mesh(a['mesh'])
        if 'mats' in a: i(8); by(1, 1); i(len(a['mats']), *a['mats'])
        for k in a['kids']: i(0); obj(k); i(1)
        if root:
            i(10, len(m['materials']))
            for x in m['materials']:
                st(x['name']); st(x['shader']); i(len(x['props']))
                for n, t, v in x['props']:
                    st(n); i(t)
                    if t == 4: i(v[0]); fl(v[1])
                    else: fl(v)
            i(12, len(m['textures']))
            for n, t in m['textures']: st(n); i(t)
    i(76543, 5); st(m['title']); obj(m['root'], True); open(path, 'wb').write(o.getvalue())
