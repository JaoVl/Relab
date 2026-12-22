"""Sample Analyzer model. Run inside Blender: exec(open('tools/analyzer.py').read(), {'OUT': <folder with labels>})
Z is up, the front looks at -Y. 1.25 m wide, 0.5 m tall."""
import bpy, bmesh, math, os
from mathutils import Matrix, Vector
OUT = globals().get('OUT', '.')
S = bpy.data.scenes.get('Analyzer')
if S: 
    for o in list(S.objects): bpy.data.objects.remove(o)
else: S = bpy.data.scenes.new('Analyzer')
bpy.context.window.scene = S
pi = math.pi

# ---------- materials
def mat(name, color, rough=0.5, metal=0.0, glow=None, image=None, over=False, wear=0.0, alpha=1.0):
    m = bpy.data.materials.get(name)
    if m: bpy.data.materials.remove(m)
    m = bpy.data.materials.new(name); m.use_nodes = True; t = m.node_tree; b = next(n for n in t.nodes if n.type == 'BSDF_PRINCIPLED'); N = t.nodes.new; L = t.links.new
    b.inputs['Roughness'].default_value = rough; b.inputs['Metallic'].default_value = metal; b.inputs['Base Color'].default_value = (*color, 1)
    if image:
        i = N('ShaderNodeTexImage'); i.image = bpy.data.images.load(os.path.join(OUT, image), check_existing=True); i.image.reload(); u = N('ShaderNodeUVMap'); u.uv_map = 'pic'; L(u.outputs['UV'], i.inputs['Vector']); L(i.outputs['Color'], b.inputs['Base Color'])
        if glow: L(i.outputs['Color'], b.inputs['Emission Color']); b.inputs['Emission Strength'].default_value = glow
    elif glow:
        b.inputs['Emission Color'].default_value = (*color, 1); b.inputs['Emission Strength'].default_value = glow
    if wear and (over or not image):
        # paint slightly uneven, dirt in the corners, edges worn to a lighter tone
        no = N('ShaderNodeTexNoise'); no.inputs['Scale'].default_value = 9; no.inputs['Detail'].default_value = 8
        co = N('ShaderNodeTexCoord'); L(co.outputs['Object'], no.inputs['Vector'])
        r = N('ShaderNodeValToRGB'); r.color_ramp.elements[0].position = 0.3; r.color_ramp.elements[1].position = 0.75
        r.color_ramp.elements[0].color = (*[c * (1 - 0.28 * wear) for c in color], 1); r.color_ramp.elements[1].color = (*[min(1, c * 1.05) for c in color], 1); L(no.outputs['Fac'], r.inputs['Fac'])
        be = N('ShaderNodeBevel'); be.samples = 6; be.inputs['Radius'].default_value = 0.006; ge = N('ShaderNodeNewGeometry')
        dot = N('ShaderNodeVectorMath'); dot.operation = 'DOT_PRODUCT'; L(be.outputs['Normal'], dot.inputs[0]); L(ge.outputs['Normal'], dot.inputs[1])
        ed = N('ShaderNodeMapRange'); ed.inputs['From Min'].default_value = 0.985; ed.inputs['From Max'].default_value = 0.88; L(dot.outputs['Value'], ed.inputs['Value'])
        mu_ = N('ShaderNodeMath'); mu_.operation = 'MULTIPLY'; L(ed.outputs['Result'], mu_.inputs[0]); L(no.outputs['Fac'], mu_.inputs[1])
        mx = N('ShaderNodeMix'); mx.data_type = 'RGBA'; L(mu_.outputs['Value'], mx.inputs['Factor']); L(r.outputs['Color'], mx.inputs[6]); mx.inputs[7].default_value = (0.62, 0.62, 0.60, 1) if sum(color) < 1.6 else (0.34, 0.33, 0.31, 1)
        last = mx.outputs[2]
        if over: # printed on the paint: white in the picture lets the paint show
            ov = N('ShaderNodeMix'); ov.data_type = 'RGBA'; ov.blend_type = 'MULTIPLY'; ov.inputs['Factor'].default_value = 1; L(last, ov.inputs[6]); L(i.outputs['Color'], ov.inputs[7]); last = ov.outputs[2]
        L(last, b.inputs['Base Color'])
    if alpha < 1: b.inputs['Alpha'].default_value = alpha
    return m
