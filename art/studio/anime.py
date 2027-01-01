"""anime.py: redraws a friend's face the way animated fighting games do: smooth, nearly flat planes, a small clear nose, a thin
mouth and large clean eyes. The head keeps its own outline, and the same points move in the blink, the shout and the rest.
The face is handled unrolled: u runs round the head, z up, r outwards."""
import math, numpy as np
from mathutils import Vector as V
from mathutils.bvhtree import BVHTree
ss = lambda a, b, x: (lambda t: t * t * (3 - 2 * t))(np.clip((np.asarray(x, float) - a) / (b - a), 0, 1))
R0 = 0.085
class Face:
    def __init__(s, base, faces, eyeballs, eye, ears, style):
        s.st = style; s.eye = eye; n = len(base) if len(base) < 13380 else 13380; B = base[:n]; head = B[(B[:, 2] > eye - 0.02)]; s.cy = (head[:, 1].min() + head[:, 1].max()) / 2 - 0.010
        mid = B[(np.abs(B[:, 0]) < 0.006) & (B[:, 1] < s.cy - 0.05) & (B[:, 2] < eye - 0.06) & (B[:, 2] > eye - 0.16)]; s.chin = mid[mid[:, 1] < mid[:, 1].min() + 0.030][:, 2].min(); print("anime: eye %.3f chin %.3f" % (eye, s.chin))
        s.B = s.outline(base); B = s.B[:n]; E = s.outline(eyeballs); T = BVHTree.FromPolygons([V(q) for q in B], faces); k = len(B); both = np.concatenate([B, E[0]]) if isinstance(E, tuple) else B; s.T = T
        # which points are the outside of the face
        ET = BVHTree.FromPolygons([V(q) for q in E], s.st["eye_faces"]); s.out = np.zeros(len(base), bool); cyl = s.cyl(B)
        for i in np.where((B[:, 2] > s.chin - 0.03) & (np.abs(cyl[:, 0]) < R0 * 1.75))[0]:
            a = cyl[i, 0] / R0; d = V((math.sin(a), -math.cos(a), 0)); o = V(B[i]) + d * 0.12; h = T.ray_cast(o, -d, 0.3); e = ET.ray_cast(o, -d, 0.3)
            s.out[i] = h[0] is not None and h[3] > 0.12 - 0.0015 and (e[0] is None or e[3] > 0.12 - 0.002)
        # where the lids open, seen from straight in front of each place
        s.lids = {}
        for sd in (1, -1):
            c = E[E[:, 0] * sd > 0]; ec = (c.min(0) + c.max(0)) / 2; uc = s.cyl(ec[None])[0, 0]; up, lo = [], []
            for u in np.linspace(uc - 0.024, uc + 0.024, 97):
                a = u / R0; d = V((math.sin(a), -math.cos(a), 0)); seen = []
                for zz in np.linspace(ec[2] - 0.014, ec[2] + 0.014, 113):
                    o = V((d.x * 0.2, s.cy + d.y * 0.2, zz)); h = T.ray_cast(o, -d, 0.3); e = ET.ray_cast(o, -d, 0.3)
                    if e[0] is not None and (h[0] is None or e[3] < h[3]): seen.append(zz)
                if len(seen) > 2: up.append((u, max(seen))); lo.append((u, min(seen)))
            s.lids[sd] = (np.array(up), np.array(lo), uc, ec[2])
        up, lo, uc, zc = s.lids[1]; print("anime: eye opening %.1f x %.1f mm at u %.1f mm" % (np.ptp(up[:, 0]) * 1000, (up[:, 1] - lo[:, 1]).max() * 1000, uc * 1000))
        # nose tip and the line between the lips
        m = s.out[:n] & (np.abs(B[:, 0]) < 0.008) & (B[:, 2] < eye - 0.015) & (B[:, 2] > eye - 0.07); s.nz = B[:n][m][B[:n][m][:, 1].argmin()][2]; prof = []
        for zz in np.linspace(s.nz - 0.021, s.nz - 0.043, 120): h = T.ray_cast(V((0, s.cy - 0.2, zz)), V((0, 1, 0)), 0.3); prof.append((zz, h[0].y if h[0] else 0))
        prof = np.array(prof); q = prof[:, 1] - np.array([np.polyval(np.polyfit(prof[:, 0], prof[:, 1], 2), a) for a in prof[:, 0]]); s.mz = prof[q.argmax(), 0]; line = []
        for u in np.linspace(0, 0.027, 10):
            a = u / R0; d = V((math.sin(a), -math.cos(a), 0)); best = None; r = []
            for zz in np.linspace(s.mz - 0.009, s.mz + 0.009, 73): h = T.ray_cast(V((d.x * 0.2, s.cy + d.y * 0.2, zz)), -d, 0.3); r.append(h[3])
            r = np.array(r); r = r - np.linspace(r[0], r[-1], 73); line.append((u, np.linspace(s.mz - 0.009, s.mz + 0.009, 73)[r.argmax()]))
        s.mouth = np.array(line); s.mouth[:, 1] = np.polyval(np.polyfit(s.mouth[:, 0], s.mouth[:, 1], 2), s.mouth[:, 0]); print("anime: nose %.3f mouth %.3f" % (s.nz, s.mz))
        s.warp(); s.plane(cyl, n)
    def outline(s, P):
        """Shorter and narrower below the eyes, down to a neat chin; the neck takes up the difference."""
        P = np.array(P, float); z = P[:, 2]; L = s.eye - s.chin; t = (s.eye - z) / L; front = ss(s.cy + 0.055, s.cy + 0.005, P[:, 1]); neck = ss(s.chin - 0.115, s.chin - 0.004, z)
        sx = 1 - s.st.get("jaw", 0.15) * ss(-0.25, 1.08, t) * front * neck; up = s.st.get("short", 0.10) * L * np.clip(t, 0, 1) * neck * (1 - ss(0.55, 1.0, t) * (1 - ss(s.cy + 0.060, s.cy - 0.030, P[:, 1]))); q = P.copy(); q[:, 0] *= np.where(np.abs(P[:, 0]) < 0.14, sx, 1); q[:, 2] += np.where(np.abs(P[:, 0]) < 0.14, up, 0); return q
    def cyl(s, P): a = np.arctan2(P[:, 0], -(P[:, 1] - s.cy)); return np.stack([a * R0, P[:, 2], np.hypot(P[:, 0], P[:, 1] - s.cy)], 1)
    def back(s, C): a = C[:, 0] / R0; return np.stack([np.sin(a) * C[:, 2], s.cy - np.cos(a) * C[:, 2], C[:, 1]], 1)
    # ---- the drawing: eye and mouth lines in (u, z)
    def lid(s, t, which):
        """t from the inner corner (0) to the outer (1)."""
        S = s.st; w, h = S.get("eye_w", 0.038), S.get("eye_h", 0.0215); t = np.asarray(t, float); x = (t - 0.5) * w; tilt = S.get("eye_tilt", 0.0022) * (t - 0.35)
        if which == "up": y = h * 0.60 * np.sin(np.pi * np.clip(t, 0, 1) ** 0.80) ** 0.62
        else: y = -h * 0.40 * np.sin(np.pi * np.clip(t, 0, 1) ** 1.18) ** 0.80
        return np.stack([s.eu + x, s.ez + y + tilt], -1)
    def mouthline(s, t): w = s.st.get("mouth_w", 0.040); return np.stack([t * w / 2, s.mz2 + 0.0008 * np.abs(t) ** 2 + s.st.get("mouth_up", 0.0006) * np.abs(t) ** 3], -1)
    def warp(s):
        up, lo, uc, zc = s.lids[1]; u2, l2, uc2, _ = s.lids[-1]; s.eu = (abs(uc) + abs(uc2)) / 2 + s.st.get("eye_out", 0.001); s.ez = zc - s.st.get("eye_down", 0.004); c_ = s.eye - (s.eye - s.chin) * (1 - s.st.get("short", 0.10)); nz2_ = s.nz + s.st.get("nose_lift", 0.002); s.mz2 = nz2_ - (nz2_ - c_) * s.st.get("mouth_at", 0.43); A, Z = [], []
        t = np.linspace(0, 1, 13); a0, a1 = up[0, 0], up[-1, 0]
        for c, w in ((up, "up"), (lo, "lo")):
            src = np.stack([a0 + (a1 - a0) * t, np.interp(a0 + (a1 - a0) * t, c[:, 0], c[:, 1])], -1); dst = s.lid(t, w); k = slice(None) if w == "up" else slice(1, -1)
            for sd in (1, -1): A += list(src[k] * [sd, 1]); Z += list(dst[k] * [sd, 1])
        tt = np.linspace(0, 1, 8); src = np.stack([0.0255 * tt, np.interp(0.0255 * tt, s.mouth[:, 0], s.mouth[:, 1])], -1); dst = s.mouthline(tt)
        for sd in (1, -1): A += list(src[(0 if sd > 0 else 1):] * [sd, 1]); Z += list(dst[(0 if sd > 0 else 1):] * [sd, 1])
        nw = s.st.get("nose_w", 0.62); s.nz2 = s.nz + s.st.get("nose_lift", 0.002)
        for u, dz in ((0, 0), (0.016, -0.004), (-0.016, -0.004), (0.010, 0.006), (-0.010, 0.006), (0, -0.009)): A.append((u, s.nz + dz)); Z.append((u * nw, s.nz2 + dz * 0.8))
        for u in np.linspace(-0.13, 0.13, 14): A += [(u, s.eye + 0.052), (u, s.chin2 if False else s.B[:, 2].min() * 0 + s.eye - 0.135)]; Z += [A[-2], A[-1]]
        for zz in np.linspace(s.eye - 0.115, s.eye + 0.035, 8):
            for sd in (1, -1): A.append((sd * 0.088, zz)); Z.append((sd * 0.088, zz))
        c = (s.eye - (s.eye - s.chin) * (1 - s.st.get("short", 0.10))); [(A.append((u, c + 0.006)), Z.append((u, c + 0.006))) for u in (-0.03, -0.015, 0, 0.015, 0.03)]
        s.A = np.array(A); Z = np.array(Z); n = len(A); K = s.ker(s.A); Q = np.c_[np.ones(n), s.A / 0.1]; M = np.block([[K + np.eye(n) * 1e-5, Q], [Q.T, np.zeros((3, 3))]]); s.W = np.linalg.solve(M, np.r_[(Z - s.A), np.zeros((3, 2))])
    def ker(s, P): d2 = ((P[:, None] - s.A[None]) ** 2).sum(-1) / 0.01; return 0.5 * d2 * np.log(d2 + 1e-12)
    def flat(s, P):
        """Where a place on the old face lands on the new one."""
        d = s.ker(P) @ s.W[:-3] + np.c_[np.ones(len(P)), P / 0.1] @ s.W[-3:]; f = ss(0.088, 0.070, np.abs(P[:, 0])) * ss(s.eye + 0.052, s.eye + 0.036, P[:, 1]) * ss(s.eye - 0.135, s.eye - 0.112, P[:, 1]); return P + d * f[:, None]
    # ---- the surface: one smooth shell, then only the features an animated face keeps
    def plane(s, cyl, n):
        C = cyl[s.out[:n]]; u, zz = np.abs(C[:, 0]), C[:, 1]; up, lo, uc, zc = s.lids[1]; c = s.eye - (s.eye - s.chin) * (1 - s.st.get("short", 0.10)); s.c2 = c
        ok = (u < 0.118) & (zz > c + 0.004) & (zz < s.eye + 0.085) & ~((u < 0.021) & (zz > s.nz - 0.014) & (zz < s.eye + 0.016)) & ~(((u - uc) / 0.026) ** 2 + ((zz - zc) / 0.019) ** 2 < 1) & ~((u < 0.030) & (np.abs(zz - s.mz) < 0.014)); s.z0 = (c + s.eye + 0.05) / 2
        X = s.terms(C[ok][:, 0], zz[ok]); s.co = np.linalg.lstsq(np.r_[X, np.eye(X.shape[1]) * 0.02], np.r_[C[ok][:, 2], np.zeros(X.shape[1])], rcond=None)[0]; e = X @ s.co - C[ok][:, 2]; print("anime: shell on %d points, usual gap %.1f mm" % (ok.sum(), np.abs(e).mean() * 1000))
    def terms(s, u, z): a = (u / 0.1) ** 2; b = (z - s.z0) / 0.1; return np.stack([a ** i * b ** j for i in range(4) for j in range(5)], -1)
    def shell(s, u, z):
        S = s.st; u, z = np.asarray(u, float), np.asarray(z, float); r = s.terms(u, z) @ s.co; au = np.abs(u); g = lambda x, w: np.exp(-(x / w) ** 2)
        brow = s.ez + 0.021; r = r - 0.0052 * g(au - s.eu * 0.92, 0.021) * ss(brow + 0.003, brow - 0.009, z) * ss(s.ez - 0.024, s.ez - 0.004, z)      # the eyes sit under the brow
        r = r - 0.0008 * g(au - 0.030, 0.012) * g(z - (s.mz2 + 0.004), 0.018) - s.st.get('cheek', 0.0020) * g(au - 0.058, 0.026) * g(z - (s.mz2 + 0.006), 0.028)          # a slight hollow beside the mouth
        r = r + 0.0016 * g(au, 0.016) * g(z - (s.mz2 + 0.0025), 0.0045) + 0.0012 * g(au, 0.013) * g(z - (s.mz2 - 0.0035), 0.0035) - 0.0012 * g(au, 0.011) * g(z - (s.mz2 - 0.0078), 0.0030) + 0.0042 * g(au, 0.016) * g(z - (s.c2 + 0.011), 0.009)
        r = r - S.get('tuck', 0.0065) * ss(s.nz2 + 0.006, s.mz2, z) * g(au, 0.052)
        top_ = s.ez + 0.010; nt = s.nz2; H = S.get("nose_h", 0.0150); k = np.clip((top_ - z) / (top_ - nt), 0, None); rise = np.where(z > nt, H * (0.16 * ss(-0.35, 0.15, (top_ - z) / (top_ - nt)) + 0.84 * np.clip(k, 0, 1) ** 1.45), H * ss(nt - 0.0085, nt - 0.0008, z)); wide = 0.0056 + 0.0036 * np.clip(k, 0, 1) ** 1.6; side = np.exp(-(au / (wide * 1.15)) ** 2) * 0.80 + 0.20 * np.clip(1 - au / (wide * 1.7), 0, 1); return r + rise * side
    def weight(s, u, z): return ss(0.118, 0.082, np.abs(u)) * ss(s.c2 - 0.001, s.c2 + 0.012, z) * ss(s.eye + 0.085, s.eye + 0.055, z)
    def move(s, P, out, old=None):
        """Any points: those on the outside land on the new shell, those inside (mouth, sockets) stay behind it."""
        C = s.cyl(s.outline(P)); F = s.flat(C[:, :2]); w = s.weight(F[:, 0], F[:, 1]); w = np.where(np.abs(C[:, 0]) > 0.14, 0, w); r0 = s.shell(F[:, 0], F[:, 1]); lift = C[:, 2] - (s.base_r(C[:, 0], C[:, 1]) if old is None else old); inside = np.minimum(C[:, 2], r0 - 0.0045); r = np.where(out, C[:, 2] * (1 - w) + (r0 + (lift if old is not None else 0)) * w, C[:, 2] * (1 - w) + inside * w); deep = C[:, 2] < 0.03; r = np.where(deep, C[:, 2], r); F = np.where(deep[:, None], C[:, :2], F); return s.back(np.c_[F, r]), C[:, 2]
    def base_r(s, u, z): return 0 * u
    def at(s, P, off=0.0): return s.back(np.c_[P, s.shell(P[:, 0], P[:, 1]) + off])
