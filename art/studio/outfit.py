"""outfit.py: clothes for everyone who is not Tom: tees with trims, a puffer coat, jeans and linen trousers, trainers, a cap, a
chain, a belt and a pint. Everything is cut from, or measured on, the person's own body, so it fits any build."""
from mh import *; import cloth, gilet
from mathutils import Vector as V, noise; from mathutils.bvhtree import BVHTree; from mathutils.kdtree import KDTree
SS = lambda a, b, x: (lambda t: t * t * (3 - 2 * t))(np.clip((np.asarray(x, float) - a) / (b - a), 0, 1))
unit = lambda v: v / np.maximum(1e-9, np.linalg.norm(v, axis=-1, keepdims=True))
def one(v): return np.repeat(np.asarray(v, float)[:, None], 3, 1)
def cut_cloth(x, keep, bones, levels):
    """Part of a garment as welded triangles, split finer, with one weight per bone."""
    me = x.data; old = [g.name for g in x.vertex_groups]; names = list(bones); at_ = {n: i for i, n in enumerate(names)}; co = [np.array(v) for v in coords(x)]; W = np.zeros((len(co), len(names)))
    for v in me.vertices:
        for g in v.groups:
            if old[g.group] in at_: W[v.index, at_[old[g.group]]] = g.weight
    W = list(W); weld = {}; same = [weld.setdefault(tuple(np.round(c, 5)), i) for i, c in enumerate(co)]; tri = []
    for p in me.polygons:
        if keep[p.index]: v = [same[i] for i in p.vertices]; tri += [(v[0], v[i], v[i + 1]) for i in range(1, len(v) - 1)]
    for _ in range(levels):
        ed, new = {}, []
        def mid(a, b):
            k = (min(a, b), max(a, b))
            if k not in ed: ed[k] = len(co); co.append((co[a] + co[b]) / 2); W.append((W[a] + W[b]) / 2)
            return ed[k]
        for a, b, c in tri: q, r, s = mid(a, b), mid(b, c), mid(c, a); new += [(a, q, s), (q, b, r), (s, r, c), (q, r, s)]
        tri = new
    used = sorted({i for t in tri for i in t}); at = {v: i for i, v in enumerate(used)}; W = np.array(W)[used]; return np.array(co)[used], [tuple(at[i] for i in t) for t in tri], W / np.maximum(W.sum(1, keepdims=True), 1e-9), names
class Piece:
    """A growing mesh with colours and weights."""
    def __init__(s, names): s.names, s.P, s.F, s.W, s.C, s.n = names, [], [], [], [], 0
    def add(s, P, F, W, C):
        P = np.asarray(P, float); W = np.asarray(W, float); W = np.tile(W, (len(P), 1)) if W.ndim == 1 else W; C = np.asarray(C, float); C = np.tile(C, (len(P), 1)) if C.ndim == 1 else C
        s.P.append(P); s.W.append(W); s.C.append(C); s.F += [tuple(int(i) + s.n for i in f) for f in F]; s.n += len(P)
    def done(s, E, name, rough=0.8):
        W = np.concatenate(s.W); x = E["plain"](name, np.concatenate(s.P), s.F, None, {n: (np.where(W[:, i] > 1e-3)[0], W[:, i][W[:, i] > 1e-3]) for i, n in enumerate(s.names) if W[:, i].max() > 1e-3}); a = x.data.color_attributes.new("Col", "FLOAT_COLOR", "POINT"); C = np.concatenate(s.C); a.data.foreach_set("color", np.c_[C, np.ones(len(C))].astype(np.float32).ravel()); E["dress"](x, E["material"](name, vertex=True, rough=rough)); return x
def rope(p, N, W, wide, thick, closed=True, sides=8, shift=0.0, sq=0.7, lift=0.0):
    """A band along a line of points lying on cloth: wide across the line, thick away from it. shift moves it sideways."""
    p, N = np.asarray(p, float), unit(np.asarray(N, float)); k = len(p); d = unit(np.roll(p, -1, 0) - np.roll(p, 1, 0)) if closed else unit(np.gradient(p, axis=0)); u = unit(N - d * (N * d).sum(1, keepdims=True)); v = np.cross(d, u); P, F, WW = [], [], []
    for i in range(k):
        for j in range(sides): g = 2 * np.pi * j / sides; c, s_ = np.cos(g), np.sin(g); P.append(p[i] + v[i] * (shift + np.sign(c) * abs(c) ** sq * wide / 2) + u[i] * (lift + np.sign(s_) * abs(s_) ** sq * thick / 2)); WW.append(W[i])
    for i in range(k if closed else k - 1):
        for j in range(sides): a, b = i * sides, ((i + 1) % k) * sides; F.append((a + j, a + (j + 1) % sides, b + (j + 1) % sides, b + j))
    if not closed: F += [tuple(range(sides)), tuple(reversed(range((k - 1) * sides, k * sides)))]
    return np.array(P), F, np.array(WW)
def even(p, n, closed=True):
    """The same line with evenly spaced points."""
    q = np.r_[p, p[:1]] if closed else np.asarray(p); s = np.r_[0, np.cumsum(np.linalg.norm(np.diff(q, axis=0), axis=1))]; t = np.linspace(0, s[-1], n + 1)[:-1] if closed else np.linspace(0, s[-1], n); return np.stack([np.interp(t, s, q[:, k]) for k in range(q.shape[1])], 1)
def ring(co, N, W, l, n, it=3):
    q = even(np.c_[co[l], N[l], W[l]], n)
    for _ in range(it): q = (np.roll(q, 1, 0) + 2 * q + np.roll(q, -1, 0)) / 4
    return q[:, :3], unit(q[:, 3:6]), q[:, 6:]
def sort_rims(co, tri):
    """neck, hem, and the two sleeve ends."""
    R = sorted(gilet.rims(co, tri), key=len, reverse=True)[:4]; c = [co[l].mean(0) for l in R]; side = sorted(range(len(R)), key=lambda i: -abs(c[i][0])); out = {}
    for i in side[:2]: out["l" if c[i][0] > 0 else "r"] = R[i]
    mid = sorted(side[2:], key=lambda i: c[i][2]); out["hem"], out["neck"] = R[mid[0]], R[mid[-1]]; return out
def near(co, N, W):
    t = KDTree(len(co)); [t.insert(V(c), i) for i, c in enumerate(co)]; t.balance()
    def f(p): q = t.find_n(V(p), 4); w = np.array([1 / (h[2] + 1e-4) for h in q]); w /= w.sum(); i = [h[1] for h in q]; return (co[i] * w[:, None]).sum(0), unit((N[i] * w[:, None]).sum(0)), (W[i] * w[:, None]).sum(0)
    return f