WHITE = mat('White', (0.66, 0.64, 0.59), 0.45, wear=1); DARK = mat('Dark', (0.055, 0.058, 0.065), 0.5, wear=0.8); METAL = mat('Metal', (0.36, 0.36, 0.37), 0.32, 0.6, wear=0.9)
INK = mat('Ink', (0.016, 0.016, 0.018), 0.45, wear=0.5); LIME = mat('Lime', (0.36, 0.60, 0.012), 0.45, wear=0.7); BLACK = mat('Black', (0.012, 0.012, 0.014), 0.6); VIAL = mat('Vial', (0.42, 1.0, 0.02), 0.3, glow=1.6); BLUE = mat('Vial2', (0.05, 0.55, 1.0), 0.3, glow=1.6); AMBER = mat('Vial3', (1.0, 0.36, 0.02), 0.3, glow=1.6)
LAMP = mat('Lamp', (0.75, 0.95, 0.6), 0.4, glow=0.9); GLASS = mat('Glass', (0.5, 0.7, 0.65), 0.05, alpha=0.16)
LABEL = mat('Label', (0.66, 0.64, 0.59), 0.45, image='label.png', over=True, wear=1); SCREEN = mat('Screen', (1, 1, 1), 0.2, image='screen.png', glow=1.0); SCREEN['gloss'] = 1.0; STRIPE = mat('Stripe', (1, 1, 1), 0.5, image='stripe.png'); INTAKE = mat('IntakeLabel', (0.66, 0.64, 0.59), 0.45, image='intake.png', over=True, wear=1)

# ---------- shapes
made = []
def add(name, bm, m, a=0, group='body', smooth=35, bevel=0, seg=1):
    if bevel:
        bm.normal_update(); e = [x for x in bm.edges if len(x.link_faces) == 2 and x.calc_face_angle(0) > math.radians(40)]
        bmesh.ops.bevel(bm, geom=e, offset=bevel, segments=seg, profile=0.6, affect='EDGES', clamp_overlap=True)
    bm.transform(Matrix.Rotation(a, 4, 'Z')); bm.normal_update(); me = bpy.data.meshes.new(name); bm.to_mesh(me); bm.free(); me.materials.append(m)
    o = bpy.data.objects.new(name, me); S.collection.objects.link(o); o['group'] = group; me.shade_smooth()
    if smooth: me.set_sharp_from_angle(angle=math.radians(smooth))
    made.append(o); return o
def box(name, m, x, y, z, w, d, h, a=0, bevel=0.004, seg=1, rot=None, **k):
    bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1); bm.transform(Matrix.Diagonal((w, d, h, 1)))
    if rot: bm.transform(rot)
    bm.transform(Matrix.Translation((x, y, z))); return add(name, bm, m, a, bevel=bevel, seg=seg, **k)
AX = {'x': Matrix.Rotation(pi / 2, 4, 'Y'), 'y': Matrix.Rotation(pi / 2, 4, 'X'), 'z': Matrix.Identity(4)}
def tube(name, m, x, y, z, r, l, axis='y', a=0, n=20, r2=None, bevel=0.003, seg=1, **k):
    bm = bmesh.new(); bmesh.ops.create_cone(bm, cap_ends=True, segments=n, radius1=r, radius2=r if r2 is None else r2, depth=l); bm.transform(AX[axis]); bm.transform(Matrix.Translation((x, y, z)))
    return add(name, bm, m, a, bevel=bevel, seg=seg, **k)
