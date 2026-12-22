"""After analyzer.py and analyzer_low.py, in the same namespace: atlas, bakes and the raw mesh file. BAKE = output folder."""
import json, numpy as np
SIZE = 2048; PIVOT = globals().get('PIVOT', (0, RY, 0))
def use(objs):
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs: o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
solid = [o for o in made if o['group'] != 'glass']; glass = [o for o in made if o['group'] == 'glass']
# faces no ray can leave are never seen: they go, and leave room in the atlas
from mathutils.bvhtree import BVHTree
vv, ff = [], []
for o in solid: k = len(vv); vv += [v.co.copy() for v in o.data.vertices]; ff += [[k + i for i in f.vertices] for f in o.data.polygons]
tree = BVHTree.FromPolygons(vv, ff); ball = [Vector((math.sqrt(1 - z * z) * math.cos(t), math.sqrt(1 - z * z) * math.sin(t), z)) for z, t in ((1 - (2 * i + 1) / 220, i * 2.39996) for i in range(220))]; lost = 0
def seen(o, f):
    c = f.center; spots = [c] + [c.lerp(o.data.vertices[i].co, 0.92) for i in f.vertices]
    return any(d.dot(f.normal) > 0.03 and tree.ray_cast(q + f.normal * 0.0004, d)[0] is None for q in spots for d in ball)
for o in solid:
    gone = [f.index for f in o.data.polygons if not seen(o, f)]; lost += len(gone)
    if gone: bm = bmesh.new(); bm.from_mesh(o.data); bm.faces.ensure_lookup_table(); bmesh.ops.delete(bm, geom=[bm.faces[i] for i in gone], context='FACES_ONLY'); bm.to_mesh(o.data); bm.free()
for o in [o for o in solid if not o.data.polygons]: solid.remove(o); bpy.data.objects.remove(o)
for o in solid:
    m = o.data
    if 'UVMap' not in m.uv_layers: m.uv_layers.new(name='UVMap')
    m.uv_layers['UVMap'].active = True; m.uv_layers['UVMap'].active_render = True
# the big rings become strips: a quarter turn long, and the four quarters (and both ends) share it
RINGS = ('Collar', 'Trim'); kind = lambda o: o.name.split('.')[0]; ring = [o for o in solid if kind(o) in RINGS]; flat = [o for o in solid if kind(o) not in RINGS]
paint = {o: o.data.materials[0] for o in solid}
for o in solid: o.data.materials[0] = None # a picture in the material would stretch its island
use(flat); bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.uv.smart_project(angle_limit=math.radians(60), island_margin=0.002, area_weight=0.0, correct_aspect=False, scale_to_bounds=False); bpy.ops.object.mode_set(mode='OBJECT')
def uvarea(o):
    d = o.data.uv_layers['UVMap'].data; t = 0
    for f in o.data.polygons:
        p = [d[l].uv for l in f.loop_indices]; t += abs(sum(p[i - 1].x * p[i].y - p[i].x * p[i - 1].y for i in range(len(p)))) / 2
    return t
