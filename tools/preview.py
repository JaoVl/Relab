"""Offline preview of the Lab panel: docs/lab-panel.gif, drawn from the mod's own assets and layout.

Units, positions and colours follow src/Scene.cs, src/Ui.cs, src/EnergyBar.cs and src/Bubbles.cs
(panel centre at 0,0, y up). Needs Pillow, numpy, ffmpeg and a NotoSans-Regular.ttf.

  python tools/preview.py [--font NotoSans-Regular.ttf] [--photo shot.png --compare out.png]

--photo is a 1920x1080 screenshot of the windowed panel; --compare stacks a preview frame above it.
"""
import argparse, math, os, shutil, struct, subprocess, tempfile
from PIL import Image, ImageDraw, ImageFont

REPO = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
ICONS = os.path.join(REPO, "GameData", "Relab", "Icons")

# panel and output
PW, PH = 1270, 296
OUT_W, OUT_H = 800, 186
SS = 3                      # supersampling
K = OUT_W * SS / PW         # panel units to canvas pixels
W, H = OUT_W * SS, OUT_H * SS

BACK, CARD, EDGE = (26, 24, 30), (40, 38, 45), (39, 37, 43)
LIME, GREEN = (190, 255, 0), (82, 178, 87)
BRIGHT, DIM = (236, 238, 242), (158, 157, 168)

# timing (seconds)
FPS, PERIOD = 20, 12.0
LEAVE_AT, LEAVE, ARRIVE = 10.9, 0.95, 0.7
CAP = 500
ATOM = (500.0, 112.0)
WARP = "1,000x"


def values(fraction):
    """Everything the panel shows for one lab fill, from a single number (0..1)."""
    return dict(percent=fraction * 100, science=fraction * CAP, size=0.3 + 0.7 * fraction,
                time="%dd" % max(1, round(100 * (1 - fraction))) if fraction < 0.999 else "-",
                per_day="%.1f/day" % (8.0 - 4.0 * fraction) if fraction < 0.999 else "-")


# ---------------------------------------------------------------- bubbles (src/Bubbles.cs)
def read_tape():
    d = open(os.path.join(ICONS, "bubbles.bin"), "rb").read()
    pos = 0

    def take(fmt):
        nonlocal pos
        v = struct.unpack_from("<" + fmt, d, pos)
        pos += struct.calcsize("<" + fmt)
        return v

    count, loop = take("HH")
    groups = []
    for _ in range(count):
        start, n = take("HH")
        tracks = []
        for _ in range(n):
            t0, frames, air = take("HHH")
            at = [(x / 40, y / 40, r / 14) for x, y, r in (take("hhB") for _ in range(frames))]
            tracks.append((t0, at, air))
        groups.append((start, tracks))
    return groups, loop


class Bubbles:
    def __init__(self):
        self.tape, self.loop = read_tape()
        self.live, self.clock, self.turn, self.next = [], 0.0, 0.0, 0

    def at(self, live, track, stay):
        start, at, _ = track
        f = self.clock - live["from"] - start
        if f < 0 or not at:
            return None
        i = int(f)
        if i >= len(at):
            if not stay:
                return None
            i = f = len(at) - 1
        a, b, u = at[i], at[min(i + 1, len(at) - 1)], f - i
        return [a[n] + (b[n] - a[n]) * u for n in range(3)], i

    def go(self, seconds, dt, reach):
        """Advance the tape; returns how many bubbles touched the atom."""
        self.clock += seconds * 30
        while self.clock >= self.turn + self.tape[self.next][0]:
            self.live.append(dict(group=self.tape[self.next], caught=False, at=None, **{"from": self.turn}))
            self.next += 1
            if self.next == len(self.tape):
                self.next, self.turn = 0, self.turn + self.loop
        pull, shrink, touches = 0.78 ** (dt * 60), 0.86 ** (dt * 60), 0
        for l in self.live:
            if l["caught"]:
                x, y, r = l["at"]
                l["at"] = [ATOM[0] + (x - ATOM[0]) * pull, ATOM[1] + (y - ATOM[1]) * pull, r * shrink]
                continue
            track = l["group"][1][0]
            hit = self.at(l, track, True)
            if not hit or hit[1] < track[2]:
                continue
            p = hit[0]
            if math.hypot(p[0] - ATOM[0], p[1] - ATOM[1]) < reach + p[2] * 0.5:
                l["caught"], l["at"] = True, p
                touches += 1
        self.live = [l for l in self.live if not (l["caught"] and l["at"][2] < 0.6)]
        return touches

    def dots(self):
        out = []
        for side in (0, 1):
            for l in self.live:
                if l["caught"] and side == 1:
                    out.append((l["at"], LIME))
                tracks = l["group"][1]
                for n in range(1 if l["caught"] else 0, len(tracks)):
                    hit = self.at(l, tracks[n], n == 0)
                    if hit and (hit[1] >= tracks[n][2]) == (side == 1) and hit[0][2] > 0.7:
                        out.append((hit[0], LIME if side else CARD))
        return out


