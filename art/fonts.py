# Draws every font in the game from scratch and saves them in fonts\.
#   (needs numpy, scikit-image and fonttools)  python art\fonts.py               all of them
#   (needs numpy, scikit-image and fonttools)  python art\fonts.py luc display   some of them
# Each letter is a skeleton: lines on a 0 to 1 square (LETTERS). Each font in FONTS puts its own flesh on that skeleton:
# how thick the strokes are, how corners turn, how it leans, and what gets cut out or grown on.
# A new fighter gets a name style by adding one entry to FONTS under the fighter's id.
import math, os, sys
import numpy as np
from skimage.measure import find_contours, approximate_polygon
from fontTools.fontBuilder import FontBuilder
from fontTools.pens.ttGlyphPen import TTGlyphPen

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
CAP, UPM, PX = 720, 880, 300           # capital height in font units, units per em (fewer makes every size bigger), pixels per capital height while drawing

# width, then strokes. A star marks a corner that a font may round off, cut or leave square. "o" closes the stroke. "." is a dot.
LETTERS = {
    "A": (1.08, ["0,0 .36,1* .64,1* 1,0", ".14,.30 .86,.30"]), "B": (.95, ["0,0 0,1 .92,1* .92,.53* 0,.53", ".6,.53 1,.53* 1,0* 0,0"]), "C": (.92, ["1,.74 1,1* 0,1* 0,0* 1,0* 1,.26"]),
    "D": (.98, ["0,0 0,1 1,1* 1,0* 0,0 o"]), "E": (.82, ["1,1 0,1 0,0 1,0", "0,.52 .82,.52"]), "F": (.80, ["1,1 0,1 0,0", "0,.48 .82,.48"]), "G": (.98, ["1,.78 1,1* 0,1* 0,0* 1,0* 1,.46 .56,.46"]),
    "H": (1, ["0,0 0,1", "1,0 1,1", "0,.5 1,.5"]), "I": (0, ["0,0 0,1"]), "J": (.78, ["1,1 1,0* 0,0* 0,.30"]), "K": (1, ["0,0 0,1", "1,1 .08,.46", ".34,.62 1,0"]), "L": (.78, ["0,1 0,0 1,0"]),
    "M": (1.28, ["0,0 0,1 .5,.32 1,1 1,0"]), "N": (1.04, ["0,0 0,1 1,0 1,1"]), "O": (1, ["0,0* 0,1* 1,1* 1,0* o"]), "P": (.92, ["0,0 0,1 1,1* 1,.42* 0,.42"]), "Q": (1.02, ["0,0* 0,1* 1,1* 1,0* o", ".62,.32 1.04,-.10"]),
    "R": (.98, ["0,0 0,1 .96,1* .96,.45* 0,.45", ".50,.45 1,0"]), "S": (.92, ["1,.78 1,1* 0,1* 0,.52* 1,.52* 1,0* 0,0* 0,.22"]), "T": (.92, ["0,1 1,1", ".5,1 .5,0"]), "U": (.98, ["0,1 0,0* 1,0* 1,1"]),
    "V": (1.06, ["0,1 .42,0 .58,0 1,1"]), "W": (1.5, ["0,1 .22,0 .5,.72 .78,0 1,1"]), "X": (1.04, ["0,0 1,1", "0,1 1,0"]), "Y": (1.02, ["0,1 .5,.44 1,1", ".5,.44 .5,0"]), "Z": (.92, ["0,1 1,1 0,0 1,0"]),
    "0": (.92, ["0,0* 0,1* 1,1* 1,0* o"]), "1": (.46, ["0,.78 .9,1 .9,0"]), "2": (.90, ["0,.74 0,1* 1,1* 1,.56* 0,0 1,0"]), "3": (.90, ["0,1 1,1* 1,.53* .34,.53", ".5,.53 1,.53* 1,0* 0,0* 0,.20"]),
    "4": (.98, [".74,0 .74,1 0,.28 1.02,.28"]), "5": (.90, ["1,1 0,1 0,.58 1,.58* 1,0* 0,0* 0,.18"]), "6": (.92, ["1,.80 1,1* 0,1* 0,0* 1,0* 1,.56* 0,.56"]), "7": (.88, ["0,1 1,1 .32,0"]),
    "8": (.94, [".04,.53* .04,1* .96,1* .96,.53* o", "0,.53* 0,0* 1,0* 1,.53* o"]), "9": (.92, ["0,.20 0,0* 1,0* 1,1* 0,1* 0,.44* 1,.44"]),
    ".": (0, [".0,0"]), ",": (.10, [".7,0 .1,-.20"]), ":": (0, [".0,.10", ".0,.64"]), ";": (.10, [".6,.64", ".7,.06 .1,-.14"]), "!": (0, ["0,1 0,.40", ".0,0"]), "?": (.82, ["0,.76 0,1* 1,1* 1,.52* .46,.52 .46,.36", ".46,0"]),
    "'": (0, ["0,1 0,.80"]), '"': (.34, ["0,1 0,.80", "1,1 1,.80"]), "-": (.50, ["0,.46 1,.46"]), "+": (.72, ["0,.46 1,.46", ".5,.80 .5,.12"]), "=": (.72, ["0,.64 1,.64", "0,.28 1,.28"]), "_": (.9, ["0,-.16 1,-.16"]),
    "/": (.62, ["0,-.04 1,1.04"]), "\\": (.62, ["1,-.04 0,1.04"]), "(": (.26, ["1,1.06 0,.80 0,.20 1,-.06"]), ")": (.26, ["0,1.06 1,.80 1,.20 0,-.06"]), "[": (.28, ["1,1.04 0,1.04 0,-.04 1,-.04"]), "]": (.28, ["0,1.04 1,1.04 1,-.04 0,-.04"]),
    "%": (1.45, ["0,.62* 0,1* .34,1* .34,.62* o", ".66,0* .66,.38* 1,.38* 1,0* o", ".20,0 .80,1"]), "&": (1.06, ["1,0 .14,.76 .14,1* .66,1* .66,.70 0,.36 0,0* .74,0 1,.38"]), "*": (.56, [".5,1 .5,.50", "0,.88 1,.62", "1,.88 0,.62"]),
    "#": (1.0, [".24,0 .34,1", ".68,0 .78,1", "0,.66 1.04,.66", "0,.32 1,.32"]), "<": (.60, ["1,.86 0,.46 1,.06"]), ">": (.60, ["0,.86 1,.46 0,.06"]), "@": (1.3, [".72,.30 .72,.70 .32,.70 .32,.30 1,.30 1,1* 0,1* 0,0* .9,0"]),
    "·": (0, [".0,.42"]), "×": (.60, ["0,.76 1,.16", "0,.16 1,.76"]), "é": None, "Ê": (.82, ["1,1 0,1 0,0 1,0", "0,.52 .82,.52", ".2,1.22 .5,1.36 .8,1.22"]), "É": (.82, ["1,1 0,1 0,0 1,0", "0,.52 .82,.52", ".3,1.24 .75,1.38"]), "…": (1.2, [".0,0", ".5,0", "1,0"]),
    "←": (1.0, ["1,.46 0,.46", ".42,.86 0,.46 .42,.06"]), "→": (1.0, ["0,.46 1,.46", ".58,.86 1,.46 .58,.06"]), "↑": (.8, [".5,0 .5,.95", "0,.55 .5,.95 1,.55"]), "↓": (.8, [".5,1 .5,.05", "0,.45 .5,.05 1,.45"]),
}
LETTERS["–"] = LETTERS["-"]; LETTERS["’"] = LETTERS["'"]; LETTERS["é"] = LETTERS["É"]; LETTERS["ê"] = LETTERS["Ê"]