# ---- closing the eyes: the upper lid slides down to the lower one
def close(F, P, out, c):
    """P: the new face's points. Returns how far each moves when the lids close by c (1 is shut)."""
    C = F.cyl(P); w = F.st.get("eye_w", 0.038); au = np.abs(C[:, 0]); t = (au - F.eu) / w + 0.5; tc = np.clip(t, 0, 1); up, lo = F.lid(tc, "up")[:, 1], F.lid(tc, "lo")[:, 1]; fade = ss(-0.10, 0.02, t) * ss(1.10, 0.98, t); mid = (up + lo) / 2; near = np.abs(C[:, 0]) < 0.11
    d = C[:, 2] > F.shell(C[:, 0], C[:, 1]) - 0.0075; drop = (up - lo + 0.0010) * c * ss(0.019, 0.0006, C[:, 1] - up) * (C[:, 1] > mid) * fade * near * d; z = C[:, 1] - drop; keep = C[:, 2] - F.shell(C[:, 0], C[:, 1]); q = F.back(np.c_[C[:, 0], z, F.shell(C[:, 0], z) + np.where(out, np.minimum(keep, 0.0004), keep)]); return np.where((drop > 1e-6)[:, None], q - P, 0)
# ---- the drawn parts
def strip(F, a, b, off, thick, n=2):
    """A raised stroke between two lines on the face: a and b are matching rows of (u, z)."""
    k = len(a); rows = [(a, off * 0.0), (a * 0.85 + b * 0.15, off + thick), (a * 0.5 + b * 0.5, off + thick * 1.25), (a * 0.15 + b * 0.85, off + thick), (b, off * 0.0)]; P = np.concatenate([F.at(r, o) for r, o in rows]); Q = []
    for j in range(len(rows) - 1):
        for i in range(k - 1): Q.append((j * k + i, j * k + i + 1, (j + 1) * k + i + 1, (j + 1) * k + i))
    return P, Q
