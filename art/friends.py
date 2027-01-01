# The rest of the fighters in the rebuilt look, made of the same cloth as Perfect Tom in bodies.py.
#   tools\blender\blender.exe -b --factory-startup -P art\bodies.py -- cal luc
import math
import numpy as np
import heads, human
from bodies import Body, PI, V, bump, creases, curve, grid, grown_head, line_paint, noise, pipe, rgb, ring, slab, step

TURN = 2 * PI
away = lambda a, at: np.abs(np.mod(a - at + PI, TURN) - PI)      # how far round the body from a direction


# ------------------------------------------------------------------ limbs any build can use

def limb(d, a, s, front, back, out, inn):
    """A limb drawn as an anatomist would: its own outline at the front, back, outside and inside, joined by an egg-shaped section."""
    c = np.cos(a); z = np.sin(a) * s; rx = np.where(c > 0, curve(d, *front), curve(d, *back)); rz = np.where(z > 0, curve(d, *out), curve(d, *inn)); return rx, rz


def arm_shape(U, F, s, k=1.0, fore=1.0):
    """Shoulder cap, biceps, triceps, elbow and a forearm that is flat at the wrist. U and F are its lengths, k its thickness, fore how heavy the forearm is."""
    def shape(a, y, fat=0.0):
        d = -y; d = np.where(d < U, d / U * 0.37, 0.37 + (d - U) / F * 0.33); c = np.cos(a); z = np.sin(a) * s
        rx, rz = limb(d, a, s, ((-0.066, 0.004), (-0.055, 0.026), (-0.03, 0.046), (0.0, 0.058), (0.07, 0.062), (0.17, 0.069), (0.26, 0.055), (0.33, 0.043), (0.37, 0.044), (0.43, 0.055), (0.52, 0.045), (0.62, 0.031), (0.71, 0.027)),
            ((-0.066, 0.004), (-0.055, 0.028), (-0.03, 0.050), (0.0, 0.062), (0.10, 0.071), (0.18, 0.066), (0.28, 0.048), (0.345, 0.043), (0.375, 0.050), (0.41, 0.043), (0.50, 0.040), (0.62, 0.029), (0.71, 0.026)),
            ((-0.066, 0.004), (-0.055, 0.026), (-0.03, 0.050), (0.03, 0.072), (0.10, 0.068), (0.165, 0.050), (0.26, 0.044), (0.34, 0.046), (0.42, 0.060), (0.50, 0.051), (0.60, 0.038), (0.71, 0.035)),
            ((-0.066, 0.004), (-0.055, 0.024), (-0.03, 0.040), (0.03, 0.050), (0.14, 0.046), (0.30, 0.040), (0.37, 0.046), (0.43, 0.050), (0.52, 0.040), (0.62, 0.032), (0.71, 0.033)))
        w = k * (1 + (fore - 1) * step(0.33, 0.45, d)); split = 0.0035 * bump(z, 0.55, 0.22) * bump(d, 0.19, 0.08)      # the line between biceps and triceps
        return (rx * w + fat - split) * c, y, (rz * w + fat - split) * np.sin(a)
    return shape


def leg_shape(T, S, s, k=1.0):
    """Quads that swell outside and over the knee, a kneecap, a straight shin and a calf that sits high at the back."""
    def shape(a, y, fat=0.0):
        d = -y; d = np.where(d < T, d / T * 0.53, 0.53 + (d - T) / S * 0.53); c = np.cos(a); z = np.sin(a) * s
        rx, rz = limb(d, a, s, ((-0.06, 0.075), (0.0, 0.098), (0.13, 0.110), (0.26, 0.103), (0.39, 0.080), (0.475, 0.062), (0.53, 0.067), (0.58, 0.053), (0.68, 0.047), (0.82, 0.042), (0.95, 0.037), (1.0, 0.040)),
            ((-0.06, 0.080), (0.0, 0.110), (0.10, 0.098), (0.25, 0.085), (0.40, 0.066), (0.50, 0.053), (0.55, 0.053), (0.61, 0.068), (0.69, 0.086), (0.77, 0.074), (0.87, 0.049), (0.96, 0.038), (1.0, 0.041)),
            ((-0.06, 0.078), (0.0, 0.108), (0.14, 0.104), (0.30, 0.087), (0.44, 0.064), (0.53, 0.058), (0.60, 0.059), (0.68, 0.066), (0.80, 0.050), (0.94, 0.036), (1.0, 0.037)),
            ((-0.06, 0.078), (0.0, 0.092), (0.12, 0.092), (0.28, 0.074), (0.40, 0.066), (0.47, 0.066), (0.53, 0.056), (0.62, 0.058), (0.73, 0.066), (0.85, 0.045), (0.95, 0.036), (1.0, 0.037)))
        return (rx * k + fat) * c - 0.010 * k * step(0.5, 0.75, d), y, (rz * k + fat) * np.sin(a)
    return shape


def hang(shape, T, S, s, k, loose):
    """Trouser cloth over a leg: it touches the thigh, the knee and the calf, and falls straight between them."""
    def f(a, y, fat=0.0):
        x, y, z = shape(a, y, fat); d = -y / (T + S) * 1.06; c = np.cos(a); sn = np.sin(a); w = loose * k * step(0.30, 0.62, d); tube = curve(d, (-0.06, 0.05), (0.30, 0.070), (0.56, 0.060), (0.80, 0.056), (1.0, 0.054)) * k
        cx = x + 0.010 * k * step(0.5, 0.75, d); r = np.sqrt(cx * cx + z * z); far = np.maximum(r, tube + fat); m = np.clip(w / np.maximum(k, 1e-6), 0, 1); r2 = r + (far - r) * m; return cx * r2 / (r + 1e-9) - 0.010 * k * step(0.5, 0.75, d), y, z * r2 / (r + 1e-9)
    return f


def fist(B, j, s, F, mat, colour, k=1.0, wear=0.3):
    """Palm, four jointed fingers and a thumb closed round a handle, k times life size."""
    y = 0; parts = [heads.blob((-0.020, y + 0.004, 0.004 * s), (0.027, 0.050, 0.040)), heads.blob((-0.012, y + 0.044, 0), (0.030, 0.034, 0.032)), heads.blob((-0.008, y + 0.020, -0.028 * s), (0.026, 0.034, 0.020))]
    for i in range(4):
        fy = y + 0.026 - i * 0.0225; r = 0.0132 - 0.0008 * abs(i - 1.3); path = [(-0.026, fy + 0.004, 0.036 * s), (0.004, fy, 0.046 * s), (0.032, fy - 0.003, 0.036 * s), (0.043, fy - 0.004, 0.008 * s), (0.030, fy - 0.004, -0.018 * s), (0.010, fy - 0.002, -0.022 * s)]
        parts.append(pipe([V(path[q]).lerp(V(path[q + 1]), t) for q in range(5) for t in (0, .5)] + [V(path[-1])], [r * (1.10 if q % 2 == 0 else 0.95) for q in range(10)] + [r * 0.7], 10))
    parts.append(heads.blob((0.012, y - 0.006, 0.006 * s), (0.024, 0.044, 0.024)))
    parts.append(pipe([(-0.004, y + 0.034, -0.036 * s), (0.022, y + 0.030, -0.034 * s), (0.042, y + 0.012, -0.022 * s), (0.050, y - 0.012, -0.006 * s)], [0.018, 0.0165, 0.0155, 0.011], 12))
    o = heads.thin(heads.weld("x", parts, 0.0036, 3, 0), 7000)
    for v in o.data.vertices: v.co = v.co * k + heads.put((0, -F - 0.055, 0))
    B.add(j, mat, colour, o, wear=wear)


def trouser_folds(s, T, w=1.0):
    """Cloth pulls in from the crotch and hip, bunches behind the knee and piles up on the shoe."""
    k = T / 0.53; at = lambda *q: tuple((x * w, y * k, z * s * w) for x, y, z in q)
    lines = [((0.10, -0.02, -0.07), (0.05, -0.16, 0.10), 0.015, 0.014), ((0.11, -0.06, -0.06), (0.05, -0.26, 0.08), 0.014, 0.011), ((0.10, -0.12, -0.05), (0.07, -0.33, 0.04), 0.012, 0.007), ((-0.10, -0.06, -0.03), (-0.02, -0.17, 0.10), 0.015, 0.014), ((-0.09, -0.13, 0.02), (-0.03, -0.30, 0.08), 0.015, 0.009),
        ((-0.065, -0.45, -0.04), (0.045, -0.39, 0.05), 0.011, 0.013), ((-0.065, -0.49, 0.04), (0.045, -0.46, -0.05), 0.010, 0.013), ((-0.065, -0.525, -0.03), (0.04, -0.52, 0.055), 0.010, 0.014), ((-0.07, -0.56, 0.03), (0.045, -0.59, -0.05), 0.011, 0.013), ((-0.075, -0.60, -0.02), (0.045, -0.66, 0.05), 0.012, 0.010),
        ((0.06, -0.66, 0.03), (-0.06, -0.77, 0.05), 0.012, 0.008), ((0.06, -0.76, -0.03), (-0.07, -0.81, 0.03), 0.011, 0.012), ((0.06, -0.81, 0.03), (-0.07, -0.84, -0.03), 0.010, 0.014), ((0.06, -0.86, -0.02), (-0.06, -0.88, 0.04), 0.009, 0.014), ((0.06, -0.90, 0.03), (-0.06, -0.915, -0.03), 0.008, 0.012)]
    return [(*at(a, b), m * w, h * w) for a, b, m, h in lines]


def pelvis(B, mat, colour, seam, k=1.0, cz=1.0):
    eggs = [heads.blob((-0.006, 0.075, 0), (0.128 * k, 0.100, 0.176 * cz))] + [heads.blob((-0.030, -0.005, z * cz), (0.124 * k, 0.118, 0.106 * k)) for z in (0.082, -0.082)] + [heads.blob((0.030, 0.000, 0), (0.080 * k, 0.085, 0.080 * k))]
    o = heads.thin(heads.weld("x", eggs, 0.010, 6, 0), 8000); pin = [((0.10 * k, 0.03, s * 0.02), (0.07 * k, -0.04, s * 0.15), 0.013, 0.011) for s in (1, -1)] + [((0.09 * k, -0.03, s * 0.02), (0.09 * k, 0.05, s * 0.12), 0.012, 0.009) for s in (1, -1)]
    co = np.array([tuple(heads.back(v.co)) for v in o.data.vertices]); nn = np.array([tuple(heads.back(v.normal)) for v in o.data.vertices]); co = co + nn * creases(co, pin, 5)[:, None]
    for v, q in zip(o.data.vertices, co): v.co = heads.put(q)
    B.add("hips", mat, line_paint(colour, seam, lambda p: np.where((p[:, 0] > 0), p[:, 2] - 0.012 * (p[:, 1] < 0.09), 1), lambda p: np.where(p[:, 0] > -0.05, (np.abs(p[:, 2]) - 0.105) - 0.5 * (p[:, 1] - 0.08), 1) + 5 * (p[:, 1] < 0.02), lambda p: np.where((p[:, 0] < 0), p[:, 2], 1)), o, wear=0.6)


def jeans(B, j, s, T, S, k, colour, stitch, hem=0.86, turn=None, stack=0.016, loose=0.7):
    """Denim, paler over the thighs and knees, with an outside seam. turn is the colour of a rolled hem."""
    shape = hang(leg_shape(T, S, s, k), T, S, s, k, loose); folds = trouser_folds(s, T, k); low = T + S * (hem - 0.53) / 0.53 if hem > 0.53 else hem
    def paint(p):
        c = line_paint(colour, stitch, lambda q: np.where(q[:, 2] * s > 0, np.abs(q[:, 0] + 0.012) - 0.005, 1))(p); pale = np.clip(0.75 * bump(p[:, 1], -0.40 * T, 0.13) + 0.6 * bump(p[:, 1], -T, 0.05), 0, 1) * step(0.0, 0.05, p[:, 0]) * (0.5 + 0.5 * noise(p * [30, 12, 30])); return c * (1 - 0.18 * pale[:, None]) + rgb("a9bad0") * 0.18 * pale[:, None]
    B.add(j, "twill", paint, grid(lambda u, v: shape(u * TURN, 0.055 - (low + 0.055) * v, 0.010 + stack * step(0.55, 0.95, v)), 84, 125, bend=lambda P, u, v: creases(P, folds, 11 + s), thick=0.006), wear=0.7)
    if turn: B.add(j, "twill", turn, grid(lambda u, v: shape(u * TURN, -low + 0.045 - 0.052 * v, 0.014 + stack + 0.005 * np.sin(PI * v)), 60, 8, bend=lambda P, u, v: 0.003 * np.sin(u * 19 + s), thick=0.006), wear=0.8)


def trainer(B, j, s, S, upper, sole, stripes=(), toe=None, tongue=None, lace="f4f1ea", gum=None, k=1.0, flag=""):
    """A low trainer: panels, a padded collar, laces and a layered sole. stripes are colours of the slanted bars on each side."""
    f = -S; x0 = -0.008; g = heads.blob; q = lambda *p: tuple(v * k for v in p); at = lambda x, y, z: (x0 + x * k, f + y * k, z * k)
    parts = [g(at(-0.045, 0.070, 0), q(0.058, 0.060, 0.048)), g(at(0.025, 0.070, 0), q(0.080, 0.058, 0.050)), g(at(0.115, 0.055, 0.004 * s), q(0.080, 0.040, 0.054)), g(at(0.170, 0.050, 0.002 * s), q(0.044, 0.033, 0.047)), pipe([at(-0.022, 0.150, 0), at(-0.018, 0.10, 0)], [0.053 * k, 0.056 * k], 24)]
    o = heads.thin(heads.weld("x", parts, 0.0050, 4, 0), 9000)
    def paint(p):
        x, y, z = (p[:, 0] - x0) / k, (p[:, 1] - f) / k, np.abs(p[:, 2]) / k; c = np.tile(rgb(upper), (len(p), 1)); cap = step(0.146, 0.150, x + 9 * z * z * 0.6)
        if toe: c = c * (1 - cap[:, None]) + rgb(toe) * cap[:, None]
        for i, h in enumerate(stripes):
            t = x - 0.030 - 0.026 * i + 0.55 * (y - 0.07); m = (step(0.010, 0.0075, np.abs(t)) * step(0.022, 0.030, z) * step(0.112, 0.106, y))[:, None]; c = c * (1 - m) + rgb(h) * m
        back = (step(-0.082, -0.088, x) * (y < 0.125))[:, None]
        if stripes: c = c * (1 - back) + rgb(stripes[-1]) * back
        for d in (x - 0.146 + 5.4 * z * z, np.where(y > 0.05, x + 0.050 + 0.35 * (y - 0.06), 1), np.where((x > -0.02) & (x < 0.12), y - 0.118 + 0.50 * (x - 0.01), 1)): m = np.clip(1.2 - np.abs(d) / 0.0035, 0, 1)[:, None]; c = c * (1 - 0.45 * m)
        dirt = np.clip((0.045 - y) / 0.04 + (noise(p * 45) - 0.5) * 0.8, 0, 0.45)[:, None]; return c * (1 - dirt) + rgb("8d7c62") * dirt
    B.add(j, "leather", paint, o, flag, wear=0.7)
    B.add(j, "cotton", upper, grid(lambda u, v: at((0.055 + 0.007 * np.sin(PI * v)) * np.cos(u * TURN) - 0.024, 0.142 + 0.022 * v + 0.012 * np.cos(u * TURN), (0.051 + 0.007 * np.sin(PI * v)) * np.sin(u * TURN)), 44, 8, thick=0.010), wear=0.4)
    def edge(u, v, lo, hi, fat):
        a = u * TURN; c, sn = np.cos(a), np.sin(a); x = 0.044 + (0.166 + fat) * np.sign(c) * np.abs(c) ** 0.8; w = curve(x, (-0.13, 0.046), (-0.05, 0.053), (0.02, 0.049), (0.11, 0.062), (0.19, 0.052), (0.22, 0.040)); return at(x, lo + (hi - lo) * v + 0.010 * step(0.12, 0.21, x) * v, (w + fat) * np.sign(sn) * np.abs(sn) ** 0.7 + 0.002 * s)
    B.add(j, "leather", sole, grid(lambda u, v: edge(u, v, 0.010, 0.044, 0.006 + 0.003 * np.sin(PI * v)), 70, 6, ends=True), wear=0.5); B.add(j, "leather", gum or "5c4636", grid(lambda u, v: edge(u, v, 0.000, 0.013, 0.004), 70, 3, ends=True), wear=0.5)
    if stripes: B.add(j, "leather", stripes[0], grid(lambda u, v: edge(u, v, 0.026, 0.032, 0.0105), 70, 3), inked=False, wear=0.2)
    B.add(j, "cotton", tongue or upper, pipe([at(0.090, 0.098, 0), at(0.056, 0.128, 0), at(0.040, 0.168, 0), at(0.046, 0.186, 0)], [0.022 * k, 0.026 * k, 0.027 * k, 0.018 * k], 14, 0.45, lambda p: V((0.8, 0, -0.6))), wear=0.4)
    def eye(i, z): t = i / 4; return at(0.112 - 0.062 * t, 0.103 + 0.046 * t + 0.010 * (1 - (z / 0.03) ** 2), z)
    for i in range(5):
        if i < 4:
            for q0 in (1, -1): a, b = np.array(eye(i, 0.024 * q0)), np.array(eye(i + 1, -0.024 * q0)); B.add(j, "cotton", lace, pipe([a, (a + b) / 2 + (0.007, 0.010, 0), b], 0.0046 * k, 6), inked=False)
    a = np.array(eye(4, 0))
    for q0 in (1, -1): B.add(j, "cotton", lace, pipe([a + (0.006, 0.006, 0), a + (0.018, 0.012, 0.026 * q0), a + (0.018, -0.008, 0.042 * q0), a + (0.012, -0.010, 0.020 * q0), a + (0.006, 0.004, 0)], 0.0044 * k, 6), inked=False)