def tri(t): return 2 * abs(t % 1 - 0.5) * 2 - 1            # a zigzag between -1 and 1
def smooth(t): return t * t * (3 - 2 * t)
def noise(x, y, seed):
    """Soft bumps, the same every time for the same seed."""
    xi, yi = np.floor(x), np.floor(y); u, v = smooth(x - xi), smooth(y - yi)
    h = lambda a, b: np.modf(np.abs(np.sin(a * 127.1 + b * 311.7 + seed * 74.7) * 43758.5453))[0] * 2 - 1
    return (h(xi, yi) * (1 - u) + h(xi + 1, yi) * u) * (1 - v) + (h(xi, yi + 1) * (1 - u) + h(xi + 1, yi + 1) * u) * v


class Glyph:
    """One letter of one font while it is being drawn. X runs right from the letter's left edge, Y up from the baseline, both in capital heights."""
    def __init__(self, font, ch, small):
        self.f, self.ch = font, ch; w0, strokes = LETTERS[ch]; self.seed = ord(ch)
        self.pw, self.ph = font["stem"], font.get("bar", font["stem"]); self.w = w0 * font["wide"] + self.pw
        m = 0.42; ny, nx = int((1 + 2 * m) * PX), int((self.w + 2 * m) * PX); self.m = m
        self.Y, self.X = np.mgrid[0:ny, 0:nx] / PX - m; self.X0, self.Y0 = self.X, self.Y
        self.paths = [self.path(s) for s in strokes]
        for warp in font.get("warp", []): self.X, self.Y = warp(self, self.X, self.Y)
        self.d = np.full(self.X.shape, 9.0)
        for pts, closed, dot in self.paths:
            if dot: self.dot(pts[0])
            else: self.stroke(pts, closed)
        for effect in font.get("effects", []): effect(self)

    def spot(self, u, v): return np.array([self.pw / 2 + u * (self.w - self.pw), self.ph / 2 + v * (1 - self.ph)])

    def path(self, s):
        bits = s.split(); closed = bits[-1] == "o"; bits = bits[:-1] if closed else bits
        pts = [(self.spot(*[float(t) for t in b.rstrip("*").split(",")]), b.endswith("*")) for b in bits]
        if len(pts) == 1: return [pts[0][0]], False, True
        out, n, kind, size = [], len(pts), self.f.get("corner", "round"), self.f.get("radius", 9)
        for i, (p, soft) in enumerate(pts):
            if not soft or kind == "square" or (not closed and i in (0, n - 1)): out.append(p); continue
            a, b = pts[i - 1], pts[(i + 1) % n]; da, db = a[0] - p, b[0] - p; la, lb = np.hypot(*da), np.hypot(*db)
            ra, rb = min(size, la * (0.5 if a[1] else 0.98)), min(size, lb * (0.5 if b[1] else 0.98)); p0, p1 = p + da / la * ra, p + db / lb * rb
            if kind == "cut": out += [p0, p1]; continue
            for t in np.linspace(0, math.pi / 2, 11): out.append(p + (p0 - p) * (1 - math.sin(t)) + (p1 - p) * (1 - math.cos(t)))
        return out, closed, False

    def stroke(self, pts, closed):
        sx, sy = self.pw, self.ph; q = [np.array([p[0] / sx, p[1] / sy]) for p in pts]; x, y = self.X / sx, self.Y / sy; n = len(q); caps = self.f.get("caps", "square")
        for i in range(n if closed else n - 1):
            a, b = q[i], q[(i + 1) % n]; v = b - a; l = np.hypot(*v)
            if l < 1e-6: continue
            v = v / l; along = (x - a[0]) * v[0] + (y - a[1]) * v[1]; across = abs((x - a[0]) * -v[1] + (y - a[1]) * v[0])
            if caps == "round" or l < 0.45: d = np.hypot(np.maximum(0, np.maximum(-along, along - l)), across)
            else:
                # Square at real ends and right angles, round where a corner has been cut, so nothing sticks out
                def turned(j, k): return 0 <= j < n and 0 <= k < n and abs(np.dot(self.unit(q[j], q[k]), v)) > 0.25
                early = turned(i - 1, i) if i or closed else False; late = turned((i + 1) % n, (i + 2) % n) if closed or i + 2 < n else False
                round_, flat = np.hypot(np.maximum(0, np.maximum(-along, along - l)), across), np.maximum(across, np.maximum(-along, along - l)); d = np.where(along < 0, round_ if early else flat, np.where(along > l, round_ if late else flat, across))
            taper = self.f.get("taper"); 
            if taper: d = d + taper(self, a, b, along / l, l)
            self.d = np.minimum(self.d, d)

    @staticmethod
    def unit(a, b): v = b - a; return v / max(1e-9, np.hypot(*v))

    def dot(self, p):
        x, y = (self.X - p[0]) / self.pw, (self.Y - p[1]) / self.ph; s = self.f.get("dot", 1.0); k = max(1, self.pw / self.ph)
        y = y / k if self.ph < self.pw else y; y = y - 0.5 * (s - 1) / 1 * 0
        self.d = np.minimum(self.d, (np.hypot(x, y) if self.f.get("caps") == "round" else np.maximum(abs(x), abs(y))) / s)

    def add(self, mask_field): self.d = np.minimum(self.d, mask_field)
    def cut(self, mask_field): self.d = np.maximum(self.d, 1 - mask_field)
    def segment(self, a, b, r0, r1=None):
        """Below 0.5 inside a line from a to b that goes from thickness r0 to r1 (half widths, in capital heights)."""
        r1 = r0 if r1 is None else r1; a, b = np.array(a, float), np.array(b, float); v = b - a; l = np.hypot(*v); t = np.clip(((self.X - a[0]) * v[0] + (self.Y - a[1]) * v[1]) / l ** 2, 0, 1)
        return 0.5 + (np.hypot(self.X - a[0] - v[0] * t, self.Y - a[1] - v[1] * t) - (r0 + (r1 - r0) * t)) / self.pw

    def outline(self):
        f = np.pad(0.5 - self.d, 1, constant_values=-1); f = np.clip(f * 6, -1, 1); keep = []; tol = self.f.get("facet", 0.35)
        for c in find_contours(f, 0):
            c = approximate_polygon(c, tol)
            if len(c) < 4: continue
            pts = [((x - 1) / PX - self.m, (y - 1) / PX - self.m) for y, x in c[:-1]]; area = sum(a[0] * b[1] - b[0] * a[1] for a, b in zip(pts, pts[1:] + pts[:1])) / 2
            if abs(area) > self.f.get("speck", 0.0008): keep.append((area, pts))
        if keep and max(keep, key=lambda k: abs(k[0]))[0] > 0: keep = [(a, p[::-1]) for a, p in keep]
        return [p for _, p in keep]