# ends of the drum look away from its middle; things in the window look out of it
UP = lambda prof: 0
# profile (radius, height) turned around an axis; closed = joins the last point to the first
# inside: True = an open wall seen from within, False = seen from outside
def lathe(name, m, prof, n=48, closed=False, axis='z', at=(0, 0, 0), a=0, inside=None, **k):
    bm = bmesh.new(); rings = []
    for r, h in prof: rings.append([bm.verts.new((r * math.cos(2 * pi * i / n), r * math.sin(2 * pi * i / n), h)) for i in range(n)] if r > 1e-6 else [bm.verts.new((0, 0, h))])
    for p, q in list(zip(rings, rings[1:])) + ([(rings[-1], rings[0])] if closed else []):
        for i in range(n):
            j = (i + 1) % n; f = [p[i % len(p)], p[j % len(p)], q[j % len(q)], q[i % len(q)]]; f = [v for n_, v in enumerate(f) if v not in f[:n_]]; bm.faces.new(f)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.normal_update()
    if inside is None and not closed: # an open cap faces away from the middle of its own height
        f = max(bm.faces, key=lambda f: abs(f.normal.z) * f.calc_area()); flip = f.normal.z * (f.calc_center_median().z - UP(prof)) < 0
    else: f = bm.faces[:][0]; c = f.calc_center_median(); flip = inside is not None and (f.normal.x * c.x + f.normal.y * c.y > 0) == inside
    if flip: bmesh.ops.reverse_faces(bm, faces=bm.faces)
    bm.transform(AX[axis]); bm.transform(Matrix.Translation(at)); return add(name, bm, m, a, **k)
def arc(name, m, mid, half, r0, r1, z0, z1, n=6, bevel=0.005, **k):
    bm = bmesh.new(); g = []
    for i in range(n + 1):
        t = math.radians(mid - half + 2 * half * i / n) - pi / 2; c, s = math.cos(t), math.sin(t); g.append([bm.verts.new((r * c, r * s, z)) for r, z in ((r0, z0), (r1, z0), (r1, z1), (r0, z1))])
    for p, q in zip(g, g[1:]):
        for i in range(4): bm.faces.new((p[i], q[i], q[(i + 1) % 4], p[(i + 1) % 4]))
    bm.faces.new(g[0]); bm.faces.new(g[-1]); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); return add(name, bm, m, 0, bevel=bevel, **k)
# picture on a flat face looking at -Y, or on the curve of the drum
def picture(name, m, x, y, z, w, h, a=0, curve=None, n=8, rot=None, **k):
    bm = bmesh.new(); uv = bm.loops.layers.uv.new('pic'); g = []
    for i in range(n + 1 if curve else 2):
        f = i / (n if curve else 1); px = -w / 2 + w * f; col = []
        for v in (0, 1):
            pz = z - h / 2 + h * v
            if curve: t = px / curve; p = Vector((curve * math.sin(t), -curve * math.cos(t), pz))
            else:
                p = Vector((px, 0, -h / 2 + h * v)); p = (rot @ p if rot else p) + Vector((x, y, z))
            col.append((bm.verts.new(p), (f, v)))
        g.append(col)
    for p, q in zip(g, g[1:]):
        f = bm.faces.new((p[0][0], q[0][0], q[1][0], p[1][0]))
        for l, c in zip(f.loops, (p[0], q[0], q[1], p[1])): l[uv].uv = c[1]
    return add(name, bm, m, a, smooth=0, **k)
def cut(o, tool):
    d = o.modifiers.new('cut', 'BOOLEAN'); d.object = tool; d.solver = 'EXACT'; dg = bpy.context.evaluated_depsgraph_get(); me = bpy.data.meshes.new_from_object(o.evaluated_get(dg)); o.modifiers.clear(); old = o.data; o.data = me; bpy.data.meshes.remove(old)
    o.data.set_sharp_from_angle(angle=math.radians(35))
def drop(o): made.remove(o); bpy.data.objects.remove(o)