# ---------------------------------------------------------------- drawing
def xy(x, y):
    return W / 2 + x * K, H / 2 - y * K


def dot(d, p, r, color):
    x, y = xy(p[0], p[1])
    d.ellipse([x - r * K, y - r * K, x + r * K, y + r * K], fill=color)


def rect(d, cx, cy, w, h, radius, **kw):
    x, y = xy(cx - w / 2, cy + h / 2)
    d.rounded_rectangle([x, y, x + w * K, y + h * K], radius=radius * K, **kw)


_art = {}


def art(img, name, x, y, w, h, color, angle=0.0):
    """A white-on-transparent icon from the mod, tinted, centred on (x, y)."""
    size = (max(1, round(w * K)), max(1, round(h * K)))
    if (name, size) not in _art:
        alpha = Image.open(os.path.join(ICONS, name)).convert("RGBA").getchannel("A")
        _art[name, size] = alpha.resize(size, Image.LANCZOS)
    mask = _art[name, size]
    if angle:
        mask = mask.rotate(angle, Image.BICUBIC, expand=True)
    cx, cy = xy(x, y)
    img.paste(color, (round(cx - mask.width / 2), round(cy - mask.height / 2)), mask)


# The game's dot font (JD LCD rounded) is not redistributed: these 5x7 glyphs follow it.
# Rows 8 and 9 are descenders.
GLYPHS = {
    "0": ".###./#...#/#..##/#.#.#/##..#/#...#/.###.", "1": "..#../.##../..#../..#../..#../..#../.###.",
    "2": ".###./#...#/....#/...#./..#../.#.../#####", "3": ".###./#...#/....#/..##./....#/#...#/.###.",
    "4": "...#./..##./.#.#./#..#./#####/...#./...#.", "5": "#####/#..../####./....#/....#/#...#/.###.",
    "6": ".###./#..../#..../####./#...#/#...#/.###.", "7": "#####/....#/...#./..#../.#.../.#.../.#...",
    "8": ".###./#...#/#...#/.###./#...#/#...#/.###.", "9": ".###./#...#/#...#/.####/....#/....#/.###.",
    "%": "...../##..#/##.#./..#../.#.##/#..##/.....", "/": "...../....#/...#./..#../.#.../#..../.....",
    ",": "...../...../...../...../...../.##../.##../..#../.#...", ".": "...../...../...../...../...../.##../.##..",
    "-": "...../...../...../.###./...../...../.....", " ": "...../",
    "x": "...../...../#...#/.#.#./..#../.#.#./#...#", "d": "....#/....#/.####/#...#/#...#/#...#/.####",
    "a": "...../...../.###./....#/.####/#...#/.####", "y": "...../...../#...#/#...#/#...#/#...#/.####/....#/.###.",
    "E": "#####/#..../#..../####./#..../#..../#####", "C": ".###./#...#/#..../#..../#..../#...#/.###.",
    "l": ".##../..#../..#../..#../..#../..#../.###.", "e": "...../...../.###./#...#/#####/#..../.###.",
    "c": "...../...../.###./#..../#..../#...#/.###.", "t": ".#.../.#.../###../.#.../.#.../.#..#/..##.",
    "r": "...../...../#.##./##..#/#..../#..../#....", "i": "..#../...../.##../..#../..#../..#../.###.",
    "h": "#..../#..../#.##./##..#/#...#/#...#/#...#", "g": "...../...../.####/#...#/#...#/#...#/.####/....#/.###.",
}


def lcd_width(text, size):
    return len(text) * size * 0.068 * 5.3