# ------------------------------------------------------------------ warps: where each point of the letter is taken from

def lean(k): return lambda g, x, y: (x - k * (y - 0.4), y)
def tilt(amount):
    """Each letter is knocked a little crooked, its own way, like cut paper."""
    def f(g, x, y): s = [1, -.7, .5, -1, .8, -.4][g.seed % 6] * amount; k = [-.6, .9, -1, .5, .8, -.8, .3][g.seed % 7] * amount; return x - k * (y - 0.5), y - s * (x - g.w / 2)
    return f
def rough(amount, scale, seed=0): return lambda g, x, y: (x + amount * noise(x * scale, y * scale, g.seed + seed), y + amount * noise(x * scale + 9, y * scale, g.seed + seed + 5))
def belly(k):
    """Swells round the middle, a little low, like a stomach."""
    def f(g, x, y): c = g.w / 2; s = 1 + k * np.exp(-((y - 0.36) / 0.34) ** 2); return c + (x - c) / s, y
    return f
def bowl(k): return lambda g, x, y: (x, y + k * (1 - ((x - g.w / 2) / (g.w / 2 + .01)) ** 2) * (y < 0.5) * np.clip(1 - 2 * y, 0, 1))


# ------------------------------------------------------------------ effects: what gets grown on or cut out