def folds(co, N, hip, neck, k):
    """Soft creases: across the waist, and fanning from the armpits."""
    d = np.zeros(len(co))
    for i, c in enumerate(co):
        z = (c[2] - hip) / (neck[2] - hip); s = 1 if c[0] > 0 else -1; arm = np.hypot(abs(c[0]) - 0.17, c[2] - (neck[2] - 0.16)); a = noise.noise(V((c[0] * 5, c[1] * 5, c[2] * 24 + 3 * c[0] * s))); b = noise.noise(V((abs(c[0]) * 16 - c[2] * 22, c[1] * 7, s * 3.0)))
        d[i] = k * ((1 - abs(a) * 2.4) * max(0, 1 - abs(z - 0.10) / 0.45) + (1 - abs(b) * 2.4) * np.exp(-(arm / 0.11) ** 2) * 0.9)
    return co + N * d[:, None]
def gilet_near_hem(co, tri, far):
    """Points close to the bottom edge, and how much each should follow the body."""
    R = sort_rims(co, tri)["hem"]; t = KDTree(len(R)); [t.insert(V(co[i]), i) for i in R]; t.balance(); return [(i, float(1 - SS(0.0, far, d))) for i, c in enumerate(co) for d in [t.find(V(c))[2]] if d < far]
def calm_belly(E, names, lo, it):
    """The belly bends softly and follows the trunk, not the legs, so that skin and shirt move as one. Changes the body, returns its weights."""
    o = E["o"]; NB = 13380; co = E["base"][:NB]; at = {o.vertex_groups[n].index: i for i, n in enumerate(names) if n in o.vertex_groups}; W = np.zeros((NB, len(names)))
    for v in o.data.vertices[:NB]:
        for g in v.groups:
            if g.group in at: W[v.index, at[g.group]] = g.weight
    W /= np.maximum(W.sum(1, keepdims=True), 1e-9); arm = sum(W[:, i] for i, n in enumerate(names) if n.startswith(("upperarm", "lowerarm", "hand", "clavicle"))); R = W.copy(); pel = names.index("pelvis"); up = one(SS(lo - 0.045, lo + 0.02, co[:, 2]))[:, :1]; tr = [tuple(f[:3]) for f in E["bodyf"]] + [(f[0], f[2], f[3]) for f in E["bodyf"] if len(f) == 4]
    for i, n in enumerate(names):
        if n.startswith(("thigh", "calf")): d = R[:, i] * up[:, 0]; R[:, pel] += d; R[:, i] -= d
    zone = (co[:, 2] > lo - 0.045) & (co[:, 2] < lo + 0.34) & (arm < 0.05); R = gilet.smooth(R, tr, it, zone); R /= np.maximum(R.sum(1, keepdims=True), 1e-9)
    ball = E["P"]["outfit"].get("ball")
    if ball:      # the belly itself moves as one solid ball, so it stays round however the back bends
        z_ = (co[:, 2] - lo) ; cy = E["B3"]["spine_01"][0][1]; m = SS(cy + 0.03, cy - 0.07, co[:, 1]) * SS(-0.06, 0.0, z_) * SS(ball[1], ball[1] - 0.24, z_) * (arm < 0.05) * (np.abs(co[:, 0]) < 0.34); fix = np.zeros(len(names)); fix[[names.index(q) for q in ("pelvis", "spine_01", "spine_02")]] = ball[0]; m = gilet.smooth(one(m), tr, 8)[:, :1]; R = R * (1 - m) + fix * m
    ch = np.where(np.abs(R - W).max(1) > 1e-4)[0]
    for i, n in enumerate(names):
        if n not in o.vertex_groups: continue
        g = o.vertex_groups[n]
        for v in ch:
            if R[v, i] > 1e-4: g.add([int(v)], float(R[v, i]), "REPLACE")
            elif W[v, i] > 0: g.remove([int(v)])
    return R
def tee(E, S, P):
    """A T-shirt: body colour, and trims at the neck, sleeves and hem."""
    C, kind, B3 = E["C"], E["kind"], E["B3"]; co, tri, W, names = cut_cloth(C, kind == 0, E["bones"], 2); neck = B3["neck_01"][0]; cy = co[:, 1].mean(); hipz = co[:, 2].min()
    if "hem" in S: top = S["hem"]; y = (co[:, 1] - cy) / np.ptp(co[:, 1]) * 2; co, tri, W = gilet.clip(co, tri, W, co[:, 2] - (hipz + top[0] + top[1] * np.clip(-y, -1, 1)))
    rim = np.zeros(len(co), bool); rim[[i for e in gilet.edges(tri) for i in e]] = True; co = gilet.smooth(co, tri, S.get("smooth", 8), ~rim); N = unit(gilet.smooth(gilet.normals(co, tri), tri, 2)); co = co + N * S.get("loose", 0.003); co = folds(co, N, hipz, neck, S.get("folds", 0.0022))
    if "hug" in S:      # the hem rests on the body instead of standing off it
        for i in gilet_near_hem(co, tri, S["hug"]):
            h = E["skin_t"].find_nearest(V(co[i[0]])); c = np.array(h[0]) + np.array(h[1]) * 0.008
            if h[3] > 0.008: co[i[0]] += (c - co[i[0]]) * i[1]
        co = gilet.smooth(co, tri, 3, ~rim); hem = sort_rims(co, tri)["hem"]; p = co[hem]
        for _ in range(60): p = (np.roll(p, 1, 0) + 2 * p + np.roll(p, -1, 0)) / 4
        co[hem] = p; co = gilet.smooth(co, tri, 12, ~rim & (co[:, 2] < p[:, 2].max() + 0.05)); SK, n_ = E["base"][:13380], E["vn0"]; f = near(SK, n_, calm_belly(E, names, co[hem][:, 2].mean(), S.get("calm", 140))); k = 1 - SS(*((0.30, 0.42) if E["P"]["outfit"].get("ball") else (0.16, 0.30)), co[:, 2] - co[hem][:, 2].mean()); W = W.copy()
        for i in np.where(k > 0)[0]: W[i] = W[i] * (1 - k[i]) + f(co[i])[2] * k[i]
        W /= W.sum(1, keepdims=True)
    N = gilet.normals(co, tri); col = np.array(S["colour"]); P.names = names; lum = 1 - 0.10 * np.clip([noise.noise(V(c * 9)) for c in co], -1, 1); P.add(co, tri, W, col * lum[:, None]); R = sort_rims(co, tri); tr = S["trim"]
    for r, (w, t, n, sh) in dict(neck=(0.021, 0.0100, 72, 0.0025), hem=(S.get("hemband", 0.016), S.get("hemthick", 0.006), 110, S.get("hemlift", 0)), l=(0.022, 0.0075, 40, 0), r=(0.022, 0.0075, 40, 0)).items():
        p, q, w_ = ring(co, N, W, R[r], n, 3 if r == "hem" and "hug" in S else 12)
        P.add(*rope(p, q, w_, w, t, lift=sh), col * 0.85 if r == "hem" and not S.get("hemtrim", True) else np.array(tr))
    return co, tri, W, N, R, names