unit = math.sqrt(sum(uvarea(o) for o in flat) / sum(f.area for o in flat for f in o.data.polygons))
for o in ring:
    m = o.data; d = m.uv_layers['UVMap'].data; vs = [v.co for v in m.vertices]; up = sum(v.z for v in vs) > 0; prof = []; at = 0
    # the profile in order, by walking the first column of vertices (lathe makes ring after ring of N_)
    col = [vs[i] for i in range(0, len(vs), N_)]; mark = [0]
    for p, q in zip(col, col[1:] + col[:1]): mark.append(mark[-1] + math.hypot(math.hypot(q.x, q.y) - math.hypot(p.x, p.y), q.z - p.z))
    for f in m.polygons:
        rows = {m.loops[l].vertex_index // N_ for l in f.loop_indices}; cols = {m.loops[l].vertex_index % N_ for l in f.loop_indices}; lastrow = len(col) - 1; wrap = lastrow > 1 and rows == {0, lastrow}; c0 = N_ - 1 if cols == {0, N_ - 1} else min(cols)
        for l in f.loop_indices:
            r, c = divmod(m.loops[l].vertex_index, N_); side = (c - c0) % N_; h = mark[-1] if wrap and r == 0 else mark[r]
            d[l].uv = ((c0 % (N_ // 4) + side) * 2 * pi * 0.6 / N_ * unit, h * unit)
# sides of the panels and boxes, seen only at a slant, take half the room (moved apart so they are packed on their own)
SLAB = ('Panel', 'Bay', 'Fins', 'Drawer', 'Foot')
def turned_away(o):
    m = o.data; w = np.zeros(len(m.loops) * 2, bool)
    if kind(o) in SLAB:
        c = sum((v.co for v in m.vertices), Vector()) / len(m.vertices); c = Vector((c.x, c.y, 0)).normalized()
        for f in m.polygons:
            if f.normal.dot(c) < 0.5 or kind(o) == 'Foot':
                for l in f.loop_indices: w[2 * l:2 * l + 2] = True
    return w
# less room for what nobody looks at, more for what is read up close
room = {'Core': 0.15, 'WellBack': 0.3, 'Well': 0.7, 'End': 0.45, 'Collar': 0.8, 'Trim': 0.7, 'Frame': 1.8, 'Panel': 1.1, 'Knob': 2.2, 'Tube': 1.3, 'Plate': 1.1}
for n_, o in enumerate(solid):
    away = 10 * (RINGS.index(kind(o)) if kind(o) in RINGS else n_ + 2); k = room.get(o.name.split('.')[0], 1.0); d = o.data.uv_layers['UVMap'].data; a = np.empty(len(d) * 2, 'f'); d.foreach_get('uv', a); a = a * k; side = turned_away(o); a[side] = a[side] * 0.5 + 3; a[0::2] += away; d.foreach_set('uv', a)
use(solid); bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.uv.select_all(action='SELECT'); bpy.ops.uv.pack_islands(rotate=True, scale=True, merge_overlap=True, shape_method='CONCAVE', margin_method='FRACTION', margin=0.004); bpy.ops.object.mode_set(mode='OBJECT')
for o in solid: o.data.materials[0] = paint[o]
# the hazard stripe has three colours at its edge and a compressed block holds two: its corners go to the corners of blocks (4 pixels of the game's texture)
GRID = 4 / (1024 if 'WZ' not in globals() else 512)
for o in [h for h in HIGH if kind(h) == 'Stripe']:
    c = sum((v.co for v in o.data.vertices), Vector()) / 4; best = min(((f.center - c).length, l_, f) for l_ in solid if kind(l_) == 'Bay' for f in l_.data.polygons if abs(f.normal.y) > 0.9 and f.center.y > 0.5); f = best[2]; m = best[1].data; uv = m.uv_layers['UVMap'].data
    p, q, r = [m.vertices[m.loops[l].vertex_index].co for l in f.loop_indices[:3]]; tp, tq, tr = [uv[l].uv for l in f.loop_indices[:3]]; M_ = np.array([[*(q - p).xz], [*(r - q).xz]]); T_ = np.array([[*(tq - tp)], [*(tr - tq)]]); J = np.linalg.solve(M_, T_)
    for v in o.data.vertices: t = np.array(tp) + (np.array(v.co.xz) - np.array(p.xz)) @ J; v.co.x, v.co.z = np.array(p.xz) + (np.round(t / GRID) * GRID - np.array(tp)) @ np.linalg.inv(J)
    print('STRIPE', [tuple(round(x, 3) for x in v.co) for v in o.data.vertices])
S.render.engine = 'CYCLES'; bk = S.render.bake; 
mats = {o.data.materials[0] for o in HIGH}
# what is baked together: a piece takes its picture only from its own detailed pieces, never from a neighbour that touches it
PASS = (('Collar Drawer Frame Rail Knob WellBack Plate Bumper', 'Latch Screen Mark'), ('End Bay Fins Case', 'EndRib Screw CaseName Led Key Switch Socket Stripe Intake DrawerGap Fin Band'), ('Core Trim Handle Hub Foot', ''), ('Rim HandleLeg RailLeg FinPost Tube Panel', 'RimBolt Cap PanelScrew Name Name2'), ('Well', 'RimLight'))
def melt(o): use(o); bpy.ops.object.join(); return bpy.context.view_layer.objects.active
def copied(o):
    c = o.copy(); c.data = o.data.copy(); S.collection.objects.link(c)
    if kind(o) in RINGS: # the four quarters share one strip: it is taken away from the window, whose shade would show on all of them
        bm = bmesh.new(); bm.from_mesh(c.data); bmesh.ops.delete(bm, geom=[f for f in bm.faces if min(f.calc_center_median().xy) < 0], context='FACES_ONLY'); bm.to_mesh(c.data); bm.free()
    return c
for o in solid: o.data.materials.clear(); o.data.materials.append(LOW)
steps = []
for low_, more in PASS:
    a = [o for o in solid if kind(o) in low_.split()]; b = [o for o in HIGH if kind(o) in (low_ + ' ' + more).split()]; assert not a or b, low_
    if a: steps.append((a, b))
assert sum(len(a) for a, b in steps) == len(solid) and sum(len(b) for a, b in steps) == len(HIGH), [kind(o) for o in HIGH if not any(o in b for a, b in steps)]
steps = [(melt([copied(o) for o in a]), melt(b)) for a, b in steps]; HIGH = [b for a, b in steps]
for o in solid: o.hide_render = True
try:
    p_ = bpy.context.preferences.addons['cycles'].preferences; p_.compute_device_type = 'OPTIX'; p_.get_devices()
    for d_ in p_.devices: d_.use = d_.type == 'OPTIX'
    S.cycles.device = 'GPU'
except Exception as e_: print('CPU:', e_)
bk.use_selected_to_active = True; bk.cage_extrusion = 0.018; bk.max_ray_distance = 0.075
def image(name, data):
    i = bpy.data.images.get(name)
    if i: bpy.data.images.remove(i)
    i = bpy.data.images.new(name, SIZE, SIZE, alpha=True); i.colorspace_settings.name = 'Non-Color' if data else 'sRGB'; return i
# the colours go on past the edge of each island, or the smaller sizes of the texture would mix with the empty space
def spread(img, empty):
    a = np.empty(SIZE * SIZE * 4, 'f'); img.pixels.foreach_get(a); a = a.reshape(SIZE, SIZE, 4); c, on = a[..., :3], a[..., 3] > 0.5
    for _ in range(12):
        t = np.zeros_like(c); k = np.zeros((SIZE, SIZE), 'f')
        for ax, d in ((0, 1), (0, -1), (1, 1), (1, -1)): n = np.roll(on, d, ax); t += np.roll(c, d, ax) * n[..., None]; k += n
        new = ~on & (k > 0); c[new] = t[new] / k[new][:, None]; on = on | new
    c[~on] = empty; a[..., 3] = 1; img.pixels.foreach_set(a.ravel()); img.update()
def bake(name, kind, data, samples, source=None):
    import time; t0 = time.time()
    img = image(name, data); undo = []; S.cycles.samples = samples
    t = LOW.node_tree; n = t.nodes.new('ShaderNodeTexImage'); n.image = img; t.nodes.active = n; undo.append((t, n))
    for m in mats:
        t = m.node_tree; b = next(x for x in t.nodes if x.type == 'BSDF_PRINCIPLED')
        if source:
            e = t.nodes.new('ShaderNodeEmission'); out = next(x for x in t.nodes if x.type == 'OUTPUT_MATERIAL'); source(t, b, e); t.links.new(e.outputs[0], out.inputs['Surface']); undo.append((t, e, out, b))
        if kind == 'NORMAL':
            v = t.nodes.new('ShaderNodeBevel'); v.samples = 8; v.inputs['Radius'].default_value = 0.004; t.links.new(v.outputs['Normal'], b.inputs['Normal']); undo.append((t, v))
    for k, (o, h) in enumerate(steps):
        for q, _ in steps: q.hide_render = q is not o
        use([o, h]); bpy.ops.object.bake(type=kind, use_clear=k == 0, margin=0, uv_layer='UVMap')
    for u in undo:
        if len(u) == 4: u[0].links.new(u[3].outputs[0], u[2].inputs['Surface'])
        u[0].nodes.remove(u[1])
    spread(img, (0.5, 0.5, 1) if kind == 'NORMAL' else (0, 0, 0)); img.filepath_raw = os.path.join(BAKE, name + '.png'); img.file_format = 'PNG'; img.save(); print('BAKE', name, round(time.time() - t0, 1), flush=True)
def follow(t, sock, e):
    if sock.links: t.links.new(sock.links[0].from_socket, e.inputs['Color'])
    else: e.inputs['Color'].default_value = tuple(sock.default_value)
shine = {m.node_tree: m.get('gloss') for m in mats}
def color(t, b, e): follow(t, b.inputs['Base Color'], e)
def gloss(t, b, e): g = shine[t] if shine.get(t) else 0.6 * (1 - b.inputs['Roughness'].default_value) * (1.0 if b.inputs['Metallic'].default_value else 0.55); e.inputs['Color'].default_value = (g, g, g, 1)
def glow(t, b, e):
    if b.inputs['Emission Strength'].default_value > 0: follow(t, b.inputs['Emission Color'], e)
    else: e.inputs['Color'].default_value = (0, 0, 0, 1)
bake('color', 'EMIT', False, 16, color); bake('gloss', 'EMIT', True, 1, gloss); bake('glow', 'EMIT', False, 4, glow); bake('normal', 'NORMAL', True, 16); bake('ao', 'AO', True, 48)

def join(name, objs):
    use(objs); bpy.ops.object.join(); o = bpy.context.view_layer.objects.active; o.name = o.data.name = name
    d = o.modifiers.new('tri', 'TRIANGULATE'); d.keep_custom_normals = True; bpy.ops.object.modifier_apply(modifier='tri'); return o
parts = [[o for o in solid if o['group'] == g_] for g_ in ('body', 'rotor')]; body = join('Body', parts[0]); rotor = join('Rotor', parts[1]); glass = join('Glass', glass); glass.hide_render = True
for a, b in steps: bpy.data.objects.remove(a)

# raw mesh in the game's axes: x, z up, y forward; the mirror also turns the triangles around
def dump(o, at=(0, 0, 0)):
    m = o.data; m.calc_loop_triangles(); uv = m.uv_layers['UVMap'] if 'UVMap' in m.uv_layers else None
    if uv: m.calc_tangents(uvmap='UVMap')
    seen = {}; r = dict(verts=[], normals=[], uv=[], tangents=[], tris=[])
    for t in m.loop_triangles:
        for l in (t.loops[0], t.loops[2], t.loops[1]):
            v = m.vertices[m.loops[l].vertex_index].co; n = m.corner_normals[l].vector; u = tuple(uv.data[l].uv) if uv else (0, 0); g = m.loops[l].tangent if uv else (1, 0, 0); s = -m.loops[l].bitangent_sign if uv else 1
            k = tuple(round(x, 5) for x in (*v, *n, *u, s))
            if k not in seen:
                seen[k] = len(r['verts']); r['verts'].append((v[0] - at[0], v[2] - at[2], v[1] - at[1])); r['normals'].append((n[0], n[2], n[1])); r['uv'].append(u); r['tangents'].append((g[0], g[2], g[1], s))
            r['tris'].append(seen[k])
    return r
json.dump(dict(body=dump(body), rotor=dump(rotor, PIVOT), glass=dump(glass), pivot=(PIVOT[0], PIVOT[2], PIVOT[1])), open(os.path.join(BAKE, 'mesh.json'), 'w'))
glass.hide_render = False
for o in HIGH: o.hide_render = True; o.hide_set(True)
for o in (body, rotor): o.hide_render = False
result = {'lost': lost}; result.update({n: (len(o.data.loop_triangles)) for n, o in (('body', body), ('rotor', rotor), ('glass', glass))})
