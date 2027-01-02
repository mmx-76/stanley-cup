"""gameface.py: a person's own head, tidied the way polished fighting games do it. The real bones of the face stay: brow, nose, lips,
jaw and chin. Small bumps go, the eyes grow a little, the skin is painted clean, and lashes and brows are solid shapes.
This sits between the plain human head and anime.py, which redraws the face completely."""
import math, numpy as np
from mathutils import Vector as V
from mathutils.bvhtree import BVHTree
from mathutils.interpolate import poly_3d_calc
import gilet
ss = lambda a, b, x: (lambda t: t * t * (3 - 2 * t))(np.clip((np.asarray(x, float) - a) / (b - a), 0, 1))
NB = 13380
class Head:
    def __init__(s, base, faces, balls, eyes, ears, S):
        """balls: the eyeballs' points. eyes: the two eye centres. ears: which points are ears."""
        s.S, s.faces = S, faces; s.tri = [tuple(f[:3]) for f in faces] + [(f[0], f[2], f[3]) for f in faces if len(f) == 4]; s.eyes0 = [np.array(e) for e in eyes]; s.eye = eyes[0][2]; B = base[:NB]; mid = np.abs(B[:, 0]) < 0.008
        n = B[mid & (B[:, 2] < s.eye - 0.015) & (B[:, 2] > s.eye - 0.07)]; s.nose = n[n[:, 1].argmin()]; c = B[mid & (B[:, 2] < s.eye - 0.075) & (B[:, 2] > s.eye - 0.17)]; s.chin = c[c[:, 1] < c[:, 1].min() + 0.030][:, 2].min(); H = B[B[:, 2] > s.eye - 0.02]; s.cy = (H[:, 1].min() + H[:, 1].max()) / 2; s.front = {1 if e[0] > 0 else -1: balls[(balls[:, 0] > 0) == (e[0] > 0)][:, 1].min() for e in s.eyes0}
        # smooth planes: everything but the eyelids, the lips, the nostrils and the ears
        d = np.min([np.hypot(B[:, 0] - e[0], (B[:, 2] - e[2]) * 1.9) for e in s.eyes0], 0); lip = np.exp(-(B[:, 0] / 0.034) ** 4) * np.exp(-((B[:, 2] - (s.nose[2] - 0.033)) / 0.021) ** 4); nz = np.exp(-(B[:, 0] / 0.022) ** 4) * np.exp(-((B[:, 2] - s.nose[2] - 0.004) / 0.018) ** 4); w = ss(0.017, 0.028, d) * (1 - lip) * (1 - 0.85 * nz) * ss(s.chin - 0.06, s.chin - 0.02, B[:, 2]) * (np.abs(B[:, 0]) < 0.14); ear = np.zeros(NB); ear[ears] = 1; ear = gilet.smooth(np.repeat(ear[:, None], 3, 1), s.tri, 3)[:, 0]; w = w * (1 - np.clip(ear * 2, 0, 1))
        on = (B[:, 2] > s.chin - 0.07) & (np.abs(B[:, 0]) < 0.14); sm = gilet.smooth(B, s.tri, S.get("planes", 10), on); s.d = np.zeros_like(base); s.d[:NB] = (sm - B) * (w * S.get("plane", 0.8))[:, None]
    def warp(s, P):
        """Bigger eyes, and a slightly shorter, narrower lower face. Everything near the face goes through this."""
        P = np.array(P, float); q = P.copy(); S = s.S; k = S.get("eyes", 1.2) - 1
        for e in s.eyes0:
            sd = 1 if e[0] > 0 else -1; c = np.array([e[0] + sd * S.get("eye_apart", 0.0), s.front[sd], e[2]]); r = np.sqrt((P[:, 0] - e[0]) ** 2 + (P[:, 2] - e[2]) ** 2 + (0.6 * np.minimum(0, P[:, 1] - s.front[sd])) ** 2 + (0.5 * np.maximum(0, P[:, 1] - s.front[sd] - 0.03)) ** 2); w = (1 - ss(0.017, 0.044, r)) * (P[:, 0] * sd > -0.004); q += ((P - c) * [k, k * 0.8, k * S.get("eye_tall", 1.0)] + [sd * S.get("eye_apart", 0.0), 0, 0]) * w[:, None]
        L = s.eye - s.chin; t = (s.eye - 0.012 - P[:, 2]) / L; near = np.abs(P[:, 0]) < 0.14; neck = ss(s.chin - 0.10, s.chin - 0.004, P[:, 2]); fr = ss(s.cy + 0.055, s.cy, P[:, 1]); q[:, 0] *= np.where(near, 1 - S.get("jaw", 0.05) * ss(0.1, 1.0, t) * fr * neck, 1); q[:, 2] += np.where(near, S.get("short", 0.08) * L * np.clip(t, 0, 1) * neck, 0)
        c_ = S.get("chin_out", 0.0) * np.exp(-((P[:, 2] - s.chin - 0.012) / 0.020) ** 2) * np.exp(-(P[:, 0] / 0.024) ** 2) * (P[:, 1] < s.cy); q[:, 1] -= c_; n_ = np.exp(-(P[:, 0] / 0.020) ** 2) * np.exp(-((P[:, 2] - s.nose[2]) / 0.016) ** 2) * (P[:, 1] < s.cy - 0.04); q[:, 0] *= 1 - S.get("nose_slim", 0.12) * n_; nb = np.exp(-(P[:, 0] / 0.024) ** 4) * ss(s.nose[2] - 0.020, s.nose[2] - 0.006, P[:, 2]) * ss(s.eye + 0.004, s.nose[2] + 0.012, P[:, 2]) * ss(s.cy, s.cy - 0.04, P[:, 1]); q[:, 1] -= nb * S.get("nose_small", 0.10) * np.minimum(0, P[:, 1] - (s.nose[1] + 0.030)); q[:, 2] += nb * S.get("nose_up", 0.0025); return q
    def shut(s, B, d, ball, ballf):
        """How strongly the closing move must be played before no eyeball shows."""
        ET = BVHTree.FromPolygons([V(v) for v in ball], ballf)
        for k in np.arange(0.9, 2.0, 0.1):
            T = BVHTree.FromPolygons([V(v) for v in (B + d * k)[:NB]], s.faces); n = 0
            for e in s.eyes0:
                for x in np.linspace(-0.015, 0.015, 25):
                    for z in np.linspace(-0.012, 0.012, 33): o = V((e[0] + x, -0.5, e[2] + z)); a, b = T.ray_cast(o, V((0, 1, 0)), 0.8), ET.ray_cast(o, V((0, 1, 0)), 0.8); n += b[0] is not None and (a[0] is None or b[3] < a[3])
            if n == 0: break
        print("gameface: eyes shut at %.1f (%d still showing)" % (k, n)); return k
    def settle(s, base, balls):
        """Called once the face has its final shape."""
        s.B = base[:NB]; s.T = BVHTree.FromPolygons([V(v) for v in s.B], s.faces); s.E = balls[0]; s.ET = BVHTree.FromPolygons([V(v) for v in balls[0]], balls[1]); s.c = {}
        for sd in (1, -1): q = s.E[s.E[:, 0] * sd > 0]; s.c[sd] = (q.min(0) + q.max(0)) / 2; s.rad = np.ptp(q[:, 0]) / 2
        s.lids = {}
        for sd in (1, -1):
            c = s.c[sd]; L = []
            for x in np.linspace(c[0] - 0.024, c[0] + 0.024, 121):
                see = []
                for z in np.linspace(c[2] - 0.016, c[2] + 0.016, 129):
                    o = V((x, c[1] - 0.15, z)); a, b = s.T.ray_cast(o, V((0, 1, 0)), 0.3), s.ET.ray_cast(o, V((0, 1, 0)), 0.3)
                    if b[0] is not None and (a[0] is None or b[3] < a[3]): see.append(z)
                if len(see) > 2: L.append((x * sd, max(see), min(see)))
            L = np.array(sorted(L)); s.lids[sd] = L; print("gameface: eye %d opening %.1f x %.1f mm, ball radius %.1f" % (sd, np.ptp(L[:, 0]) * 1000, (L[:, 1] - L[:, 2]).max() * 1000, s.rad * 1000))
    def on(s, x, z):
        h = s.T.ray_cast(V((x, s.cy - 0.25, z)), V((0, 1, 0)), 0.4); return None if h[0] is None else (np.array(h[0]), np.array(h[1]), h[2])
    def strip(s, sd, rows, lifts):
        """Lines of (x, z), one under the other, laid on the skin; remembers which skin each point sits on."""
        k = len(rows[0]); P, H = [], []
        for r, l in zip(rows, lifts):
            for i, (x, z) in enumerate(r):
                h = s.on(x * sd, z); l_ = l[i] if np.ndim(l) else l; P.append(h[0] + np.array([0.15 * sd * 0, -1, 0]) * l_); f = s.faces[h[2]]; H.append((f, np.array(poly_3d_calc([V(s.B[v]) for v in f], V(h[0])))))
        Q = [(j * k + i, j * k + i + 1, (j + 1) * k + i + 1, (j + 1) * k + i) for j in range(len(rows) - 1) for i in range(k - 1)]; return np.array(P), (Q if sd > 0 else [q[::-1] for q in Q]), H
    def follow(s, H, d): return np.array([(d[list(f)] * w[:, None]).sum(0) for f, w in H])
    def lash(s, sd, low=False, closed=False):
        L = s.lids[sd]; x0, x1 = L[0, 0], L[-1, 0]; w = x1 - x0; S = s.S; t = np.linspace(0.02 if not low else 0.42, 1.0, 30 if not low else 16); x = x0 + w * t; n = 9; f = lambda c: np.convolve(np.pad(np.interp(x, L[:, 0], L[:, c]), n // 2, mode="edge"), np.ones(n) / n, "valid") * 0.5 + np.interp(x, L[:, 0], L[:, c]) * 0.5
        if low: z = f(2); th = S.get("lash", 0.0022) * 0.38 * np.sin(np.pi * np.clip((t - 0.40) / 0.70, 0, 1)); return s.strip(sd, [np.c_[x, z + 0.0002], np.c_[x, z - th]], [0.0012, 0.0007])
        z = f(2) + 0.0010 if closed else f(1); th = S.get("lash", 0.0032) * (0.35 + 0.65 * ss(0.0, 0.5, t)); wing = np.clip((t - 0.78) / 0.22, 0, 1) ** 1.5; x2 = x + wing * 0.0030; z2 = z + wing * 0.0006; th = th * (1 - 0.75 * wing); return s.strip(sd, [np.c_[x2, z2 - 0.0005], np.c_[x2, z2 + th * 0.45], np.c_[x2, z2 + th]], [0.0024, 0.0026, 0.0010])
    def brow(s, sd, bx, bz):
        """bx, bz: the line of this person's own brow."""
        S = s.S; t = np.linspace(0, 1, 26); lo, hi = bx[0], bx[-1]; m = (lo + hi) / 2; w = (hi - lo) * S.get("brow_long", 1.0); x = m - w / 2 + w * t; z = np.polyval(np.polyfit(bx, bz, 2), np.clip(x, lo, hi)); z = z.mean() + (z - z.mean()) * S.get("brow_arch", 0.55) + S.get("brow_up", 0.0) + S.get("brow_tilt", 0.0) * (t - 0.3); th = S.get("brow", 0.0070) * np.interp(t, [0, 0.07, 0.45, 0.75, 1], [0.50, 0.92, 1.0, 0.66, 0.06]); v = np.linspace(-0.5, 0.5, 5); z = z + th * 0.12 * np.sin(t * 9); return s.strip(sd, [np.c_[x + k * 0.0022, z - th * k] for k in v], [0.0002, 0.0013, 0.0017, 0.0013, 0.0002])
    def inside(s, B):
        """The inside of the mouth and the nostrils: points whose own outward ray meets the face again."""
        N = gilet.normals(B, s.tri); r = np.zeros(NB)
        for i in np.where((np.abs(B[:, 0]) < 0.045) & (B[:, 2] < s.nz - 0.002) & (B[:, 2] > s.nz - 0.075) & (B[:, 1] < s.cy))[0]:
            a = s.T.ray_cast(V(B[i] + N[i] * 0.0006), V(N[i]), 0.05); f = s.T.ray_cast(V((B[i][0], s.cy - 0.25, B[i][2])), V((0, 1, 0)), 0.4); r[i] = a[0] is not None and f[0] is not None and f[0].y < B[i][1] - 0.0022
        return r
def paint(h, S, tex, hit, X, Y, Z, lipm, inn, edge, srgb, ear):
    """Clean skin: one tone with a trace of the real one, warm cheeks, nose and ears, soft lips."""
    b = lambda q, a, w: np.exp(-((q - a) / w) ** 2); ax = np.abs(X); fr = np.clip((-(Y - h.cy) - 0.02) / 0.05, 0, 1) * hit; flat = srgb(np.array(S["skin"])); hand = np.clip((ax - 0.45) / 0.05, 0, 1)[..., None]; hm = tex[hit & (ax > 0.5)].mean(0); fm = tex[hit & (ax < 0.07) & (Z > h.nz - 0.06) & (Z < h.eye + 0.05)].mean(0); real = tex / (hm * hand + fm * (1 - hand)); k = S.get("real", 0.22) * (1 - hand) + 0.45 * hand; t = flat * (1 + (np.clip(real, 0.4, 1.5) - 1) * k); ez = h.c[1][2]; ex = h.c[1][0]
    warm = 0.34 * b(ax, 0.046, 0.022) * b(Z, h.nz + 0.006, 0.016) * fr + 0.24 * b(ax, 0, 0.012) * b(Z, h.nz - 0.001, 0.010) * fr + 0.30 * ear + 0.26 * b(ax, ex, 0.020) * ss(ez + 0.020, ez + 0.007, Z) * ss(ez - 0.002, ez + 0.006, Z) * fr + 0.16 * b(ax, ex, 0.017) * b(Z, ez - 0.012, 0.006) * fr + 0.30 * np.clip((Z - h.eye - edge + 0.024) / 0.028, 0, 1) * fr + 0.20 * b(ax, 0, 0.011) * b(Z, h.nz - 0.010, 0.004) * fr
    t = t * (1 - np.clip(warm, 0, 0.8)[..., None] * np.array([0.10, 0.40, 0.42])); lc = np.array(S.get("lips", (0.93, 0.74, 0.74))); t = t * (1 - lipm[..., None] * (1 - lc)); return t * (1 - inn[..., None]) + np.array(S.get("in", (0.34, 0.11, 0.11))) * inn[..., None]
def ball(h, S, im, hit, P, lids=True):
    """The eye, painted on the real eyeball: off-white, a clear iris with a dark rim, lit from below, one highlight."""
    c0, c1, rim = [np.array(S[k]) for k in ("iris_top", "iris_low", "iris_rim")]; out = im.copy()
    for sd in (1, -1):
        m = hit & (P[..., 0] * sd > 0); c = h.c[sd]; L = h.lids[sd]; zm = (L[:, 1].max() + L[:, 2].min()) / 2 + S.get("look_up", 0.0006); xm = (L[0, 0] + L[-1, 0]) / 2 * sd; x = P[..., 0] - (c[0] * 0.5 + xm * 0.5); y = P[..., 2] - zm; R = S.get("iris", 0.0078); d = np.hypot(x, y); f = m & (P[..., 1] < c[1]); aa = 0.00018; q = lambda a: np.clip(a / aa + 0.5, 0, 1)[..., None]; w = np.ones(im.shape[:2] + (3,)) * np.array([0.96, 0.95, 0.935]); far = np.clip(np.abs(x) / 0.016, 0, 1)[..., None] ** 2; w = w * (1 - 0.14 * far)
        v = np.clip((y / R + 0.85) / 1.5, 0, 1)[..., None]; col = c1 * (1 - v) + c0 * v; col = col * (1 + 0.06 * np.sin(np.arctan2(y, x) * 30) * np.clip(d / R * 1.6 - 0.5, 0, 1))[..., None]; g = q(R - d); w = w * (1 - g) + col * g; r = g * q(d - R * 0.84); w = w * (1 - 0.8 * r) + rim * 0.8 * r; p = q(R * 0.40 - d); w = w * (1 - p) + 0.025 * p; top = np.interp(P[..., 0] * sd, L[:, 0], L[:, 1]); sh = np.clip(1 - (top - P[..., 2]) / 0.0040, 0, 1)[..., None]; w = w * (1 - 0.55 * sh); hl = q(R * 0.23 - np.hypot(x - R * 0.34, y - R * 0.36)); w = w * (1 - hl) + hl; hl = 0.5 * q(R * 0.10 - np.hypot(x + R * 0.36, y + R * 0.42)); w = w * (1 - hl) + hl; out[f, :3] = w[f]; b = m & ~f; out[b, :3] = 0.85
    return out
def tache(h, S, sd, lip, n=20, m=8):
    """Half a moustache between nose and lip (lip: height of the upper lip's top edge): thick in the middle, tapering over the corner of the mouth."""
    base = h.nz - 0.0080; w = S.get("tache_w", 0.027); P, H = [], []; t = np.linspace(0, 1, n); c = (base * 0.42 + lip * 0.58) - S.get("tache_droop", 0.0050) * t ** 2.0; hh = np.clip((base - lip) * 0.55 + 0.0008, 0.0036, 0.0046) * (1 - t ** 3) ** 0.8 * (1 - 0.25 * (1 - t) ** 4) + 0.0002
    rows = [np.c_[w * t, c + hh * v] for v in np.linspace(1, -1, m)]; lifts = [0.0002 + 0.0030 * (1 - v * v) ** 0.6 * (1 - 0.55 * t) + 0.00035 * np.sin(t * 60 + 2 * v) * (1 - v * v) for v in np.linspace(1, -1, m)]; return h.strip(sd, rows, lifts)