def neck(B, colour, y0, y1, k=1.0):
    B.add("chest", "skin", colour, grid(lambda u, v: ((0.064 * k + 0.014 * (1 - v) ** 2) * np.cos(u * TURN) - 0.012 + 0.034 * v, y0 + (y1 - y0) * v, (0.064 * k + 0.020 * (1 - v) ** 2) * np.sin(u * TURN)), 56, 26, bend=lambda P, u, v: 0.006 * bump(away(u * TURN, 0), 0.5 + 0.9 * v, 0.24)), wear=0.1)


def places(chest, head, sh, U, F, hip, T, extra={}):
    out = dict(chest=(0, chest, 0), hips=(0, 0, 0), head=(head[0], chest + head[1], 0), **extra)
    for s, k in ((1, "r"), (-1, "l")): out.update({"arm_" + k: (0, chest + sh[0], s * (sh[1] + 0.10)), "fore_" + k: (0, chest + sh[0] - U, s * (sh[1] + 0.10)), "leg_" + k: (0, 0, s * hip), "shin_" + k: (0, -T, s * hip)})
    return out


# ------------------------------------------------------------------ Cal: the biggest man in the pub

def cal():
    """A heavyweight: barrel chest, a gut that carries on from it, a neck as wide as his head, forearms like hams, short thick legs."""
    B = Body(); U, F, T, S = 0.43, 0.42, 0.40, 0.43; flesh, green, cream, denim, hide, brass = "d9a07f", "2c6e4a", "d9cfb6", "384f74", "5b3a24", "a8843f"; CH, SH, SZ = 0.10, 0.690, 0.330
    front = lambda y: curve(y, (-0.16, 0.170), (0.0, 0.200), (0.25, 0.250), (0.45, 0.285), (0.58, 0.290), (0.70, 0.235), (0.80, 0.150), (0.90, 0.110), (0.98, 0.100))
    rear = lambda y: curve(y, (-0.16, 0.185), (0.0, 0.185), (0.20, 0.205), (0.42, 0.250), (0.60, 0.262), (0.74, 0.225), (0.84, 0.160), (0.92, 0.115), (0.98, 0.105))
    wide = lambda y: curve(y, (-0.16, 0.235), (0.0, 0.265), (0.20, 0.305), (0.42, 0.355), (0.58, 0.385), (0.68, 0.392), (0.745, 0.345), (0.81, 0.240), (0.875, 0.155), (0.93, 0.118), (0.98, 0.104))
    def trunk(a, y, fat=0.0):
        c = np.cos(a); x, z = ring(np.where(c > 0, front(y), rear(y)) + fat, wide(y) + fat, a, 2.35); off = away(a, 0); back = away(a, PI)
        pec = 0.030 * bump(off, 0.55, 0.34) * bump(y, 0.56, 0.085) - 0.014 * bump(off, 0, 0.12) * bump(y, 0.57, 0.11); blade = -0.016 * bump(back, 0.55, 0.28) * bump(y, 0.60, 0.11) + 0.014 * bump(back, 0, 0.10) * bump(y, 0.45, 0.25); return x + pec + blade, y, z
    pt = lambda f, a, y: tuple(float(q) for q in f(np.array(float(a)), np.array(float(y))))
    line = lambda f, a0, y0, a1, y1, w, h: (pt(f, a0, y0), pt(f, a1, y1), w, h)
    pull = [line(trunk, s * 1.25, 0.72, s * 0.35, 0.50, 0.018, 0.013) for s in (1, -1)] + [line(trunk, s * 1.35, 0.62, s * 0.70, 0.42, 0.017, 0.012) for s in (1, -1)] + [line(trunk, s * 1.9, 0.68, s * 2.7, 0.44, 0.020, 0.014) for s in (1, -1)] + [line(trunk, s * 1.8, 0.48, s * 2.6, 0.28, 0.018, 0.012) for s in (1, -1)] + [line(trunk, s * 1.7, 0.16, s * 2.9, 0.07, 0.016, 0.013) for s in (1, -1)] + [line(trunk, s * 1.7, 0.10, s * 2.7, 0.03, 0.013, 0.012) for s in (1, -1)]
    B.add("chest", "skin", flesh, grid(lambda u, v: trunk(u * TURN, -0.12 + 0.25 * v), 70, 20), wear=0.1)
    B.add("chest", "cotton", line_paint(green, "1b4a31", lambda p: np.where(np.abs(p[:, 0] + 0.01) < 0.003, 0, 1)), grid(lambda u, v: trunk(u * TURN, 0.015 + 0.850 * v, 0.010), 130, 110, bend=lambda P, u, v: creases(P, pull, 3), thick=0.007), "s", wear=0.2)
    B.add("chest", "cotton", cream, grid(lambda u, v: trunk(u * TURN, 0.853 + 0.030 * v, 0.014 + 0.005 * np.sin(PI * v)), 60, 6, thick=0.007), wear=0.25)

    # The gut hangs from its own joint so that it can wobble, and runs up into the chest without a step
    out = lambda y: curve(y, (-0.335, 0.05), (-0.315, 0.175), (-0.24, 0.320), (-0.11, 0.410), (0.02, 0.408), (0.15, 0.345), (0.27, 0.255), (0.36, 0.170), (0.42, 0.10)); across = lambda y: curve(y, (-0.335, 0.05), (-0.315, 0.190), (-0.24, 0.310), (-0.11, 0.378), (0.02, 0.385), (0.15, 0.370), (0.27, 0.340), (0.36, 0.290), (0.42, 0.20))
    def belly(a, y, fat=0.0): c = np.cos(a); x, z = ring(np.where(c > 0, out(y), 0.16 * np.minimum(1, across(y) / 0.2)) + fat, across(y) + fat, a, 2.06); return x - 0.012 * bump(away(a, 0), 0, 0.10) * bump(y, 0.16, 0.14), y, z
    navel = lambda P: (-0.030 * np.exp(-((P[..., 1] + 0.165) / 0.020) ** 2 - (P[..., 2] / 0.030) ** 2) - 0.010 * np.exp(-((P[..., 1] + 0.160) / 0.05) ** 2 - (P[..., 2] / 0.065) ** 2)) * (P[..., 0] > 0.2) - 0.007 * np.exp(-((P[..., 1] + 0.262 - 0.25 * P[..., 2] ** 2) / 0.012) ** 2) * (P[..., 0] > 0.05)      # and the fold under it
    def flush(p): c = np.tile(rgb(flesh), (len(p), 1)); m = np.clip(0.50 * np.exp(-((p[:, 1] + 0.165) / 0.05) ** 2 - (p[:, 2] / 0.06) ** 2) * (p[:, 0] > 0.2) + 0.35 * step(-0.20, -0.30, p[:, 1]) + 0.16 * (noise(p * 14) - 0.4), 0, 1)[:, None]; return c * (1 - m) + rgb("a9644c") * m
    B.add("belly", "skin", flush, grid(lambda u, v: belly(u * TURN, -0.335 + 0.40 * v), 120, 90, ends=True, bend=lambda P, u, v: navel(P)), wear=0.05)
    hem = lambda a: -0.085 + 0.020 * np.cos(a * 2) + 0.007 * np.sin(a * 5 + 1) + 0.05 * step(1.0, 2.4, away(a, 0))
    strain = [line(belly, s * 0.10, 0.00, s * 0.95, 0.20, 0.018, 0.012) for s in (1, -1)] + [line(belly, s * 0.75, -0.03, s * 1.45, 0.13, 0.017, 0.012) for s in (1, -1)] + [line(belly, s * 0.12, 0.13, s * 0.75, 0.31, 0.017, 0.010) for s in (1, -1)] + [line(belly, s * 0.9, -0.07, s * 1.6, -0.02, 0.012, 0.012) for s in (1, -1)] + [line(belly, s * 0.35, -0.05, s * 1.25, 0.06, 0.013, 0.010) for s in (1, -1)]
    def tee(u, v): a = u * TURN; y = hem(a) + (0.415 - hem(a)) * v; return belly(a, y, 0.013 + 0.010 * bump(v, 0.0, 0.07))
    B.add("belly", "cotton", green, grid(tee, 130, 90, bend=lambda P, u, v: creases(P, strain, 4), thick=0.008), "s", wear=0.2)
    B.add("belly", "cotton", cream, grid(lambda u, v: belly(u * TURN, hem(u * TURN) - 0.003 + 0.020 * v, 0.026 + 0.004 * np.sin(PI * v)), 120, 6, thick=0.006), wear=0.3)

    # Jeans slung low under it all, and a wide belt
    pelvis(B, "twill", denim, "26385a", 1.42, 1.46); B.add("hips", "leather", "33221a", grid(lambda u, v: (lambda q: (q[0], np.broadcast_to(0.072 + 0.058 * v, u.shape), q[2]))(trunk(u * TURN, 0.072 + 0.058 * v - CH, 0.016)), 110, 6, bend=lambda P, u, v: 0.003 * np.sin(v * PI), thick=0.011), wear=0.7)
    x = 0.213; B.add("hips", "steel", brass, slab((0.007, 0.036, 0.046), (x, 0.101, 0), soft=0.35), wear=0.7); B.add("hips", "steel", "6d5226", slab((0.007, 0.023, 0.031), (x + 0.004, 0.101, 0), soft=0.7), wear=0.7)

    def arm(j, s):
        shape = arm_shape(U, F, s, 1.62, 1.16); folds = [((0.12, -0.02, 0.04 * s), (-0.04, -0.16, 0.13 * s), 0.016, 0.014), ((0.06, 0.02, 0.13 * s), (0.12, -0.19, 0.07 * s), 0.015, 0.012), ((-0.13, -0.05, 0), (0.0, -0.20, -0.12 * s), 0.016, 0.014)]
        def hairy(p): c = np.tile(rgb(flesh), (len(p), 1)); m = (0.30 * step(-U - 0.02, -U - 0.10, p[:, 1]) * step(0.62, 0.75, noise(p * [170, 40, 170])))[:, None]; e = 0.35 * bump(p[:, 1], -U, 0.05)[:, None]; c = c * (1 - e) + rgb("c97b62") * e; return c * (1 - m) + rgb("6b4a35") * m
        B.add(j, "skin", hairy, grid(lambda u, v: shape(u * TURN, -0.14 - (U + F - 0.15) * v), 50, 74, bend=lambda P, u, v: 0.003 * bump(np.mod(u * TURN, TURN), 1.2 + 1.5 * v, 0.12) * np.sin(PI * v)), wear=0.1)
        B.add(j, "cotton", green, grid(lambda u, v: shape(u * TURN, 0.077 - 0.332 * v, (0.012 + 0.016 * v) * np.minimum(1, v / 0.07) - 0.004 * (v == 0)), 80, 60, bend=lambda P, u, v: creases(P, folds, 7 + s) * step(0.0, 0.2, v), thick=0.007), "s", wear=0.35)
        B.add(j, "cotton", cream, grid(lambda u, v: shape(u * TURN, -0.237 - 0.024 * v, 0.032 + 0.004 * np.sin(PI * v)), 60, 6, thick=0.006), wear=0.5)
        if s < 0:      # a big old watch on the left wrist
            y = -U - F + 0.075; B.add(j, "leather", "2c1b12", grid(lambda u, v: shape(u * TURN, y - 0.028 * v, 0.006), 40, 5, thick=0.006), wear=0.9); q = shape(np.array(-PI / 2), y - 0.014, 0.016); B.add(j, "steel", brass, slab((0.024, 0.024, 0.007), (float(q[0]), y - 0.014, float(q[2])), 0, 0.85, 5), wear=0.8); B.add(j, "eye", "f3ecd8", slab((0.018, 0.018, 0.007), (float(q[0]), y - 0.014, float(q[2]) - 0.003), 0, 0.85, 4), inked=False)
    B.both("arm", arm); B.both("fore", lambda j, s: fist(B, j, s, F, "skin", flesh, 1.62))
    B.both("leg", lambda j, s: jeans(B, j, s, T, S, 1.50, denim, "26385a", 0.90, "7387a6"))
    B.both("shin", lambda j, s: trainer(B, j, s, S, "cfc6b2", "d9d2c2", toe="b9ad94", tongue="8f3529", gum="8a5a3c", k=1.36))

    # A dimpled glass tankard, full
    N = 10; dimple = lambda P, u, v: -0.006 * np.abs(np.sin(u * PI * N)) ** 0.7 * np.minimum(1, 6 * np.minimum(v, 1 - v))
    def ale(p): t = np.clip((p[:, 1] + 0.13) / 0.22, 0, 1)[:, None]; b = np.clip(noise(p * 95) * 3 - 2.1, 0, 1)[:, None] * 0.6; c = rgb("b8620f") * (1 - t) + rgb("f0a326") * t; return c * (1 - b) + rgb("ffdf90") * b
    mug = lambda y: curve(y, (-0.145, 0.074), (-0.10, 0.078), (0.10, 0.092), (0.155, 0.095)); cx = 0.125
    B.add("pint", "glass", ale, grid(lambda u, v: (cx + mug(-0.118 + 0.215 * v) * np.cos(u * TURN), -0.118 + 0.215 * v, mug(-0.118 + 0.215 * v) * np.sin(u * TURN)), 100, 24, ends=True, bend=dimple), wear=0.9)
    for y0, y1, fat in ((-0.150, -0.112, 0.006), (0.094, 0.112, 0.003)): B.add("pint", "glass", "cfe0e6", grid(lambda u, v: (cx + (mug(y0) + fat) * np.cos(u * TURN), y0 + (y1 - y0) * v, (mug(y0) + fat) * np.sin(u * TURN)), 48, 5, ends=True), wear=1.0)
    blobs = [heads.blob((cx, 0.128, 0), (0.090, 0.034, 0.090))] + [heads.blob((cx + 0.055 * math.cos(i * 1.26), 0.146 + 0.008 * math.sin(i * 2.4), 0.055 * math.sin(i * 1.26)), (0.040, 0.030, 0.040)) for i in range(5)] + [heads.blob((cx, 0.162, 0.01), (0.045, 0.026, 0.045)), heads.blob((cx + 0.075, 0.095, 0.050), (0.017, 0.042, 0.017)), heads.blob((cx + 0.010, 0.088, 0.093), (0.014, 0.034, 0.012))]
    B.add("pint", "cotton", "fff6df", heads.thin(heads.weld("x", blobs, 0.005, 3, 0), 4000), wear=0.2)
    B.add("pint", "glass", "cfe0e6", pipe([(cx - 0.082, 0.080, 0), (cx - 0.120, 0.082, 0), (cx - 0.142, 0.050, 0), (cx - 0.142, -0.020, 0), (cx - 0.125, -0.062, 0), (cx - 0.074, -0.072, 0)], 0.014, 10), wear=1.0)

    old = heads.PEOPLE["cal"]["hair"]; p = dict(heads.PEOPLE["cal"], iris="5f8a99", skin="d39a78", rosy="bd5f4e", stubble="5e4334", lip="a5544c", shadow=0.62, brow=dict(colour="2c1a12", thick=0.0105, high=1.05, arch=0.007, slant=0.006, hairs=190), hairline=[(0, 0.355), (35, 0.335), (60, 0.27), (74, 0.19), (100, 0.19), (125, 0.11), (180, 0.05)], scalp="2a190f")
    f = human.head(B, p, dict(muscle=0.85, weight=0.80, eth=dict(caucasian=1), detail={"head/head-square": 0.85, "chin/chin-width-incr": 0.8, "chin/chin-prominent-incr": 0.35, "chin/chin-cleft-incr": 0.5, "nose/nose-scale-horiz-incr": 0.3, "mouth/mouth-scale-horiz-incr": 0.35, "both/eyes/*-eye-scale-incr": 0.5, "both/cheek/*-cheek-bones-incr": 0.3, "head/head-fat-incr": 0.55, "both/cheek/*-cheek-volume-incr": 0.5, "neck/neck-double-incr": 0.5}), {"mouth-corner-puller": 0.45}, thick=1.35)
    B.add("head", "hair", None, heads.hair(dict(p, hair=dict(old, dark="22130b", light="5f3e28", cell=0.0036, smooth=1, faces=34000, line=p["hairline"], locks=[dict(q, r=q["r"] * 0.62, n=int(q["n"] * 1.7), len=q["len"] * 0.86, lift=q["lift"] * 0.8) for q in old["locks"]])), f.centre, f.size), "", wear=0.8)
    B.finish("cal", places(CH, (0.090, 0.930), (SH, SZ), U, F, 0.155, T, dict(belly=(0.10, 0.30, 0), pint=(0, CH + SH - U - F - 0.05, SZ + 0.10))))


# ------------------------------------------------------------------ Luc: a quilted jacket, a moustache and a rocket on his back