def ends(g):
    for pts, closed, dot in g.paths:
        if not closed and not dot: yield pts[0], pts[1]; yield pts[-1], pts[-2]

def serifs(length, thick, point=0.0):
    """A foot on every stroke that stops at the top or the bottom."""
    def f(g):
        for p, q in ends(g):
            if abs(p[1] - q[1]) < 0.12 or not (p[1] < g.ph or p[1] > 1 - g.ph) or not g.ch.isalnum(): continue
            y = thick / 2 if p[1] < 0.5 else 1 - thick / 2; half = np.maximum(abs(g.X - p[0]) - (g.pw / 2 + length), 0); k = np.clip(abs(g.X - p[0]) / (g.pw / 2 + length), 0, 1); g.add(np.where(half > 0, 9, abs(g.Y - y) / (thick * (1 - point * k ** 2))))
    return f

def stripes(angle, gap, thick, start=0.0, only=None):
    def f(g):
        if only and not only(g): return
        a = math.radians(angle); t = ((g.X * math.cos(a) + g.Y * math.sin(a) - start) / gap) % 1; g.cut(0.5 + (abs(t - 0.5) * gap - thick / 2) / 0.05)
    return f

def claws(g):
    """Three scratches."""
    if g.w < 0.3 or not g.ch.isalnum(): return
    x = g.w * 0.56
    for i in (-1, 0, 1): g.cut(g.segment((x + i * 0.085 + 0.12, 0.76 - abs(i) * 0.05), (x + i * 0.085 - 0.10, 0.26 + abs(i) * 0.06), 0.017, 0.002))

def points(size, where="top"):
    """Ends grow into points."""
    def f(g):
        for p, q in ends(g):
            v = p - q; v = v / np.hypot(*v)
            if not g.ch.isalnum() or where == "top" and p[1] < 0.6: continue
            g.add(g.segment(p, p + v * (size + g.pw / 2), g.pw / 2 * 0.98, 0.004))
    return f