# ---------- drum
F, R, B, L_ = 0, pi / 2, pi, -pi / 2
core = lathe('Core', DARK, [(0, -0.2), (0.52, -0.2), (0.52, 0.2), (0, 0.2)], 40)
for s in (1, -1):
    lathe('Collar', METAL, [(0.50, s * 0.187), (0.612, s * 0.187), (0.625, s * 0.198), (0.625, s * 0.238), (0.613, s * 0.25), (0.545, s * 0.25), (0.53, s * 0.236), (0.50, s * 0.236)], 48, True)
    lathe('End', DARK, [(0.529, s * 0.2365), (0.40, s * 0.2365), (0.39, s * 0.228), (0.24, s * 0.228), (0.23, s * 0.240), (0.19, s * 0.240), (0.18, s * 0.230), (0, s * 0.230)], 40)
    for i in range(8): t = 2 * pi * i / 8 + pi / 8; box('EndRib', METAL, 0, -0.315, s * 0.231, 0.03, 0.14, 0.012, t, 0.003)
    lathe('Trim', INK, [(0.50, s * 0.158), (0.603, s * 0.158), (0.603, s * 0.187), (0.50, s * 0.187)], 48, True)
for q in (45, 135, 225, 315):
    arc('Panel', WHITE, q, 18.2, 0.50, 0.600, -0.158, 0.158)
    for dx in (-0.155, 0.155):
        for z in (-0.13, 0.13): tube('PanelScrew', METAL, dx * 0.98, -0.578, z, 0.008, 0.006, 'y', math.radians(q), 8, bevel=0)

# ---------- flat bays on the four sides
hole = tube('Hole', BLACK, 0, -0.5, 0, 0.140, 0.24, 'y', F, 32, bevel=0)
for a in (F, R, B, L_):
    h = box('Bay', WHITE if a in (F, B) else DARK, 0, -0.51, 0, 0.478, 0.13, 0.318, a, 0.008, 2)
    if a == F: cut(h, hole); cut(core, hole)
drop(hole)

# front: round window with the sample carousel inside
lathe('Well', BLACK, [(0.1395, 0.39), (0.1395, 0.578)], 32, axis='y', inside=True); tube('WellBack', DARK, 0, -0.392, 0, 0.142, 0.01, 'y', n=32, bevel=0)
# it stands out past the trim, which would otherwise cut through it
lathe('Rim', METAL, [(0.137, 0.565), (0.137, 0.606), (0.143, 0.614), (0.168, 0.614), (0.176, 0.606), (0.176, 0.565)], 40, True, axis='y')
lathe('RimLight', LAMP, [(0.1385, 0.540), (0.1385, 0.556), (0.132, 0.556), (0.132, 0.540)], 32, True, axis='y')
for i in range(8): t = 2 * pi * i / 8 + pi / 8; tube('RimBolt', DARK, 0.156 * math.cos(t), -0.616, 0.156 * math.sin(t), 0.0075, 0.008, 'y', n=6, bevel=0)
# the window's glass: one flat plate of eight sides, its corners hidden inside the rim, with a faint glare painted on it
def glass_disc(r, y):
    bm = bmesh.new(); uv = bm.loops.layers.uv.new('UVMap'); f = bm.faces.new([bm.verts.new((r * math.cos(t), y, r * math.sin(t))) for t in (pi * i / 4 for i in range(8))]); f.normal_update()
    if f.normal.y > 0: f.normal_flip()
    for l in f.loops: l[uv].uv = (l.vert.co.x / r / 2 + 0.5, l.vert.co.z / r / 2 + 0.5)
    add('GlassDisc', bm, GLASS, group='glass', smooth=0)
glass_disc(0.1505, -0.590)
RY = -0.455 # the carousel turns around the Y axis through (0, RY, 0)
lathe('Plate', METAL, [(0, 0.452), (0.124, 0.452), (0.128, 0.448), (0.128, 0.436)], 32, axis='y', group='rotor')
lathe('Hub', INK, [(0, 0.500), (0.020, 0.500), (0.026, 0.494), (0.030, 0.452)], 20, axis='y', group='rotor')
for i in range(6):
    r = Matrix.Rotation(2 * pi * i / 6, 4, 'Y')
    def turned(o): o.data.transform(r); return o
    turned(tube('Tube', [VIAL, BLUE, VIAL, AMBER, VIAL, BLUE][i], 0, -0.472, 0.083, 0.0165, 0.052, 'z', n=12, bevel=0.005, seg=2, group='rotor')); turned(tube('Cap', DARK, 0, -0.472, 0.049, 0.0185, 0.018, 'z', n=12, group='rotor'))