def luc():
    B = Body(); U, F, T, S = 0.32, 0.30, 0.41, 0.43; flesh, red, black, denim, brass, strap = "ebb292", "c9252a", "22242c", "5a85c4", "c79a45", "4a2f1c"
    wide = lambda y: curve(y, (-0.10, 0.205), (0.05, 0.215), (0.24, 0.226), (0.38, 0.240), (0.47, 0.222), (0.53, 0.160), (0.58, 0.105)); deep = lambda y: curve(y, (-0.10, 0.158), (0.05, 0.170), (0.24, 0.182), (0.38, 0.182), (0.47, 0.158), (0.53, 0.122), (0.58, 0.095))
    def trunk(a, y, fat=0.0): x, z = ring(deep(y) + fat, wide(y) + fat, a, 2.35); return x, y, z
    # Quilted rolls: each swells between two rows of stitching, puckers beside them and sags a little
    seams = [-0.085, 0.010, 0.105, 0.200, 0.295, 0.385, 0.470, 0.560]
    def quilt(y, marks): i = np.clip(np.searchsorted(marks, y) - 1, 0, len(marks) - 2); m = np.array(marks); t = np.clip((y - m[i]) / (m[i + 1] - m[i]), 0, 1); return t, i
    def puff(P, u, v, marks, big, turns, lead=1):
        t, i = quilt(P[..., 1] * lead, marks); k = np.sin(PI * t); pinch = np.sin(u * TURN * turns + i * 2.1 + 2.5 * noise(P * 6)) * (1 - k) ** 1.5; return big * (k + 1e-4) ** 0.62 + 0.0075 * pinch * np.minimum(1, k * 5 + 0.3) + 0.006 * (noise(P * [14, 9, 14] + 3) - 0.5) * k
    stitched = lambda marks, base, dark, lead=1: lambda p: (lambda k, c: c * (1 - 0.75 * k) + rgb(dark) * 0.75 * k)(np.clip(1.3 - np.abs(p[:, 1:2] * lead - np.array(marks)[None]).min(1) / 0.006, 0, 1)[:, None], base(p))
    zipped = lambda P, u, v: puff(P, u, v, seams, 0.042, 15) * (1 - 0.55 * bump(away(u * TURN, 0), 0, 0.16))
    # Two pieces so that the red can change for a second player while the black yoke stays black
    for lo, hi, colour, flag in ((-0.085, 0.387, red, "s"), (0.383, 0.560, black, "")): B.add("chest", "nylon", stitched(seams, lambda p, c=colour: np.tile(rgb(c), (len(p), 1)), "4e0b10" if flag else "0c0d11"), grid(lambda u, v: trunk(u * TURN, lo + (hi - lo) * v, 0.010), 170, 110 if flag else 46, bend=zipped, thick=0.010), flag, wear=0.45)
    B.add("chest", "cotton", black, grid(lambda u, v: trunk(u * TURN, -0.125 + 0.050 * v, 0.006 + 0.010 * np.sin(PI * v)), 90, 8, bend=lambda P, u, v: 0.003 * np.sin(u * TURN * 40), thick=0.010), wear=0.3)
    B.add("chest", "steel", "b9c0c8", grid(lambda u, v: (lambda q: (q[0] + 0.034 + 0.004 * np.sin(v * PI * 46), q[1], q[2]))(trunk((u - 0.5) * 0.085, -0.075 + 0.60 * v)), 6, 160, False), inked=False, wear=0.6)
    for s in (1, -1): B.add("chest", "nylon", black, grid(lambda u, v: (lambda q: (q[0] + 0.030 + 0.012 * np.sin(PI * u), q[1], q[2]))(trunk(s * (0.055 + 0.085 * u), -0.080 + 0.61 * v)), 6, 60, False, thick=0.006), wear=0.7)
    q = trunk(0, 0.46); B.add("chest", "steel", brass, slab((0.007, 0.022, 0.009), (float(q[0]) + 0.052, 0.455, 0), soft=0.4, n=4), wear=0.8)
    for s in (1, -1):      # slanted pockets with a leather edge
        B.add("chest", "leather", strap, pipe([(lambda q: (float(q[0]), float(q[1]), float(q[2])))(trunk(s * (0.62 + 0.34 * t), 0.115 - 0.105 * t, 0.052)) for t in np.linspace(0, 1, 7)], 0.008, 8), wear=1.0)
    q = trunk(0.56, 0.345, 0.054); B.add("chest", "cotton", lambda p: np.where((np.abs(p[:, 1] - 0.345) < 0.006)[:, None], rgb("d8232a"), np.where((p[:, 1] > 0.345)[:, None], rgb("f6f3ea"), rgb("1f4fa8"))), slab((0.005, 0.026, 0.036), tuple(map(float, q)), 0.62, 0.25, 7), wear=0.5)
    # A tall padded collar, open at the front, with a pale fleece inside
    def collar(u, v, fat=0.0): a = 0.42 + u * (TURN - 0.84); lean = 0.5 - 0.5 * np.cos(a); return (0.098 + 0.034 * v + fat) * np.cos(a) * 1.05 - 0.010 - 0.016 * v, 0.515 + (0.105 + 0.050 * lean) * v, (0.108 + 0.034 * v + fat) * np.sin(a)
    B.add("chest", "nylon", black, grid(collar, 90, 34, False, bend=lambda P, u, v: 0.026 * np.abs(np.sin(PI * v * 2)) ** 0.62 + 0.004 * np.sin(u * 60) * np.abs(np.cos(PI * v * 2)), thick=0.012), wear=0.6)
    B.add("chest", "cotton", "e4d6bc", grid(lambda u, v: collar(u, 0.25 + 0.77 * v, -0.018), 90, 20, False, bend=lambda P, u, v: 0.010 * (noise(P * 85) - 0.3), thick=0.008), wear=0.6)
    neck(B, flesh, 0.48, 0.80, 0.98)

    # The harness and the rocket: two straps over the shoulders and one across the chest, a brushed steel body, red nose and fins, brass nozzle
    for s in (1, -1):
        def over(u, v, s=s): t = v * PI; z = s * (0.118 + 0.018 * (u * 2 - 1) + 0.020 * np.sin(t)); y = 0.18 + 0.418 * np.sin(t) ** 0.66 - 0.07 * np.abs(np.cos(t)) ** 6; x = np.cos(t) * (0.250 + 0.004 * np.sin(t) ** 2); return x, y, z
        B.add("chest", "leather", strap, grid(over, 7, 70, False, thick=0.010), wear=1.0); B.add("chest", "steel", brass, slab((0.007, 0.022, 0.026), (0.256, 0.235, s * 0.119), soft=0.35, n=4), wear=1.0)
    B.add("chest", "leather", strap, grid(lambda u, v: (lambda q: (q[0], q[1], q[2]))(trunk(u * TURN, 0.135 + 0.036 * v, 0.054)), 90, 5, thick=0.009), wear=1.0); q = trunk(0, 0.153, 0.064); B.add("chest", "steel", brass, slab((0.009, 0.030, 0.034), (float(q[0]), 0.153, 0), soft=0.4, n=5), wear=1.0)
    cx, cy = -0.345, 0.26; tank = lambda y: curve(y, (-0.24, 0.074), (-0.20, 0.094), (0.0, 0.104), (0.16, 0.096), (0.20, 0.090))
    at = lambda r, a, y: (cx + r * np.cos(a), cy + y, r * np.sin(a))
    B.add("chest", "steel", lambda p: line_paint("aeb8c2", "4b545e", lambda q: q[:, 1] - cy + 0.10, lambda q: q[:, 1] - cy - 0.09)(p), grid(lambda u, v: at(tank(-0.24 + 0.44 * v), u * TURN, -0.24 + 0.44 * v), 64, 44, ends=True), wear=1.0)
    B.add("chest", "nylon", red, grid(lambda u, v: at(0.094 * np.sqrt(np.maximum(0, 1 - v ** 1.7)) + 0.002, u * TURN, 0.20 + 0.155 * v), 56, 24, ends=True), "s", wear=1.0); B.add("chest", "steel", brass, grid(lambda u, v: at(0.099 + 0.004 * np.sin(PI * v), u * TURN, 0.185 + 0.026 * v), 56, 5, ends=True), wear=1.0)
    for i in range(14): a = i * TURN / 14; B.add("chest", "steel", "7c8791", slab((0.006, 0.006, 0.006), tuple(map(float, at(0.103, a, -0.10 + 0.012))), soft=0.8, n=2), inked=False) if i % 2 == 0 else None
    B.add("chest", "steel", brass, grid(lambda u, v: at(0.046 + 0.036 * v ** 0.7, u * TURN, -0.235 - 0.085 * v), 48, 14, thick=0.008), wear=1.0); B.add("chest", "steel", "2b2522", grid(lambda u, v: at(0.066 * v + 0.001, u * TURN, -0.285), 32, 4), inked=False)
    for a0 in (PI, PI - 1.55, PI + 1.55):
        def fin(u, v, a0=a0): r = 0.090 + v * (0.085 - 0.030 * np.abs(u * 2 - 1.3)); y = -0.065 - 0.185 * u - 0.075 * v; return at(r, a0, y)
        B.add("chest", "nylon", red, grid(fin, 12, 10, False, thick=0.012), "s", wear=1.0)
    for y in (0.02, -0.15): B.add("chest", "leather", strap, grid(lambda u, v: at(0.107, u * TURN, y + 0.026 * v), 56, 4, thick=0.007), wear=1.0)
    B.add("chest", "steel", "7c8791", slab((0.060, 0.120, 0.070), (cx + 0.115, cy - 0.01, 0), soft=0.3, n=5), wear=1.0)

    pelvis(B, "twill", denim, "2f4f86", 1.08, 1.04); marks = [i * (U + F - 0.015) / 6.6 - 0.06 for i in range(9)]

    def arm(j, s):
        shape = arm_shape(U, F, s, 0.98); end = U + F - 0.045; cut = marks[1]
        for lo, hi, colour, flag in ((-0.082, cut + 0.003, black, ""), (cut - 0.003, end, red, "s")): B.add(j, "nylon", stitched(marks, lambda p, c=colour: np.tile(rgb(c), (len(p), 1)), "4e0b10" if flag else "0c0d11", -1), grid(lambda u, v: shape(u * TURN, -(lo + (hi - lo) * v), 0.012 + 0.012 * step(0.30, 0.55, lo + (hi - lo) * v) - 0.008 * step(-0.05, -0.08, lo + (hi - lo) * v)), 96, 80 if flag else 34, bend=lambda P, u, v: puff(P, u, v, marks, 0.027, 9, -1) * step(-0.084, -0.045, -P[..., 1]), thick=0.008), flag, wear=0.5)
        B.add(j, "cotton", black, grid(lambda u, v: shape(u * TURN, -end + 0.008 - 0.040 * v, 0.014 + 0.007 * np.sin(PI * v)), 60, 8, bend=lambda P, u, v: 0.0025 * np.sin(u * TURN * 22), thick=0.008), wear=0.3)
    B.both("arm", arm)

    def glove(j, s):
        k = 1.38; y = -F - 0.055; fist(B, j, s, F, "leather", "30343e", k, 1.0)
        for i in range(4): B.add(j, "steel", "b9c2cc", slab((0.006, 0.0125, 0.017), (0.043 * k + 0.006, y + (0.022 - 0.0225 * i) * k, s * 0.010 * k), -s * 0.25, 0.45, 4), wear=1.0)
        B.add(j, "leather", "8e1719", grid(lambda u, v: (0.047 * k * np.cos(u * TURN) * (1 + 0.10 * v) - 0.012, y + (0.052 + 0.030 * v) * k, 0.044 * k * np.sin(u * TURN) * (1 + 0.10 * v)), 44, 6, thick=0.008), "s", wear=0.9)
    B.both("fore", glove)
    B.both("leg", lambda j, s: jeans(B, j, s, T, S, 0.98, denim, "2f4f86", 0.90, "a9c3e6", 0.014))
    B.both("shin", lambda j, s: trainer(B, j, s, S, "f4f1ea", "fbf9f4", ("d8232a", "1f4fa8", "d8232a", "1f4fa8")[:3], k=1.02, gum="d9c9a8"))

    p = dict(heads.PEOPLE["luc"], iris="5f8296", adult=0.85, skin=flesh, rosy="cc6a55", stubble="a67a58", lip="b05a50", shadow=0.40, long=0.022, face=(0.052, 0.110, 0.126, 0.145, 0.151), square=2.45, jaw_y=0.012, eye=(0.160, 0.200, 0.068), eye_size=0.034, lid=0.30, lidcolour="d39a7c", nose=dict(len=1.30, wide=0.95, down=0.006), mouth=dict(wide=0.062, curve=0.017, tilt=0.005, lips=0.8, y=0.038),
        tache=dict(dark="6b4522", light="b98a50", wide=0.062, y=0.078, thick=0.0075))
    f = grown_head(B, p, "7a5330", 0.0072, 0.242); B.add("head", "hair", None, heads.tache(p, f), "", False, 0.3)
    old = heads.PEOPLE["luc"]["hair"]; B.add("head", "hair", None, heads.hair(dict(p, hair=dict(old, dark="4a2f19", light="b8874f", cell=0.0042, smooth=1, faces=26000, locks=[dict(q, n=int(q["n"] * 1.15), r=q["r"] * 0.92) for q in old["locks"]]))), "", wear=0.8)
    B.finish("luc", places(0.12, (0.03, 0.70), (0.445, 0.275), U, F, 0.115, T))


# ------------------------------------------------------------------ Arun: a long wool coat, a bulging backpack and an open laptop

