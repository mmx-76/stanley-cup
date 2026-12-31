# Makes every surface texture in the game from numbers. Nothing is downloaded or photographed.
#   python art/textures.py            all of them
#   python art/textures.py stone wood some of them
# Each file repeats without a seam. Red and green hold the slope of the surface, blue how light it is, alpha how rough.
import os, sys, zlib
import numpy as np
from PIL import Image
from scipy.ndimage import gaussian_filter, map_coordinates
from scipy.spatial import cKDTree

N = 1024
OUT = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), "textures")
Y, X = np.mgrid[0:N, 0:N] / N


def blur(a, s): return gaussian_filter(a, s, mode="wrap")
def fit(a): return (a - a.min()) / (a.max() - a.min() + 1e-9)
def step(a, b, x): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)


def noise(rng, fx, fy=None, layers=5, fall=0.5):
    """Cloudy noise with fx by fy lumps across the tile."""
    fy = fy or fx; out = np.zeros((N, N)); amp = 1.0
    for _ in range(layers):
        if max(fx, fy) > N // 2: break
        g = rng.random((fy, fx)); out += amp * map_coordinates(g, [Y * fy, X * fx], order=3, mode="grid-wrap"); amp *= fall; fx *= 2; fy *= 2
    return fit(out)


def cells(rng, n, even=0.0, stretch=1.0, warp=None):
    """Distance to the nearest and second nearest of n scattered points, and which one is nearest."""
    k = int(np.sqrt(n)); gy, gx = np.mgrid[0:k, 0:k]; p = np.stack([(gx.ravel() + 0.5 + 0.5 * (gy.ravel() % 2) * even) / k, (gy.ravel() + 0.5) / k], 1); p = (p + (rng.random(p.shape) - 0.5) * (1 - even) / k * 1.1) % 1
    every = np.concatenate([p + [i, j] for i in (-1, 0, 1) for j in (-1, 0, 1)]); q = np.stack([X.ravel(), Y.ravel()], 1)
    if warp is not None: q = q + np.stack([warp[0].ravel(), warp[1].ravel()], 1)
    d, i = cKDTree(every * [1, stretch]).query(q * [1, stretch], k=2); return d[:, 0].reshape(N, N) * k, d[:, 1].reshape(N, N) * k, (i[:, 0] % len(p)).reshape(N, N)


def save(name, height, light, rough, deep):
    """deep is how steep the steepest usual slope looks."""
    sx = (np.roll(height, -1, 1) - np.roll(height, 1, 1)); sy = (np.roll(height, -1, 0) - np.roll(height, 1, 0)); k = np.percentile(np.hypot(sx, sy), 97) + 1e-9
    a = np.stack([0.5 + 0.5 * np.clip(sx / k * deep, -1, 1), 0.5 + 0.5 * np.clip(sy / k * deep, -1, 1), np.clip(light, 0, 1), np.clip(rough, 0, 1)], -1)
    Image.fromarray((a * 255 + 0.5).astype(np.uint8), "RGBA").save(os.path.join(OUT, name + ".png"), optimize=True); print(name)


def skin(r):
    d0, d1, _ = cells(r, 14000, 0.0); h = blur(step(0, 0.5, d1 - d0), 0.8) * 0.6 + noise(r, 60, layers=4) * 0.5; blotch = noise(r, 6, layers=4)
    save("skin", h, 0.42 + 0.22 * blotch + 0.10 * noise(r, 90, layers=3), 0.44 + 0.22 * noise(r, 24, layers=4), 0.45)

def cotton(r):
    n = 128; warp = np.abs(np.sin(np.pi * X * n)); weft = np.abs(np.sin(np.pi * Y * n)); over = ((np.floor(X * n) + np.floor(Y * n)) % 2) > 0; h = np.where(over, warp * (0.6 + 0.4 * weft), weft * (0.6 + 0.4 * warp)); slub = noise(r, 4, 128, 3) * 0.5 + noise(r, 128, 4, 3) * 0.5
    save("cotton", h + slub * 0.7, 0.36 + 0.22 * h + 0.22 * slub, 0.78 + 0.16 * slub, 0.6)

def twill(r):
    n = 96; d = (X * n + Y * n) % 1; h = np.sin(np.pi * d) ** 0.7 * (0.75 + 0.25 * np.abs(np.sin(np.pi * (X - Y) * n))); wear = noise(r, 7, layers=5)
    save("twill", h + noise(r, 200, layers=2) * 0.4, 0.28 + 0.24 * h + 0.26 * wear, 0.74 + 0.2 * noise(r, 50, layers=3), 0.6)

def waxed(r):
    """Waxed cotton: creased, rubbed pale on the creases."""
    c = np.zeros((N, N))
    for f, a in ((5, 1.0), (9, 0.7), (17, 0.45), (33, 0.22)): c += a * (1 - np.abs(noise(r, f, layers=2) * 2 - 1)) ** 5
    c = fit(c); w = np.abs(np.sin(np.pi * X * 160)) * np.abs(np.sin(np.pi * Y * 160)); save("waxed", c * 1.2 + noise(r, 12, layers=4) * 0.6 + w * 0.03, 0.34 + 0.34 * c + 0.18 * noise(r, 5, layers=5), 0.60 - 0.22 * c + 0.16 * noise(r, 14, layers=4), 0.55)