def lash(F, side, close=0.0, low=False):
    t = np.linspace(-0.015, 1.0, 26); tc = np.clip(t, 0, 1); up, lo = F.lid(tc, "up"), F.lid(tc, "lo")
    if low:
        t = np.linspace(0.45, 1.0, 14); l = F.lid(t, "lo"); th = 0.0011 * np.sin(np.pi * np.clip((t - 0.43) / 0.62, 0, 1)) ** 0.8; a, b = l + np.c_[t * 0, th * 0.2], l - np.c_[t * 0, th]
    else:
        l = up * (1 - close) + (lo + [0, 0.0006]) * close; th = F.st.get("lash", 0.0031) * (0.30 + 0.70 * ss(0, 0.55, tc)) * (1 - 0.10 * close); wing = np.clip((tc - 0.80) / 0.20, 0, 1) ** 1.6; out = np.c_[wing * 0.0042, wing * 0.0016 * (1 - 1.6 * close)]; b = l - np.c_[t * 0, 0.0005 + 0 * t] + out; a = l + np.c_[t * 0, th * (1 - 0.82 * wing)] + out
    a, b = a * [side, 1], b * [side, 1]; P, Q = strip(F, a, b, 0.0003, 0.0007); return P, Q if side > 0 else [q[::-1] for q in Q]