def drips(g):
    """Paint running off the bottom."""
    if not g.ch.isalnum(): return
    rng = np.random.default_rng(g.seed); base = g.d.copy(); row = int((g.m + g.ph * 0.35) * PX); on = base[row] < 0.35; xs = g.X[row][on]
    for k in range(3):
        if len(xs) == 0: return
        x = xs[int(rng.uniform(0.08, 0.92) * (len(xs) - 1))]; l = rng.uniform(0.08, 0.26); r = rng.uniform(0.026, 0.042); g.add(g.segment((x, g.ph * 0.5), (x, -l), r * 1.2, r * 0.8)); g.add(0.5 + (np.hypot(g.X - x, g.Y + l) - r * 1.25) / g.pw)
    x, y = 0.30 * g.pw + 0.02, 1 - 0.36 * g.ph; g.cut(0.5 + (np.hypot((g.X - x - 0.03) / 1.5, g.Y - y) - 0.020) / g.pw * 2)        # a shine

def stencil(width):
    def f(g):
        if g.ch in "ABDOPQR04689": g.cut(0.5 + (abs(g.X - g.w * 0.52) - width / 2) / g.pw)
        elif g.ch in "EFGHKMNSUWXZ235": g.cut(0.5 + (abs(g.Y - (0.27 if g.ch not in "GS" else 0.27)) - width / 2) / g.pw)
    return f

def rivets(g):
    for p, q in ends(g):
        if g.ch.isalnum(): g.cut(0.5 + (np.hypot(g.X - p[0], g.Y - p[1]) - 0.026) / g.pw)

def bark(g):
    """Short dark dashes across the strokes, like birch bark."""
    if not g.ch.isalnum(): return
    for i in range(9):
        y = 0.06 + i * 0.115; x = (0.12 + 0.37 * ((i * 7 + ord(g.ch)) % 5) / 2) * g.w * 0.62
        g.cut(0.5 + (np.maximum(abs(g.X - x) - 0.055, 0) + abs(g.Y - y) * 1.0 - 0.012) / g.pw)

def inline(thick):
    """A thin line inside the strokes, like the letters on a team jacket."""
    def f(g):
        if g.ch.isalnum(): g.cut(0.5 + (abs(g.d - 0.27) - thick) * 1.0)
    return f

def pixels(size, gap=0.0):
    def f(g):
        i, j = np.floor(g.X0 / size), np.floor(g.Y0 / size); cx, cy = (i + 0.5) * size, (j + 0.5) * size; at = np.clip(((cy + g.m) * PX).astype(int), 0, g.d.shape[0] - 1), np.clip(((cx + g.m) * PX).astype(int), 0, g.d.shape[1] - 1)
        on = g.d[at] < 0.5; edge = np.maximum(abs(g.X0 - cx), abs(g.Y0 - cy)) / size; g.d = np.where(on, np.where(edge < 0.5 - gap, 0.0, 1.0), 1.0)
    return f

def burst(depth, teeth):
    """Saw teeth all round the edge."""
    def f(g):
        a = np.arctan2(g.Y - 0.5, g.X - g.w / 2) / math.tau; g.d = g.d - depth * tri(a * teeth + 0.3 * noise(g.X * 5, g.Y * 5, g.seed)) - depth * 0.4
    return f

def torn(depth):
    """Rips along the bottom edge."""
    def f(g):
        if g.ch.isalnum(): g.cut(0.5 + (g.Y - (0.015 + depth * np.clip(noise(g.X * 9, g.X * 0, g.seed) + 0.5 * tri(g.X * 7), 0, 2))) / g.pw)
    return f

def spurs(size):
    """Little spikes half way up the stems, as on old wanted posters."""
    def f(g):
        for pts, closed, dot in g.paths:
            if dot or not g.ch.isalnum(): continue
            for a, b in zip(pts, pts[1:] + (pts[:1] if closed else [])):
                if abs(a[0] - b[0]) < 0.02 and abs(a[1] - b[1]) > 0.30:
                    y = (a[1] + b[1]) / 2; k = np.clip(1 - abs(g.Y - y) / (size * 1.3), 0, 1); g.add(np.where(k > 0, 0.5 + (abs(g.X - a[0]) - g.pw / 2 - size * k ** 1.5) / g.pw, 9))
    return f

def balls(r):
    def f(g):
        for p, q in ends(g):
            if g.ch.isalnum(): g.add(0.5 + (np.hypot(g.X - p[0], g.Y - p[1]) - r) / g.pw)
    return f

