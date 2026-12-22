"""After analyzer.py, in the same namespace: the mesh the game gets. Small things live only in the textures."""
HIGH = [o for o in made if o['group'] != 'glass']
for o in made:
    if o['group'] == 'glass': bpy.data.objects.remove(o)
made.clear(); LOW = mat('Low', (1, 1, 1)); N_ = 36
lathe('Core', LOW, [(0.52, -0.19), (0.52, 0.19)], 20, inside=False)
for s in (1, -1):
    lathe('Collar', LOW, [(0.56, s * 0.187), (0.625, s * 0.187), (0.625, s * 0.25), (0.540, s * 0.25), (0.525, s * 0.236)], N_, smooth=60)
    lathe('End', LOW, [(0, s * 0.236), (0.525, s * 0.236)], N_, smooth=60)
    lathe('Trim', LOW, [(0.603, s * 0.187), (0.603, s * 0.158), (0.505, s * 0.158)], N_, inside=False, smooth=60)
for q in (45, 135, 225, 315): arc('Panel', LOW, q, 18.2, 0.52, 0.600, -0.158, 0.158, n=4, bevel=0, smooth=60)
hole = tube('Hole', LOW, 0, -0.5, 0, 0.140, 0.24, 'y', F, 20, bevel=0)
for a in (F, R, B, L_):
    h = box('Bay', LOW, 0, -0.51, 0, 0.478, 0.13, 0.318, a, 0)
    if a == F: cut(h, hole)
drop(hole)
# the core must not show through the window
c = next(o for o in made if o.name.startswith('Core')); bm = bmesh.new(); bm.from_mesh(c.data); bmesh.ops.delete(bm, geom=[f for f in bm.faces if f.calc_center_median().y < -0.48], context='FACES_ONLY'); bm.to_mesh(c.data); bm.free()
lathe('Well', LOW, [(0.1395, 0.396), (0.1395, 0.578)], 20, axis='y', inside=True, smooth=60); tube('WellBack', LOW, 0, -0.392, 0, 0.142, 0.01, 'y', n=20, bevel=0)
lathe('Rim', LOW, [(0.1385, 0.566), (0.1385, 0.612), (0.174, 0.612), (0.176, 0.566)], 20, axis='y', smooth=60)
box('Frame', LOW, -0.055, -0.578, 0.018, 0.300, 0.032, 0.215, R, 0, rot=tilt)
for z in (0.085, 0.015): tube('Knob', LOW, 0.168, -0.588, z, 0.024, 0.030, 'y', R, 10, bevel=0, smooth=60)
box('Drawer', LOW, 0, -0.578, 0, 0.350, 0.026, 0.160, B, 0); tube('Handle', LOW, 0, -0.622, 0.028, 0.011, 0.220, 'x', B, 6, bevel=0, smooth=70)
for x in (-0.095, 0.095): box('HandleLeg', LOW, x, -0.604, 0.028, 0.020, 0.036, 0.020, B, 0)
box('Fins', LOW, 0, -0.580, 0, 0.404, 0.048, 0.250, L_, 0)
for x in (-0.214, 0.214): box('FinPost', LOW, x, -0.580, 0, 0.022, 0.046, 0.290, L_, 0)
for q in (135, 315):
    a = math.radians(q); tube('Rail', LOW, 0, -0.640, 0, 0.011, 0.230, 'z', a, 6, bevel=0, smooth=70)
    for z in (-0.100, 0.100): box('RailLeg', LOW, 0, -0.618, z, 0.016, 0.050, 0.016, a, 0)
lathe('Plate', LOW, [(0, 0.452), (0.128, 0.452), (0.128, 0.436)], 20, axis='y', group='rotor', smooth=60); lathe('Hub', LOW, [(0, 0.500), (0.024, 0.500), (0.030, 0.452)], 8, axis='y', group='rotor', smooth=60)
for i in range(6): o = tube('Tube', LOW, 0, -0.472, 0.0745, 0.0172, 0.069, 'z', n=8, bevel=0, smooth=60, group='rotor'); o.data.transform(Matrix.Rotation(2 * pi * i / 6, 4, 'Y'))
glass_disc(0.1505, -0.590)
