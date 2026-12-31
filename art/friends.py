# The rest of the fighters in the rebuilt look, made of the same cloth as Perfect Tom in bodies.py.
#   tools\blender\blender.exe -b --factory-startup -P art\bodies.py -- cal luc
import math
import numpy as np
import heads
from bodies import Body, PI, V, bump, creases, curve, grid, grown_head, line_paint, noise, pipe, rgb, ring, slab, step

TURN = 2 * PI
away = lambda a, at: np.abs(np.mod(a - at + PI, TURN) - PI)      # how far round the body from a direction


# ------------------------------------------------------------------ limbs any build can use

def arm_shape(U, F, s, k=1.0, fore=1.0):
    """Muscles of an arm. U and F are its lengths, k its thickness, fore how heavy the forearm is."""
    def shape(a, y, fat=0.0):
        d = -y; d = np.where(d < U, d / U * 0.37, 0.37 + (d - U) / F * 0.33); c = np.cos(a); z = np.sin(a) * s
        r = curve(d, (-0.085, 0.004), (-0.07, 0.044), (-0.04, 0.072), (0.02, 0.087), (0.10, 0.078), (0.20, 0.067), (0.31, 0.054), (0.37, 0.052), (0.44, 0.058), (0.52, 0.052), (0.62, 0.037), (0.71, 0.031))
        r = r + 0.014 * np.clip(c, 0, 1) ** 2 * bump(d, 0.20, 0.08) + 0.010 * np.clip(-c, 0, 1) ** 2 * bump(d, 0.13, 0.09) + 0.012 * np.clip(z, 0, 1) ** 2 * bump(d, 0.05, 0.07) + 0.011 * np.clip(z * 0.8 + c * 0.5, 0, 1) ** 2 * bump(d, 0.43, 0.06) + 0.008 * np.clip(-c, 0, 1) ** 4 * bump(d, 0.375, 0.025)
        r = r * k * (1 + (fore - 1) * step(0.33, 0.45, d)); return (r + fat) * c * (1 + 0.10 * step(0.55, 0.7, d)), y, (r + fat) * np.sin(a) * (1 - 0.14 * step(0.55, 0.7, d))
    return shape


def leg_shape(T, S, s, k=1.0):
    def shape(a, y, fat=0.0):
        d = -y; d = np.where(d < T, d / T * 0.53, 0.53 + (d - T) / S * 0.53); c = np.cos(a); z = np.sin(a) * s; r = curve(d, (-0.06, 0.075), (0.0, 0.112), (0.12, 0.108), (0.28, 0.090), (0.44, 0.072), (0.53, 0.066), (0.62, 0.068), (0.72, 0.066), (0.86, 0.050), (1.0, 0.044))
        r = r + 0.016 * np.clip(c * 0.9 + z * 0.4, 0, 1) ** 2 * bump(d, 0.24, 0.14) + 0.012 * np.clip(-c, 0, 1) ** 2 * bump(d, 0.20, 0.14) + 0.012 * np.clip(c, 0, 1) ** 3 * bump(d, 0.52, 0.035) + 0.022 * np.clip(-c, 0, 1) ** 2 * bump(d, 0.68, 0.09); r = r * k; return (r + fat) * c - 0.012 * step(0.5, 0.75, d), y, (r + fat) * np.sin(a)
    return shape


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


def trouser_folds(s, T):
    k = T / 0.53; at = lambda *q: tuple((x, y * k, z * s) for x, y, z in q)
    return [(*at(a, b), w, h) for a, b, w, h in [((0.10, -0.02, -0.05), (0.04, -0.14, 0.11), 0.016, 0.013), ((0.11, -0.07, -0.04), (0.03, -0.22, 0.09), 0.014, 0.010), ((-0.10, -0.10, 0), (0.0, -0.20, 0.10), 0.016, 0.011), ((-0.07, -0.47, -0.03), (0.05, -0.41, 0.06), 0.013, 0.014), ((-0.07, -0.51, 0.03), (0.05, -0.47, -0.06), 0.012, 0.012), ((-0.075, -0.54, 0), (0.05, -0.60, 0.05), 0.013, 0.014), ((-0.08, -0.57, -0.02), (0.05, -0.63, -0.05), 0.012, 0.012), ((0.07, -0.72, 0.02), (-0.07, -0.78, 0.05), 0.012, 0.012), ((0.06, -0.80, -0.03), (-0.07, -0.84, 0.02), 0.011, 0.014), ((0.065, -0.86, 0.03), (-0.06, -0.89, -0.04), 0.010, 0.014)]]