def brow(F, side, lower=0.0, inner=0.0):
    S = F.st; t = np.linspace(0, 1, 22); w = S.get("brow_w", 0.040); u = F.eu - w * 0.52 + w * t; z = F.ez + S.get("brow_z", 0.0205) + 0.0052 * np.sin(np.pi * t ** 1.25 * 0.86) + S.get("brow_tilt", 0.001) * t - lower * 0.0055 * (1 - 0.65 * t) + inner * 0.006 * (1 - t) ** 1.5 - inner * 0.0015 * t; th = S.get("brow_t", 0.0050) * np.interp(t, [0, 0.10, 0.5, 0.8, 1], [0.55, 0.98, 0.92, 0.55, 0.05]); a = np.c_[u, z + th * 0.5] * [side, 1]; b = np.c_[u, z - th * 0.5] * [side, 1]; P, Q = strip(F, a, b, 0.0004, 0.0009); return P, Q if side > 0 else [q[::-1] for q in Q]
def eyepatch(F, side, n=22):
    S = F.st; w, h = S.get("eye_w", 0.038) * 1.30, S.get("eye_h", 0.0215) * 1.55; g = np.linspace(-0.5, 0.5, n); P, uv, Q = [], [], []
    for j in range(n):
        for i in range(n): u, z = F.eu + g[i] * w, F.ez + 0.0015 + g[j] * h; d = (g[i] * 2) ** 2 + (g[j] * 2) ** 2; P.append((u * side, z, -0.0030 - 0.0016 * d)); uv.append((0.5 + g[i] * side, 0.5 + g[j]))
    P = np.array(P); c = np.array([[F.eu * side, F.ez]]); r = F.terms(P[:, 0], P[:, 1]) @ F.co - 0.0052; X = F.back(np.c_[P[:, :2], r + P[:, 2]])
    for j in range(n - 1):
        for i in range(n - 1): q = (j * n + i, j * n + i + 1, (j + 1) * n + i + 1, (j + 1) * n + i); Q.append(q if side > 0 else q[::-1])
    return X, np.array(uv), Q