def slices(slope):
    """Every stroke ends in a slanting cut, like something hacked out with a knife."""
    def f(g):
        if not g.ch.isalnum(): return
        for n, (p, q) in enumerate(ends(g)):
            v = (p - q) / np.hypot(*(p - q)); along = (g.X - p[0]) * v[0] + (g.Y - p[1]) * v[1]; across = (g.X - p[0]) * -v[1] + (g.Y - p[1]) * v[0]; way = 1 if (g.seed + n) % 2 else -1; half = g.pw / 2
            near = (abs(across) < half * 1.12) & (along > -half * 0.9) & (along < half * 1.7); g.cut(np.where(near, 0.5 - (along - half * 0.55 + way * slope * across) / g.pw, 9)); g.add(np.where(near & (along < half * 1.6), np.maximum(0.5 + (abs(across) - half) / g.pw, 0.5 + (along - half * 0.75 + way * slope * across) / g.pw), 9))
    return f

def nicks(count, size):
    """Small wedges knocked out of the edges."""
    def f(g):
        if not g.ch.isalnum(): return
        rng = np.random.default_rng(g.seed * 3 + 1); ys, xs = np.nonzero(abs(g.d - 0.5) < 0.02)
        if len(ys) == 0: return
        for _ in range(count):
            i = rng.integers(len(ys)); x, y = g.X[ys[i], xs[i]], g.Y[ys[i], xs[i]]; a = rng.uniform(0, math.pi); v = np.array([math.cos(a), math.sin(a)]) * size * 1.6; g.cut(g.segment((x - v[0], y - v[1]), (x + v[0], y + v[1]), size * 0.34, 0.001))
    return f

def streaks(g):
    """Speed lines torn out of the left hand side."""
    if g.w < 0.3 or not g.ch.isalnum(): return
    for i, (y, l) in enumerate(((0.70, 0.30), (0.50, 0.42), (0.28, 0.26))): g.cut(g.segment((-0.2, y), (l * (0.9 + 0.2 * (g.seed % 3)), y), 0.021, 0.001))

def combed(g):
    """Fine wavy lines through every stroke, like freshly combed hair."""
    if not g.ch.isalnum(): return
    for k in range(-3, 9): g.cut(0.5 + np.where(g.d < 0.40, (abs(g.X + 0.35 * g.Y - 0.115 * k - 0.030 * np.sin(g.Y * 15 + k)) - 0.0085) / g.pw, 9))

def horizon(g):
    """A thin sloping gap right across, the way chrome lettering catches the skyline, and a wing swept off the left of the first letter's middle."""
    if g.ch.isalnum(): g.cut(0.5 + (abs(g.Y - 0.47 - 0.10 * (g.X - g.w / 2)) - 0.024) / g.pw)

def shouted(g):
    """Short strokes knocked out near the right-hand edge, like lettering still shaking from being shouted."""
    if not g.ch.isalnum(): return
    for i, y in enumerate((0.80, 0.52, 0.24)): g.cut(g.segment((g.w - 0.20 - 0.05 * ((g.seed + i) % 2), y + 0.03), (g.w + 0.2, y - 0.02), 0.019, 0.004))

def crate(g):
    """Bridges left in every letter, as on a crate or a turret."""
    if g.ch.isalnum(): g.cut(0.5 + np.where(abs(g.Y - 0.5) > 0.0, (abs(g.X - g.w / 2) - 0.030) / g.pw, 9))

def squared(g):
    """Ruled lines showing through, like chalk on squared paper."""
    if not g.ch.isalnum(): return
    for k in range(1, 7): g.cut(0.5 + np.where(g.d < 0.42, (abs(g.Y - k / 7) - 0.0075) / g.pw, 9)); g.cut(0.5 + np.where(g.d < 0.42, (abs(g.X - k / 7) - 0.0075) / g.pw, 9))

def shot(g):
    """Two clean bullet holes in each letter, with a short crack or two."""
    if not g.ch.isalnum(): return
    rng = np.random.default_rng(g.seed + 5); on = np.argwhere(g.d < 0.16)
    for k in range(2):
        if not len(on): return
        j, i = on[rng.integers(len(on))]; x, y = g.X[j, i], g.Y[j, i]; g.cut(0.5 + (np.hypot(g.X - x, g.Y - y) - 0.042) / g.pw)

def snowcap(g):
    """A gap that parts the snow on top from the rest, in a ragged line."""
    if not g.ch.isalnum(): return
    y = 0.735 + 0.055 * tri(g.X * 3.1 + g.seed * 0.37); g.cut(0.5 + (abs(g.Y - y) - 0.017) / g.pw)