def pelvis(B, mat, colour, seam, k=1.0, cz=1.0):
    eggs = [heads.blob((-0.006, 0.075, 0), (0.128 * k, 0.100, 0.176 * cz))] + [heads.blob((-0.030, -0.005, z * cz), (0.124 * k, 0.118, 0.106 * k)) for z in (0.082, -0.082)] + [heads.blob((0.030, 0.000, 0), (0.080 * k, 0.085, 0.080 * k))]
    o = heads.thin(heads.weld("x", eggs, 0.010, 6, 0), 8000); pin = [((0.10 * k, 0.03, s * 0.02), (0.07 * k, -0.04, s * 0.15), 0.013, 0.011) for s in (1, -1)] + [((0.09 * k, -0.03, s * 0.02), (0.09 * k, 0.05, s * 0.12), 0.012, 0.009) for s in (1, -1)]
    co = np.array([tuple(heads.back(v.co)) for v in o.data.vertices]); nn = np.array([tuple(heads.back(v.normal)) for v in o.data.vertices]); co = co + nn * creases(co, pin, 5)[:, None]
    for v, q in zip(o.data.vertices, co): v.co = heads.put(q)
    B.add("hips", mat, line_paint(colour, seam, lambda p: np.where((p[:, 0] > 0), p[:, 2] - 0.012 * (p[:, 1] < 0.09), 1), lambda p: np.where(p[:, 0] > -0.05, (np.abs(p[:, 2]) - 0.105) - 0.5 * (p[:, 1] - 0.08), 1) + 5 * (p[:, 1] < 0.02), lambda p: np.where((p[:, 0] < 0), p[:, 2], 1)), o, wear=0.6)


def jeans(B, j, s, T, S, k, colour, stitch, hem=0.86, turn=None, stack=0.016):
    """Denim, paler over the thighs and knees, with an outside seam. turn is the colour of a rolled hem."""
    shape = leg_shape(T, S, s, k); folds = trouser_folds(s, T); low = T + S * (hem - 0.53) / 0.53 if hem > 0.53 else hem
    def paint(p):
        c = line_paint(colour, stitch, lambda q: np.where(q[:, 2] * s > 0, np.abs(q[:, 0] + 0.012) - 0.005, 1))(p); pale = np.clip(0.75 * bump(p[:, 1], -0.40 * T, 0.13) + 0.6 * bump(p[:, 1], -T, 0.05), 0, 1) * step(0.0, 0.05, p[:, 0]) * (0.5 + 0.5 * noise(p * [30, 12, 30])); return c * (1 - 0.40 * pale[:, None]) + rgb("b7cbe4") * 0.40 * pale[:, None]
    B.add(j, "twill", paint, grid(lambda u, v: shape(u * TURN, 0.055 - (low + 0.055) * v, 0.010 + stack * step(0.55, 0.95, v)), 84, 125, bend=lambda P, u, v: creases(P, folds, 11 + s), thick=0.006), wear=0.7)
    if turn: B.add(j, "twill", turn, grid(lambda u, v: shape(u * TURN, -low + 0.045 - 0.052 * v, 0.014 + stack + 0.005 * np.sin(PI * v)), 60, 8, bend=lambda P, u, v: 0.003 * np.sin(u * 19 + s), thick=0.006), wear=0.8)


