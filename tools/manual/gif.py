"""The three pages as moving pictures. python tools/manual/gif.py <folder with page-NNN.png, one cycle> <prefix> <output prefix> [roll]
<out>-roll.gif = a window that goes down from page to page and around; <out>-tall.gif = the three pages in one long picture."""
import sys, glob, subprocess
import numpy as np
from PIL import Image
folder, prefix, out = sys.argv[1:4]; W, H, MS, TURNS, MOVE = 1000, 750, 70, 1, 24
pages = [[np.asarray(Image.open(f).convert('RGB').resize((W, H), Image.LANCZOS)) for f in sorted(glob.glob('%s/%s%s-???.png' % (folder, prefix, n)))] for n in ('relay', 'lab', 'analyzer')]
N = len(pages[0]); assert N > 1 and all(len(p) == N for p in pages); tall = [np.concatenate([p[f] for p in pages]) for f in range(N)]
def roll():
    each = N * TURNS
    for n in range(each * 3):
        page, at = divmod(n, each); k = max(0, at - (each - MOVE)) / MOVE; y = int(round((page + k * k * (3 - 2 * k)) * H)); s = tall[n % N]
        yield s[y:y + H] if y + H <= H * 3 else np.concatenate([s[y:], s[:y + H - H * 3]])
def save(frames, h, name):
    p = subprocess.Popen(['ffmpeg', '-v', 'error', '-y', '-f', 'rawvideo', '-pix_fmt', 'rgb24', '-s', '%dx%d' % (W, h), '-r', '100/%d' % (MS // 10), '-i', '-', '-filter_complex', 'split[a][b];[a]palettegen=max_colors=160:stats_mode=full[p];[b][p]paletteuse=dither=none:diff_mode=rectangle', name], stdin=subprocess.PIPE)
    for f in frames: p.stdin.write(f.tobytes())
    p.stdin.close(); assert p.wait() == 0
save(tall, H * 3, out + '-tall.gif')
if sys.argv[4:] == ['roll']: save(roll(), H, out + '-roll.gif')
