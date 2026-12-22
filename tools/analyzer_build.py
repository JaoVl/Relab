"""blender -b --factory-startup -P tools/analyzer_build.py -- <work folder> <name>: model and bakes, in <work folder>/<name>. name = analyzer or analyzer-radial"""
import sys, os
here = os.path.dirname(os.path.abspath(__file__)); work, name = sys.argv[sys.argv.index('--') + 1:][:2]; out = os.path.join(work, name); os.makedirs(out, exist_ok=True)
g = {'OUT': os.path.join(here, 'analyzer'), 'BAKE': out}
for f in ('analyzer.py', 'analyzer_low.py') + (() if name == 'analyzer' else ('analyzer_radial.py',)) + ('analyzer_bake.py',): exec(compile(open(os.path.join(here, f), encoding='utf-8').read(), f, 'exec'), g)
print('TRIS', g['result'], flush=True)