def blade(g, a, b, t, l):
    """Strokes thin out towards the bottom, like a sword."""
    down = a[1] > b[1]; k = t if down else 1 - t
    return np.clip(k, 0, 1) ** 1.6 * 0.20 if abs(a[1] - b[1]) > abs(a[0] - b[0]) * 0.8 else 0


# ------------------------------------------------------------------ the fonts

FONTS = {
    # Everything that isn't a fighter's name. Heavy for titles and numbers, light for the small print. Small letters are small capitals.
    "display": dict(name="Stanley Display", wide=0.50, stem=0.225, bar=0.200, corner="cut", radius=0.15, space=0.055, warp=[tilt(0.055)], effects=[slices(0.55), nicks(3, 0.060)], facet=1.8, small=0.84),
    "body": dict(name="Stanley Text", wide=0.50, stem=0.135, bar=0.125, corner="cut", radius=0.14, space=0.080, warp=[tilt(0.022)], effects=[slices(0.45)], facet=0.9, small=0.84),

    # Fat, soft and heavy in the middle
    "cal": dict(name="Stanley Cal", wide=0.60, stem=0.33, bar=0.235, corner="round", caps="round", space=0.03, warp=[belly(0.20), bowl(-0.05)], effects=[lambda g: g.cut(0.5 + (np.hypot((g.X - g.w * 0.5) / 1.0, g.Y - 0.2) - 0) / 0.0001 * 0 + 9)], small=1),
    # Black tie, with claw marks
    "mr_pog": dict(name="Stanley Pog", wide=0.66, stem=0.205, bar=0.060, corner="round", space=0.075, effects=[serifs(0.075, 0.048), claws], small=0.80),
    # Knocked together out of birch logs
    "bonk": dict(name="Stanley Bonk", wide=0.60, stem=0.265, bar=0.225, corner="round", radius=0.16, space=0.05, warp=[tilt(0.07), rough(0.022, 3.4)], effects=[bark, nicks(3, 0.05)], small=1),
    # Thick wet paint
    "glug": dict(name="Stanley Glug", wide=0.56, stem=0.27, bar=0.225, corner="round", caps="round", space=0.03, warp=[rough(0.035, 3.0)], effects=[drips], small=1),
    # Snow on top, leaning downhill
    "gog": dict(name="Stanley Gog", wide=0.56, stem=0.235, bar=0.200, corner="cut", radius=0.22, space=0.045, warp=[lean(0.26)], effects=[snowcap], facet=0.8, small=1),
    # Spotless, every stroke a blade
    "perfect_tom": dict(name="Stanley Tom", wide=0.70, stem=0.185, bar=0.080, corner="round", space=0.095, taper=blade, effects=[serifs(0.060, 0.040, 0.7)], small=0.80),
    # Straight off a screen
    "arun": dict(name="Stanley Arun", wide=0.60, stem=0.20, bar=0.20, corner="square", space=0.07, effects=[pixels(0.1, 0.045)], facet=0.6, speck=0.0001, small=1),
    # Too quick to keep up with
    "foxy": dict(name="Stanley Foxy", wide=0.60, stem=0.205, bar=0.165, corner="round", radius=0.20, space=0.04, warp=[lean(0.42)], effects=[points(0.14, "all"), streaks], small=1),
    # Goes off with a bang
    "luc": dict(name="Stanley Luc", wide=0.58, stem=0.255, bar=0.215, corner="cut", radius=0.12, space=0.05, warp=[tilt(0.13), lean(0.10)], effects=[burst(0.085, 17)], facet=1.6, small=1),
    # Back of a team shirt
    "freddy": dict(name="Stanley Freddy", wide=0.60, stem=0.250, bar=0.215, corner="cut", radius=0.17, space=0.055, effects=[serifs(0.060, 0.135), inline(0.055)], small=1),
    # Wanted, dead or alive
    "james": dict(name="Stanley James", wide=0.56, stem=0.205, bar=0.115, corner="round", radius=0.26, space=0.075, effects=[serifs(0.085, 0.125), spurs(0.060), torn(0.045)], facet=0.8, small=0.82),
    # Combed: thick wavy locks with the parting lines showing
    "ajay": dict(name="Stanley Ajay", wide=0.60, stem=0.275, bar=0.225, corner="round", caps="round", space=0.045, warp=[rough(0.030, 2.6), lean(0.12)], effects=[combed], small=1),
    # Short, wide and wobbly, shot full of holes
    "zogggy": dict(name="Stanley Zogggy", wide=0.74, stem=0.285, bar=0.235, corner="round", radius=0.10, space=0.045, warp=[tilt(0.10), belly(0.08)], effects=[shot], small=1),
    # Broken strokes and diamond feet, like the sign outside an old mountain inn
    "marcus": dict(name="Stanley Marcus", wide=0.50, stem=0.225, bar=0.120, corner="cut", radius=0.24, space=0.055, effects=[serifs(0.035, 0.130, 0.8), points(0.05, "all")], facet=1.4, small=1),
    # The badge on the back of a fast red car
    "ethan": dict(name="Stanley Ethan", wide=0.72, stem=0.205, bar=0.185, corner="round", radius=0.24, space=0.050, warp=[lean(0.30)], effects=[horizon], small=1),
    # A word balloon at full volume
    "hannah": dict(name="Stanley Hannah", wide=0.60, stem=0.265, bar=0.215, corner="cut", radius=0.10, space=0.045, warp=[tilt(0.11), lean(0.14)], effects=[shouted], facet=1.2, small=1),
    # Painted on the side of a turret through a stencil
    "dan": dict(name="Stanley Dan", wide=0.66, stem=0.275, bar=0.225, corner="cut", radius=0.20, space=0.070, effects=[crate], facet=0.9, small=1),
    # Chalk on a squared board, a little curly
    "amelia": dict(name="Stanley Amelia", wide=0.60, stem=0.190, bar=0.135, corner="round", radius=0.28, caps="round", space=0.060, effects=[serifs(0.045, 0.085), squared], small=1),
    # Scratched into a deck with a key
    "alex": dict(name="Stanley Alex", wide=0.64, stem=0.215, bar=0.165, corner="cut", radius=0.30, space=0.055, warp=[lean(0.10), rough(0.014, 9)], effects=[spurs(0.075), slices(0.35)], facet=1.2, small=1),
    # Written fast with a loaded brush that is running dry
    "kieran": dict(name="Stanley Kieran", wide=0.58, stem=0.235, bar=0.130, corner="cut", radius=0.22, space=0.045, warp=[lean(0.12), rough(0.020, 5)], effects=[points(0.07, "all"), streaks], facet=1.3, small=1),
}
FONTS["cal"]["effects"] = []