def leather(r):
    d0, d1, i = cells(r, 5200, 0.0, warp=(0.012 * (noise(r, 9, layers=3) - 0.5), 0.012 * (noise(r, 9, layers=3) - 0.5))); g = step(0.02, 0.35, d1 - d0); wear = noise(r, 5, layers=6); scuff = step(0.66, 0.8, noise(r, 9, 40, 4))
    save("leather", blur(g, 1.2) + 0.7 * noise(r, 10, layers=4), 0.26 + 0.18 * g + 0.34 * wear + 0.22 * scuff, 0.52 + 0.26 * wear + 0.12 * (1 - g), 0.55)

def hair(r):
    h = noise(r, 220, 3, 2) * 0.6 + noise(r, 90, 2, 3) * 0.7 + noise(r, 26, 2, 2) * 0.5; h = fit(h)
    save("hair", h, 0.12 + 0.76 * h, 0.40 + 0.25 * noise(r, 60, 3, 3), 0.8)

def steel(r):
    s = noise(r, 3, 400, 2) * 0.6 + noise(r, 2, 170, 3) * 0.4; nick = step(0.80, 0.86, noise(r, 40, 60, 3)); smear = noise(r, 6, layers=5)
    save("steel", s * 0.6 - nick * 0.5, 0.52 + 0.14 * s - 0.20 * nick + 0.10 * smear, 0.24 + 0.20 * smear + 0.12 * s + 0.2 * nick, 0.22)

def wood(r):
    """Four sawn planks across the tile, with grain, knots and gaps."""
    k = 4; col = np.floor(X * k); u = (X * k) % 1; off = r.random(k)[col.astype(int)]; bend = 0.10 * noise(r, 3, 3, 3); g = np.zeros((N, N))
    ring = np.sin(2 * np.pi * (u * 5 + 9 * bend + off * 7 + 1.2 * noise(r, 8, 2, 3))) * 0.5 + 0.5; fibre = noise(r, 256, 4, 2); long = noise(r, 60, 3, 3); g = 0.45 * ring + 0.35 * long + 0.35 * fibre; crack = step(0.80, 0.9, noise(r, 90, 3, 2)); gap = step(0, 0.035, np.minimum(u, 1 - u))
    save("wood", (g * 0.35 - crack * 0.5) * gap + gap * 1.6, (0.22 + 0.42 * g + 0.20 * off - 0.22 * crack) * (0.25 + 0.75 * gap), 0.66 + 0.24 * fibre, 0.7)

def stone(r):
    """Rubble walling: rough blocks bedded in mortar."""
    rows = 9; wob = 0.10 * (noise(r, 5, 5, 3) - 0.5); v = (Y + wob * 0.35) * rows; row = np.floor(v).astype(int) % rows; n = r.integers(4, 7, rows)[row]; sh = r.random(rows)[row]; u = (X + sh + wob * 0.2) * n; col = np.floor(u).astype(int) % n
    fx, fy = u % 1, v % 1; ex, ey = np.minimum(fx, 1 - fx) / n * rows, np.minimum(fy, 1 - fy); e = 1 / (1 / (ex + 1e-3) ** 3 + 1 / (ey + 1e-3) ** 3) ** (1 / 3) + 0.10 * (noise(r, 22, layers=4) - 0.5); body = step(0.03, 0.17, e); tone = r.random((rows, 8))[row, col]; face = noise(r, 26, layers=6, fall=0.6)
    save("stone", body * (1.2 + 0.5 * tone) + face * 0.9 * body + noise(r, 180, layers=2) * 0.15, 0.62 * (1 - body) + body * (0.22 + 0.38 * tone + 0.28 * face), 0.84 + 0.12 * face, 0.8)

def plaster(r):
    """Old limewash: trowelled, stained and flaking."""
    t = noise(r, 9, 6, 6, 0.55); flake = step(0.70, 0.73, noise(r, 5, layers=7, fall=0.6)); stain = noise(r, 14, 2, 5); crack = (1 - np.abs(noise(r, 7, layers=5) * 2 - 1)) ** 26
    save("plaster", t * 0.8 - flake * 0.5 - crack * 0.25 + noise(r, 160, layers=2) * 0.18, 0.46 + 0.20 * t + 0.20 * stain - 0.30 * flake - 0.18 * crack, 0.86 + 0.10 * t, 0.5)

def tiles(r):
    """Clay roof tiles in overlapping rows."""
    rows, n = 10, 14; v = Y * rows; row = np.floor(v).astype(int) % rows; fv = v % 1; u = X * n + 0.5 * (row % 2) + 0.05 * (r.random(rows)[row] - 0.5); col = np.floor(u).astype(int) % n; fu = u % 1; tone = r.random((rows, n))[row, col]; lip = 0.10 * (r.random((rows, n))[row, col] - 0.5)
    arch = np.sqrt(np.clip(1 - (2 * fu - 1) ** 2, 0, 1)); fall = step(0.0, 0.10, 1 - fv + lip) ; h = arch * 0.9 + fv * 0.9 * fall; moss = step(0.62, 0.8, noise(r, 7, layers=6)); grit = noise(r, 60, layers=4)
    save("tiles", h + grit * 0.12, (0.16 + 0.46 * tone + 0.22 * grit) * (0.45 + 0.55 * arch) * (0.4 + 0.6 * fall) + 0.10 * moss, 0.82 + 0.14 * grit, 0.9)