def arun():
    B = Body(); U, F, T, S = 0.31, 0.29, 0.38, 0.40; flesh, wool, lapel, white, denim, green, teal, steel = "a67240", "17171c", "0d0d11", "e6e4e0", "26365f", "2f8f66", "3fe0b4", "aeb6c0"; CH = 0.11
    front = lambda y: curve(y, (-0.12, 0.128), (0.05, 0.128), (0.24, 0.142), (0.36, 0.150), (0.46, 0.122), (0.54, 0.080), (0.60, 0.066)); rear = lambda y: curve(y, (-0.12, 0.135), (0.05, 0.122), (0.24, 0.140), (0.38, 0.158), (0.47, 0.130), (0.54, 0.088), (0.60, 0.070))
    wide = lambda y: curve(y, (-0.12, 0.176), (0.05, 0.172), (0.24, 0.198), (0.37, 0.224), (0.45, 0.212), (0.505, 0.150), (0.55, 0.092), (0.60, 0.070))
    def trunk(a, y, fat=0.0): c = np.cos(a); x, z = ring(np.where(c > 0, front(y), rear(y)) + fat, wide(y) + fat, a, 2.3); return x, y, z
    pull = [((0.14, 0.44, s * 0.10), (0.15, 0.24, s * 0.02), 0.013, 0.008) for s in (1, -1)] + [((0.14, 0.10, s * 0.09), (0.15, 0.02, -s * 0.05), 0.013, 0.009) for s in (1, -1)] + [((0.14, 0.20, -0.08), (0.15, 0.13, 0.05), 0.012, 0.006)]
    B.add("chest", "cotton", white, grid(lambda u, v: trunk(u * TURN, -0.125 + 0.665 * v, 0.004), 110, 90, bend=lambda P, u, v: creases(P, pull, 3), thick=0.006), wear=0.25)
    B.add("chest", "cotton", "cfcdc8", grid(lambda u, v: trunk(u * TURN, 0.528 + 0.020 * v, 0.010 + 0.004 * np.sin(PI * v)), 60, 6, thick=0.006), wear=0.3); neck(B, flesh, 0.46, 0.78, 0.94)
    # The coat hangs open. Everything below the waist is a piece of its own, so that it can swing
    gape = lambda y: curve(y, (-0.42, 0.74), (-0.10, 0.52), (0.10, 0.44), (0.26, 0.42), (0.40, 0.62), (0.52, 0.95))
    folds = [((0.10, 0.44, s * 0.20), (0.14, 0.22, s * 0.12), 0.017, 0.011) for s in (1, -1)] + [((-0.15, 0.42, s * 0.14), (-0.15, 0.16, s * 0.05), 0.018, 0.012) for s in (1, -1)] + [((0.02, 0.38, s * 0.24), (0.08, 0.12, s * 0.20), 0.018, 0.012) for s in (1, -1)] + [((-0.13, 0.12, s * 0.13), (-0.02, 0.03, s * 0.21), 0.014, 0.010) for s in (1, -1)]
    def coat(u, v, y0=-0.02, y1=0.545, up=0.026): y = y0 + (y1 - y0) * v; g = gape(y); q = trunk(g + u * (TURN - 2 * g), y, up); return q[0], q[1] + 0.012 * bump(y, 0.47, 0.05), q[2] * (1 + 0.10 * bump(y, 0.46, 0.07))
    seams = [lambda p: np.where(p[:, 0] < 0, p[:, 2], 1), lambda p: np.where(p[:, 0] < 0.05, np.abs(p[:, 2]) - 0.150 - 0.18 * (p[:, 1] - 0.2), 1)]
    B.add("chest", "flannel", line_paint(wool, "040406", *seams), grid(coat, 150, 96, False, bend=lambda P, u, v: creases(P, folds, 9), thick=0.012), "s", wear=0.7)
    low = 0.02      # where the swinging part hangs from, on the chest
    def skirt(u, v):
        y = 0.035 - 0.425 * v; g = gape(y); a = g + u * (TURN - 2 * g); r = trunk(a, np.maximum(y, -0.10), 0.024 + 0.140 * v ** 1.15); k = 0.017 * v ** 0.8 * np.sin(u * 41 + 1.5 * np.sin(u * 9)); return r[0] + k * np.cos(a), y - low - 0.008 * np.sin(u * 17) * v, r[2] + k * np.sin(a)
    slit = lambda p: np.where((p[:, 0] < 0) & (p[:, 1] < -0.10), np.abs(p[:, 2]) - 0.003, 1); B.add("tail", "flannel", line_paint(wool, "040406", slit, lambda p: p[:, 1] + 0.355), grid(skirt, 170, 74, False, thick=0.012), "s", wear=0.8)
    for s in (1, -1):
        def lap(u, v, s=s): y = 0.235 + 0.295 * v; w = 0.50 * curve(v, (0, 0.04), (0.55, 0.92), (0.63, 1.10), (0.66, 0.66), (0.72, 0.98), (1, 0.75)); q = trunk(gape(y) - 0.03 + w * u, y, 0.040 + 0.010 * np.sin(PI * u * 0.8)); return q[0], q[1], q[2] * s
        B.add("chest", "flannel", lapel, grid(lap, 14, 70, False, thick=0.009), wear=0.9)
        def flap(u, v, s=s): y = 0.030 + 0.042 * v; q = trunk(1.02 + 0.50 * u, y, 0.041); return q[0], q[1] + 0.022 * u, q[2] * s
        B.add("chest", "flannel", lapel, grid(flap, 14, 6, False, thick=0.010), wear=0.9)
        for i in range(3): y = 0.205 - 0.080 * i; q = trunk(gape(y) + 0.10, y, 0.040); B.add("chest", "leather", "6b4a30", slab((0.005, 0.0125, 0.0125), (float(q[0]), y, float(q[2]) * s), s * 0.5, 0.75, 4), inked=False, wear=0.8)
    def collar(u, v): a = 0.80 + u * (TURN - 1.60); lean = 0.5 - 0.5 * np.cos(a); return (0.100 + 0.026 * v) * np.cos(a) - 0.010, 0.512 + (0.040 + 0.075 * lean) * v, (0.108 + 0.050 * v) * np.sin(a)
    B.add("chest", "flannel", lapel, grid(collar, 80, 12, False, thick=0.012), wear=0.9)
    # A short steel chain over the T-shirt
    chain = [trunk(np.array(t), 0.455 + 0.070 * abs(t / 0.75) ** 1.6, 0.016) for t in np.linspace(-0.75, 0.75, 27)]; B.add("chest", "steel", "c9d2dc", pipe([tuple(float(w) for w in q) for q in chain], [0.0068 if i % 2 else 0.0040 for i in range(27)], 8), inked=False, wear=0.2)
    # Headphones round the neck
    band = lambda t: ((-0.128) * math.cos(t) + 0.005, 0.585 - 0.030 * (1 - math.cos(t)), 0.128 * math.sin(t)); B.add("chest", "nylon", "1d222b", pipe([band(t) for t in np.linspace(-1.95, 1.95, 25)], 0.0125, 10, 0.6), wear=1.0)
    for s in (1, -1):
        c = band(2.05 * s); c = (c[0] + 0.022, c[1] - 0.018, c[2] + 0.004 * s); B.add("chest", "nylon", "1d222b", slab((0.026, 0.047, 0.043), c, 0.7 * s, 0.75, 7), wear=1.0); B.add("chest", "screen", teal, slab((0.006, 0.024, 0.022), (c[0] + 0.026, c[1], c[2] + 0.018 * s), 0.7 * s, 0.8, 4), inked=False, wear=0)

    # A rucksack that has never been emptied: rolled top, front pocket, bottle, and leads hanging out
    seam = lambda p: line_paint(green, "174a35", lambda q: np.abs(q[:, 2]) - 0.112, lambda q: q[:, 1] - 0.095)(p)
    def sack(u, v): a = u * TURN; y = -0.215 + 0.44 * v; k = np.sin(PI * np.clip(v, 0.0, 1)) ** 0.28; x, z = ring(0.098 * k + 0.010, 0.142 * k + 0.010, a, 3.2); return x - 0.070 - 0.028 * bump(v, 0.35, 0.3), y, z
    B.add("bag", "waxed", seam, grid(sack, 96, 70, ends=True, bend=lambda P, u, v: 0.008 * (noise(P * 13) - 0.5) + 0.004 * np.sin(P[..., 1] * 60 + P[..., 2] * 20) * (P[..., 0] < -0.1)), "s", wear=0.9)
    B.add("bag", "waxed", "27785a", slab((0.045, 0.092, 0.095), (-0.190, -0.085, 0), soft=0.42, n=9), "s", wear=1.0); B.add("bag", "steel", steel, pipe([(-0.230, -0.030, -0.075), (-0.237, -0.028, 0), (-0.230, -0.030, 0.075)], 0.005, 6), inked=False)
    B.add("bag", "waxed", "27785a", slab((0.100, 0.034, 0.132), (-0.075, 0.232, 0), soft=0.5, n=8), "s", wear=1.0)
    for z in (0.066, -0.066): B.add("bag", "leather", "5a3b24", pipe([(0.012, 0.225, z), (-0.075, 0.276, z), (-0.176, 0.225, z), (-0.196, 0.120, z), (-0.200, 0.040, z)], 0.017, 8, 0.32, lambda p: V((-1, 0.6, 0))), wear=1.0); B.add("bag", "steel", "c79a45", slab((0.008, 0.017, 0.022), (-0.204, 0.098, z), soft=0.4, n=4), inked=False)
    B.add("bag", "steel", steel, slab((0.012, 0.120, 0.080), (-0.060, 0.300, 0.020), 0.15, 0.3, 6), wear=0.8); B.add("bag", "screen", teal, slab((0.004, 0.006, 0.030), (-0.074, 0.385, 0.020), 0.15, 0.5, 3), inked=False, wear=0)
    for i, (z, h, drop) in enumerate(((0.10, teal, 0.30), (0.05, "1d222b", 0.40), (-0.07, "d8d8d4", 0.26), (-0.11, "e08a2e", 0.34))):
        path = [(-0.15, -0.17, z), (-0.215, -0.22 - 0.05 * i, z * 1.1), (-0.190, -0.20 - drop * 0.8, z * 1.3), (-0.225, -0.20 - drop, z * 1.15)]; B.add("bag", "nylon", h, pipe([V(path[q]).lerp(V(path[q + 1]), t) for q in range(3) for t in (0, 0.33, 0.66)] + [V(path[-1])], 0.0085, 8), wear=0.4); B.add("bag", "steel", steel, slab((0.010, 0.020, 0.013), (path[-1][0], path[-1][1] - 0.012, path[-1][2]), soft=0.4, n=3), wear=0.8)
    B.add("bag", "steel", "3f7fd0", grid(lambda u, v: (-0.075 + curve(v, (0, 0.032), (0.7, 0.034), (0.85, 0.018), (1, 0.017)) * np.cos(u * TURN), -0.170 + 0.250 * v, 0.180 + curve(v, (0, 0.032), (0.7, 0.034), (0.85, 0.018), (1, 0.017)) * np.sin(u * TURN)), 36, 22, ends=True), wear=1.0)
    for s in (1, -1):
        def over(u, v, s=s): t = v * PI; z = s * (0.130 + 0.024 * (u * 2 - 1) + 0.022 * np.sin(t)); y = 0.150 + 0.375 * np.sin(t) ** 0.62; x = np.cos(t) * (0.205 + 0.006 * np.sin(t)); return x, y, z
        B.add("chest", "waxed", "27785a", grid(over, 9, 70, False, thick=0.015), "s", wear=1.0); B.add("chest", "nylon", "1d222b", slab((0.010, 0.015, 0.032), (0.208, 0.250, s * 0.135), 0.2 * s, 0.35, 4), wear=0.9)
        B.add("chest", "nylon", "1d222b", pipe([(0.200, 0.165, s * 0.140), (0.150, 0.120, s * 0.225), (0.0, 0.100, s * 0.262), (-0.170, 0.095, s * 0.200), (-0.260, 0.100, s * 0.120)], 0.012, 8, 0.4), wear=0.6)

    pelvis(B, "twill", denim, "141d38", 0.94, 0.90)
    def arm(j, s):
        shape = arm_shape(U, F, s, 0.92); end = U + F - 0.030; creased = [((0.08, -0.02, 0.03 * s), (-0.03, -0.17, 0.09 * s), 0.015, 0.012), ((0.03, 0.02, 0.09 * s), (0.08, -0.18, 0.05 * s), 0.014, 0.011)] + [((-0.09, -U + d, 0.03 * s), (0.05, -U + d + 0.05, -0.06 * s), 0.012, 0.012) for d in (0.05, 0.0, -0.05)] + [((0.07, -U - 0.14, 0), (-0.06, -U - 0.20, 0.05 * s), 0.013, 0.010)]
        cloth = line_paint(wool, "040406", lambda p: np.where(p[:, 0] < 0, p[:, 2] + 0.02 * s, 1))
        B.add(j, "flannel", cloth, grid(lambda u, v: shape(u * TURN, 0.080 - (end + 0.080) * v, 0.022 + 0.014 * step(0.35, 1, v)), 90, 110, bend=lambda P, u, v: creases(P, creased, 5 + s) * step(0, 0.12, v), thick=0.010), "s", wear=0.7)
        B.add(j, "flannel", lapel, grid(lambda u, v: shape(u * TURN, -end + 0.040 - 0.046 * v, 0.042 + 0.004 * np.sin(PI * v)), 60, 8, thick=0.009), wear=0.9)
        for i in range(2): q = shape(np.array(PI * 0.80 * s), -end + 0.022, 0.050); q2 = -end + 0.028 - 0.022 * i; B.add(j, "leather", "6b4a30", slab((0.010, 0.0085, 0.010), (float(q[0]), q2, float(q[2])), 0, 0.8, 3), inked=False)
    B.both("arm", arm); B.both("fore", lambda j, s: fist(B, j, s, F, "skin", flesh, 1.14, 0.2))
    B.both("leg", lambda j, s: jeans(B, j, s, T, S, 0.92, denim, "141d38", 0.92, "4a5f92", 0.010))
    B.both("shin", lambda j, s: trainer(B, j, s, S, "2f74dc", "f4f4f6", toe="f1f1f0", tongue="1d4fa6", gum="d7d9de", k=0.98))

    # The mouse in one hand, the laptop flat on the other with its lid up. Both sit where they always did, because he hits with them
    B.add("hand_r", "nylon", "2a2f3a", slab((0.034, 0.052, 0.036), (0.045, -0.040, 0), soft=0.75, n=8), wear=0.8); B.add("hand_r", "screen", teal, slab((0.006, 0.020, 0.006), (0.078, -0.052, 0), soft=0.7, n=4), inked=False, wear=0)
    B.add("hand_l", "steel", steel, slab((0.013, 0.150, 0.210), (0.030, -0.100, 0), soft=0.14, n=8), wear=0.9)
    def board(p): r, k = np.mod((p[:, 1] + 0.20) / 0.026, 1), np.mod(p[:, 2] / 0.030 + 0.5 * np.floor((p[:, 1] + 0.20) / 0.026), 1); m = ((r > 0.16) & (k > 0.14))[:, None]; return np.where(m, rgb("3a4050"), rgb("0f1116"))
    B.add("hand_l", "nylon", board, grid(lambda u, v: (0.0445 + 0 * u, -0.095 + 0.130 * v, (u * 2 - 1) * 0.185), 150, 90, False, thick=0.003), inked=False, wear=0); B.add("hand_l", "nylon", "7d8693", slab((0.002, 0.038, 0.052), (0.044, -0.175, 0), soft=0.2, n=3), inked=False, wear=0.2)
    c, n = math.cos(math.radians(70)), math.sin(math.radians(70)); tip = lambda x, y, z: (0.030 + x * c + y * n, 0.050 - x * n + y * c, z)
    v0, f0 = slab((0.011, 0.150, 0.210), (0, 0.150, 0), soft=0.14, n=8); B.add("hand_l", "steel", steel, (np.stack(tip(v0[:, 0], v0[:, 1], v0[:, 2]), 1), f0), wear=0.9)
    def code(p):
        y = ((p[:, 0] - 0.030) * n + (p[:, 1] - 0.050) * c - 0.025) / 0.250; z = p[:, 2] / 0.370 + 0.5; row = np.floor(y * 11); inside = np.abs(y * 11 - row - 0.5) < 0.27; start = 0.07 + 0.07 * np.mod(row * 5, 4); long = 0.22 + 0.13 * np.mod(row * 7, 5); m = inside & (z > start) & (z < start + long) & (np.mod(z * 9 + row * 0.37, 1) > 0.16) & (row > 0) & (row < 10)
        ink = np.array([rgb("eafff8"), rgb("ffd257"), rgb("7fe6ff"), rgb("ff8fa8")])[np.mod(row * 3 + np.floor(z * 5), 4).astype(int)]; return np.where(m[:, None], ink, rgb("0f6a5a"))
    B.add("hand_l", "screen", code, grid(lambda u, v: tip(0.0125 + 0 * u, 0.025 + 0.250 * v, (u * 2 - 1) * 0.185), 170, 150, False, thick=0.002), inked=False, wear=0)
    w0, g0 = slab((0.003, 0.026, 0.026), (-0.012, 0.150, 0), soft=0.8, n=5); B.add("hand_l", "screen", teal, (np.stack(tip(w0[:, 0], w0[:, 1], w0[:, 2]), 1), g0), inked=False, wear=0)

    p = dict(heads.PEOPLE["arun"], adult=0.95, skin="b27c44", rosy="a0623a", stubble="6b432a", lip="8a4a3c", shadow=0.30, long=0.028, face=(0.056, 0.121, 0.127, 0.145, 0.148), square=2.75, jaw_y=0.010, chin=0.8, ridge=1, eye=(0.158, 0.200, 0.070), eye_size=0.036, lid=0.40, lidcolour="75522f", nose=dict(len=1.18, wide=1.06, down=0.004), mouth=dict(wide=0.066, curve=0.006, tilt=0.009, lips=1.0, y=0.040))
    grown_head(B, p, "0c0808", 0.0108, 0.238, slant=0.016, nick=0.090); old = heads.PEOPLE["arun"]["hair"]
    B.add("hair", "hair", None, heads.hair(dict(p, hair=dict(old, dark="0a0708", light="282022", cell=0.0036, smooth=1, faces=36000))), "", wear=0.8)
    hand = {"hand_" + k: (0, CH + 0.435 - U - F - 0.05, s * 0.355) for s, k in ((1, "r"), (-1, "l"))}
    B.finish("arun", places(CH, (0.03, 0.68), (0.435, 0.255), U, F, 0.11, T, dict(tail=(0, CH + low, 0), hair=(0.03, CH + 0.68, 0), bag=(-0.23, CH + 0.28, 0), **hand)))


# ------------------------------------------------------------------ Ajay: Arun's brother, a fitted black T-shirt and a great deal of hair