def build(fid):
    f = FONTS[fid]; glyphs, widths, cmap, order = {}, {}, {}, [".notdef", "space"]; pen = TTGlyphPen(None); blank = pen.glyph(); glyphs[".notdef"] = glyphs["space"] = blank; widths[".notdef"] = widths["space"] = int((0.30 + f["space"]) * CAP); cmap[32] = cmap[160] = "space"
    def put(name, ch, scale):
        g = Glyph(f, ch, scale < 1); pen = TTGlyphPen(None); side = f["space"] / 2
        for poly in g.outline():
            for i, (x, y) in enumerate(poly): (pen.moveTo if i == 0 else pen.lineTo)((round((x + side) * CAP * scale), round(y * CAP * scale)))
            pen.closePath()
        glyphs[name] = pen.glyph(); widths[name] = round((g.w + f["space"]) * CAP * scale); order.append(name)
    for ch in LETTERS: put(f"u{ord(ch):04X}", ch, 1); cmap[ord(ch)] = f"u{ord(ch):04X}"
    small = f.get("small", 1)
    for ch in "ABCDEFGHIJKLMNOPQRSTUVWXYZ":
        if small < 1: put(f"s{ord(ch):04X}", ch, small); cmap[ord(ch.lower())] = f"s{ord(ch):04X}"
        else: cmap[ord(ch.lower())] = f"u{ord(ch):04X}"
    b = FontBuilder(UPM, isTTF=True); b.setupGlyphOrder(order); b.setupCharacterMap(cmap); b.setupGlyf(glyphs); table = b.font["glyf"]
    b.setupHorizontalMetrics({n: (widths[n], getattr(table[n], "xMin", 0) or 0) for n in order}); b.setupHorizontalHeader(ascent=960, descent=-260)
    b.setupNameTable({"familyName": f["name"], "styleName": "Regular", "copyright": "Drawn for the game Stanley Cup"}); b.setupOS2(sTypoAscender=960, sTypoDescender=-260, usWinAscent=1100, usWinDescent=300, sCapHeight=CAP); b.setupPost()
    os.makedirs(f"{ROOT}/fonts", exist_ok=True); b.save(f"{ROOT}/fonts/{fid}.ttf"); print("drew", fid, len(order), "glyphs,", os.path.getsize(f"{ROOT}/fonts/{fid}.ttf") // 1024, "KB")


if __name__ == "__main__":
    for fid in sys.argv[1:] or FONTS: build(fid)