for x in (-0.208, 0.208):
    for z in (-0.13, 0.13): tube('Screw', METAL, x, -0.577, z, 0.010, 0.008, 'y', F, 8, bevel=0)
for n, m in enumerate((VIAL, AMBER, BLUE)): tube('Led', m, 0.208, -0.577, 0.03 - 0.03 * n, 0.0075, 0.010, 'y', F, 10, bevel=0.002)

# right: console with screen, buttons and a knob
tilt = Matrix.Rotation(math.radians(-9), 4, 'X')
box('Frame', METAL, -0.055, -0.578, 0.018, 0.300, 0.032, 0.215, R, 0.008, 2, tilt); picture('Screen', SCREEN, -0.055, -0.5965, 0.0205, 0.262, 0.177, R, rot=tilt)
for i in range(4): box('Key', LIME if i == 0 else WHITE, -0.160 + 0.070 * i, -0.580, -0.120, 0.050, 0.020, 0.026, R, 0.004)
for z in (0.085, 0.015): tube('Knob', METAL, 0.168, -0.588, z, 0.024, 0.030, 'y', R, 16, bevel=0.004); box('Mark', INK, 0.168, -0.604, z + 0.010, 0.005, 0.003, 0.018, R, 0)
for i in range(3): box('Switch', WHITE, 0.140 + 0.028 * i, -0.584, -0.066, 0.011, 0.026, 0.024, R, 0.003, rot=Matrix.Rotation(math.radians(25 if i % 2 else -25), 4, 'X')); 
box('Socket', BLACK, 0.168, -0.577, -0.120, 0.080, 0.010, 0.030, R, 0.003)

# back: drawer where samples go in
picture('Stripe', STRIPE, 0, -0.5765, 0.118, 0.40, 0.040, B); picture('Intake', INTAKE, 0, -0.5765, -0.122, 0.36, 0.045, B)
box('DrawerGap', BLACK, 0, -0.570, 0, 0.372, 0.014, 0.182, B, 0.004); box('Drawer', DARK, 0, -0.578, 0, 0.350, 0.026, 0.160, B, 0.008, 2)
tube('Handle', METAL, 0, -0.622, 0.028, 0.011, 0.220, 'x', B, 12); 
for x in (-0.095, 0.095): box('HandleLeg', METAL, x, -0.604, 0.028, 0.020, 0.036, 0.020, B, 0.003)
for x in (-0.13, 0.13): box('Latch', METAL, x, -0.594, -0.042, 0.050, 0.012, 0.028, B, 0.003)

# left: heat sink
for i in range(9): box('Fin', METAL, 0, -0.580, -0.120 + 0.030 * i, 0.400, 0.050, 0.009, L_, 0.002)
for x in (-0.214, 0.214): box('FinPost', WHITE, x, -0.580, 0, 0.022, 0.046, 0.290, L_, 0.005)

# corners: name plate and grab rails
picture('Name', LABEL, 0, 0, 0.0, 0.290, 0.145, math.radians(45), curve=0.6015); picture('Name2', LABEL, 0, 0, 0.0, 0.290, 0.145, math.radians(225), curve=0.6015)
for q in (135, 315):
    a = math.radians(q); tube('Rail', METAL, 0, -0.640, 0, 0.011, 0.230, 'z', a, 10); 
    for z in (-0.100, 0.100): tube('RailLeg', METAL, 0, -0.618, z, 0.009, 0.050, 'y', a, 8, bevel=0)

tris = {}
for o in made: o.data.calc_loop_triangles(); tris[o['group']] = tris.get(o['group'], 0) + len(o.data.loop_triangles)
result = {'objects': len(made), 'tris': tris}