def turf(r):
    """Trodden grass seen from above, with bare patches."""
    h = np.zeros((N, N)); lit = np.zeros((N, N)); ang = noise(r, 6, layers=2) * 6.28
    for k in range(26000):
        x, y, a, L = r.random() * N, r.random() * N, r.random() * 6.28, r.integers(12, 30); t = np.arange(L); px, py = (x + np.cos(a) * t + 0.012 * t * t * np.sin(a)).astype(int) % N, (y + np.sin(a) * t - 0.012 * t * t * np.cos(a)).astype(int) % N; z = 0.3 + 0.7 * k / 26000 + 0.2 * t / L; tone = r.random(); h[py, px] = z; lit[py, px] = tone; h[py, (px + 1) % N] = z * 0.93; lit[py, (px + 1) % N] = tone * 0.9
    bare = step(0.60, 0.80, noise(r, 5, layers=6)); h = blur(h, 0.7); save("turf", h * (1 - 0.8 * bare) + 0.5 * noise(r, 40, layers=4), 0.10 + 0.72 * blur(lit, 0.5) * h * (1 - 0.6 * bare) + 0.10 * noise(r, 9, layers=4), 0.86 + 0.1 * h, 0.8)

def rock(r):
    """Split rock in ledges."""
    warp = noise(r, 4, layers=5); led = (Y * 7 + warp * 3.0) % 1; ledge = led ** 0.5 * step(0, 0.12, 1 - led); ridge = 1 - np.abs(noise(r, 9, 14, 6, 0.55) * 2 - 1); grit = noise(r, 70, layers=4)
    save("rock", ledge * 0.8 + ridge ** 2 * 1.0 + grit * 0.25, 0.16 + 0.30 * ledge + 0.26 * ridge ** 2 + 0.24 * grit, 0.84 + 0.12 * grit, 0.9)

def soil(r):
    d0, d1, i = cells(r, 420, 0.0, warp=(0.02 * noise(r, 14, layers=3), 0.02 * noise(r, 14, layers=3))); peb = step(0.42, 0.20, d0) * (r.random(1000)[i] > 0.62); clod = noise(r, 16, layers=6, fall=0.6)
    save("soil", clod * 1.1 + peb * 0.6, 0.16 + 0.40 * clod + 0.34 * peb * r.random(1000)[i], 0.92 - 0.25 * peb, 0.9)

def canvas(r):
    n = 150; h = np.abs(np.sin(np.pi * X * n)) * 0.5 + np.abs(np.sin(np.pi * Y * n)) * 0.5; stain = noise(r, 4, 3, 6); run = noise(r, 30, 2, 4); save("canvas", h * 0.35 + noise(r, 7, 4, 4) * 1.3, 0.40 + 0.08 * h + 0.28 * stain + 0.12 * run, 0.84 + 0.1 * stain, 0.35)

def bark(r):
    a = noise(r, 26, 5, 5, 0.55); h = 1 - np.abs(a * 2 - 1); save("bark", h ** 2 + noise(r, 90, 30, 3) * 0.3, 0.16 + 0.5 * h ** 2 + 0.2 * noise(r, 60, layers=3), np.full((N, N), 0.93), 0.95)

def concrete(r):
    agg = noise(r, 120, layers=3); pit = step(0.78, 0.86, noise(r, 44, layers=3)); stain = noise(r, 4, layers=7, fall=0.6); crack = (1 - np.abs(noise(r, 4, layers=6) * 2 - 1)) ** 60
    save("concrete", agg * 0.3 - pit * 0.6 - crack * 1.2 + stain * 0.4, 0.26 + 0.40 * stain + 0.16 * agg - 0.22 * pit - 0.3 * crack, 0.92 - 0.55 * step(0.55, 0.75, noise(r, 3, layers=5)), 0.6)

def rust(r):
    """Painted metal with chips down to rust."""
    n = noise(r, 6, layers=8, fall=0.62); chip = step(0.62, 0.66, n); run = noise(r, 60, 2, 4); save("rust", chip * -0.8 + noise(r, 9, 7, 3) * 0.9 + chip * noise(r, 90, layers=3), 0.62 + 0.14 * run - 0.42 * chip, 0.36 + 0.16 * run + 0.5 * chip, 0.45)

ALL = [skin, cotton, twill, waxed, leather, hair, steel, wood, stone, plaster, tiles, turf, rock, soil, canvas, bark, concrete, rust]
if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    for f in ALL:
        if len(sys.argv) < 2 or f.__name__ in sys.argv[1:]: f(np.random.default_rng(zlib.crc32(f.__name__.encode())))