def lcd(d, x, y, text, size, color, right=False):
    """Text in the dot font; (x, y) is the left (or right) end, middle of the digits."""
    p = size * 0.068
    if right:
        x -= lcd_width(text, size)
    for ch in text:
        for row, line in enumerate(GLYPHS[ch].split("/")):
            for col, c in enumerate(line):
                if c == "#":
                    rect(d, x + (col + 0.5) * p, y + (3 - row) * p, p * 1.04, p * 1.04, p * 0.4, fill=color)
        x += p * 5.3
    return x


def energy(img, font_size=26):
    """The battery under the numbers (src/EnergyBar.cs inside a node scaled by 0.8)."""
    d, s = ImageDraw.Draw(img), 0.8
    # the bar hangs from the page at (661, -476); the card is centred at (295, -354)
    ox, y, w = 661 - 295 - 7 * s, -476 + 354, 566
    rect(d, ox + (w / 2 + 4) * s, y, 16 * s, 24 * s, 4.5 * s, fill=DIM)
    rect(d, ox, y, w * s, 52 * s, 18 * s, fill=BACK)
    rect(d, ox, y, (w - 14) * s, 38 * s, 12 * s, fill=GREEN)
    rect(d, ox, y, w * s, 52 * s, 18 * s, outline=DIM, width=max(1, round(2.5 * s * K)))
    lcd(d, ox - 265 * s, y, "Electric Charge", font_size * s, BACK)
    lcd(d, ox + 265 * s, y, "1,005 / 1,005", 27 * s, BACK, right=True)


def panel(state, font):
    img = Image.new("RGB", (W, H), CARD)
    d = ImageDraw.Draw(img)
    art(img, "flask.png", -515, -38, 240, 220, LIME)
    for radius, width, alpha in state["rings"]:
        if alpha > 0.02:
            color = tuple(round(c + (l - c) * alpha) for c, l in zip(CARD, LIME))
            x, y = xy(*ATOM)
            r = (radius + width / 2) * K
            d.ellipse([x - r, y - r, x + r, y + r], outline=color, width=max(1, round(width * K)))
    for p, color in state["dots"]:
        dot(d, p, p[2], color)
    size = 330 * state["size"]
    art(img, "symbols/science.png", ATOM[0], ATOM[1] + state["lift"], size, size, LIME, state["angle"])

    d.text(xy(-610, 124), "Data processed", font=font, fill=DIM, anchor="lm")
    d.text(xy(-310, 124), "Science in the lab", font=font, fill=DIM, anchor="lm")
    lcd(d, -609, 87, "%d%%" % round(state["percent"]), 48, BRIGHT)
    end = lcd(d, -309, 87, "%d" % round(state["science"]), 48, BRIGHT)
    lcd(d, end + 9, 82, "/%d" % CAP, 48 * 0.55, DIM)

    lcd(d, 135, -80, state.get("warp", WARP), 34, BRIGHT)
    art(img, "symbols/clock.png", 318, -80, 30, 30, DIM)
    lcd(d, 341, -80, state["time"], 28, BRIGHT)
    art(img, "symbols/science.png", 448, -80, 30, 30, DIM)
    lcd(d, 471, -80, state["per_day"], 28, BRIGHT)
    energy(img)

    mask = Image.new("L", (W, H), 0)
    ImageDraw.Draw(mask).rounded_rectangle([0, 0, W - 1, H - 1], radius=18 * K, fill=255)
    out = Image.new("RGB", (W, H), BACK)
    out.paste(img, (0, 0), mask)
    return out.resize((OUT_W, OUT_H), Image.LANCZOS)


# ---------------------------------------------------------------- animation
def phase(t):
    """What the atom is doing at time t of the loop."""
    if LEAVE_AT <= t < LEAVE_AT + LEAVE:
        return "leave", t - LEAVE_AT
    since = (t - LEAVE_AT - LEAVE) % PERIOD
    return ("arrive", since) if since < ARRIVE else ("grow", since)