def puffer(E, S, P):
    """A quilted coat: fat rolls round the body and along the sleeves, a tall collar, a zip and dark elastic."""
    C, kind, B3 = E["C"], E["kind"], E["B3"]; co, tri, W, names = cut_cloth(C, kind == 0, E["bones"], S.get("fine", 2)); neck = B3["neck_01"][0]; cy = co[:, 1].mean(); A = W[:, [i for i, n in enumerate(names) if n.startswith(("upperarm", "lowerarm", "hand"))]].sum(1); A = gilet.smooth(one(A), tri, 3)[:, 0]
    t = np.zeros(len(co))
    for s in "lr": a, b = B3["upperarm_" + s][0], B3["lowerarm_" + s][1]; d = b - a; L = np.linalg.norm(d); m = (co[:, 0] > 0) == (s == "l"); t[m] = ((co - a) @ d / L)[m]
    L = np.linalg.norm(B3["upperarm_l"][0] - B3["lowerarm_l"][0]) + np.linalg.norm(B3["lowerarm_l"][0] - B3["lowerarm_l"][1]); W = np.c_[W, A, t]; co, tri, W = gilet.clip(co, tri, W, np.where(W[:, -2] > 0.5, L - 0.030 - W[:, -1], 1)); co, tri, W = gilet.clip(co, tri, W, np.linalg.norm((co - neck) * [1, 1, 0.9], axis=1) - S.get("neck", 0.088)); hip = co[:, 2].min() + S.get("hem", 0.0); co, tri, W = gilet.clip(co, tri, W, co[:, 2] - hip); A, t, W = W[:, -2], W[:, -1], W[:, :-2]
    par = list(range(len(co)))
    def root(i):
        while par[i] != i: par[i] = par[par[i]]; i = par[i]
        return i
    for q in tri: a = root(q[0]); par[root(q[1])] = a; par[root(q[2])] = root(a)
    r = np.array([root(i) for i in range(len(co))]); big = r == np.bincount(r).argmax(); ok = np.where(big)[0]; at = -np.ones(len(co), int); at[ok] = np.arange(len(ok)); tri = [tuple(at[list(q)]) for q in tri if big[q[0]]]; co, W, A, t = co[ok], W[ok], A[ok], t[ok]
    rim = np.zeros(len(co), bool); rim[[i for e in gilet.edges(tri) for i in e]] = True; flat = gilet.smooth(co, tri, 45, ~rim); N = unit(gilet.smooth(gilet.normals(flat, tri), tri, 4)); raw = np.clip(((co - flat) * N).sum(1), 0, 0.04); gap = raw.copy()
    for _ in range(4): gap = np.maximum(gilet.smooth(one(gap), tri, 4)[:, 0], raw)
    far = np.ones(len(co)); far[rim] = 0; far = gilet.smooth(one(far), tri, 3)[:, 0]; seam = np.clip(np.abs(A - 0.5) / 0.42, 0, 1) ** 0.6; zz = np.where(A > 0.5, t / S.get("roll_arm", 0.066), (flat[:, 2] - hip) / S.get("roll", 0.072)); puff = np.abs(np.sin(np.pi * zz)) ** 0.5; crinkle = np.array([noise.noise(V((c[0] * 42, c[1] * 42, c[2] * 16))) for c in flat]); amp = puff * seam * far; co = flat + N * (gap + S.get("fat", 0.010) + S.get("puff", 0.019) * amp + 0.0022 * crinkle * (1 - amp) * far)[:, None]; N = gilet.normals(co, tri); col = np.array(S["colour"]); P.names = names; dark = np.array(S["dark"]); ra_, rb_ = S.get("roll_arm", 0.066), S.get("roll", 0.072); split = round((neck[2] - S.get("yoke", 0.20) - hip) / rb_) * rb_ + hip; yoke = np.where(A > 0.5, t < ra_ * S.get("yoke_arm", 1), flat[:, 2] > split) if "yoke" in S else np.zeros(len(co), bool)
    P.add(co, tri, W, np.where(yoke[:, None], dark * 1.25, col) * (0.45 + 0.55 * np.clip(amp * 1.5, 0, 1))[:, None]); R = sort_rims(co, tri)
    for r, (w, th, n) in dict(hem=(0.042, 0.016, 110), l=(0.040, 0.016, 44), r=(0.040, 0.016, 44)).items(): p, q, w_ = ring(co, N, W, R[r], n, 12); P.add(*rope(p + q * 0.001, q, w_, w, th), dark)
    # the collar: two fat rolls standing round the neck, open a little at the front
    p, q, w_ = ring(co, N, W, R["neck"], 64, 14); c0 = p.mean(0); out = unit((p - c0) * [1, 1, 0]); tops = []
    for k, (up, inn, r_, flat_) in enumerate(((0.004, 0.000, 0.024, 1.0), (0.027, 0.004, 0.021, 0.72), (0.048, 0.008, 0.016, 0.42))): m = p * [1, 1, flat_] + [0, 0, c0[2] * (1 - flat_)] + [0, 0, up] - out * inn; P.add(*rope(m, out, w_, r_ * 2, r_ * 1.5, sides=12, sq=0.95), (dark * 1.25 if "yoke" in S else col) * (1.0 if k else 0.94)); tops.append(m)
    # the zip, from hem to collar
    T = BVHTree.FromPolygons([V(c) for c in co], tri); f = near(co, N, W); zs = np.linspace(R and co[R["hem"]][:, 2].mean() + 0.005, co[R["neck"]][:, 2].min() - 0.004, 40); line = []
    for z in zs: h = T.ray_cast(V((0, -0.6, z)), V((0, 1, 0)), 0.6); line.append(h[0] if h[0] else (line[-1] if line else V((0, cy - 0.15, z))))
    for m in tops: i = m[:, 1].argmin(); line.append(V(m[i] + out[i] * 0.019))
    line = np.array(line); g = np.convolve(np.pad(line[:, 1], 2, mode="edge"), np.ones(5) / 5, "valid"); line[:, 1] = np.minimum(line[:, 1], g); wl = np.array([f(c)[2] for c in line]); nn = np.tile([0, -1.0, 0], (len(line), 1)); P.add(*rope(line, nn, wl, 0.030, 0.010, closed=False), dark); P.add(*rope(line + [0, -0.004, 0], nn, wl, 0.009, 0.006, closed=False), [0.55, 0.56, 0.58]); k = len(line) - 3; P.add(*rope(np.array([line[k] + [0, -0.010, 0.004], line[k] + [0, -0.013, -0.030]]), nn[:2], wl[[k, k]], 0.010, 0.004, closed=False), [0.60, 0.61, 0.63]); return co, tri, W, N, R, names
