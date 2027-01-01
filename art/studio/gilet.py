"""gilet.py: a waxed, quilted gilet cut from the shirt itself, so that it fits and moves with any body."""
import numpy as np
def clip(co, tri, W, f):
    """Keep the part of each triangle where f > 0, cut cleanly along the line."""
    co, W, f = list(co), list(W), list(f); cut, out = {}, []
    def mid(a, b):
        k = (min(a, b), max(a, b))
        if k not in cut: t = f[a] / (f[a] - f[b]); t = min(0.98, max(0.02, t)); cut[k] = len(co); co.append(co[a] * (1 - t) + co[b] * t); W.append(W[a] * (1 - t) + W[b] * t); f.append(0.0)
        return cut[k]
    for t in tri:
        s = [f[i] > 0 for i in t]
        if all(s): out.append(tuple(t)); continue
        if not any(s): continue
        p = []
        for i in range(3):
            a, b = t[i], t[(i + 1) % 3]
            if s[i]: p.append(a)
            if s[i] != s[(i + 1) % 3]: p.append(mid(a, b))
        out += [(p[0], p[i], p[i + 1]) for i in range(1, len(p) - 1)]
    used = sorted({i for t in out for i in t}); at = {v: i for i, v in enumerate(used)}
    return np.array([co[i] for i in used]), [tuple(at[i] for i in t) for t in out], np.array([W[i] for i in used])
def edges(tri):
    c = {}
    for t in tri:
        for i in range(3): a, b = t[i], t[(i + 1) % 3]; c[(a, b)] = 1
    return [e for e in c if (e[1], e[0]) not in c]
def normals(co, tri):
    T = np.array(tri); n = np.cross(co[T[:, 1]] - co[T[:, 0]], co[T[:, 2]] - co[T[:, 0]]); N = np.zeros_like(co); [np.add.at(N, T[:, i], n) for i in range(3)]; return N / np.maximum(1e-9, np.linalg.norm(N, axis=1, keepdims=True))
def smooth(co, tri, it, only=None, hold=0.0):
    E = np.array(sorted({(min(t[i], t[(i + 1) % 3]), max(t[i], t[(i + 1) % 3])) for t in tri for i in range(3)})); co = co.copy()
    for _ in range(it):
        s = np.zeros_like(co); n = np.zeros(len(co)); np.add.at(s, E[:, 0], co[E[:, 1]]); np.add.at(s, E[:, 1], co[E[:, 0]]); np.add.at(n, E[:, 0], 1); np.add.at(n, E[:, 1], 1); q = s / n[:, None]; co = np.where((only if only is not None else np.ones(len(co), bool))[:, None], co * 0.5 + q * 0.5, co)
    return co
def rims(co, tri):
    nx = dict(edges(tri)); loops = []
    while nx:
        a, b = nx.popitem(); l = [a, b]
        while l[-1] in nx: l.append(nx.pop(l[-1]))
        if len(l) > 12: loops.append(l[:-1] if l[0] == l[-1] else l)
    return loops