def ajay():
    B = Body(); U, F, T, S = 0.32, 0.30, 0.39, 0.41; flesh, black, red, navy, gold = "9c6a48", "24232b", "c9242c", "27314c", "94703f"; CH = 0.11
    front = lambda y: curve(y, (-0.12, 0.128), (0.05, 0.124), (0.20, 0.138), (0.36, 0.172), (0.45, 0.146), (0.54, 0.092), (0.62, 0.068)); rear = lambda y: curve(y, (-0.12, 0.138), (0.05, 0.122), (0.24, 0.146), (0.40, 0.174), (0.49, 0.140), (0.56, 0.092), (0.62, 0.072))
    wide = lambda y: curve(y, (-0.12, 0.180), (0.05, 0.172), (0.20, 0.198), (0.37, 0.252), (0.44, 0.262), (0.495, 0.218), (0.54, 0.135), (0.58, 0.094), (0.62, 0.076))
    def trunk(a, y, fat=0.0):
        c = np.cos(a); x, z = ring(np.where(c > 0, front(y), rear(y)) + fat, wide(y) + fat, a, 2.3); off = away(a, 0); pec = 0.018 * bump(off, 0.55, 0.32) * bump(y, 0.375, 0.065) - 0.008 * bump(off, 0, 0.10) * bump(y, 0.36, 0.09); abs_ = 0.005 * bump(off, 0.24, 0.13) * (0.5 + 0.5 * np.sin(y * 78)) * step(-0.02, 0.04, y) * step(0.27, 0.22, y); return x + pec + abs_ - 0.010 * bump(away(a, PI), 0, 0.14) * -bump(y, 0.28, 0.2), y, z
    pull = [((0.08, 0.45, s * 0.19), (0.17, 0.36, s * 0.05), 0.013, 0.009) for s in (1, -1)] + [((0.02, 0.38, s * 0.24), (0.12, 0.26, s * 0.10), 0.014, 0.009) for s in (1, -1)] + [((0.05, 0.13, s * 0.17), (0.14, 0.05, s * 0.02), 0.012, 0.008) for s in (1, -1)] + [((-0.14, 0.42, s * 0.14), (-0.13, 0.20, s * 0.03), 0.015, 0.010) for s in (1, -1)] + [((-0.12, 0.08, s * 0.10), (0.0, 0.01, s * 0.17), 0.012, 0.009) for s in (1, -1)]
    cloth = lambda P: creases(P, pull, 5)
    B.add("chest", "cotton", line_paint(black, "0a0a0d", lambda p: np.where(np.abs(p[:, 0] + 0.005) < 0.004, 0, 1), lambda p: p[:, 1] + 0.080), grid(lambda u, v: trunk(u * TURN, -0.105 + 0.665 * v, 0.006), 130, 110, bend=lambda P, u, v: cloth(P), thick=0.006), wear=0.45)
    B.add("chest", "cotton", red, grid(lambda u, v: trunk(u * TURN, 0.548 + 0.024 * v, 0.011 + 0.005 * np.sin(PI * v)), 60, 6, thick=0.007), "s", wear=0.5)
    B.add("chest", "steel", "d2a24a", pipe([(lambda q: (float(q[0]), float(q[1]), float(q[2])))(trunk(a, 0.555 - 0.075 * math.cos(a / 2) ** 6, 0.017)) for a in np.linspace(-PI, PI, 60)], 0.0046, 6), wear=1.0)
    # The badge: a white pony rearing up on a red square, stitched on
    mid, half = 0.315, 0.088
    def on(x, y, up):
        a = x / 0.17
        for _ in range(4): a = a + (x - trunk(a, y, up)[2]) / 0.20
        q = trunk(a, y, up); P = np.stack(np.broadcast_arrays(*q), -1); return trunk(a, y, up + cloth(P))
    B.add("chest", "cotton", red, grid(lambda u, v: on(-(u * 2 - 1) * half, mid + (v * 2 - 1) * half, 0.013), 40, 40, False, thick=0.004), "s", wear=0.6)
    for x0, x1, y0, y1 in ((-1, 1, 0.93, 0.93), (-1, 1, -0.93, -0.93), (0.93, 0.93, -1, 1), (-0.93, -0.93, -1, 1)):
        B.add("chest", "cotton", "f3ead8", pipe([tuple(float(w) for w in on(np.array(-(x0 + (x1 - x0) * t) * half * 0.99), np.array(mid + (y0 + (y1 - y0) * t) * half * 0.99), 0.016)) for t in np.linspace(0, 1, 12)], 0.0022, 6), inked=False, wear=0.3)
    pony = []
    def part(w0, w1, *line):
        pts = heads_line([(x * half, y * half) for x, y in line], 9); pony.append(pipe([tuple(float(w) for w in on(np.array(-x), np.array(mid + y), 0.016)) for x, y in pts], [half * (w0 + (w1 - w0) * i / (len(pts) - 1)) for i in range(len(pts))], 10, 0.45, lambda p: V((1, 0, 0))))
    part(0.20, 0.17, (-0.34, -0.20), (-0.10, -0.04), (0.16, 0.16)); part(0.17, 0.10, (0.10, 0.10), (0.24, 0.36), (0.34, 0.60)); part(0.11, 0.06, (0.30, 0.62), (0.46, 0.52), (0.60, 0.38)); part(0.045, 0.02, (0.26, 0.66), (0.24, 0.78), (0.25, 0.86))
    part(0.10, 0.045, (-0.36, -0.20), (-0.26, -0.50), (-0.42, -0.80)); part(0.10, 0.045, (-0.24, -0.20), (-0.04, -0.46), (-0.12, -0.80)); part(0.075, 0.04, (0.16, 0.12), (0.46, 0.10), (0.44, -0.16)); part(0.075, 0.04, (0.12, 0.04), (0.36, -0.10), (0.28, -0.34))
    part(0.05, 0.09, (-0.40, -0.10), (-0.64, 0.10), (-0.76, -0.18), (-0.70, -0.46)); part(0.07, 0.05, (0.18, 0.66), (0.04, 0.46), (-0.06, 0.20))
    B.add("chest", "cotton", "f6f1e6", heads.thin(heads.weld("x", pony, 0.0022, 1, 0), 9000), inked=False, wear=0.2)

    pelvis(B, "twill", navy, "141d38", 0.96, 0.94); belt = lambda u, v: (lambda q: (q[0], np.broadcast_to(0.052 + 0.040 * v, u.shape), q[2]))(trunk(u * TURN, 0.052 + 0.040 * v - CH, 0.012)); B.add("hips", "leather", "3d281b", grid(belt, 100, 6, thick=0.010), wear=1.0); B.add("hips", "steel", "d2a24a", slab((0.007, 0.026, 0.032), (0.146, 0.072, 0), soft=0.35, n=5), wear=1.0)

    def arm(j, s):
        shape = arm_shape(U, F, s, 1.04, 1.06); folds = [((0.08, -0.01, 0.03 * s), (-0.03, -0.13, 0.09 * s), 0.012, 0.009), ((0.04, 0.03, 0.09 * s), (0.08, -0.14, 0.05 * s), 0.012, 0.008), ((-0.09, -0.03, 0), (0.0, -0.15, -0.09 * s), 0.012, 0.009)]
        def tan(p): c = np.tile(rgb(flesh), (len(p), 1)); e = 0.35 * bump(p[:, 1], -U, 0.05)[:, None]; return c * (1 - e) + rgb("8a5440") * e
        B.add(j, "skin", tan, grid(lambda u, v: shape(u * TURN, -0.10 - (U + F - 0.11) * v), 54, 80, bend=lambda P, u, v: 0.0028 * bump(np.mod(u * TURN, TURN), 1.2 + 1.5 * v, 0.12) * np.sin(PI * v)), wear=0.1)
        B.add(j, "cotton", black, grid(lambda u, v: shape(u * TURN, 0.057 - 0.232 * v, (0.010 + 0.005 * v) * np.minimum(1, v / 0.07)), 80, 56, bend=lambda P, u, v: creases(P, folds, 7 + s) * step(0.0, 0.2, v), thick=0.006), wear=0.45)
        B.add(j, "cotton", red, grid(lambda u, v: shape(u * TURN, -0.160 - 0.020 * v, 0.018 + 0.004 * np.sin(PI * v)), 60, 6, thick=0.006), "s", wear=0.5)
        if s > 0:      # beads on the right wrist
            for i in range(16): q = shape(np.array(i * TURN / 16), -U - F + 0.050, 0.004); B.add(j, "wood", ("7a4423", "2a1710")[i % 4 == 0], slab((0.0085, 0.0085, 0.0085), tuple(map(float, q)), soft=1.0, n=3), inked=False, wear=0.6)
    B.both("arm", arm); B.both("fore", lambda j, s: fist(B, j, s, F, "skin", flesh, 1.22, 0.2))
    def leg(j, s):
        jeans(B, j, s, T, S, 0.97, navy, gold, 0.94, None, 0.008)
    B.both("leg", leg); B.both("shin", lambda j, s: trainer(B, j, s, S, "f3f1ec", "fbf9f4", toe="e4e0d8", tongue="c9242c", gum="b9b4aa", k=1.02))

    p = dict(heads.PEOPLE["ajay"], skin="9a6848", rosy="8c4f3a", stubble="35241c", lip="8a4a44", shadow=0.30, iris="3a2214", brow=dict(colour="140d0c", thick=0.0095, high=1.12, arch=0.011, slant=0.004, hairs=170))
    # Full, springy curls that follow the shape of the head: shorter all round, nothing hanging down the neck
    curls = dict(heads.PEOPLE["ajay"]["hair"], dark="100a09", light="35221b", close=0.016, line=[(0, 0.345), (30, 0.335), (55, 0.28), (72, 0.20), (100, 0.19), (125, 0.12), (180, 0.07)])
    p.update(hairline=curls["line"], scalp="140c0a"); f = human.head(B, p, dict(muscle=0.65, weight=0.42, eth=dict(asian=0.25, african=0.2, caucasian=0.55), detail={"head/head-oval": 0.5, "nose/nose-scale-horiz-incr": 0.25, "mouth/mouth-scale-horiz-incr": 0.35, "mouth/mouth-upperlip-volume-incr": 0.5, "mouth/mouth-lowerlip-volume-incr": 0.45, "both/eyes/*-eye-scale-incr": 0.55, "chin/chin-width-incr": 0.2, "both/cheek/*-cheek-bones-incr": 0.4}), dict(**{"mouth-corner-puller": 0.35}))
    B.add("head", "hair", None, heads.hair(dict(p, hair=dict(curls, coils=[])), f.centre, f.size), "", False, 0.3)
    B.add("hair", "hair", None, heads.hair(dict(p, hair=dict(curls, coils=[dict(n=120, a=(0, 180), y=(0.36, 0.462), out=0.076, fall=0.080, turns=2.6, wide=0.018, r=0.0125, flat=0.85), dict(n=110, a=(62, 180), y=(0.23, 0.38), out=0.046, fall=0.075, turns=2.4, wide=0.017, r=0.0120, flat=0.85), dict(n=64, a=(96, 180), y=(0.10, 0.25), out=0.026, fall=0.045, turns=1.8, wide=0.014, r=0.0110, flat=0.85), dict(n=34, a=(0, 64), y=(0.355, 0.40), out=0.040, fall=0.050, turns=2.0, wide=0.016, r=0.0115, flat=0.85), dict(n=40, a=(0, 180), y=(0.44, 0.4635), out=0.084, fall=0.060, turns=2.2, wide=0.018, r=0.0125, flat=0.85)])), f.centre, f.size), "", False, 0.25)
    B.finish("ajay", places(CH, (0.035, 0.665), (0.420, 0.228), U, F, 0.115, T, dict(hair=(0.035, CH + 0.665, 0))))


def slacks(B, j, s, T, S, k, mat, colour, fat=0.006, hem=0.86, flag="", bag=0.0):
    """Plain trousers: fat stands them off the leg, bag gathers them above the hem."""
    shape = hang(leg_shape(T, S, s, k), T, S, s, k, 0.7); low = T + S * (hem - 0.53) / 0.53; folds = trouser_folds(s, T, k)
    B.add(j, mat, line_paint(colour, "08080b", lambda p: np.where(p[:, 2] * s > 0, p[:, 0] + 0.008, 1)), grid(lambda u, v: shape(u * TURN, 0.045 - (low + 0.045) * v, (fat + bag * bump(v, 0.93, 0.13)) * np.minimum(1, (1 - v) / 0.02 + 0.15)), 84, 110, bend=lambda P, u, v: creases(P, folds, 3 + s) + 0.35 * bag * np.sin(P[..., 1] * 95 + u * 9) * bump(v, 0.92, 0.10), thick=0.006), flag, wear=0.55)


def marcus():
    """Black shirt, black satin cape with a red lining, a very wide hat, and a climbing harness with everything on it."""
    B = Body(); U, F, T, S = 0.32, 0.30, 0.41, 0.42; flesh, black, satin, lining, cloth, steel, web = "ecb898", "34323b", "2b2932", "9c1f28", "2c2e38", "c3cad2", "b5272d"; CH = 0.12
    front = lambda y: curve(y, (-0.12, 0.126), (0.05, 0.124), (0.24, 0.140), (0.36, 0.152), (0.46, 0.126), (0.54, 0.082), (0.60, 0.066)); rear = lambda y: curve(y, (-0.12, 0.134), (0.05, 0.120), (0.24, 0.140), (0.38, 0.160), (0.47, 0.132), (0.54, 0.088), (0.60, 0.070))
    wide = lambda y: curve(y, (-0.12, 0.174), (0.05, 0.168), (0.24, 0.198), (0.37, 0.228), (0.45, 0.214), (0.505, 0.150), (0.55, 0.092), (0.60, 0.070))
    def trunk(a, y, fat=0.0): c = np.cos(a); x, z = ring(np.where(c > 0, front(y), rear(y)) + fat, wide(y) + fat, a, 2.3); return x, y, z
    pull = [((0.13, 0.45, s * 0.11), (0.15, 0.24, s * 0.02), 0.013, 0.009) for s in (1, -1)] + [((0.12, 0.10, s * 0.10), (0.15, 0.02, -s * 0.05), 0.013, 0.009) for s in (1, -1)] + [((0.03, 0.40, s * 0.22), (0.12, 0.22, s * 0.08), 0.014, 0.010) for s in (1, -1)] + [((-0.13, 0.40, s * 0.14), (-0.13, 0.14, s * 0.03), 0.015, 0.010) for s in (1, -1)]
    B.add("chest", "cotton", line_paint(black, "111014", lambda p: np.where(p[:, 0] > 0, p[:, 2] - 0.021, 1), lambda p: np.where(p[:, 0] > 0, p[:, 2] + 0.021, 1)), grid(lambda u, v: trunk(u * TURN, -0.125 + 0.670 * v, 0.006), 120, 100, bend=lambda P, u, v: creases(P, pull, 4) + 0.005 * bump(away(u * TURN, 0), 0, 0.14), thick=0.006), wear=0.6)
    for i in range(6): y = 0.455 - 0.088 * i; q = trunk(0, y, 0.015); B.add("chest", "steel", "8d8a94", slab((0.004, 0.0105, 0.0105), (float(q[0]), y, 0), soft=0.9, n=4), inked=False, wear=0.4)
    neck(B, flesh, 0.46, 0.80, 0.96)
    # Two long pointed wings of a shirt collar
    for s in (1, -1):
        def wing(u, v, s=s):
            a = 0.16 + u * (PI - 0.16); y = 0.548 + 0.040 * (1 - np.cos(a)) * 0.5; r = 0.092 + 0.010 * np.sin(a); drop = 0.040 + 0.075 * np.clip(1 - np.abs(a - 0.50) / 0.62, 0, 1); up = 0.040 * (1 - v) ** 2
            return (r + 0.046 * v ** 0.8 * (0.6 + 0.6 * np.cos(a) ** 2)) * np.cos(a) - 0.004, y + up - drop * v, (r + 0.036 * v ** 0.8) * np.sin(a) * s
        B.add("chest", "cotton", "3d3a45", grid(wing, 54, 14, False, thick=0.008), wear=1.0)
    # The chain, looped low over the front
    chain = [(lambda q: (float(q[0]), float(q[1]), float(q[2])))(trunk(a, 0.515 - 0.150 * math.cos(min(1.0, abs(a) / 1.15) * PI / 2) ** 0.8, 0.024)) for a in np.linspace(-1.15, 1.15, 45)]
    for i in range(44): p, q = V(chain[i]), V(chain[i + 1]); B.add("chest", "steel", "d8dde2", pipe([p.lerp(q, -0.25), p.lerp(q, 0.5), p.lerp(q, 1.25)], [0.0036, 0.0060, 0.0036], 6), inked=False, wear=0.6)
    # The cape: a gathered yoke over the shoulders, and a long swinging back of its own with the red showing inside
    def yoke(u, v):
        a = 0.62 + u * (TURN - 1.24); c, sn = np.cos(a), np.sin(a); side = np.abs(sn) ** 1.5; k = v ** 0.9; y = 0.562 - 0.026 * v - k * (0.215 + 0.045 * side) * (0.20 + 0.80 * v); pleat = 0.016 * k * np.sin(a * 21 + 1.2 * np.sin(a * 5))
        rx = 0.110 + 0.122 * k + pleat; rz = 0.112 + 0.268 * v ** 0.62 + pleat; return rx * c - 0.012, y, rz * sn
    B.add("chest", "nylon", satin, grid(yoke, 170, 40, False, thick=0.010), wear=0.9)
    B.add("chest", "nylon", satin, grid(lambda u, v: (lambda a: ((0.112 + 0.026 * np.sin(PI * v)) * np.cos(a) - 0.010, 0.540 + 0.034 * v + 0.026 * (0.5 - 0.5 * np.cos(a)), (0.116 + 0.026 * np.sin(PI * v)) * np.sin(a)))(0.62 + u * (TURN - 1.24)), 110, 12, False, bend=lambda P, u, v: 0.005 * np.sin(u * 70) * np.sin(PI * v), thick=0.010), wear=0.9)
    low = 0.44
    def back(u, v, inn=0.0):
        a = 1.72 + u * (TURN - 3.44); spread = 1 + 0.42 * v; p = (0.030 * v ** 0.7 + 0.004) * np.sin(u * 47 + 2.0 * np.sin(u * 8)); r = trunk(a, 0.40, 0.040); return (r[0] - 0.035 - 0.110 * v ** 1.1 - inn) * 1.0 + p * np.cos(a) + inn * 2, 0.020 - 0.830 * v - 0.012 * np.sin(u * 23) * v, r[2] * spread + p * np.sin(a) * 0.6
    B.add("cape", "nylon", satin, grid(back, 170, 80, False, thick=0.008), wear=0.9); B.add("cape", "nylon", lining, grid(lambda u, v: back(0.012 + 0.976 * u, 0.995 * v, 0.007), 130, 60, False), "s", inked=False, wear=0.6)

    pelvis(B, "twill", cloth, "131419", 0.95, 0.94)
    # Harness: a padded belt, leg loops, a belay loop, clips and a chalk bag
    belt = lambda y0, h, fat: (lambda u, v: (lambda q: (q[0], np.broadcast_to(y0 + h * v, u.shape), q[2]))(trunk(u * TURN, y0 + h * v - CH, fat + 0.006 * np.sin(PI * v))))
    B.add("hips", "nylon", web, grid(belt(0.046, 0.052, 0.018), 100, 8, thick=0.010), "s", wear=1.0); B.add("hips", "nylon", "23242b", grid(belt(0.063, 0.018, 0.027), 100, 5, thick=0.005), wear=0.7); B.add("hips", "steel", steel, slab((0.008, 0.022, 0.026), (0.160, 0.072, 0.030), soft=0.35, n=5), wear=1.0)
    B.add("hips", "nylon", web, pipe([(0.158, 0.060, 0), (0.176, 0.010, 0.006), (0.160, -0.045, 0), (0.146, 0.005, -0.006), (0.158, 0.058, 0)], 0.009, 8, 0.6), "s", wear=1.0)
    for i, (z, colour) in enumerate(((0.176, "3f7fd0"), (0.182, "e0a02e"), (-0.178, "3aa06a"), (-0.180, "c3cad2"))):
        x = 0.055 - 0.075 * (i % 2); loop = [(x + 0.017 * math.cos(t), 0.010 + 0.040 * math.sin(t), z * 1.12 + 0.004 * math.cos(t)) for t in np.linspace(0, TURN, 17)]; B.add("hips", "steel", colour, pipe(loop, 0.0052, 6), wear=1.0)
    B.add("hips", "waxed", "2f6f9e", grid(lambda u, v: (-0.205 + 0.055 * np.cos(u * TURN), -0.085 + 0.145 * v, 0.055 * np.sin(u * TURN)), 40, 16, ends=True), wear=1.0); B.add("hips", "cotton", "f3f1ec", grid(lambda u, v: (-0.205 + (0.058 + 0.008 * np.sin(PI * v)) * np.cos(u * TURN), 0.050 + 0.028 * v, (0.058 + 0.008 * np.sin(PI * v)) * np.sin(u * TURN)), 40, 7, ends=True), wear=0.2)

    def arm(j, s):
        shape = arm_shape(U, F, s, 0.92); folds = [((0.07, -0.01, 0.03 * s), (-0.03, -0.13, 0.08 * s), 0.012, 0.009), ((0.06, -U + 0.03, -0.02 * s), (0.02, -U - 0.05, 0.06 * s), 0.013, 0.012), ((-0.06, -U - 0.02, 0), (0.05, -U + 0.05, 0.05 * s), 0.012, 0.010)]
        B.add(j, "cotton", black, grid(lambda u, v: shape(u * TURN, 0.080 - (0.085 + U + F - 0.075) * v, 0.011 * np.minimum(1, v / 0.05)), 80, 100, bend=lambda P, u, v: creases(P, folds, 7 + s), thick=0.006), wear=0.6)
        B.add(j, "cotton", "3d3a45", grid(lambda u, v: shape(u * TURN, -U - F + 0.078 - 0.040 * v, 0.016), 50, 6, thick=0.007), wear=1.0)
    B.both("arm", arm)
    chalky = lambda p: rgb(flesh) * (1 - 0.6 * noise(p * 26)[:, None] ** 1.3) + rgb("ffffff") * 0.6 * noise(p * 26)[:, None] ** 1.3
    B.both("fore", lambda j, s: fist(B, j, s, F, "skin", chalky, 1.22, 0.1))
    def leg(j, s):
        slacks(B, j, s, T, S, 0.95, "twill", cloth, 0.008); shape = leg_shape(T, S, s, 0.95); B.add(j, "nylon", web, grid(lambda u, v: shape(u * TURN, -0.105 - 0.040 * v + 0.03 * np.cos(u * TURN), 0.018 + 0.004 * np.sin(PI * v)), 60, 7, thick=0.009), "s", wear=1.0)
    B.both("leg", leg); B.both("shin", lambda j, s: trainer(B, j, s, S, "7a4a2a", "2a2422", toe="4a2c1a", tongue="8f5a34", lace="c9242c", gum="3a3230", k=1.08))

    p = dict(heads.PEOPLE["marcus"], adult=0.75, skin=flesh, rosy="cb7a66", stubble="9a6e46", lip="b0635a", shadow=0.62, long=0.022, face=(0.052, 0.106, 0.122, 0.141, 0.149), square=2.5, jaw_y=0.010, eye=(0.159, 0.200, 0.069), eye_size=0.0355, lid=0.27, lidcolour="cf9478", nose=dict(len=1.18, wide=0.96, down=0.003), mouth=dict(wide=0.060, curve=0.012, tilt=0.004, lips=0.95, y=0.038), tache=dict(dark="6d4a2c", light="ab8052", wide=0.062, y=0.077, thick=0.0070))
    f = grown_head(B, p, "2e2019", 0.0098, 0.240); B.add("head", "hair", None, heads.tache(p, f), "", False, 0.3)
    # A short beard along the jaw and chin
    rng = np.random.default_rng(6); tufts = []
    for y in np.arange(0.026, -0.036, -0.0075):
        reach = 0.086 - 0.55 * abs(y - 0.012) - (0.012 if y > 0.02 else 0)
        for z in np.arange(-reach, reach + 0.001, 0.0085):
            if y > 0.012 and abs(z) < 0.040 or y > -0.002 and 0.012 < abs(z) < 0.030: continue
            q = z + rng.uniform(-0.003, 0.003); l = rng.uniform(0.020, 0.030); tufts.append(heads.tube([f.at(q, y, 0.0005), f.at(q * 1.02, y - l * 0.45, 0.0045), f.at(q * 1.03, max(-0.058, y - l), 0.0050)], [0.0046, 0.0050, 0.0012], n=5))
    beard = heads.weld("beard", tufts, 0.0024, 1, 0); heads.paint(beard, lambda q: heads.mix(heads.linear("6d4a2c"), heads.linear("b08657"), 0.5 + 0.5 * math.sin(q.z * 210 + q.y * 60))); B.add("head", "hair", None, beard, "", False, 0.4)
    old = heads.PEOPLE["marcus"]["hair"]; B.add("head", "hair", None, heads.hair(dict(p, hair=dict(old, cell=0.0042, smooth=1, faces=28000))), "", wear=0.8)
    for name, v, faces in heads.round_hat(heads.hat_seat, 96): o = heads.outwards(heads.new_mesh("hat", v, faces), heads.V((-0.03, 0.40, 0))); B.add("head", "felt", (lambda q: np.where((np.hypot(q[:, 0] + 0.03, q[:, 2]) > 0.422)[:, None], rgb("4a4654"), rgb("2a2830"))) if name == "brim" else "2a2830", o, wear=0.9)
    B.add("head", "nylon", lining, pipe([heads.hat_seat(TURN * i / 48, 0.181, 0.030) for i in range(49)], 0.017, 8, 0.35, None), "s", wear=0.8)
    B.finish("marcus", places(CH, (0.03, 0.70), (0.432, 0.250), U, F, 0.108, T, dict(cape=(0, CH + low, 0))))


