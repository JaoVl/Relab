"""After analyzer.py and analyzer_low.py, in the same namespace: the small one that goes on the side of a ship.
The window, the carousel and the screen are the ones of the big part, at 70 %. 0.30 m wide, 0.52 m tall, 0.17 m deep; the hull is at y = 0."""
K = 0.7; WZ, SZ = 0.105, -0.105
WINDOW = ('Well', 'WellBack', 'Rim', 'RimLight', 'RimBolt', 'GlassDisc', 'Plate', 'Hub', 'Tube', 'Cap'); PANEL = ('Frame', 'Screen', 'Key')
kind = lambda o: o.name.split('.')[0]
toWindow = Matrix.Translation((0, -0.172, WZ)) @ Matrix.Scale(K, 4) @ Matrix.Translation((0, 0.600, 0))
toPanel = Matrix.Translation((0, -0.166, SZ)) @ Matrix.Scale(K, 4) @ Matrix.Translation((0.055, 0.594, -0.018)) @ Matrix.Rotation(-R, 4, 'Z')
def pick(objs):
    keep = []
    for o in objs:
        t = toWindow if kind(o) in WINDOW else toPanel if kind(o) in PANEL else None
        if t is None: bpy.data.objects.remove(o)
        else: o.data.transform(Matrix.Translation((0, 0, 0.006 if kind(o) in ('Frame', 'Screen') else 0)) @ t); keep.append(o)
    return keep
HIGH = pick(HIGH); low = pick(list(made)); made.clear(); PIVOT = tuple(toWindow @ Vector((0, RY, 0)))
def window(o): h = tube('Hole', LOW, 0, -0.10, WZ, 0.0985, 0.158, 'y', n=32 if o['group'] == 'body' and len(o.data.polygons) > 6 else 20, bevel=0); cut(o, h); drop(h)

# as built
window(box('Case', WHITE, 0, -0.080, 0, 0.300, 0.140, 0.500, 0, 0.010, 2)); box('Foot', DARK, 0, 0.006, 0, 0.270, 0.050, 0.470, 0, 0.004)
box('Band', LIME, 0, -0.026, 0, 0.305, 0.014, 0.480, 0, 0.002)
for s in (1, -1): box('Bumper', METAL, 0, -0.082, s * 0.250, 0.312, 0.152, 0.030, 0, 0.007, 2)
for x in (-0.132, 0.132):
    for z in (-0.218, -0.012, 0.218): tube('Screw', METAL, x, -0.151, z, 0.0075, 0.006, 'y', n=8, bevel=0)
for n, m in enumerate((VIAL, AMBER, BLUE)): tube('Led', m, 0.024 * (n - 1), -0.151, -0.224, 0.0055, 0.008, 'y', n=10, bevel=0.0015)
# the smaller words of the label would be specks at this size: only the name and its line
for a in (R, L_):
    for l in picture('CaseName', LABEL, 0, -0.1505, 0.105, 0.100, 0.0436, a).data.uv_layers['pic'].data: l.uv = (l.uv.x * 0.672, 0.383 + l.uv.y * 0.586)
for o in made[-2:]: o.data.transform(Matrix.Translation((0, -0.090, 0)))
for s in (1, -1):
    for i in range(8): box('Fin', DARK, s * 0.150, -0.090, -0.020 - 0.022 * i, 0.010, 0.090, 0.009, 0, 0.002)
HIGH += made; made.clear()

# for the game
window(box('Case', LOW, 0, -0.080, 0, 0.300, 0.140, 0.500, 0, 0)); box('Foot', LOW, 0, 0.006, 0, 0.270, 0.050, 0.470, 0, 0)
for s in (1, -1): box('Bumper', LOW, 0, -0.082, s * 0.250, 0.312, 0.152, 0.030, 0, 0)
made += low