def legs(E, S, size=2048):
    """Jeans or linen from the free trousers: our own colour, keeping their folds, seams and pockets."""
    C, kind, B3 = E["C"], E["kind"], E["B3"]; me = C.data; co = coords(C); loop = np.empty(len(me.loops), int); me.loops.foreach_get("vertex_index", loop); src = E["P"]["clothes"][0]; d = os.path.join(MH, "clothes", src, src + "_"); dif = cloth.linear_img(d + "diffuse.png", size)[..., :3]; ao = cloth.linear_img(d + "ao.png", size)[..., :3].mean(-1); pos, hit = cloth.raster(C, size, co[loop], kind == 1); ids = np.unique([v for p in me.polygons if kind[p.index] == 1 for v in p.vertices])
    def centre(z, sd): h, k, a = [B3[n + sd][0] for n in ("thigh_", "calf_", "foot_")]; return np.stack([np.interp(z, [a[2], k[2], h[2]], [a[i], k[i], h[i]]) for i in (0, 1)], -1)
    if S.get("wide"):      # a looser leg, more so towards the ankle
        for sd in "lr":
            m = np.array([i for i in ids if (co[i, 0] > 0) == (sd == "l")]); k = SS(B3["thigh_l"][0][2] - 0.05, B3["foot_l"][0][2] + 0.10, co[m][:, 2]) * S["wide"]; c = centre(co[m][:, 2], sd); co[m, :2] = c + (co[m, :2] - c) * (1 + k)[:, None]
    lum = dif @ np.array([0.3, 0.6, 0.1]); med = np.median(lum[hit]); t = np.clip(lum / med, 0.3, 1.9)[..., None]; rng = np.random.default_rng(1); fuzz = 1 + (rng.random((size, size, 1)) - 0.5) * S.get("weave", 0.05); col = np.array(S["colour"]); res = np.ones((size, size, 3)) * 0.5
    if S.get("linen"):      # no denim fading: an even colour with fine uneven threads both ways
        def th(n, L): g = rng.random((size // n, size // L)); g = np.repeat(np.repeat(g, n, 0), L, 1)[:size, :size]; return sum(np.roll(g, k * L // 8, 1) for k in range(8)) / 8      # short threads, n wide and L long
        th = [th(2, 64), th(2, 64).T]
        t = 1 + S["linen"] * ((th[0] + th[1])[..., None] - 1.0); t = t * np.clip(0.80 + 0.25 * ao, 0.85, 1.05)[..., None]; S = dict(S, worn=1.0)
    res[hit] = (cloth.srgb(col) * t ** S.get("worn", 0.6) * fuzz)[hit]
    if S.get("stripe"):
        for sd in "lr": m = hit & ((pos[..., 0] > 0) == (sd == "l")); c = centre(pos[..., 2], sd); x = (pos[..., 0] - c[..., 0]) * (1 if sd == "l" else -1); y = pos[..., 1] - c[..., 1]; r = np.hypot(x, y); arc = np.abs(np.arctan2(y - 0.004, x)) * r; m &= x > 0; res[m & (arc < 0.0135)] = cloth.srgb(np.array(S["stripe"][1])); res[m & (arc < 0.0085)] = cloth.srgb(np.array(S["stripe"][0]))
    got = hit.copy()
    for _ in range(12):
        for ax, st in ((0, 1), (0, -1), (1, 1), (1, -1)): r = np.roll(got, st, ax) & ~got; res[r] = np.roll(res, st, ax)[r]; got |= r
    who, OUT = E["who"], E["OUT"]; orm = np.stack([np.maximum(0.45 + 0.55 * ao, 0.55), np.full_like(ao, 0.9), ao * 0], -1); J = E["take"](C, kind == 1, "clothes", co); q = J.modifiers.new("s", "SUBSURF"); q.levels = q.render_levels = 1; E["dress"](J, E["material"]("cloth", image=cloth.save_img(OUT + f"/{who}_cloth.png", np.clip(res, 0, 1)), normal=cloth.save_img(OUT + f"/{who}_cloth_n.png", np.dstack([np.full((size, size), 0.5), np.full((size, size), 0.5), np.ones((size, size))]), data=True) if S.get("linen") else E["load"](d + "normal.png"), orm=cloth.save_img(OUT + f"/{who}_cloth_orm.png", orm, data=True), rough=0.9)); lc, lt, lw, nm = cut_cloth(C, kind == 1, E["bones"], 1)
    if S.get("wide"):
        for sd in "lr": m = (lc[:, 0] > 0) == (sd == "l"); k = SS(B3["thigh_l"][0][2] - 0.05, B3["foot_l"][0][2] + 0.10, lc[m][:, 2]) * S["wide"]; c = centre(lc[m][:, 2], sd); lc[m, :2] = c + (lc[m, :2] - c) * (1 + k)[:, None]
    ln = gilet.normals(lc, lt); R = sorted(gilet.rims(lc, lt), key=len, reverse=True); R = sorted(R[:3], key=lambda l: -lc[l][:, 2].mean()); print("trouser top %.3f ends %.3f" % (lc[R[0]][:, 2].mean(), lc[R[1]][:, 2].mean())); return J, lc, lt, lw, ln, R, nm
def belt(S, P, L):
    _, lc, lt, lw, ln, R, nm = L; P.names = nm; p, n, w = ring(lc, ln, lw, R[0], 96, 10); n = unit(n * [1, 1, 0]); p = p - [0, 0, S.get("drop", 0.018)]; f = BVHTree.FromPolygons([V(c) for c in lc], lt)
    for i in range(len(p)):
        h = f.find_nearest(V(p[i])); p[i, :2] = np.array(h[0])[:2] if h[0] else p[i, :2]
    for _ in range(3): p = (np.roll(p, 1, 0) + 2 * p + np.roll(p, -1, 0)) / 4
    P.add(*rope(p, n, w, S.get("wide", 0.036), 0.009, lift=0.002), S["colour"])
    if "buckle" in S:
        i = p[:, 1].argmin(); c = p[i] + n[i] * 0.009
        for r, col, th in ((0.0245, S["buckle"], 0.010), (0.0150, np.array(S["colour"]) * 0.7, 0.012)): a = np.linspace(0, 2 * np.pi, 4, endpoint=False) + np.pi / 4; x = np.stack([np.cos(a) * r * 1.15, a * 0, np.sin(a) * r], 1); q = np.concatenate([c + x + [0, th / 2, 0], c + x - [0, th / 2, 0]]); P.add(q, [(0, 1, 2, 3)[::-1], (4, 5, 6, 7)] + [(k, (k + 1) % 4, 4 + (k + 1) % 4, 4 + k) for k in range(4)], w[i], col)
def turnups(S, P, L):
    _, lc, lt, lw, ln, R, nm = L
    for l in R[1:3]: p, n, w = ring(lc, ln, lw, l, 44, 6); n = unit(n * [1, 1, 0]); P.add(*rope(p + [0, 0, 0.018], n, w, 0.050, 0.013, lift=0.003), S["colour"]); P.add(*rope(p + [0, 0, 0.041], n, w, 0.004, 0.015, lift=0.003), np.array(S["colour"]) * 0.6)
def trainers(E, S, P, names):
    """Trainers of our own: a free low shoe as the last, with our sole, toe cap, slanting stripes and laces; white socks."""
    wear(E["o"], "clothes", "shoes06"); x = [q for q in bpy.data.objects if q.type == "MESH" and "shoes06" in q.name][0]; co = coords(x); me = x.data; base, B3 = E["base"], E["B3"]; isl = cloth.islands(x); sockf = np.zeros(len(me.polygons), bool)
    for i in set(isl):
        f = np.where(isl == i)[0]; sockf[f] = max(co[v][2] for q in f for v in me.polygons[q].vertices) > 0.15
    shoev = np.zeros(len(co), bool); shoev[[v for p in me.polygons if not sockf[p.index] for v in p.vertices]] = True
    for sd in "lr":
        side = (co[:, 0] > 0) == (sd == "l"); shoe = side & shoev; c = co[shoe]; ball, ank = B3["ball_" + sd][0], B3["foot_" + sd][0]; d = (ball - ank) * [1, 1, 0]; d = d / np.linalg.norm(d); v = np.cross([0, 0, 1], d); v = v * (1 if (v[0] > 0) == (sd == "l") else -1)      # v points outwards
        a0, a1 = (c @ d).min(), (c @ d).max(); mid = d * (a0 + a1) / 2 + v * ((c @ v).min() + (c @ v).max()) / 2; z0 = c[:, 2].min(); k = S.get("size", 1.05); warp = lambda q: mid * [1, 1, 0] + (q - mid) * [k, k, 1] * [1, 1, 1] - [0, 0, 0]
        ww = lambda q: (lambda toe, leg: {("calf_" + sd): leg, ("foot_" + sd): (1 - leg) * (1 - toe), ("ball_" + sd): (1 - leg) * toe})(np.clip(((q - ball) @ d) / 0.05 + 0.5, 0, 1) * (q[:, 2] < 0.12), np.clip((q[:, 2] - ank[2] - 0.01) / 0.05, 0, 1))
        def weights(q): h = ww(q); return np.stack([h[n] if n in h else np.zeros(len(q)) for n in names], 1)
        for part in ("sock", "shoe"):
            keep = [p for p in me.polygons if side[p.vertices[0]] and sockf[p.index] == (part == "sock")]
            if not keep: continue
            weld = {}; same = [weld.setdefault(tuple(np.round(q, 5)), i) for i, q in enumerate(co)]; tri = []
            for p in keep: q = [same[i] for i in p.vertices]; tri += [(q[0], q[i], q[i + 1]) for i in range(1, len(q) - 1)]
            used = sorted({i for t in tri for i in t}); at = {u: i for i, u in enumerate(used)}; q = co[used].copy(); tri = [tuple(at[i] for i in t) for t in tri]
            lv = 0 if part == "sock" else 2
            for _ in range(lv):
                ed, new, q = {}, [], list(q)
                def m_(a, b):
                    e = (min(a, b), max(a, b))
                    if e not in ed: ed[e] = len(q); q.append((q[a] + q[b]) / 2)
                    return ed[e]
                for a, b, c_ in tri: x1, x2, x3 = m_(a, b), m_(b, c_), m_(c_, a); new += [(a, x1, x3), (x1, b, x2), (x3, x2, c_), (x1, x2, x3)]
                tri, q = new, np.array(q)
            if part == "shoe": rm = np.zeros(len(q), bool); ee = [i for e in gilet.edges(tri) for i in e]; rm[ee] = True; q = gilet.smooth(q, tri, 5, ~rm); q = warp(q); N_ = gilet.normals(q, tri); q = q + N_ * 0.002
            if part == "sock": P.add(q, tri, weights(q), np.array(S.get("sock", (0.80, 0.79, 0.76))) * (0.92 + 0.08 * np.sin(q[:, 2:3] * 900))); continue
            s = ((q @ d) - (q @ d).min()) / np.ptp(q @ d); h = q[:, 2] - z0; out = (q - mid) @ v; col = np.tile(np.array(S["white"], float), (len(q), 1)); toe = np.array(S.get("toe", S["white"])); col[(s > 0.80) & (h < 0.050)] = toe * 0.93; col[(s < 0.115)] = S.get("heel", S["white"]); steep = np.abs(N_[:, 2]) < 0.80
            P.add(q, tri, weights(q), col); T = BVHTree.FromPolygons([V(a) for a in q], tri); lo_, ln_ = (q @ d).min(), np.ptp(q @ d)
            for j, cc in enumerate(S["stripes"]):      # slanting stripes, laid on both sides
                for w_ in (1, -1):
                    L_, N2 = [], []
                    for hh in np.linspace(0.010, 0.072, 10):
                        o_ = d * (lo_ + ln_ * (0.44 + 0.088 * j - (hh - 0.045) * 1.9)) + v * ((mid @ v) + w_ * 0.12) + np.array([0, 0, z0 + hh]); g = T.ray_cast(V(o_), V(-v * w_), 0.2)
                        if g[0] and abs(g[1].z) < 0.86: L_.append(np.array(g[0])); N2.append(v * w_ + [0, 0, 0.35])
                    if len(L_) > 3: L_ = np.array(L_); P.add(*rope(L_, N2, weights(L_), 0.0125, 0.0035, closed=False), cc)
            f = q[h < 0.030]; xy = np.stack([f @ d, f @ v], 1); cx = xy.mean(0); ang = np.linspace(0, 2 * np.pi, 120, endpoint=False); D_ = np.stack([np.cos(ang), np.sin(ang)], 1); sup = (xy @ D_.T).max(0) + 0.0045; line = []      # the outline of the foot, as the meeting of its tangents
            for a_, a2_ in zip(range(120), np.roll(np.arange(120), -1)): line.append(np.linalg.solve(np.stack([D_[a_], D_[a2_]]), [sup[a_], sup[a2_]]))
            line = even(np.array(line), 64)
            for _ in range(2): line = (np.roll(line, 1, 0) + 2 * line + np.roll(line, -1, 0)) / 4
            sole = []; sc = []; prof = ((-0.024, 0.93, 0), (-0.021, 0.985, 0), (-0.016, 1.0, 1), (0.004, 1.012, 1), (0.014, 1.0, 1), (0.018, 0.96, 1)); lw_ = np.array(S.get("sole", (0.78, 0.75, 0.68)))
            for hh, kk, tone in prof: e_ = cx + (line - cx) * kk; lift = 0.010 * np.clip((e_[:, 0] - xy[:, 0].max() + 0.05) / 0.05, 0, 1) ** 2; sole.append(e_[:, :1] * d + e_[:, 1:] * v + np.c_[e_ * 0, z0 + hh + lift]); sc.append(np.tile(lw_ * (1 if tone else 0.35), (64, 1)))
            n_ = len(prof); FF = [(a * 64 + b, a * 64 + (b + 1) % 64, (a + 1) * 64 + (b + 1) % 64, (a + 1) * 64 + b) for a in range(n_ - 1) for b in range(64)] + [tuple(range(64))[::-1]]; sole = np.concatenate(sole); flip = np.cross(d, v)[2] < 0; P.add(sole, [f_[::-1] for f_ in FF] if flip else FF, weights(sole), np.concatenate(sc))
            for j in range(4):      # laces
                line = []
                for u in np.linspace(-0.020, 0.020, 7): o_ = (q @ d).min() * d + d * np.ptp(q @ d) * (0.52 + 0.058 * j + 0.010 * (j % 2 * 2 - 1) * u / 0.02) + v * ((mid @ v) + u) + np.array([0, 0, 0.25]); g = T.ray_cast(V(o_), V((0, 0, -1)), 0.3); line += [np.array(g[0])] if g[0] else []
                if len(line) > 4: line = np.array(line); P.add(*rope(line, np.tile([0, 0, 1.0], (len(line), 1)), weights(line), 0.0075, 0.005, closed=False, sides=6, lift=0.0015), S.get("lace", (0.62, 0.60, 0.56)))
    bpy.data.objects.remove(x, do_unlink=True)
def cap(E, S, P, names):
    """A plain baseball cap shaped on the person's own head."""
    base, eye, NB = E["base"], E["eye"], 13380; T = BVHTree.FromPolygons([V(v) for v in base[:NB]], E["noears"]); H = base[:NB][base[:NB, 2] > eye - 0.02]; cy = (H[:, 1].min() + 0.02 + H[:, 1].max()) / 2; cen = V((0, cy, eye + 0.030)); n, m = 72, 16; g = np.zeros((n, m + 1, 3)); w = np.array([1.0 if q == "head" else 0.0 for q in names]); col = np.array(S["colour"]); top = H[:, 2].max()
    lowz = lambda a: eye + S.get("front", 0.066) + (S.get("back", 0.030) - S.get("front", 0.066)) * SS(0.45, 2.6, abs(a)); R = np.zeros((n, m + 1))
    for i in range(n):
        a = 2 * np.pi * i / n; a = a - 2 * np.pi if a > np.pi else a
        for j in range(m + 1):
            z = lowz(a); h0 = T.ray_cast(V((math.sin(a) * 0.4, cy - math.cos(a) * 0.4, z)), V((-math.sin(a), math.cos(a), 0)), 0.5)[0]; e0 = math.atan2(z - cen.z, math.hypot(h0.x, h0.y - cy)) if h0 else 0; e = e0 + (math.pi / 2 - e0) * (j / m); d = V((math.sin(a) * math.cos(e), -math.cos(a) * math.cos(e), math.sin(e))); h = T.ray_cast(cen + d * 0.5, -d, 0.6)[0]; R[i, j] = (h - cen).length if h else 0.1; g[i, j] = d
    for _ in range(6): R = (np.roll(R, 1, 0) + np.roll(R, -1, 0) + 2 * R) / 4; R[:, 1:-1] = (R[:, :-2] + 2 * R[:, 1:-1] + R[:, 2:]) / 4
    R[:, m] = R[:, m].mean(); el = np.linspace(0, 1, m + 1); R = R + S.get("off", 0.021) + 0.008 * np.sin(np.pi * np.clip(el * 0.9, 0, 1)); pts = np.array(cen) + g * R[..., None]; az = np.arange(n) * 360 / n; seam = np.min([np.abs((az - s + 180) % 360 - 180) for s in range(0, 360, 60)], 0); tone = np.ones((n, m + 1)); tone[seam < 2.6] = 0.72; tone[:, 0] = 0.8; F = [(i * (m + 1) + j, ((i + 1) % n) * (m + 1) + j, ((i + 1) % n) * (m + 1) + j + 1, i * (m + 1) + j + 1) for i in range(n) for j in range(m)]; P.add(pts.reshape(-1, 3), F, w, col * tone.reshape(-1, 1)); rim = pts[:, 0]; nn = unit((rim - np.array(cen)) * [1, 1, 0]); P.add(*rope(rim, nn, np.tile(w, (n, 1)), 0.016, 0.006), col * 0.82); c = pts[:, m].mean(0); P.add(*rope(np.array([c + [math.cos(a) * 0.006, math.sin(a) * 0.006, 0.001] for a in np.linspace(0, 2 * np.pi, 12, endpoint=False)]), np.tile([0, 0, 1.0], (12, 1)), np.tile(w, (12, 1)), 0.014, 0.008), col * 0.85)
    # the peak: from the front of the band, forward and curving down at the sides
    A = np.radians(np.linspace(-62, 62, 29)); D = np.linspace(0, 1, 9); q = np.zeros((2, 29, 9, 3)); az_ = np.radians(az); az_[az_ > np.pi] -= 2 * np.pi; od = np.argsort(az_)
    for i, a in enumerate(A):
        r0 = np.array([np.interp(a, az_[od], rim[od][:, k]) for k in range(3)]); x = a / A[-1]; long = S.get("peak", 0.078) * (1 - abs(x) ** 2.6) ** 0.62
        for j, t in enumerate(D):
            p = r0 + np.array([math.sin(a) * 0.25, -1, 0]) * long * t; p[2] += 0.002 - 0.016 * t * (1 - 0.5 * t) - 0.024 * x * x * t * (1 - abs(x) ** 8); q[0, i, j] = p + [0, 0, 0.0025]; q[1, i, j] = p - [0, 0, 0.0025]
    for s in (0, 1): f = [(i * 9 + j, (i + 1) * 9 + j, (i + 1) * 9 + j + 1, i * 9 + j + 1) for i in range(28) for j in range(8)]; P.add(q[s].reshape(-1, 3), [u[::-1] for u in f] if s == 0 else f, w, col * (0.95 if s == 0 else 0.55))
    e = q.mean(0)[:, -1]; P.add(*rope(e, np.tile([0, 0, 1.0], (29, 1)), np.tile(w, (29, 1)), 0.006, 0.0065, closed=False), col * 0.8)
def pony(n=256):
    """Ajay's badge: a white pony rearing on a red square, drawn here from simple strokes."""
    y, x = np.mgrid[0:n, 0:n] / n; y = 1 - y; im = np.ones((n, n, 3)) * np.array([0.58, 0.018, 0.022]); ink = np.zeros((n, n))
    def stroke(pts, r0, r1):
        pts = np.array(pts, float)
        for a, b, k in zip(pts[:-1], pts[1:], range(len(pts))): d = b - a; t = np.clip(((x - a[0]) * d[0] + (y - a[1]) * d[1]) / (d @ d), 0, 1); u = (k + t) / (len(pts) - 1); np.maximum(ink, np.clip((r0 + (r1 - r0) * u - np.hypot(x - a[0] - t * d[0], y - a[1] - t * d[1])) * n / 1.5 + 0.5, 0, 1), out=ink)
    stroke([(0.34, 0.36), (0.45, 0.47), (0.56, 0.58)], 0.085, 0.090); stroke([(0.57, 0.60), (0.63, 0.72), (0.66, 0.80)], 0.070, 0.045); stroke([(0.66, 0.80), (0.73, 0.77), (0.79, 0.71)], 0.045, 0.024); stroke([(0.655, 0.83), (0.66, 0.885)], 0.018, 0.006)
    stroke([(0.35, 0.34), (0.43, 0.25), (0.37, 0.17), (0.43, 0.11)], 0.055, 0.018); stroke([(0.31, 0.34), (0.29, 0.23), (0.22, 0.17), (0.25, 0.10)], 0.050, 0.018); stroke([(0.60, 0.58), (0.72, 0.60), (0.75, 0.50)], 0.040, 0.016); stroke([(0.58, 0.54), (0.70, 0.49), (0.79, 0.54)], 0.036, 0.015); stroke([(0.28, 0.38), (0.19, 0.44), (0.14, 0.36), (0.12, 0.26)], 0.030, 0.008)
    for k in range(5): stroke([(0.60 - 0.022 * k, 0.83 - 0.055 * k), (0.54 - 0.022 * k, 0.80 - 0.060 * k)], 0.020, 0.005)
    im = im * (1 - ink[..., None]) + 0.85 * ink[..., None]; e = np.minimum(np.minimum(x, 1 - x), np.minimum(y, 1 - y)); im[e < 0.045] = [0.80, 0.78, 0.74]; return im
def badge(E, top):
    co, tri, W, N, R, names = top; T = BVHTree.FromPolygons([V(c) for c in co], tri); f = near(co, N, W); z0 = E["B3"]["neck_01"][0][2] - 0.185; h = 0.062; n = 9; P, UV, WW = [], [], []
    for j in range(n):
        for i in range(n): x, z = (i / (n - 1) - 0.5) * 2 * h, z0 + (j / (n - 1) - 0.5) * 2 * h; g = T.ray_cast(V((x, -0.6, z)), V((0, 1, 0)), 0.8)[0]; P.append(np.array(g) + [0, -0.0032, 0]); UV.append((i / (n - 1), j / (n - 1))); WW.append(f(g)[2])
    F = [(j * n + i, j * n + i + 1, (j + 1) * n + i + 1, (j + 1) * n + i) for j in range(n - 1) for i in range(n - 1)]; WW = np.array(WW); im = cloth.save_img(E["OUT"] + "/badge.png", cloth.srgb(pony())[::-1]); x = E["plain"]("badge", P, F, [UV[i] for q in F for i in q], {m: (np.arange(len(P)), WW[:, k]) for k, m in enumerate(names) if WW[:, k].max() > 1e-3}); E["dress"](x, E["material"]("badge", image=im, rough=0.75)); return x
def chain(E, S, P, top):
    """A fine chain lying on the shirt, hanging from the neck."""
    co, tri, W, N, R, names = top; T = BVHTree.FromPolygons([V(c) for c in co], tri); f = near(co, N, W); p, q, w = ring(co, N, W, R["neck"], 72, 8); c = p.mean(0); L = []
    for i in range(72): d = unit((p[i] - c) * [1, 1, 0]); fr = np.clip(-d[1], 0, 1); k = p[i] + d * (0.020 + 0.012 * fr) + np.array([0, 0, -0.012 - S.get("hang", 0.045) * fr ** 2]); h = T.find_nearest(V(k)); L.append(np.array(h[0]) + np.array(f(h[0])[1]) * 0.004)
    L = np.array(L); nn = np.array([f(a)[1] for a in L]); ww = np.array([f(a)[2] for a in L]); P.add(*rope(L, nn, ww, 0.0052, 0.0052, sides=6), S["colour"])
def strap(E, S, P, names):
    """Something round a wrist, measured on the arm."""
    s = S["side"]; a, b = E["B3"]["lowerarm_" + s]; d = unit(b - a); c = a + (b - a) * S.get("at", 0.88); u = unit(np.cross(d, [0, 1, 0])); v = np.cross(d, u); T = E["skin_t"]; L, N_ = [], []
    for g in np.linspace(0, 2 * np.pi, 32, endpoint=False): o_ = u * math.cos(g) + v * math.sin(g); h = T.ray_cast(V(c + o_ * 0.10), V(-o_), 0.1)[0]; L.append(np.array(h) if h else c + o_ * 0.03); N_.append(o_)
    L = np.array(L); w = np.tile([1.0 if n == "lowerarm_" + s else 0.0 for n in names], (32, 1))
    if not S.get("beads"): P.add(*rope(L, N_, w, S.get("wide", 0.022), 0.007, lift=0.002), S["colour"]); return
    q = even(L, 18); m = q.mean(0)
    for i, p in enumerate(q):
        o_ = unit(p - m); r = 0.0062; c_ = p + o_ * r * 0.7; X = []; F = []
        for j in range(5):
            for k in range(8): t, g = np.pi * j / 4, 2 * np.pi * k / 8; X.append(c_ + r * np.array([math.sin(t) * math.cos(g), math.sin(t) * math.sin(g), math.cos(t)]))
        F = [(j * 8 + k, (j + 1) * 8 + k, (j + 1) * 8 + (k + 1) % 8, j * 8 + (k + 1) % 8) for j in range(4) for k in range(8)]; P.add(X, F, w[0], S["colour"] if i % 3 else S.get("other", S["colour"]))
def pint(E, S):
    """A dimpled pint glass full of beer, held by the handle side in the fist."""
    B3, s = E["B3"], S["side"]; hand, mid1, ix, pk = [B3[n + s][0] for n in ("hand_", "middle_01_", "index_01_", "pinky_01_")]; up = unit(ix - pk); fwd = mid1 - hand; fwd = fwd - up * (fwd @ up); ln = np.linalg.norm(fwd); fwd = fwd / ln; pal = np.cross(up, fwd); pal *= np.sign(pal @ (B3["middle_03_" + s][1] - mid1) + 1e-9); r0 = S.get("r", 0.043); c = hand + fwd * ln * 0.95 + pal * (r0 * 0.80 + 0.012); c = c + up * (((ix + pk) / 2 - c) @ up); P = Piece([b for b in E["bones"]]); w = np.array([1.0 if b == "hand_" + s else 0.0 for b in P.names]); n = 28; L = []
    prof = [(-0.075, 0.0, (0.55, 0.60, 0.62)), (-0.075, 0.86, (0.55, 0.60, 0.62)), (-0.062, 0.90, (0.62, 0.66, 0.66)), (-0.060, 0.90, (0.80, 0.34, 0.02)), (-0.02, 0.95, (0.86, 0.40, 0.03)), (0.03, 1.02, (0.92, 0.48, 0.05)), (0.052, 1.05, (0.95, 0.55, 0.08)), (0.054, 1.05, (0.92, 0.86, 0.72)), (0.072, 1.10, (0.95, 0.91, 0.80)), (0.086, 1.06, (0.96, 0.93, 0.84)), (0.096, 0.72, (0.96, 0.93, 0.84)), (0.100, 0.0, (0.96, 0.93, 0.84))]; X, C = [], []
    for z, k, col in prof:
        for i in range(n): g = 2 * np.pi * i / n; dim = 1 - 0.045 * (abs(math.sin(5 * g)) ** 3) * (-0.055 < z < 0.05); f = 1 + (0.05 * noise.noise(V((math.cos(g) * 2, math.sin(g) * 2, z * 40)))) * (z > 0.053); X.append(c + up * (z * 1.12 + (0.006 * noise.noise(V((math.cos(g) * 1.5, math.sin(g) * 1.5, 3))) if z > 0.06 else 0)) + (fwd * math.cos(g) + pal * math.sin(g)) * r0 * k * dim * f); C.append(np.array(col) * (1 if abs(math.sin(5 * g)) < 0.8 else 0.90))
    P.add(X, [(j * n + i, j * n + (i + 1) % n, (j + 1) * n + (i + 1) % n, (j + 1) * n + i) for j in range(len(prof) - 1) for i in range(n)], w, C); h = [c - pal * 0.0 - fwd * 0 + up * z + (pal * 0.0 + fwd * 0) for z in (0,)]; t = np.linspace(-1, 1, 15); hd = np.array([c + up * 0.052 * a + fwd * (r0 * 0.95 + 0.034 * (1 - abs(a) ** 2.5)) for a in t]); P.add(*rope(hd, np.tile(pal, (15, 1)), np.tile(w, (15, 1)), 0.012, 0.014, closed=False), (0.70, 0.74, 0.74)); return P.done(E, "prop_" + s, 0.12)
def make(E):
    """Dresses the person. Returns the names of what was made, and which of the skin's polygons still show."""
    P, base, B3, NB = E["P"], E["base"], E["B3"], 13380; O = P["outfit"]; C = E["C"]; co = coords(C); isl = cloth.islands(C); me = C.data; cen = np.array([co[list(p.vertices)].mean(0) for p in me.polygons]); hip = B3["pelvis"][0][2]; kind = np.zeros(len(cen), int)
    for i in set(isl): f = np.where(isl == i)[0]; z = cen[f].mean(0)[2]; kind[f] = (1 if z > 0.2 else 2) if z < hip - 0.02 else 0
    E["kind"] = kind; names = list(E["bones"]); made = []; E["vn0"] = gilet.normals(base[:NB], [tuple(f[:3]) for f in E["bodyf"]] + [(f[0], f[2], f[3]) for f in E["bodyf"] if len(f) == 4]); L = legs(E, O["legs"]); made.append("clothes"); low = Piece(names); top = Piece(names)
    if "tee" in O: t = tee(E, O["tee"], top)
    else: t = puffer(E, O["puffer"], top)
    if "belt" in O: belt(O["belt"], low, L)
    if "turnups" in O: turnups(O["turnups"], low, L)
    trainers(E, O["shoes"], low, names)
    for q in O.get("straps", []): strap(E, q, low, names)
    if "chain" in O: g = Piece(names); chain(E, O["chain"], g, t); g.done(E, "gold", 0.3); made.append("gold")
    if "badge" in O: badge(E, t); made.append("badge")
    if "cap" in O: g = Piece(names); cap(E, O["cap"], g, names); g.done(E, "cap", 0.85); made.append("cap")
    if "pint" in O: made.append(pint(E, O["pint"]).name)
    top.done(E, "gilet", 0.75); low.done(E, "boots", 0.75); made += ["gilet", "boots"]
    # The skin shows only where nothing covers it, and a little way in under each edge
    cov = np.concatenate([t[0], L[1]]); tri = list(t[1]) + [tuple(i + len(t[0]) for i in f) for f in L[2]]; T = BVHTree.FromPolygons([V(c) for c in cov], tri); vn = gilet.normals(base[:NB], [tuple(f[:3]) for f in E["bodyf"]] + [(f[0], f[2], f[3]) for f in E["bodyf"] if len(f) == 4]); under = np.zeros(NB); deep = np.zeros(NB)
    for i in np.where(base[:NB, 2] < B3["neck_01"][0][2] + 0.10)[0]:
        h = T.ray_cast(V(base[i] - vn[i] * 0.012), V(vn[i]), 0.13)
        if h[0] is not None: under[i] = 1; deep[i] = h[3] - 0.012
    fc = np.array([base[f].mean(0) for f in E["bodyf"]]); bare = np.array([min(under[i] for i in f) < 1 for f in E["bodyf"]]) & (fc[:, 2] > B3["foot_l"][0][2] + 0.10); k = KDTree(int(bare.sum())); [k.insert(V(c), i) for i, c in enumerate(fc[bare])]; k.balance(); near_ = np.array([k.find(V(c))[2] < O.get("under", 0.045) for c in fc]) & (fc[:, 2] > B3["foot_l"][0][2] + 0.10); pull = np.zeros_like(base)
    for i in np.where(under > 0)[0]:
        if base[i, 2] > 0.3: pull[i] = vn[i] * min(0, deep[i] - 0.007 - min(0.022, 0.40 * k.find(V(base[i]))[2]))
    bt = [tuple(f[:3]) for f in E["bodyf"]] + [(f[0], f[2], f[3]) for f in E["bodyf"] if len(f) == 4]; pull[:NB] = gilet.smooth(pull[:NB], bt, 3)      # no steps where the cloth begins
    show = np.zeros(len(E["o"].data.polygons), bool); show[[p.index for p in E["o"].data.polygons if max(p.vertices) < NB]] = near_; print("skin polygons showing", int(near_.sum()), "deepest tuck mm", round(np.linalg.norm(pull, axis=1).max() * 1000, 1)); base += pull; return made, show