def ethan():
    """A black fleece onesie with a big white belly, half unzipped over a white T-shirt, the hood down, and red driving shoes."""
    B = Body(); U, F, T, S = 0.32, 0.30, 0.38, 0.40; flesh, fleece, dark, white, red = "eeb99c", "33333d", "1f1f26", "eceae4", "c4161f"; CH = 0.12
    front = lambda y: curve(y, (-0.13, 0.168), (0.02, 0.190), (0.16, 0.194), (0.34, 0.182), (0.46, 0.142), (0.54, 0.092), (0.62, 0.074)); rear = lambda y: curve(y, (-0.13, 0.158), (0.05, 0.144), (0.24, 0.158), (0.40, 0.178), (0.49, 0.142), (0.56, 0.094), (0.62, 0.076))
    wide = lambda y: curve(y, (-0.13, 0.208), (0.05, 0.216), (0.20, 0.226), (0.37, 0.252), (0.46, 0.238), (0.515, 0.174), (0.56, 0.108), (0.62, 0.076))
    def trunk(a, y, fat=0.0): c = np.cos(a); x, z = ring(np.where(c > 0, front(y), rear(y)) + fat, wide(y) + fat, a, 2.25); return x, y, z
    B.add("chest", "cotton", white, grid(lambda u, v: trunk(u * TURN, 0.20 + 0.345 * v, 0.004), 80, 40, thick=0.006), wear=0.3); B.add("chest", "cotton", "d8d5ce", grid(lambda u, v: trunk(u * TURN, 0.528 + 0.024 * v, 0.010 + 0.005 * np.sin(PI * v)), 60, 6, thick=0.006), wear=0.3); neck(B, flesh, 0.48, 0.80, 1.08)
    # Unzipped down to the middle of the chest
    gape = lambda y: 0.02 + 0.62 * np.clip((y - 0.315) / 0.225, 0, 1) ** 1.05
    folds = [((0.10, 0.45, s * 0.18), (0.18, 0.30, s * 0.06), 0.016, 0.010) for s in (1, -1)] + [((0.02, 0.38, s * 0.25), (0.12, 0.20, s * 0.16), 0.018, 0.012) for s in (1, -1)] + [((0.10, 0.02, s * 0.18), (0.18, -0.06, s * 0.03), 0.017, 0.013) for s in (1, -1)] + [((-0.14, 0.42, s * 0.15), (-0.14, 0.18, s * 0.05), 0.018, 0.012) for s in (1, -1)] + [((-0.12, 0.06, s * 0.14), (0.0, -0.03, s * 0.21), 0.016, 0.012) for s in (1, -1)]
    fluff = lambda P: creases(P, folds, 11) + 0.0030 * (noise(P * 95) - 0.4)
    def suit(u, v): y = -0.135 + 0.680 * v; g = gape(y); return trunk(g + u * (TURN - 2 * g), y, 0.020)
    def two(p):      # the belly: a big white oval, with a stitched edge
        d = np.sqrt((p[:, 2] / 0.178) ** 2 + ((p[:, 1] - 0.105) / 0.275) ** 2); on = (p[:, 0] > 0); k = np.where(on, np.clip((1 - d) / 0.030 + 0.5, 0, 1), 0)[:, None]; e = np.where(on, np.clip(1.3 - np.abs(d - 0.975) / 0.022, 0, 1), 0)[:, None]; c = rgb(fleece) * (1 - k) + rgb(white) * k; return c * (1 - 0.45 * e) + rgb("6a6872") * 0.45 * e
    B.add("chest", "flannel", two, grid(suit, 190, 150, False, bend=lambda P, u, v: fluff(P), thick=0.012), wear=0.35)
    for s in (1, -1): B.add("chest", "steel", "b9bfc6", pipe([(lambda q: (float(q[0]), float(q[1]), float(q[2]) * s))(trunk(gape(y) + 0.004, y, 0.033)) for y in np.linspace(-0.10, 0.530, 60)], 0.0048, 6, 0.6), inked=False, wear=0.6)
    q = trunk(0.0, 0.305, 0.042); B.add("chest", "steel", "d8dde2", slab((0.006, 0.014, 0.010), (float(q[0]), 0.312, 0), soft=0.5, n=4), wear=0.8); B.add("chest", "steel", "d8dde2", slab((0.004, 0.024, 0.008), (float(q[0]) + 0.004, 0.276, 0), soft=0.4, n=4), wear=0.8)
    # The hood, down: a thick soft roll round the neck that sags into a bag at the back
    def hood(u, v):
        a = 0.62 + u * (TURN - 1.24); lean = 0.5 - 0.5 * np.cos(a); t = v * TURN * 0.62 - 0.5; r = 0.026 + 0.050 * lean; return (0.120 + 0.020 * lean + r * np.sin(t)) * np.cos(a) - 0.012, 0.530 + 0.045 * lean - 0.030 * (1 - lean) + r * np.cos(t) * 0.95, (0.128 + r * np.sin(t) * 0.9) * np.sin(a)
    B.add("chest", "flannel", fleece, grid(hood, 120, 36, False, bend=lambda P, u, v: 0.0030 * (noise(P * 95) - 0.4) + 0.006 * np.sin(u * 31) * np.sin(PI * v), thick=0.014), wear=0.4)
    bag = heads.thin(heads.weld("x", [heads.blob((-0.195, 0.500, 0), (0.072, 0.105, 0.135)), heads.blob((-0.190, 0.415, 0), (0.050, 0.080, 0.080))], 0.010, 5, 0), 5000); B.add("chest", "flannel", line_paint(fleece, "121217", lambda p: p[:, 2]), bag, wear=0.4)
    eggs = [heads.blob((0.0, 0.055, 0), (0.158, 0.118, 0.202))] + [heads.blob((-0.020, -0.025, z), (0.138, 0.128, 0.118)) for z in (0.086, -0.086)]; o = heads.thin(heads.weld("x", eggs, 0.010, 6, 0), 7000)
    B.add("hips", "flannel", line_paint(fleece, "15151a", lambda p: np.where(p[:, 0] < 0, p[:, 2], 1)), o, wear=0.4)

    def arm(j, s):
        shape = arm_shape(U, F, s, 1.10, 1.12); end = U + F - 0.060; folds = [((0.09, 0.0, 0.03 * s), (-0.03, -0.13, 0.10 * s), 0.016, 0.012), ((0.07, -U + 0.04, -0.03 * s), (0.02, -U - 0.05, 0.08 * s), 0.016, 0.015), ((-0.07, -U - 0.02, 0), (0.05, -U + 0.06, 0.07 * s), 0.015, 0.013), ((0.06, -end + 0.09, 0.02 * s), (-0.04, -end + 0.05, 0.05 * s), 0.013, 0.012)]
        B.add(j, "flannel", fleece, grid(lambda u, v: shape(u * TURN, 0.085 - (0.085 + end) * v, (0.020 + 0.016 * bump(v, 0.90, 0.10)) * np.minimum(1, v / 0.05)), 90, 110, bend=lambda P, u, v: creases(P, folds, 3 + s) + 0.0030 * (noise(P * 95) - 0.4), thick=0.010), wear=0.4)
        B.add(j, "cotton", dark, grid(lambda u, v: shape(u * TURN, -end + 0.008 - 0.046 * v, 0.014 + 0.006 * np.sin(PI * v)), 60, 8, bend=lambda P, u, v: 0.0025 * np.sin(u * TURN * 22), thick=0.008), wear=0.5)
    B.both("arm", arm); B.both("fore", lambda j, s: fist(B, j, s, F, "skin", flesh, 1.26, 0.15))
    def leg(j, s):
        slacks(B, j, s, T, S, 1.10, "flannel", fleece, 0.022, 0.84, "", 0.026); shape = leg_shape(T, S, s, 1.10); low = T + S * 0.585
        B.add(j, "cotton", dark, grid(lambda u, v: shape(u * TURN, -low + 0.010 - 0.044 * v, 0.012 + 0.006 * np.sin(PI * v)), 60, 8, bend=lambda P, u, v: 0.0025 * np.sin(u * TURN * 24), thick=0.008), wear=0.5)
    B.both("leg", leg); B.both("shin", lambda j, s: trainer(B, j, s, S, red, "f4f1ea", ("f4f1ea", "f4f1ea"), toe="a80f18", tongue="8d0d14", lace="f4f1ea", gum="2a2422", k=1.06, flag="s"))

    p = dict(heads.PEOPLE["ethan"], adult=0.55, skin=flesh, rosy="d67c6c", stubble="b98a70", lip="bb6a63", shadow=0.22, long=0.012, face=(0.074, 0.134, 0.149, 0.157, 0.156), square=2.15, jaw_y=0.008, eye=(0.158, 0.199, 0.070), eye_size=0.0350, lid=0.44, lidcolour="d1967e", nose=dict(len=0.98, wide=1.04, down=0.001), mouth=dict(wide=0.058, curve=0.006, tilt=0.006, lips=1.10, y=0.040))
    grown_head(B, p, "2a1b15", 0.0096, 0.241); old = heads.PEOPLE["ethan"]["hair"]; B.add("head", "hair", None, heads.hair(dict(p, hair=dict(old, dark="1f130e", light="5a3c2b", cell=0.0042, smooth=1, faces=27000))), "", wear=0.8)
    B.finish("ethan", places(CH, (0.03, 0.69), (0.430, 0.272), U, F, 0.118, T))


# ------------------------------------------------------------------ Hannah, Dan and Amelia

def slight(k=1.0):
    """A narrow trunk: sloping shoulders, a waist, and a soft front with no fuss made of it."""
    front = lambda y: curve(y, (-0.14, 0.122), (0.02, 0.108), (0.14, 0.108), (0.28, 0.136), (0.36, 0.130), (0.45, 0.092), (0.52, 0.068), (0.60, 0.056)) * k; rear = lambda y: curve(y, (-0.14, 0.128), (0.02, 0.104), (0.14, 0.100), (0.30, 0.122), (0.42, 0.116), (0.50, 0.080), (0.60, 0.060)) * k
    wide = lambda y: curve(y, (-0.14, 0.176), (0.02, 0.146), (0.12, 0.140), (0.28, 0.168), (0.38, 0.184), (0.445, 0.176), (0.50, 0.118), (0.55, 0.076), (0.60, 0.060)) * k
    def trunk(a, y, fat=0.0): c = np.cos(a); x, z = ring(np.where(c > 0, front(y), rear(y)) + fat, wide(y) + fat, a, 2.15); return x, y, z
    return trunk


def skirt(B, mat, colour, top, low, r0, r1, pleats=15, depth=0.012, wear=0.5):
    def f(u, v): a = u * TURN; k = v ** 0.50; x, z = ring(r0[0] + (r1[0] - r0[0]) * k, r0[1] + (r1[1] - r0[1]) * k, a, 2.1); p = 1 + depth / 0.17 * k * np.sin(a * pleats + 1.3 * np.sin(a * 3)); return x * p - 0.008, top + (low - top) * v - 0.008 * np.sin(a * pleats) * k, z * p
    B.add("skirt", mat, colour, grid(f, 200, 50, thick=0.007), wear=wear)


def sleeve(B, j, s, U, F, k, mat, colour, short=0.075, fat=0.010, seed=3, flare=0.0):
    shape = arm_shape(U, F, s, k); end = U + F - short; folds = [((0.06, -0.01, 0.03 * s), (-0.03, -0.12, 0.07 * s), 0.012, 0.008), ((0.05, -U + 0.03, -0.02 * s), (0.02, -U - 0.05, 0.05 * s), 0.012, 0.011), ((-0.05, -U - 0.02, 0), (0.04, -U + 0.05, 0.04 * s), 0.011, 0.009)]
    B.add(j, mat, colour, grid(lambda u, v: shape(u * TURN, 0.070 - (0.070 + end) * v, (fat + flare * v ** 6) * np.minimum(1, v / 0.05)), 84, 100, bend=lambda P, u, v: creases(P, folds, seed + s), thick=0.006), wear=wear_of(mat))
def wear_of(mat): return 0.9 if mat == "nylon" else 0.5