def eyepicture(S, size=1024):
    """The eye as painted: warm white, a large iris with a dark rim, lighter below, and one clear highlight."""
    w, h = S.get("eye_w", 0.038) * 1.30, S.get("eye_h", 0.0215) * 1.55; yy, xx = np.mgrid[0:size, 0:size] / size - 0.5; x, y = xx * w, yy * h - 0.0008; R = S.get("iris_r", 0.0098); d = np.hypot(x, y / 1.12); aa = 0.00022; s_ = lambda q: np.clip(q / aa + 0.5, 0, 1)[..., None]; im = np.ones((size, size, 3)) * np.array([0.88, 0.86, 0.84]); c0, c1, rim = [np.array(S[k]) for k in ("iris_top", "iris_low", "iris_rim")]
    v = np.clip((y / R + 0.9) / 1.6, 0, 1)[..., None]; v = v ** 0.85; col = c1 * (1 - v) + c0 * v; ray = 1 + 0.05 * np.sin(np.arctan2(y, x) * 34) * np.clip(d / R * 1.6 - 0.5, 0, 1); col = col * ray[..., None]; glow = np.exp(-((x / (R * 0.62)) ** 2 + ((y + R * 0.52) / (R * 0.34)) ** 2))[..., None]; col = col * (1 - 0.45 * glow) + np.minimum(1, c1 * 1.5) * 0.45 * glow; im = im * (1 - s_(R - d)) + col * s_(R - d); ring = s_(R - d) * s_(d - R * 0.86); im = im * (1 - ring * 0.85) + rim * ring * 0.85; pu = s_(R * 0.40 - d); im = im * (1 - pu) + np.array([0.03, 0.03, 0.04]) * pu
    top_ = np.clip((y - h * 0.10) / (h * 0.22), 0, 1)[..., None]; im = im * (1 - top_ * np.array([0.42, 0.40, 0.34]))
    for hx, hy, hr in ((0.34, 0.38, 0.25), (-0.36, -0.42, 0.11)): q = s_(R * hr - np.hypot(x - R * hx, y - R * hy)); im = im * (1 - q) + q
    return im
def moustache(F, side, n=18, m=7):
    """Two soft wings under the nose, thicker in the middle and drooping a little at the ends."""
    S = F.st; w = S.get("tache_w", 0.0235); P, Q = [], []
    for i in range(n):
        t = i / (n - 1); u = -0.0010 + w * t; c = F.mz2 + S.get("tache_z", 0.0102) - S.get("tache_droop", 0.0058) * t ** 2.2; h = S.get("tache_h", 0.0042) * (1 - 0.15 * (1 - t) ** 3) * max(0.0, 1 - t ** 3.2) ** 0.8 + 0.0002
        for j in range(m): v = 2 * j / (m - 1) - 1; z = c + h * v; P.append((u * side, z, 0.0004 + 0.0034 * (1 - v * v) ** 0.6 * (1 - 0.6 * t) + 0.0003 * math.sin(t * 46 + v)))
    P = np.array(P); X = F.back(np.c_[P[:, :2], F.shell(P[:, 0], P[:, 1]) + P[:, 2]])
    for i in range(n - 1):
        for j in range(m - 1): q = (i * m + j, (i + 1) * m + j, (i + 1) * m + j + 1, i * m + j + 1); Q.append(q if side > 0 else q[::-1])
    return X, Q