def trainer(B, j, s, S, upper, sole, stripes=(), toe=None, tongue=None, lace="f4f1ea", gum=None, k=1.0):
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
    B.add(j, "leather", paint, o, wear=0.7)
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
    B = Body(); U, F, T, S = 0.42, 0.40, 0.50, 0.52; flesh, green, cream, denim, hide, brass = "eab192", "2f8f5b", "efe6cf", "3f5f92", "5b3a24", "c79a45"
    front = lambda y: curve(y, (-0.14, 0.130), (0.0, 0.140), (0.30, 0.175), (0.48, 0.185), (0.60, 0.150), (0.70, 0.098), (0.78, 0.074))
    rear = lambda y: curve(y, (-0.14, 0.140), (0.0, 0.135), (0.20, 0.140), (0.42, 0.172), (0.56, 0.160), (0.68, 0.104), (0.78, 0.078))
    wide = lambda y: curve(y, (-0.14, 0.196), (0.0, 0.205), (0.20, 0.226), (0.42, 0.262), (0.56, 0.276), (0.64, 0.232), (0.71, 0.140), (0.78, 0.082))
    def trunk(a, y, fat=0.0): c = np.cos(a); x, z = ring(np.where(c > 0, front(y), rear(y)) + fat, wide(y) + fat, a, 2.3); return x + 0.022 * bump(away(a, 0), 0.60, 0.34) * bump(y, 0.50, 0.08), y, z
    pull = [((0.14, 0.62, s * 0.18), (0.17, 0.42, s * 0.05), 0.018, 0.010) for s in (1, -1)] + [((-0.14, 0.50, s * 0.14), (-0.12, 0.22, s * 0.06), 0.018, 0.011) for s in (1, -1)] + [((0.02, 0.56, s * 0.25), (0.12, 0.40, s * 0.18), 0.017, 0.011) for s in (1, -1)]
    B.add("chest", "skin", flesh, grid(lambda u, v: trunk(u * TURN, -0.10 + 0.25 * v), 70, 20), wear=0.1)
    B.add("chest", "cotton", green, grid(lambda u, v: trunk(u * TURN, 0.03 + 0.685 * v, 0.010), 110, 90, bend=lambda P, u, v: creases(P, pull, 3), thick=0.007), "s", wear=0.35)
    B.add("chest", "cotton", cream, grid(lambda u, v: trunk(u * TURN, 0.700 + 0.030 * v, 0.014 + 0.005 * np.sin(PI * v)), 60, 6, thick=0.007), wear=0.4)
    # A leather waistcoat that has not met in the middle for years: it hangs open round the belly
    gape = lambda y: curve(y, (-0.06, 1.62), (0.20, 1.60), (0.42, 0.92), (0.54, 0.52), (0.70, 0.62))
    def vest(u, v): y = -0.05 + 0.755 * v; g = gape(y); return trunk(g + u * (TURN - 2 * g), y, 0.030 + 0.016 * (1 - v))
    vseam = lambda p: np.where(p[:, 0] < 0, p[:, 2], 1); yoke = lambda p: np.where(p[:, 0] < 0, p[:, 1] - 0.50 + 0.05 * bump(p[:, 2], 0, 0.10), 1)
    B.add("chest", "leather", line_paint(hide, "2a180d", vseam, yoke), grid(vest, 150, 90, False, bend=lambda P, u, v: creases(P, pull, 9) * 0.8, thick=0.013), wear=1.0)
    for s in (1, -1):
        def lapel(u, v, s=s): y = 0.40 + 0.31 * v; q = trunk(gape(y) - 0.03 + 0.20 * u * np.sin(PI * np.clip(v * 0.85 + 0.15, 0, 1)), y, 0.047 + 0.004 * np.sin(PI * u)); return q[0], q[1], q[2] * s
        B.add("chest", "leather", "6d4830", grid(lapel, 10, 40, False, thick=0.009), wear=1.0)
        def pocket(u, v, s=s): y = 0.06 + 0.11 * v; q = trunk(1.78 + 0.46 * u, y, 0.052 + 0.007 * np.minimum(1, 6 * np.minimum(np.minimum(u, 1 - u), 1 - v))); return q[0], q[1], q[2] * s
        B.add("chest", "leather", "6d4830", grid(pocket, 18, 14, False, thick=0.008), wear=1.0)
        for i in range(3): y = 0.20 + 0.10 * i; q = trunk(gape(y) + 0.09, y, 0.049); B.add("chest", "steel", brass, slab((0.005, 0.010, 0.010), (float(q[0]), y, float(q[2]) * s), s * 1.3, 0.7, 4), inked=False)
    neck(B, flesh, 0.66, 0.92, 1.34)

    # The belly hangs from its own joint so that it can wobble. Its middle is where the joint is
    out = lambda y: curve(y, (-0.315, 0.02), (-0.295, 0.150), (-0.22, 0.315), (-0.09, 0.420), (0.03, 0.408), (0.15, 0.312), (0.26, 0.170), (0.33, 0.04)); across = lambda y: curve(y, (-0.315, 0.02), (-0.295, 0.160), (-0.22, 0.290), (-0.09, 0.352), (0.03, 0.340), (0.15, 0.285), (0.26, 0.200), (0.33, 0.06))
    def belly(a, y, fat=0.0): c = np.cos(a); x, z = ring(np.where(c > 0, out(y), 0.16 * np.minimum(1, across(y) / 0.2)) + fat, across(y) + fat, a, 2.12); return x, y, z
    navel = lambda P: -0.030 * np.exp(-((P[..., 1] + 0.150) / 0.022) ** 2 - (P[..., 2] / 0.026) ** 2) * (P[..., 0] > 0.2) - 0.006 * np.exp(-((P[..., 1] + 0.150) / 0.05) ** 2 - (P[..., 2] / 0.055) ** 2) * (P[..., 0] > 0.2)
    def flush(p): c = np.tile(rgb(flesh), (len(p), 1)); m = np.clip(0.55 * np.exp(-((p[:, 1] + 0.15) / 0.05) ** 2 - (p[:, 2] / 0.05) ** 2) * (p[:, 0] > 0.2) + 0.30 * step(-0.18, -0.28, p[:, 1]), 0, 1)[:, None]; return c * (1 - m) + rgb("b96f58") * m
    B.add("belly", "skin", flush, grid(lambda u, v: belly(u * TURN, -0.315 + 0.40 * v), 120, 90, ends=True, bend=lambda P, u, v: navel(P)), wear=0.05)
    hem = lambda a: -0.045 + 0.022 * np.cos(a * 2) + 0.007 * np.sin(a * 5 + 1) + 0.075 * step(1.0, 2.4, away(a, 0))
    strain = [((0.38, -0.02, s * 0.05), (0.20, 0.13, s * 0.24), 0.018, 0.011) for s in (1, -1)] + [((0.33, 0.00, s * 0.20), (0.10, 0.10, s * 0.31), 0.017, 0.011) for s in (1, -1)] + [((0.36, 0.10, s * 0.03), (0.18, 0.25, s * 0.12), 0.017, 0.009) for s in (1, -1)] + [((0.30, -0.03, s * 0.27), (0.04, -0.01, s * 0.35), 0.012, 0.010) for s in (1, -1)]
    def tee(u, v): a = u * TURN; y = hem(a) + (0.325 - hem(a)) * v; return belly(a, y, 0.013 + 0.010 * bump(v, 0.0, 0.07))
    B.add("belly", "cotton", green, grid(tee, 130, 80, bend=lambda P, u, v: creases(P, strain, 4), thick=0.008), "s", wear=0.35)
    # An old print on the front: a full mug in a ring, cut from thin cream rubber
    def on(z, y, up=0.018):
        a = z / 0.30
        for _ in range(4): a = a + (z - belly(a, y, up)[2]) / 0.33
        q = belly(a, y, up); P = np.stack(np.broadcast_arrays(*q), -1); q = belly(a, y, up + creases(P, strain, 4)); return q
    mid = 0.115; stamp = lambda f, nu, nv, closed=False: B.add("belly", "cotton", lambda p: rgb(cream) * (0.80 + 0.25 * noise(p * 60))[:, None], grid(f, nu, nv, closed, thick=0.002, flip=False), inked=False, wear=0.6)
    stamp(lambda u, v: on((0.092 + 0.011 * v) * np.cos(u * TURN), mid + (0.088 + 0.011 * v) * np.sin(u * TURN)), 70, 3, True)
    stamp(lambda u, v: on((u * 2 - 1) * (0.030 + 0.006 * v) - 0.008, mid - 0.050 + 0.066 * v), 9, 9); stamp(lambda u, v: on((u * 2 - 1) * 0.040 - 0.008, mid + 0.024 + (0.018 + 0.010 * np.abs(np.sin(u * 3 * PI))) * v), 20, 4)
    stamp(lambda u, v: on(0.030 + (0.017 + 0.009 * v) * np.cos((u - 0.5) * PI), mid - 0.018 + (0.017 + 0.009 * v) * np.sin((u - 0.5) * PI)), 16, 3)
    B.add("belly", "cotton", cream, grid(lambda u, v: belly(u * TURN, hem(u * TURN) - 0.003 + 0.020 * v, 0.026 + 0.004 * np.sin(PI * v)), 120, 6, thick=0.006), wear=0.5)

    # Jeans slung low under it all, a wide belt, a bar towel through the belt and a ring of keys
    pelvis(B, "twill", denim, "2b4470", 1.10, 1.10); belt = lambda u, v: (lambda q: (q[0], np.broadcast_to(0.090 + 0.052 * v, u.shape), q[2]))(trunk(u * TURN, 0.090 + 0.052 * v - 0.10, 0.016)); B.add("hips", "leather", "3a2415", grid(belt, 110, 6, bend=lambda P, u, v: 0.003 * np.sin(v * PI), thick=0.011), wear=1.0)
    x = 0.160; B.add("hips", "steel", brass, slab((0.007, 0.034, 0.044), (x, 0.116, 0), soft=0.35), wear=1.0); B.add("hips", "steel", "8a6428", slab((0.007, 0.022, 0.030), (x + 0.004, 0.116, 0), soft=0.7), wear=1.0)
    def towel(u, v): q = trunk(1.62 + 0.55 * u, 0.0, 0.040 + 0.020 * np.sin(u * 9.0) * (0.35 + 0.65 * v) + 0.018 * v); return q[0], 0.150 - (0.30 + 0.03 * np.sin(u * 5)) * v, q[2]
    B.add("hips", "cotton", lambda p: np.where((np.abs(p[:, 1] + 0.085) < 0.010)[:, None] | (np.abs(p[:, 1] + 0.055) < 0.006)[:, None], rgb("b5382d"), rgb("e9e2d0")), grid(towel, 46, 40, False, thick=0.007), wear=0.4)
    q = trunk(-1.35, 0.0, 0.040); c = (float(q[0]), 0.055, float(q[2])); B.add("hips", "steel", "aab2ba", pipe([(c[0] + 0.024 * math.cos(t), c[1] + 0.024 * math.sin(t), c[2]) for t in np.linspace(0, TURN, 17)], 0.0035, 6), wear=0.6)
    for i, t in enumerate((-0.35, 0.0, 0.4)): B.add("hips", "steel", (brass, "aab2ba", brass)[i], pipe([(c[0] + 0.020 * t, c[1] - 0.022, c[2] - 0.004 * i), (c[0] + 0.080 * t, c[1] - 0.080, c[2] - 0.006 * i)], [0.0045, 0.0085], 6, 0.35, lambda p: V((0, 0, 1))), inked=False)

    def arm(j, s):
        shape = arm_shape(U, F, s, 1.12, 1.20); folds = [((0.08, -0.02, 0.03 * s), (-0.03, -0.14, 0.09 * s), 0.013, 0.011), ((0.04, 0.02, 0.09 * s), (0.08, -0.16, 0.05 * s), 0.013, 0.010), ((-0.09, -0.05, 0), (0.0, -0.18, -0.09 * s), 0.014, 0.011)]
        def hairy(p): c = np.tile(rgb(flesh), (len(p), 1)); m = (0.30 * step(-U - 0.02, -U - 0.10, p[:, 1]) * step(0.62, 0.75, noise(p * [170, 40, 170])))[:, None]; e = 0.35 * bump(p[:, 1], -U, 0.05)[:, None]; c = c * (1 - e) + rgb("c97b62") * e; return c * (1 - m) + rgb("6b4a35") * m
        B.add(j, "skin", hairy, grid(lambda u, v: shape(u * TURN, -0.12 - (U + F - 0.13) * v), 50, 74, bend=lambda P, u, v: 0.003 * bump(np.mod(u * TURN, TURN), 1.2 + 1.5 * v, 0.12) * np.sin(PI * v)), wear=0.1)
        B.add(j, "cotton", green, grid(lambda u, v: shape(u * TURN, 0.100 - 0.325 * v, (0.012 + 0.016 * v) * np.minimum(1, v / 0.07) - 0.004 * (v == 0)), 80, 60, bend=lambda P, u, v: creases(P, folds, 7 + s) * step(0.0, 0.2, v), thick=0.007), "s", wear=0.35)
        B.add(j, "cotton", cream, grid(lambda u, v: shape(u * TURN, -0.207 - 0.024 * v, 0.032 + 0.004 * np.sin(PI * v)), 60, 6, thick=0.006), wear=0.5)
        if s < 0:      # a big old watch on the left wrist
            y = -U - F + 0.075; B.add(j, "leather", "2c1b12", grid(lambda u, v: shape(u * TURN, y - 0.028 * v, 0.006), 40, 5, thick=0.006), wear=0.9); q = shape(np.array(-PI / 2), y - 0.014, 0.016); B.add(j, "steel", brass, slab((0.024, 0.024, 0.007), (float(q[0]), y - 0.014, float(q[2])), 0, 0.85, 5), wear=0.8); B.add(j, "eye", "f3ecd8", slab((0.018, 0.018, 0.007), (float(q[0]), y - 0.014, float(q[2]) - 0.003), 0, 0.85, 4), inked=False)
    B.both("arm", arm); B.both("fore", lambda j, s: fist(B, j, s, F, "skin", flesh, 1.32))
    B.both("leg", lambda j, s: jeans(B, j, s, T, S, 1.13, denim, "2b4470", 0.90, "8fa6c8"))
    B.both("shin", lambda j, s: trainer(B, j, s, S, "e6ddc9", "f3eee2", toe="d3c6ab", tongue="b9402f", gum="b9402f", k=1.16))

    # A dimpled glass tankard, full
    N = 10; dimple = lambda P, u, v: -0.006 * np.abs(np.sin(u * PI * N)) ** 0.7 * np.minimum(1, 6 * np.minimum(v, 1 - v))
    def ale(p): t = np.clip((p[:, 1] + 0.13) / 0.22, 0, 1)[:, None]; b = np.clip(noise(p * 95) * 3 - 2.1, 0, 1)[:, None] * 0.6; c = rgb("b8620f") * (1 - t) + rgb("f0a326") * t; return c * (1 - b) + rgb("ffdf90") * b
    mug = lambda y: curve(y, (-0.145, 0.074), (-0.10, 0.078), (0.10, 0.092), (0.155, 0.095)); cx = 0.125
    B.add("pint", "glass", ale, grid(lambda u, v: (cx + mug(-0.118 + 0.215 * v) * np.cos(u * TURN), -0.118 + 0.215 * v, mug(-0.118 + 0.215 * v) * np.sin(u * TURN)), 100, 24, ends=True, bend=dimple), wear=0.9)
    for y0, y1, fat in ((-0.150, -0.112, 0.006), (0.094, 0.112, 0.003)): B.add("pint", "glass", "cfe0e6", grid(lambda u, v: (cx + (mug(y0) + fat) * np.cos(u * TURN), y0 + (y1 - y0) * v, (mug(y0) + fat) * np.sin(u * TURN)), 48, 5, ends=True), wear=1.0)
    blobs = [heads.blob((cx, 0.128, 0), (0.090, 0.034, 0.090))] + [heads.blob((cx + 0.055 * math.cos(i * 1.26), 0.146 + 0.008 * math.sin(i * 2.4), 0.055 * math.sin(i * 1.26)), (0.040, 0.030, 0.040)) for i in range(5)] + [heads.blob((cx, 0.162, 0.01), (0.045, 0.026, 0.045)), heads.blob((cx + 0.075, 0.095, 0.050), (0.017, 0.042, 0.017)), heads.blob((cx + 0.010, 0.088, 0.093), (0.014, 0.034, 0.012))]
    B.add("pint", "cotton", "fff6df", heads.thin(heads.weld("x", blobs, 0.005, 3, 0), 4000), wear=0.2)
    B.add("pint", "glass", "cfe0e6", pipe([(cx - 0.082, 0.080, 0), (cx - 0.120, 0.082, 0), (cx - 0.142, 0.050, 0), (cx - 0.142, -0.020, 0), (cx - 0.125, -0.062, 0), (cx - 0.074, -0.072, 0)], 0.014, 10), wear=1.0)

    p = dict(heads.PEOPLE["cal"], iris="6f9099", adult=0.55, skin=flesh, rosy="c4604f", stubble="7d5a48", lip="a9564e", shadow=0.52, wide=1.02, long=0.022, face=(0.088, 0.156, 0.162, 0.162, 0.158), square=2.7, jaw_y=0.004, ears=0.95, eye=(0.160, 0.200, 0.070), eye_size=0.034, lid=0.42, lidcolour="cb8a70", nose=dict(len=1.12, wide=1.08, down=0.004), mouth=dict(wide=0.056, curve=0.010, tilt=0.008, lips=1.0, y=0.040))
    grown_head(B, p, "2c1a12", 0.0100, 0.240)
    old = heads.PEOPLE["cal"]["hair"]; B.add("head", "hair", None, heads.hair(dict(p, hair=dict(old, dark="22130b", light="5f3e28", cell=0.0044, smooth=1, faces=26000))), "", wear=0.8)
    B.finish("cal", places(0.10, (0.02, 0.86), (0.60, 0.285), U, F, 0.12, T, dict(belly=(0.10, 0.30, 0), pint=(0, 0.10 + 0.60 - U - F - 0.05, 0.39))))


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