def hannah():
    """A black sequin tunic with long sleeves over black leggings, big black boots, and a hair tie on her wrist in case."""
    B = Body(); U, F, T, S = 0.29, 0.27, 0.37, 0.38; flesh, black, legs = "f0c3aa", "1f1c27", "26242d"; CH = 0.11; trunk = slight(0.97)
    def sequins(p):
        h = np.mod(np.sin(np.floor(p[:, 0] * 130) * 12.9898 + np.floor(p[:, 1] * 130) * 78.233 + np.floor(p[:, 2] * 130) * 37.719) * 43758.5453, 1)[:, None]; c = rgb(black) * (0.7 + 0.9 * h); return c * (1 - (h > 0.90)) + rgb("77709c") * (h > 0.90) * (0.5 + h * 0.5)
    B.add("chest", "nylon", sequins, grid(lambda u, v: trunk(u * TURN, -0.130 + 0.640 * v, 0.008), 200, 160, bend=lambda P, u, v: 0.0016 * np.sin(P[..., 1] * 300), thick=0.006), wear=0.9); B.add("chest", "cotton", black, grid(lambda u, v: trunk(u * TURN, 0.500 + 0.030 * v, 0.012 + 0.005 * np.sin(PI * v)), 60, 7, thick=0.006), wear=0.7)
    neck(B, flesh, 0.46, 0.74, 0.84); skirt(B, "nylon", sequins, 0.045, -0.200, (0.130, 0.170), (0.186, 0.224), 13, 0.010, 0.9); pelvis(B, "cotton", legs, "15141a", 0.74, 0.76)
    def arm(j, s):
        sleeve(B, j, s, U, F, 0.78, "nylon", sequins, 0.070, 0.008, 5, 0.014)
        if s > 0: shape = arm_shape(U, F, s, 0.78); B.add(j, "cotton", "0e0d12", grid(lambda u, v: shape(u * TURN, -U - F + 0.062 - 0.014 * v, 0.008 + 0.005 * np.sin(PI * v)), 40, 6, thick=0.006), wear=0.6)
    B.both("arm", arm); B.both("fore", lambda j, s: fist(B, j, s, F, "skin", flesh, 1.04, 0.1)); B.both("leg", lambda j, s: slacks(B, j, s, T, S, 0.86, "cotton", legs, 0.003, 0.90)); B.both("shin", lambda j, s: boot_low(B, j, s, S, T, "24222a", "100f14"))
    p = dict(heads.PEOPLE["hannah"], adult=0.12, skin=flesh, rosy="df8a80", stubble=flesh, lip="c4606c", shadow=0.0, long=-0.016, face=(0.046, 0.098, 0.120, 0.141, 0.147), square=2.1, jaw_y=0.022, eye=(0.157, 0.200, 0.069), eye_size=0.0410, lid=0.24, lidcolour="c98a86", nose=dict(len=0.74, wide=0.74), mouth=dict(wide=0.056, curve=0.010, tilt=0.008, lips=1.15, y=0.040))
    grown_head(B, p, "6a4b34", 0.0050, 0.248, 0.004); old = heads.PEOPLE["hannah"]["hair"]; B.add("head", "hair", None, heads.hair(dict(p, hair=dict(old, dark="573a26", light="cfa26c", cell=0.0042, smooth=1, faces=30000))), "", wear=0.9)
    B.finish("hannah", places(CH, (0.028, 0.595), (0.400, 0.198), U, F, 0.092, T, dict(skirt=(0, 0, 0))))


def boot_low(B, j, s, S, T, colour, sole):
    """On the shin joint, whose zero is the knee."""
    trainer(B, j, s, S, colour, sole, lace="3a3842", tongue=colour, gum=sole, k=1.02); B.add(j, "leather", colour, grid(lambda u, v: ((0.060 + 0.012 * v) * np.cos(u * TURN) - 0.018, -S + 0.120 + 0.110 * v, (0.056 + 0.010 * v) * np.sin(u * TURN)), 54, 24, bend=lambda P, u, v: 0.0045 * np.sin(P[..., 1] * 120 + 2 * np.sin(u * TURN)) * (1 - v) + 0.006 * bump(v, 0.97, 0.05), thick=0.010), wear=0.9)


def dan():
    """A dark ribbed jumper over a white T-shirt, a silver chain, and a black satin cloak with the hood down."""
    B = Body(); U, F, T, S = 0.34, 0.32, 0.41, 0.42; flesh, wool, white, satin, lining, cloth = "ecb59c", "3d4047", "eceae4", "1d1b22", "2a2731", "33363f"; CH = 0.12
    front = lambda y: curve(y, (-0.13, 0.156), (0.03, 0.160), (0.20, 0.172), (0.35, 0.188), (0.46, 0.156), (0.54, 0.100), (0.62, 0.080)); rear = lambda y: curve(y, (-0.13, 0.156), (0.05, 0.142), (0.24, 0.160), (0.40, 0.186), (0.49, 0.152), (0.56, 0.100), (0.62, 0.082))
    wide = lambda y: curve(y, (-0.13, 0.202), (0.05, 0.202), (0.22, 0.232), (0.37, 0.272), (0.46, 0.262), (0.515, 0.190), (0.56, 0.116), (0.62, 0.082))
    def trunk(a, y, fat=0.0): c = np.cos(a); x, z = ring(np.where(c > 0, front(y), rear(y)) + fat, wide(y) + fat, a, 2.4); return x, y, z
    folds = [((0.10, 0.45, s * 0.18), (0.17, 0.28, s * 0.05), 0.016, 0.009) for s in (1, -1)] + [((0.02, 0.38, s * 0.26), (0.12, 0.20, s * 0.17), 0.018, 0.010) for s in (1, -1)] + [((0.10, 0.02, s * 0.17), (0.16, -0.05, s * 0.03), 0.016, 0.011) for s in (1, -1)]
    ribs = lambda u, n: 0.0035 * np.sin(u * TURN * n)
    B.add("chest", "cotton", wool, grid(lambda u, v: trunk(u * TURN, -0.085 + 0.610 * v, 0.012), 300, 80, bend=lambda P, u, v: creases(P, folds, 9) + ribs(u, 38), thick=0.010), wear=0.9); B.add("chest", "cotton", "33363d", grid(lambda u, v: trunk(u * TURN, -0.145 + 0.070 * v, 0.010 + 0.008 * np.sin(PI * v)), 300, 10, bend=lambda P, u, v: ribs(u, 38), thick=0.010), wear=0.9)
    B.add("chest", "cotton", wool, grid(lambda u, v: trunk(u * TURN, 0.508 + 0.030 * v, 0.014 + 0.008 * np.sin(PI * v)), 240, 8, bend=lambda P, u, v: ribs(u, 30), thick=0.010), wear=0.9); B.add("chest", "cotton", white, grid(lambda u, v: trunk(u * TURN, 0.500 + 0.056 * v, 0.008), 70, 8, thick=0.006), wear=0.2); neck(B, flesh, 0.48, 0.80, 1.16)
    chain = [tuple(float(q) for q in trunk(a, 0.535 - 0.085 * math.cos(min(1.0, abs(a) / 1.2) * PI / 2) ** 0.8, 0.030)) for a in np.linspace(-1.2, 1.2, 41)]
    for i in range(40): p, q = V(chain[i]), V(chain[i + 1]); B.add("chest", "steel", "dfe4e8", pipe([p.lerp(q, -0.25), p.lerp(q, 0.5), p.lerp(q, 1.25)], [0.0050, 0.0084, 0.0050], 6), inked=False, wear=0.6)
    # The cloak: a yoke over the shoulders, the hood lying down the back, and a long back that swings on its own
    def yoke(u, v):
        a = 0.80 + u * (TURN - 1.60); c, sn = np.cos(a), np.sin(a); side = np.abs(sn) ** 1.5; k = v ** 0.9; y = 0.566 - 0.026 * v - k * (0.190 + 0.045 * side) * (0.20 + 0.80 * v); pleat = 0.014 * k * np.sin(a * 17 + 1.2 * np.sin(a * 5)); rx = 0.118 + 0.126 * k + pleat; rz = 0.120 + 0.300 * v ** 0.62 + pleat; return rx * c - 0.012, y, rz * sn
    B.add("chest", "nylon", satin, grid(yoke, 170, 40, False, thick=0.010), wear=0.9)
    def hood(u, v): a = 0.70 + u * (TURN - 1.40); lean = 0.5 - 0.5 * np.cos(a); t = v * TURN * 0.62 - 0.5; r = 0.028 + 0.048 * lean; return (0.124 + 0.020 * lean + r * np.sin(t)) * np.cos(a) - 0.012, 0.545 + 0.040 * lean - 0.030 * (1 - lean) + r * np.cos(t) * 0.95, (0.134 + r * np.sin(t) * 0.9) * np.sin(a)
    B.add("chest", "nylon", satin, grid(hood, 120, 36, False, bend=lambda P, u, v: 0.008 * np.sin(u * 47) * np.sin(PI * v), thick=0.012), wear=0.9); B.add("chest", "steel", "c3cad2", slab((0.008, 0.014, 0.046), (0.178, 0.452, 0), soft=0.5, n=5), wear=0.9)
    bag = heads.thin(heads.weld("x", [heads.blob((-0.215, 0.505, 0), (0.066, 0.100, 0.145)), heads.blob((-0.215, 0.405, 0), (0.046, 0.090, 0.080))], 0.010, 5, 0), 5000); B.add("chest", "nylon", satin, bag, wear=0.9); low = 0.44
    def back(u, v, inn=0.0): a = 1.72 + u * (TURN - 3.44); spread = 1 + 0.34 * v; p = (0.030 * v ** 0.7 + 0.004) * np.sin(u * 41 + 2.0 * np.sin(u * 8)); r = trunk(a, 0.40, 0.040); return (r[0] - 0.035 - 0.110 * v ** 1.1 - inn) + p * np.cos(a) + inn * 2, 0.020 - 0.880 * v - 0.012 * np.sin(u * 23) * v, r[2] * spread + p * np.sin(a) * 0.6
    B.add("cape", "nylon", satin, grid(back, 170, 80, False, thick=0.008), wear=0.9); B.add("cape", "nylon", lining, grid(lambda u, v: back(0.012 + 0.976 * u, 0.995 * v, 0.007), 130, 60, False), inked=False, wear=0.6)
    pelvis(B, "twill", cloth, "17181d", 1.10, 1.06)
    def arm(j, s):
        shape = arm_shape(U, F, s, 1.16, 1.10); end = U + F - 0.060; f = [((0.09, 0.0, 0.03 * s), (-0.03, -0.13, 0.10 * s), 0.016, 0.011), ((0.07, -U + 0.04, -0.03 * s), (0.02, -U - 0.05, 0.08 * s), 0.016, 0.014), ((-0.07, -U - 0.02, 0), (0.05, -U + 0.06, 0.07 * s), 0.015, 0.012)]
        B.add(j, "cotton", wool, grid(lambda u, v: shape(u * TURN, 0.085 - (0.085 + end) * v, 0.014 * np.minimum(1, v / 0.05)), 160, 80, bend=lambda P, u, v: creases(P, f, 3 + s) + ribs(u, 24), thick=0.010), wear=0.9); B.add(j, "cotton", "33363d", grid(lambda u, v: shape(u * TURN, -end + 0.010 - 0.046 * v, 0.014 + 0.006 * np.sin(PI * v)), 150, 8, bend=lambda P, u, v: ribs(u, 24), thick=0.008), wear=0.9)
    B.both("arm", arm); B.both("fore", lambda j, s: fist(B, j, s, F, "skin", flesh, 1.34, 0.15)); B.both("leg", lambda j, s: slacks(B, j, s, T, S, 1.10, "twill", cloth, 0.010)); B.both("shin", lambda j, s: trainer(B, j, s, S, "1f1e24", "d9d5ca", ("eceae4", "eceae4"), toe="17161b", lace="eceae4", gum="4a4038", k=1.14, flag="s"))
    p = dict(heads.PEOPLE["dan"], adult=0.85, skin=flesh, rosy="d5705f", stubble="a87a62", lip="b9645f", shadow=0.34, long=0.022, face=(0.066, 0.126, 0.138, 0.146, 0.151), square=2.6, jaw_y=0.006, eye=(0.158, 0.199, 0.069), eye_size=0.0350, lid=0.33, lidcolour="d1917c", nose=dict(len=1.16, wide=1.02, down=0.002), mouth=dict(wide=0.060, curve=0.008, tilt=0.004, lips=0.95, y=0.038))
    grown_head(B, p, "22150f", 0.0102, 0.239); old = heads.PEOPLE["dan"]["hair"]; B.add("head", "hair", None, heads.hair(dict(p, hair=dict(old, cell=0.0042, smooth=1, faces=26000))), "", wear=0.7)
    B.finish("dan", places(CH, (0.03, 0.70), (0.446, 0.290), U, F, 0.118, T, dict(cape=(0, CH + low, 0))))


def paper_crown(u, v):
    """A cracker crown: six points, a little squashed and worn slightly back."""
    a = u * TURN; t = np.abs(np.mod(u * 7, 1) * 2 - 1); h = v * (0.060 + 0.072 * t); r = 1 + 0.10 * v + 0.012 * np.sin(a * 5); x, z = 0.186 * r * np.cos(a), 0.176 * r * np.sin(a); c, s = math.cos(0.14), math.sin(0.14); return x * c - h * s - 0.030, 0.372 + x * s + h * c, z


def amelia():
    """A burgundy velvet dress with a folded collar, black tights and boots, a paper crown from a cracker, a gold flower and a cream bag."""
    B = Body(); U, F, T, S = 0.29, 0.27, 0.38, 0.39; flesh, velvet, deep, tights, gold, cream = "eebb9f", "5f1029", "3a0818", "24232b", "e0b04a", "e9dcc2"; CH = 0.11; trunk = slight(1.0)
    pull = [((0.10, 0.40, s * 0.12), (0.12, 0.18, s * 0.03), 0.015, 0.008) for s in (1, -1)] + [((0.04, 0.20, s * 0.14), (0.11, 0.06, s * 0.06), 0.014, 0.008) for s in (1, -1)] + [((-0.10, 0.36, s * 0.12), (-0.09, 0.10, s * 0.04), 0.014, 0.009) for s in (1, -1)]
    nap = lambda p: rgb(velvet) * (0.78 + 0.5 * noise(p * [9, 5, 9]))[:, None]
    B.add("chest", "felt", nap, grid(lambda u, v: trunk(u * TURN, -0.125 + 0.600 * v, 0.008), 120, 100, bend=lambda P, u, v: creases(P, pull, 6), thick=0.007), wear=0.9)
    B.add("chest", "felt", nap, grid(lambda u, v: (lambda q: (q[0], q[1] - 0.012 * np.cos(u * TURN), q[2]))(trunk(u * TURN, 0.502 - 0.085 * v, 0.014 + 0.026 * v ** 0.7 + 0.010 * np.sin(PI * v))), 110, 16, bend=lambda P, u, v: 0.004 * np.sin(u * TURN * 9) * v, thick=0.012), wear=1.0)
    neck(B, flesh, 0.45, 0.74, 0.86); skirt(B, "felt", nap, 0.050, -0.270, (0.134, 0.166), (0.220, 0.262), 11, 0.018, 0.9); pelvis(B, "cotton", tights, "15141a", 0.74, 0.76)
    # Gold flower on a fine chain
    line = [tuple(float(q) for q in trunk(a, 0.560 - 0.190 * math.cos(min(1.0, abs(a) / 1.3) * PI / 2) ** 0.9, 0.050 - 0.018 * abs(a))) for a in np.linspace(-1.3, 1.3, 33)]; B.add("chest", "steel", gold, pipe(line, 0.0034, 6), inked=False, wear=0.6); x, y = line[16][0] + 0.006, line[16][1] - 0.030
    for i in range(6): a = i * TURN / 6; B.add("chest", "steel", gold, heads.blob((x, y + 0.019 * math.sin(a), 0.019 * math.cos(a)), (0.005, 0.0125, 0.0125)), inked=False, wear=1.0)
    B.add("chest", "steel", "fff2c8", heads.blob((x + 0.004, y, 0), (0.006, 0.010, 0.010)), inked=False, wear=1.0)
    # The bag across her
    strap = [(-0.02, 0.492, 0.120), (0.100, 0.420, 0.090), (0.158, 0.290, 0.020), (0.150, 0.130, -0.080), (0.080, 0.000, -0.180), (0.010, -0.050, -0.205)]; rear = [(-0.02, 0.492, 0.120), (-0.120, 0.400, 0.080), (-0.150, 0.250, 0.000), (-0.130, 0.090, -0.100), (-0.060, -0.030, -0.190), (-0.010, -0.050, -0.205)]
    for q in (strap, rear): B.add("chest", "leather", cream, pipe(smooth(q), 0.011, 8, 0.4), wear=0.9)
    B.add("chest", "leather", cream, slab((0.085, 0.060, 0.032), (0.005, -0.110, -0.222), soft=0.4, n=10), wear=1.0); B.add("chest", "leather", "d9c8a6", slab((0.088, 0.032, 0.036), (0.005, -0.080, -0.222), soft=0.4, n=10), wear=1.0); B.add("chest", "steel", gold, slab((0.010, 0.010, 0.006), (0.005, -0.108, -0.260), soft=0.6, n=5), wear=1.0)
    B.both("arm", lambda j, s: sleeve(B, j, s, U, F, 0.80, "felt", nap, 0.066, 0.010, 5, 0.010)); B.both("fore", lambda j, s: fist(B, j, s, F, "skin", flesh, 1.04, 0.1)); B.both("leg", lambda j, s: slacks(B, j, s, T, S, 0.86, "cotton", tights, 0.003, 0.90)); B.both("shin", lambda j, s: boot_low(B, j, s, S, T, "2b1a1c", "130e10"))
    p = dict(heads.PEOPLE["amelia"], adult=0.12, skin=flesh, rosy="de8273", stubble=flesh, lip="c5636b", shadow=0.0, long=-0.006, face=(0.046, 0.098, 0.120, 0.141, 0.147), square=2.05, jaw_y=0.022, eye=(0.157, 0.200, 0.069), eye_size=0.0410, lid=0.20, lidcolour="cf9280", nose=dict(len=0.72, wide=0.74), mouth=dict(wide=0.064, curve=0.024, teeth=0.020, lips=1.05, y=0.040))
    grown_head(B, p, "33211a", 0.0052, 0.253, -0.004); old = heads.PEOPLE["amelia"]["hair"]; B.add("head", "hair", None, heads.hair(dict(p, hair=dict(old, cell=0.0042, smooth=1, faces=30000))), "", wear=0.8)
    B.add("head", "cotton", "d3202f", grid(paper_crown, 234, 16, thick=0.004), wear=1.0)
    B.finish("amelia", places(CH, (0.028, 0.595), (0.400, 0.200), U, F, 0.094, T, dict(skirt=(0, 0, 0))))