def simulate():
    """Runs a few loops until it is steady and returns the frames of the last one."""
    sub = 4
    dt, per = 1.0 / (FPS * sub), int(PERIOD * FPS) * sub
    bubbles = Bubbles()
    speed = 2 * bubbles.loop / 30 / PERIOD          # two turns of the recording per loop: no seam
    loops = 4
    arrive_at = LEAVE_AT + LEAVE - PERIOD           # start of a fill, relative to each loop
    touches, snaps = [], []
    size, reach = 0.3, 60.0
    for step in range(loops * per):
        t = step * dt
        kind, _ = phase(t % PERIOD)
        reach = max(48, 132 * size) if kind == "grow" else 60
        n = bubbles.go(dt * speed, dt, reach)
        touches += [t] * n
        since = (t - arrive_at) % PERIOD
        size = 0.3 + 0.7 * min(1, since / (LEAVE_AT - arrive_at))
        if step >= (loops - 1) * per and (step % sub) == 0:
            snaps.append((t, bubbles.dots()))

    frames, angle_rate = [], 240 / PERIOD           # a multiple of the atom's 60 degree symmetry
    for t, dots in snaps:
        local = t % PERIOD
        kind, clock = phase(local)
        # seconds since this fill began, and the touches of one steady loop on the same scale
        since = (t - arrive_at) % PERIOD
        full = LEAVE_AT - arrive_at                 # when the full atom leaves
        hits = sorted(h for h in ((x - arrive_at) % PERIOD for x in touches
                                  if (loops - 2) * PERIOD <= x < (loops - 1) * PERIOD) if h <= full)
        # each touch adds one share; the number glides from one touch to the next
        knots = [0.0] + hits
        fraction = 1.0
        for i in range(len(hits)):
            if since < knots[i + 1]:
                fraction = (i + (since - knots[i]) / (knots[i + 1] - knots[i])) / len(hits)
                break
        if kind == "leave":
            fraction = 1.0
        state = values(max(0.0, min(1.0, fraction)))
        state.update(dots=dots, rings=[], lift=0.0, angle=-angle_rate * t)
        # a small spring kick for every bubble that has just touched
        state["size"] *= 1 + sum(0.035 * math.sin((t - h) * 22) * math.exp(-(t - h) * 9)
                                 for h in touches if 0 <= t - h < 0.5)
        if kind == "leave":
            q = max(0, (clock - 0.45) / 0.5)
            state["lift"] = 360 * q * q
            state["size"] = 1 + 0.1 * math.sin(min(1, clock / 0.45) * math.pi)
            wave = clock / 0.75
            if wave < 1:
                state["rings"] = [(115 + 75 * wave, 9 * (1 - wave * 0.6), (1 - wave) * 0.9)]
        elif kind == "arrive":
            q = min(1, clock / ARRIVE)
            state["lift"] = 250 * (1 - q) ** 2 * math.cos(q * math.pi * 1.5)
        frames.append(state)
    return frames


def main():
    ap = argparse.ArgumentParser(description=__doc__)
    ap.add_argument("--font", default=os.path.join(os.path.dirname(REPO), "fontes", "NotoSans-Regular.ttf"))
    ap.add_argument("--out", default=os.path.join(REPO, "docs", "lab-panel.gif"))
    ap.add_argument("--photo")
    ap.add_argument("--compare")
    a = ap.parse_args()
    font = ImageFont.truetype(a.font, round(17 * K))

    if a.photo and a.compare:
        # the windowed panel on a 1920x1080 screen: 0.8 scale, card at x 688..1704, y 704.6..941.4
        real = Image.open(a.photo).convert("RGB").resize((OUT_W, OUT_H), Image.LANCZOS, box=(688, 704.6, 1704, 941.4))
        frames = simulate()
        state = dict(frames[int(4.6 * FPS)])
        state.update(values(0.38), time="4d", per_day="16.2/day", warp="100,000x", angle=0)
        both = Image.new("RGB", (OUT_W, OUT_H * 2 + 8), (255, 0, 255))
        both.paste(panel(state, font), (0, 0))
        both.paste(real, (0, OUT_H + 8))
        both.save(a.compare)

    tmp = tempfile.mkdtemp()
    for i, state in enumerate(simulate()):
        panel(state, font).save(os.path.join(tmp, "%04d.png" % i))
    subprocess.run(["ffmpeg", "-y", "-loglevel", "error", "-framerate", str(FPS), "-i", os.path.join(tmp, "%04d.png"),
                    "-vf", "split[a][b];[a]palettegen=max_colors=96:stats_mode=full[p];[b][p]paletteuse=dither=none:diff_mode=rectangle",
                    "-loop", "0", a.out], check=True)
    shutil.rmtree(tmp)
    print(a.out, os.path.getsize(a.out), "bytes")


if __name__ == "__main__":
    main()