def make(co, tri, W, names, neck, hip, cy, arms):
    """co, tri, W: the shirt (points, triangles, weights per bone); returns pieces [(name, points, faces, weights, colours)]."""
    arm = W[:, [i for i, n in enumerate(names) if n.startswith(("upperarm", "lowerarm", "hand"))]].sum(1); arm = smooth(np.repeat(arm[:, None], 3, 1), tri, 4)[:, 0]; W = np.c_[W, arm]
    co, tri, W = clip(co, tri, W, arms - W[:, -1])
    co, tri, W = clip(co, tri, W, np.linalg.norm((co - neck) * [1, 1, 0.9], axis=1) - np.where(co[:, 1] < cy, 0.150, 0.104))
    z = (co[:, 2] - hip) / (neck[2] - hip); co, tri, W = clip(co, tri, W, np.where(co[:, 1] < cy, np.abs(co[:, 0]) - (0.050 + 0.030 * np.clip(z, 0, 1)), 1.0))
    co, tri, W = clip(co, tri, W, co[:, 2] - hip)
    lab = {}        # only the biggest piece on each side, no crumbs
    par = list(range(len(co)))
    def root(i):
        while par[i] != i: par[i] = par[par[i]]; i = par[i]
        return i
    for t in tri: a = root(t[0]); par[root(t[1])] = a; par[root(t[2])] = root(a)
    r = [root(i) for i in range(len(co))]; best = max(set(r), key=r.count); ok = [i for i in range(len(co)) if r[i] == best]; at = {v: i for i, v in enumerate(ok)}; tri = [tuple(at[i] for i in t) for t in tri if t[0] in at]; co, W = co[ok], W[ok]
    W = W[:, :-1]; rim = np.zeros(len(co), bool); rim[[i for e in edges(tri) for i in e]] = True
    flat = smooth(co, tri, 60, ~rim); E = edges(tri); nb = {}
    for a, b in E: nb.setdefault(a, []).append(b); nb.setdefault(b, []).append(a)
    two = np.array([i for i, n in nb.items() if len(n) == 2]); na = np.array([nb[i] for i in two])
    for _ in range(40): q = flat.copy(); q[two] = flat[two] * 0.5 + (flat[na[:, 0]] + flat[na[:, 1]]) * 0.25; flat = smooth(q, tri, 2, ~rim)
    N = smooth(normals(flat, tri), tri, 3); N /= np.linalg.norm(N, axis=1, keepdims=True); zz = (flat[:, 2] - hip) / 0.085; puff = np.abs(np.sin(np.pi * zz)) ** 0.55
    far = np.ones(len(co)) * 1.0; far[rim] = 0; far = smooth(np.repeat(far[:, None], 3, 1), tri, 3)[:, 0]
    raw_ = np.clip(((co - flat) * N).sum(1), 0, 0.045); gap = raw_.copy()
    for _ in range(4): gap = np.maximum(smooth(np.repeat(gap[:, None], 3, 1), tri, 4)[:, 0], raw_)
    gap = gap[:, None]; out = flat + N * gap + N * (0.009 + 0.0045 * puff * far)[:, None]; inn = flat + N * gap * 0.5 + N * 0.001; n = len(co)
    F = list(tri) + [(a + n, c + n, b + n) for a, b, c in tri] + [(b, a, a + n, b + n) for a, b in E]; col = np.concatenate([0.72 + 0.28 * puff, np.full(n, 0.4)])
    parts = [("gilet_body", np.concatenate([out, inn]), F, np.concatenate([W, W]), np.array([0.098, 0.105, 0.045]) * col[:, None])]
    P, FF, WW = [], [], []     # a corded edge all the way round
    for l in rims(out, tri):
        p = (out[l] + inn[l]) / 2; k = len(l); closed = (l[0], l[-1]) in set(E) or (l[-1], l[0]) in set(E); b0 = len(P)
        for _ in range(6): p = (np.roll(p, 1, 0) + 2 * p + np.roll(p, -1, 0)) / 4 if closed else p
        for i in range(k):
            d = p[(i + 1) % k] - p[i - 1]; d /= np.linalg.norm(d) + 1e-9; u = N[l[i]] - d * (N[l[i]] @ d); u /= np.linalg.norm(u) + 1e-9; v = np.cross(d, u)
            for j in range(6): g = np.pi * j / 3; P.append(p[i] + u * np.cos(g) * 0.0078 + v * np.sin(g) * 0.0062); WW.append(W[l[i]])
        for i in range(k if closed else k - 1):
            for j in range(6): a, b = b0 + i * 6, b0 + ((i + 1) % k) * 6; FF.append((a + j, b + j, b + (j + 1) % 6, a + (j + 1) % 6))
    parts.append(("gilet_edge", np.array(P), FF, np.array(WW), np.tile([0.085, 0.040, 0.016], (len(P), 1))))
    for sx in (1, -1):      # one patch pocket with a flap on each side
        for (z0, z1, lift, c) in ((0.030, 0.125, 0.004, (0.082, 0.088, 0.038)), (0.112, 0.150, 0.009, (0.105, 0.055, 0.022))):
            g = []; X0, X1 = (0.078, 0.158) if lift < 0.005 else (0.074, 0.162)
            for i in range(9):
                for j in range(7):
                    x = X0 + (X1 - X0) * i / 8; h = hip + z0 + (z1 - z0) * j / 6 - (0.006 * abs(i / 4 - 1) if j == 0 and lift > 0.005 else 0); fr = out[out[:, 1] < cy]; fi = np.where(out[:, 1] < cy)[0]; d = (fr[:, 0] - sx * x) ** 2 + (fr[:, 2] - h) ** 2; q = np.argsort(d)[:4]; w = 1 / (d[q] + 1e-6); w /= w.sum(); g.append((np.array([sx * x, (fr[q, 1] * w).sum(), h]), (N[fi[q]] * w[:, None]).sum(0), (W[fi[q]] * w[:, None]).sum(0)))
            A = np.array([q[0] for q in g]); B = np.array([q[1] for q in g]); B /= np.linalg.norm(B, axis=1, keepdims=True); ed = np.array([min(i, 8 - i, j, 6 - j) for i in range(9) for j in range(7)]); ft = A + B * (lift + 0.004 * np.minimum(ed, 1))[:, None]; bk = A - B * 0.006; m = len(A); FQ = []
            for i in range(8):
                for j in range(6): a = i * 7 + j; FQ += [(a, a + 7, a + 8, a + 1)]
            ring = [i * 7 for i in range(9)] + [56 + j for j in range(1, 7)] + [i * 7 + 6 for i in range(7, -1, -1)] + [j for j in range(5, 0, -1)]; FQ += [(a, a + m, b + m, b) for a, b in zip(ring, ring[1:] + ring[:1])]
            if sx < 0: FQ = [f[::-1] for f in FQ]
            WQ = np.array([q[2] for q in g]); parts.append(("gilet_pocket", np.concatenate([ft, bk]), FQ, np.concatenate([WQ, WQ]), np.tile(c, (2 * m, 1)) * (0.75 + 0.25 * np.r_[np.minimum(ed, 1), np.zeros(m)])[:, None]))
    return parts