def alex():
    """A heavy lilac T-shirt two sizes too big with its pocket coming off, a chunky silver chain and watch, black trousers and skate shoes."""
    B = Body(); U, F, T, S = 0.32, 0.30, 0.40, 0.41; flesh, lilac, deep, black, silver = "efbf9c", "bba8c9", "8d7a9f", "212228", "d5dade"; CH = 0.12
    front = lambda y: curve(y, (-0.20, 0.215), (0.0, 0.180), (0.20, 0.164), (0.35, 0.164), (0.45, 0.134), (0.53, 0.090), (0.60, 0.072)); rear = lambda y: curve(y, (-0.20, 0.205), (0.05, 0.160), (0.24, 0.156), (0.39, 0.168), (0.48, 0.136), (0.55, 0.092), (0.60, 0.074))
    wide = lambda y: curve(y, (-0.20, 0.262), (0.05, 0.232), (0.22, 0.226), (0.36, 0.246), (0.445, 0.232), (0.50, 0.166), (0.545, 0.106), (0.60, 0.076))
    def trunk(a, y, fat=0.0): c = np.cos(a); x, z = ring(np.where(c > 0, front(y), rear(y)) + fat, wide(y) + fat, a, 2.3); return x, y, z
    folds = [((0.10, 0.45, s * 0.19), (0.17, 0.16, s * 0.05), 0.020, 0.013) for s in (1, -1)] + [((0.03, 0.40, s * 0.23), (0.13, -0.02, s * 0.15), 0.022, 0.014) for s in (1, -1)] + [((-0.14, 0.44, s * 0.15), (-0.16, 0.02, s * 0.06), 0.022, 0.014) for s in (1, -1)] + [((0.16, 0.06, -0.12), (0.17, -0.06, 0.08), 0.018, 0.012), ((-0.02, 0.10, 0.22), (0.10, -0.08, 0.17), 0.018, 0.012), ((-0.02, 0.10, -0.22), (0.10, -0.08, -0.17), 0.018, 0.012)]
    hem = lambda a: -0.150 + 0.012 * np.sin(a * 3 + 0.6)
    def tee(u, v): a = u * TURN; return trunk(a, hem(a) + (0.520 - hem(a)) * v, 0.006 + 0.010 * bump(v, 0.0, 0.05))
    B.add("chest", "cotton", lilac, grid(tee, 160, 130, bend=lambda P, u, v: creases(P, folds, 31), thick=0.009), "s", wear=0.45)
    B.add("chest", "cotton", deep, grid(lambda u, v: trunk(u * TURN, 0.505 + 0.040 * v, 0.016 + 0.006 * np.sin(PI * v)), 90, 8, bend=lambda P, u, v: 0.0016 * np.sin(u * TURN * 40), thick=0.009), wear=0.4); B.add("chest", "cotton", deep, grid(lambda u, v: trunk(u * TURN, hem(u * TURN) + 0.003 + 0.016 * v, 0.024 + 0.003 * np.sin(PI * v)), 110, 5, thick=0.005), wear=0.5); neck(B, flesh, 0.47, 0.80, 1.00)
    # The chest pocket hangs open at the outer corner
    def pocket(u, v): a = -(0.34 + 0.56 * u); drop = 0.050 * step(0.35, 1.0, u) * v; q = trunk(a, 0.215 + 0.150 * v - drop, 0.024 + 0.034 * step(0.45, 1.0, v) * step(0.2, 0.8, u) + 0.006 * np.sin(PI * u)); return q
    B.add("chest", "cotton", "a794b6", grid(pocket, 30, 26, False, thick=0.008), "s", wear=0.6); B.add("chest", "cotton", "6f5f80", grid(lambda u, v: trunk(-(0.37 + 0.50 * u), 0.235 + 0.125 * v, 0.021), 16, 12, False, thick=0.003), inked=False, wear=0.2)
    # A flat curb chain, close to the neck, with its clasp showing at the side
    line = [V(tuple(float(q) for q in trunk(a, 0.556 - 0.050 * math.cos(a / 2) ** 4, 0.020))) for a in np.linspace(-PI, PI, 61)]
    for i in range(60):
        p, q = line[i], line[i + 1]; m = (p + q) / 2; way = (q - p); out = V((m.x, 0, m.z)).normalized(); up = V((0, 1, 0)); k = 0.0115; ringed = [m + way * 1.05 * math.cos(t) + (up * math.sin(t) + way.normalized() * 0.5 * math.sin(t)) * k + out * 0.003 * math.sin(t + i) for t in np.linspace(0, TURN, 11)]
        B.add("chest", "steel", silver, pipe(ringed, 0.0042, 5), inked=False, wear=0.7)
    c = line[41]; B.add("chest", "steel", "eef1f3", slab((0.008, 0.013, 0.020), (c.x * 1.06, c.y, c.z * 1.06), 1.0, 0.5, 4), wear=0.5)
    pelvis(B, "twill", black, "0e0e12", 0.96, 0.96)
    def arm(j, s):
        shape = arm_shape(U, F, s, 0.94, 0.98); f = [((0.08, 0.0, 0.03 * s), (-0.03, -0.17, 0.10 * s), 0.018, 0.013), ((0.05, 0.02, 0.09 * s), (0.09, -0.20, 0.06 * s), 0.018, 0.012), ((-0.09, -0.04, 0), (0.01, -0.22, -0.10 * s), 0.018, 0.013)]
        def skin(p): c = np.tile(rgb(flesh), (len(p), 1)); e = 0.32 * bump(p[:, 1], -U, 0.05)[:, None]; c = c * (1 - e) + rgb("c0714f") * e; h = (0.22 * step(-U - 0.04, -U - 0.12, p[:, 1]) * step(0.62, 0.75, noise(p * [170, 40, 170])))[:, None]; return c * (1 - h) + rgb("5a3f30") * h
        B.add(j, "skin", skin, grid(lambda u, v: shape(u * TURN, -0.10 - (U + F - 0.11) * v), 50, 76), wear=0.1)
        B.add(j, "cotton", lilac, grid(lambda u, v: shape(u * TURN, 0.082 - 0.385 * v, (0.014 + 0.034 * v ** 0.8) * np.minimum(1, v / 0.06)), 90, 76, bend=lambda P, u, v: creases(P, f, 11 + s) * step(0.0, 0.2, v) + 0.005 * np.sin(u * TURN * 5 + s) * v ** 2, thick=0.009), "s", wear=0.45)
        B.add(j, "cotton", deep, grid(lambda u, v: shape(u * TURN, 0.082 - 0.118 - 0.006 * v, 0.030), 70, 3, thick=0.004), inked=False, wear=0.4)      # the dropped shoulder seam
        if s < 0:
            y = -U - F + 0.070
            for i in range(18): q = shape(np.array(i * TURN / 18), y, 0.009); B.add(j, "steel", (silver, "aeb6bd")[i % 2], slab((0.0105, 0.016, 0.0105), (float(q[0]), y, float(q[2])), i * TURN / 18, 0.35, 4), inked=False, wear=0.6)
            q = shape(np.array(-PI / 2), y, 0.018); B.add(j, "steel", silver, slab((0.027, 0.027, 0.008), (float(q[0]), y, float(q[2])), 0, 0.85, 5), wear=0.6); B.add(j, "eye", "1a2230", slab((0.020, 0.020, 0.008), (float(q[0]), y, float(q[2]) - 0.003), 0, 0.85, 4), inked=False)
            B.add(j, "cotton", "b3242c", pipe([tuple(float(w) for w in shape(np.array(a), y + 0.030, 0.005)) for a in np.linspace(0, TURN, 30)], 0.0036, 5), inked=False, wear=0.3)
    B.both("arm", arm); B.both("fore", lambda j, s: fist(B, j, s, F, "skin", flesh, 1.20, 0.15)); B.both("leg", lambda j, s: slacks(B, j, s, T, S, 1.06, "twill", black, 0.010)); B.both("shin", lambda j, s: trainer(B, j, s, S, "1f5d55", "efe6d2", ("efe6d2",), toe="184a44", tongue="bba8c9", lace="efe6d2", gum="b9824a", k=1.08, flag="s"))
    p = dict(heads.PEOPLE["alex"], adult=0.62, skin=flesh, rosy="c9715a", stubble="7d5a42", lip="b3625a", shadow=0.46, long=0.018, face=(0.056, 0.114, 0.130, 0.147, 0.152), square=2.4, jaw_y=0.010, eye=(0.158, 0.199, 0.070), eye_size=0.0355, lid=0.34, lidcolour="b57f62", nose=dict(len=1.16, wide=1.02, down=0.004), mouth=dict(wide=0.060, curve=0.014, teeth=0.006, lips=1.05, y=0.038),
        tache=dict(dark="1d120c", light="4f3625", wide=0.040, y=0.080, thick=0.0075), beard=dict(dark="1a100b", light="45301f", wide=0.044, y=0.004, tall=0.026, patch=0.022, n=190), specs=dict(at=(0.226, 0.194, 0.072), r=0.054, colour="16232f", low="54706a", rim=0.0056))
    f = grown_head(B, p, "1a100b", 0.0125, 0.246); B.add("head", "hair", None, heads.tache(p, f), "", False, 0.3); goatee, specs, rings = heads.alex_extra(p, f)
    B.add("head", "hair", None, goatee, "", False, 0.3); B.add("head", "leather", None, specs, "", False, 0.2); B.add("head", "steel", None, rings, "", False, 0.5)
    old = heads.PEOPLE["alex"]["hair"]; B.add("head", "hair", None, heads.hair(dict(p, hair=dict(old, dark="170e0a", light="5e3a27", cell=0.0042, smooth=1, faces=27000))), "", wear=0.8)
    B.finish("alex", places(CH, (0.03, 0.69), (0.425, 0.262), U, F, 0.115, T))


def kieran():
    """A brown hooded robe tied with rope over a black T-shirt, wide sleeves, and black trainers underneath."""
    B = Body(); U, F, T, S = 0.32, 0.30, 0.40, 0.41; flesh, robe, black, rope, cloth = "edb79c", "5c3a29", "19181d", "b79a6a", "26252b"; CH = 0.12
    front = lambda y: curve(y, (-0.13, 0.142), (0.03, 0.140), (0.20, 0.150), (0.35, 0.160), (0.46, 0.130), (0.54, 0.088), (0.62, 0.070)); rear = lambda y: curve(y, (-0.13, 0.144), (0.05, 0.128), (0.24, 0.144), (0.39, 0.164), (0.48, 0.134), (0.55, 0.090), (0.62, 0.072))
    wide = lambda y: curve(y, (-0.13, 0.186), (0.05, 0.180), (0.22, 0.204), (0.37, 0.236), (0.455, 0.222), (0.51, 0.160), (0.55, 0.100), (0.62, 0.072))
    def trunk(a, y, fat=0.0): c = np.cos(a); x, z = ring(np.where(c > 0, front(y), rear(y)) + fat, wide(y) + fat, a, 2.3); return x, y, z
    gape = lambda y: 0.02 + 0.62 * np.clip((y - 0.375) / 0.165, 0, 1)
    folds = [((0.10, 0.45, s * 0.17), (0.16, 0.20, s * 0.03), 0.020, 0.014) for s in (1, -1)] + [((0.03, 0.38, s * 0.22), (0.12, 0.06, s * 0.13), 0.020, 0.014) for s in (1, -1)] + [((-0.14, 0.42, s * 0.14), (-0.14, 0.08, s * 0.05), 0.020, 0.014) for s in (1, -1)] + [((0.13, 0.28, -0.10), (0.14, 0.10, 0.06), 0.016, 0.010)]
    B.add("chest", "cotton", black, grid(lambda u, v: trunk(u * TURN, 0.25 + 0.285 * v, 0.004), 70, 30, thick=0.006), wear=0.3); neck(B, flesh, 0.47, 0.80, 1.02)
    def coat(u, v): y = -0.13 + 0.670 * v; g = gape(y); return trunk(g + u * (TURN - 2 * g), y, 0.020 + 0.016 * bump(y, -0.01, 0.05))
    B.add("chest", "twill", robe, grid(coat, 170, 130, False, bend=lambda P, u, v: creases(P, folds, 21), thick=0.010), wear=0.7)
    # The hood, lying open round his neck in big stiff folds
    def hood(u, v): a = 0.42 + u * (TURN - 0.84); lean = 0.5 - 0.5 * np.cos(a); t = v * TURN * 0.60 - 0.5; r = 0.034 + 0.056 * lean; return (0.122 + 0.030 * lean + r * np.sin(t)) * np.cos(a) - 0.014 + 0.035 * (1 - lean), 0.520 + 0.075 * lean - 0.050 * (1 - lean) ** 2 + r * np.cos(t), (0.138 + r * np.sin(t) * 0.95) * np.sin(a)
    B.add("chest", "twill", robe, grid(hood, 130, 40, False, bend=lambda P, u, v: 0.010 * np.sin(u * 27 + 2 * np.sin(u * 9)) * np.sin(PI * v), thick=0.010), wear=0.9)
    bag = heads.thin(heads.weld("x", [heads.blob((-0.215, 0.495, 0), (0.060, 0.115, 0.135)), heads.blob((-0.215, 0.385, 0), (0.044, 0.100, 0.075))], 0.010, 5, 0), 5000); B.add("chest", "twill", robe, bag, wear=0.9)
    skirt(B, "twill", robe, 0.075, -0.560, (0.172, 0.210), (0.255, 0.290), 9, 0.024, 0.8); belt = lambda a: trunk(a, -0.045, 0.042)
    for k in (0, 1): B.add("chest", "flannel", rope, pipe([tuple(float(c) for c in (belt(a)[0], -0.045 + 0.011 * math.sin(a * 24 + k * PI), belt(a)[2])) for a in np.linspace(0, TURN, 120)], 0.0125, 7), wear=0.9)
    for z, l in ((0.035, 0.26), (0.062, 0.20)): B.add("chest", "flannel", rope, pipe([(0.190, -0.045, 0.045), (0.215, -0.10, z), (0.222, -0.045 - l, z + 0.01)], 0.0115, 7), wear=0.9); B.add("chest", "flannel", rope, heads.blob((0.222, -0.050 - l, z + 0.01), (0.018, 0.026, 0.018)), wear=0.9)
    pelvis(B, "twill", cloth, "111115", 0.84, 0.86)
    def arm(j, s):
        shape = arm_shape(U, F, s, 1.0); end = U + F - 0.085; f = [((0.08, 0.0, 0.03 * s), (-0.03, -0.15, 0.09 * s), 0.018, 0.013), ((0.07, -U + 0.05, -0.03 * s), (0.02, -U - 0.08, 0.08 * s), 0.018, 0.016), ((-0.06, -U - 0.04, 0), (0.05, -U + 0.06, 0.07 * s), 0.016, 0.014)]
        B.add(j, "twill", robe, grid(lambda u, v: (lambda q: (q[0] - 0.030 * v ** 3, q[1], q[2]))(shape(u * TURN, 0.080 - (0.080 + end) * v, (0.018 + 0.052 * v ** 2.2) * np.minimum(1, v / 0.05))), 90, 100, bend=lambda P, u, v: creases(P, f, 3 + s) + 0.005 * np.sin(u * TURN * 7) * v ** 3, thick=0.009), wear=0.8)
    B.both("arm", arm); B.both("fore", lambda j, s: fist(B, j, s, F, "skin", flesh, 1.20, 0.15)); B.both("leg", lambda j, s: slacks(B, j, s, T, S, 0.96, "twill", cloth, 0.006)); B.both("shin", lambda j, s: trainer(B, j, s, S, "212026", "e6e2d8", ("e6e2d8",), toe="17161b", lace="e6e2d8", gum="3c3430", k=1.06, flag="s"))
    p = dict(heads.PEOPLE["kieran"], adult=0.50, skin=flesh, rosy="da7161", stubble="a2774f", lip="bd6660", shadow=0.42, long=0.006, face=(0.070, 0.132, 0.147, 0.155, 0.155), square=2.3, jaw_y=0.006, eye=(0.158, 0.199, 0.070), eye_size=0.0355, lid=0.34, lidcolour="d1917c", nose=dict(len=1.00, wide=1.12, down=0.001), mouth=dict(wide=0.072, curve=0.018, teeth=0.008, lips=0.95, y=0.038))
    grown_head(B, p, "46301f", 0.0090, 0.241); old = heads.PEOPLE["kieran"]["hair"]; B.add("head", "hair", None, heads.hair(dict(p, hair=dict(old, cell=0.0042, smooth=1, faces=28000))), "", wear=0.8)
    B.finish("kieran", places(CH, (0.03, 0.69), (0.430, 0.256), U, F, 0.110, T, dict(skirt=(0, 0, 0))))


def smooth(q, n=6):
    q = [V(p) for p in q]; out = []
    for i in range(len(q) - 1):
        a, b, c, d = q[max(0, i - 1)], q[i], q[i + 1], q[min(len(q) - 1, i + 2)]
        for k in range(n): t = k / n; out.append(0.5 * ((2 * b) + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3))
    return out + [q[-1]]


def heads_line(points, n):
    """Evenly spaced points along a bent line, rounded at the bends."""
    P = np.array(points, float); t = np.linspace(0, len(P) - 1, len(P)); q = np.linspace(0, len(P) - 1, n); return [(float(curve(np.array(w), *zip(t, P[:, 0]))), float(curve(np.array(w), *zip(t, P[:, 1])))) for w in q]
