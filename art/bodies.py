# Builds the fighters' bodies in Blender: layered clothes with seams, folds and wear, painted by hand-like rules.
#   tools\blender\blender.exe -b --factory-startup -P art\bodies.py -- perfect_tom
# Directions are the game's: x forwards, y up, z to the side. Each piece belongs to a joint and is named joint__material__flag__number.
# Flags: s changes colour when two players pick the same fighter, c is a woven check, o has no ink line round it.
import bpy, math, os, sys
import numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import heads
from mathutils import Vector as V
from mathutils.bvhtree import BVHTree

ROOT = heads.ROOT; PI = math.pi
rgb = lambda h: np.array(heads.linear(h))


def hashed(i, j, k):
    n = (i * 73856093) ^ (j * 19349663) ^ (k * 83492791); n = (n ^ (n >> 13)) * 1274126177; return ((n ^ (n >> 16)) & 0xFFFF) / 65535.0
def noise(p):
    q = np.floor(p).astype(np.int64); f = p - q; f = f * f * (3 - 2 * f); out = 0
    for a in (0, 1):
        for b in (0, 1):
            for c in (0, 1): out = out + hashed(q[..., 0] + a, q[..., 1] + b, q[..., 2] + c) * (f[..., 0] if a else 1 - f[..., 0]) * (f[..., 1] if b else 1 - f[..., 1]) * (f[..., 2] if c else 1 - f[..., 2])
    return out
def bump(x, at, wide): return np.exp(-((x - at) / wide) ** 2)
def step(a, b, x): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)
def curve(x, *p):
    """A smooth line through (x, y) points."""
    xs, ys = np.array([q[0] for q in p], float), np.array([q[1] for q in p], float); d = np.diff(ys) / np.diff(xs); m = np.zeros(len(xs)); m[0], m[-1] = d[0], d[-1]
    for i in range(1, len(d)): m[i] = 0 if d[i - 1] * d[i] <= 0 else 2 * d[i - 1] * d[i] / (d[i - 1] + d[i])
    x = np.clip(x, xs[0], xs[-1]); i = np.clip(np.searchsorted(xs, x) - 1, 0, len(d) - 1); h = xs[i + 1] - xs[i]; t = (x - xs[i]) / h
    return (2 * t ** 3 - 3 * t * t + 1) * ys[i] + (t ** 3 - 2 * t * t + t) * h * m[i] + (3 * t * t - 2 * t ** 3) * ys[i + 1] + (t ** 3 - t * t) * h * m[i + 1]


def normals(P, closed):
    du = np.roll(P, -1, 1) - np.roll(P, 1, 1) if closed else np.gradient(P, axis=1); dv = np.gradient(P, axis=0); n = np.cross(du, dv); return n / (np.linalg.norm(n, axis=-1, keepdims=True) + 1e-9)


def creases(P, lines, seed=0):
    """Folds pressed into cloth: each line is start, end, width, depth. A valley with a ridge along one side, fading out at the tip."""
    d = np.zeros(P.shape[:-1]); wob = (noise(P * 9 + seed) - 0.5) * 0.035
    for a, b, w, h in lines:
        a, b = np.array(a, float), np.array(b, float); ab = b - a; t = ((P - a) @ ab) / (ab @ ab); c = np.clip(t, 0, 1); off = P - (a + c[..., None] * ab); far = np.linalg.norm(off, axis=-1) + wob * np.minimum(1, c * 3)
        fade = np.sin(PI * np.clip(c * 0.92 + 0.06, 0, 1)) ** 0.6 * (1 - 0.4 * c); d += h * fade * (-np.exp(-(far / w) ** 2) + 0.75 * np.exp(-((far - 1.9 * w) / (0.9 * w)) ** 2))
    return d


def grid(f, nu, nv, closed=True, bend=None, thick=0, ends=False, flip=None):
    """A surface from f(u, v) with u and v from 0 to 1. bend(P, u, v) pushes it in and out; thick gives it an inside and rounded edges."""
    nu, nv = (max(3, round(q * (0.60 if q > 30 else 0.8 if q > 12 else 1))) for q in (nu, nv)); u, v = np.meshgrid(np.arange(nu) / nu if closed else np.linspace(0, 1, nu), np.linspace(0, 1, nv)); P = np.stack(np.broadcast_arrays(*f(u, v)), -1).astype(float); n = normals(P, closed)
    mid = P.mean((0, 1)); axis = P[-1].mean(0) - P[0].mean(0); out = P - mid; out = out - (out @ axis)[..., None] * axis / (axis @ axis + 1e-9)
    if flip if flip is not None else (n * out).sum() < 0: n = -n
    if bend is not None: P = P + n * bend(P, u, v)[..., None]; m = normals(P, closed); n = m if (m * n).sum() > 0 else -m
    verts, faces = [P.reshape(-1, 3)], []; w = nu if closed else nu - 1; at = lambda j, i, o=0: o + j * nu + i % nu
    for j in range(nv - 1):
        for i in range(w): faces.append((at(j, i), at(j, i + 1), at(j + 1, i + 1), at(j + 1, i)))
    j, i = nv // 2, nu // 4; q = P.reshape(-1, 3); g = np.array([np.cross(q[f0[1]] - q[f0[0]], q[f0[2]] - q[f0[0]]) @ n.reshape(-1, 3)[f0[0]] for f0 in faces[::7]]).sum()
    if g < 0: faces = [t[::-1] for t in faces]
    if thick:
        inner = P - n * thick; o = nu * nv; verts.append(inner.reshape(-1, 3))
        for j in range(nv - 1):
            for i in range(w): faces.append((at(j, i, o), at(j + 1, i, o), at(j + 1, i + 1, o), at(j, i + 1, o)))
        rim = [[(j, i) for i in range(nu)] for j in (0, nv - 1)] + ([] if closed else [[(j, i) for j in range(nv)] for i in (0, nu - 1)])
        for edge in rim:
            b = sum(len(q) for q in verts); m = np.array([(P[j, i] + inner[j, i]) / 2 for j, i in edge]); inwards = np.array([P[1 if j == 0 else nv - 2 if j == nv - 1 else j, i] if edge[0][0] == edge[1][0] else P[j, 1 if i == 0 else nu - 2] for j, i in edge]); g = m - inwards; m = m + g / (np.linalg.norm(g, axis=1, keepdims=True) + 1e-9) * thick * 0.4; verts.append(m)
            k = len(edge)
            for i in range(k if closed else k - 1): a, c = edge[i], edge[(i + 1) % k]; faces += [(at(*a), at(*c), b + (i + 1) % k, b + i), (b + i, b + (i + 1) % k, at(*c, o), at(*a, o))]
    if ends:
        for j in (0, nv - 1): b = sum(len(q) for q in verts); verts.append(P[j].mean(0)[None]); faces += [(b, at(j, i), at(j, i + 1)) for i in range(nu)]
    return np.concatenate(verts), faces


def ring(rx, rz, a, square=2.3):
    c, s = np.cos(a), np.sin(a); k = (np.abs(c) ** square + np.abs(s) ** square) ** (-1 / square); return c * k * rx, s * k * rz


class Body:
    def __init__(self): self.pieces = []; bpy.ops.wm.read_factory_settings(use_empty=True)
    def add(self, joint, mat, colour, shape, flag="", inked=True, wear=0.5, sharp=False):
        """colour is a hex or a function of the points. wear is how much edges are rubbed pale."""
        if isinstance(shape, tuple): v, f = shape; o = heads.new_mesh("x", [tuple(q) for q in v], f)
        else: o = shape
        import bmesh
        b = bmesh.new(); b.from_mesh(o.data); (not any(q.is_boundary for q in b.edges)) and bmesh.ops.recalc_face_normals(b, faces=b.faces); b.to_mesh(o.data); b.free(); o.data.polygons.foreach_set("use_smooth", [True] * len(o.data.polygons))
        self.pieces.append((o, joint, mat, colour, flag + ("" if inked else "o"), wear, sharp)); return o
    def both(self, joint, make):
        for s, side in ((1, "r"), (-1, "l")): make(joint + "_" + side, s)

    def finish(self, name, places):
        """Works out how shut in and how sharp every spot is, paints with that, and saves."""
        tree_v, tree_f = [], []; data = []
        for o, joint, *_ in self.pieces:
            me = o.data; n = len(me.vertices); co = np.empty(n * 3); me.vertices.foreach_get("co", co); co = co.reshape(-1, 3); no = np.empty(n * 3); me.vertices.foreach_get("normal", no); no = no.reshape(-1, 3); e = np.empty(len(me.edges) * 2, int); me.edges.foreach_get("vertices", e); e = e.reshape(-1, 2)
            at = np.array(heads.put(places[joint])) + np.array(o.location); data.append((co, no, e, at)); b = len(tree_v); tree_v += [tuple(q) for q in co + at]; tree_f += [tuple(b + i for i in p.vertices) for p in me.polygons]
        tree = BVHTree.FromPolygons(tree_v, tree_f); rays = []
        for i in range(14): z = 1 - (i + 0.5) / 14 * 0.92; r = math.sqrt(1 - z * z); a = i * 2.39996; rays.append((r * math.cos(a), r * math.sin(a), z))
        for (o, joint, mat, colour, flag, wear, sharp), (co, no, e, at) in zip(self.pieces, data):
            n = len(co); ao = np.zeros(n)
            for i in range(n):
                q = V(no[i]); 
                if q.length < 0.5: continue
                t = q.orthogonal().normalized(); s = q.cross(t); p = V(co[i] + at) + q * 0.004; hit = 0
                for r in rays:
                    h = tree.ray_cast(p, t * r[0] + s * r[1] + q * r[2], 0.16)
                    if h[0] is not None: hit += 1 - h[3] / 0.16 * 0.7
                ao[i] = 1 - hit / len(rays)
            if flag.rstrip("o") in ("lids", "shut", "mouth", "mouth", "brow_r", "brow_l"): ao[:] = 0.92      # a face is lit by eye, not by how deep the sockets are
            count = np.zeros(n); np.add.at(count, e.ravel(), 1); count = np.maximum(count, 1)
            def spread(x):
                s = np.zeros_like(x); np.add.at(s, e[:, 0], x[e[:, 1]]); np.add.at(s, e[:, 1], x[e[:, 0]]); return s / (count if x.ndim == 1 else count[:, None])
            long = np.linalg.norm(co[e[:, 0]] - co[e[:, 1]], axis=1).mean() + 1e-9; hill = -((spread(co) - co) * no).sum(1) / long
            for _ in range(2): hill = hill * 0.4 + spread(hill) * 0.6; ao = ao * 0.4 + spread(ao) * 0.6
            p = np.stack([co[:, 0], co[:, 2], -co[:, 1]], 1); up = no[:, 2]
            given = o.data.color_attributes.get("Col")
            if colour is None: base = np.empty(n * 4, np.float32); given.data.foreach_get("color", base); base = base.reshape(-1, 4)[:, :3].astype(float); o.data.color_attributes.remove(given)
            else: base = colour(p) if callable(colour) else np.tile(rgb(colour), (n, 1))
            hill = hill / (np.percentile(np.abs(hill), 92) + 1e-9)
            # Brush strokes: patches of slightly different paint, longer than they are wide
            brush = np.floor(noise(p * [26, 9, 26] + noise(p * 5)[:, None] * 2) * 4.99) / 4 - 0.5; fine = noise(p * [70, 22, 70]) - 0.5
            shade = np.clip(0.30 + 0.80 * ao ** 1.3 + 0.12 * up - 0.22 * np.clip(-hill, 0, 1.2), 0.14, 1.15); cool = np.array([0.80, 0.84, 1.10]); warm = np.array([1.10, 1.02, 0.90])
            c = base * (shade * (1 + 0.16 * brush + 0.10 * fine))[:, None] * (cool * (1 - np.clip(shade, 0, 1))[:, None] + warm * np.clip(shade, 0, 1)[:, None])
            rub = np.clip(hill - 0.35 + 0.5 * fine, 0, 1) * wear; c = c * (1 - rub[:, None]) + (base * 1.45 + 0.05) * rub[:, None]; c = np.clip(c, 0, 1)
            o.data.materials.clear(); a = o.data.color_attributes.new("Col", "FLOAT_COLOR", "POINT"); a.data.foreach_set("color", np.concatenate([c, np.ones((n, 1))], 1).astype(np.float32).ravel())
            if sharp:
                m = o.modifiers.new("e", "EDGE_SPLIT"); m.split_angle = math.radians(32); heads.bake(o)
        for i, (o, joint, mat, colour, flag, *_) in enumerate(self.pieces): o.name = o.data.name = f"{joint}__{mat}__{flag or 'n'}__{i}"
        print(name, "faces:", sum(len(p.vertices) - 2 for o, *_ in self.pieces for p in o.data.polygons)); os.makedirs(os.path.join(ROOT, "art", "blend"), exist_ok=True)
        bpy.ops.wm.save_as_mainfile(filepath=os.path.join(ROOT, "art", "blend", name + "_body.blend"), compress=True)
        bpy.ops.export_scene.gltf(filepath=os.path.join(ROOT, "models", name + "_body.glb"), export_format="GLB", export_yup=True, export_vertex_color="ACTIVE", export_all_vertex_colors=True, export_materials="NONE", export_animations=False)


# ------------------------------------------------------------------ small parts

def slab(size, at, turn=0, soft=0.25, n=7):
    """A cushion with crisp corners: buckles, pocket flaps, buttons. turn swings it round the body."""
    def f(u, v):
        a, b = u * 2 * PI, (v - 0.5) * PI; e = soft; g = lambda t: np.sign(t) * np.abs(t) ** e; x, y, z = g(np.cos(b)) * g(np.cos(a)), g(np.sin(b)), g(np.cos(b)) * g(np.sin(a)); x, y, z = x * size[0], y * size[1], z * size[2]; c, s = math.cos(turn), math.sin(turn); return x * c - z * s + at[0], y + at[1], x * s + z * c + at[2]
    return grid(f, n * 4, n * 2)
def pipe(points, r, n=8, flat=1.0, out=None): return heads.tube([V(q) for q in points], [r] * len(points) if np.isscalar(r) else r, flat, out, n)
def line_paint(base, dark, *seams):
    """Paints seams and stitches: each seam is a function giving the distance from it."""
    def f(p):
        c = np.tile(rgb(base), (len(p), 1))
        for s in seams: k = np.clip(1.2 - np.abs(s(p)) / 0.0045, 0, 1)[:, None]; c = c * (1 - k) + rgb(dark) * k
        return c
    return f


# ------------------------------------------------------------------ Perfect Tom: gentleman farmer, waxed gilet, two hunting knives

def perfect_tom():
    B = Body(); UPPER, FORE, THIGH, SHIN = 0.37, 0.33, 0.53, 0.53; SH = (0, 0.53, 0.245)
    shirt, wax, waxdark, cord, trouser, hide, dark, brass, flesh = "efe4cc", "4c5a2c", "2f3a1c", "5a3a22", "5f4630", "b9793a", "3a2518", "c79a45", "e3a887"

    # The trunk: chest forwards, a hollow back, shoulders wider than the hips
    front = lambda y: curve(y, (-0.20, 0.118), (0.0, 0.112), (0.14, 0.116), (0.30, 0.146), (0.41, 0.158), (0.50, 0.128), (0.58, 0.084), (0.66, 0.062))
    rear = lambda y: curve(y, (-0.20, 0.128), (0.0, 0.100), (0.14, 0.100), (0.32, 0.132), (0.44, 0.146), (0.52, 0.128), (0.60, 0.086), (0.66, 0.066))
    wide = lambda y: curve(y, (-0.20, 0.186), (0.0, 0.158), (0.14, 0.166), (0.32, 0.212), (0.42, 0.236), (0.50, 0.232), (0.55, 0.180), (0.60, 0.100), (0.66, 0.064))
    def trunk(a, y, fat=0.0):
        c = np.cos(a); x, z = ring(np.where(c > 0, front(y), rear(y)) + fat, wide(y) + fat, a, 2.35); x = x + 0.020 * bump(np.abs(np.mod(a + PI, 2 * PI) - PI), 0.62, 0.35) * bump(y, 0.37, 0.09) - 0.014 * bump(np.abs(np.mod(a + PI, 2 * PI) - PI), PI, 0.25) * bump(y, 0.25, 0.2) * -1; return x, y, z
    pull = [((0.10, 0.44, s * 0.16), (0.13, 0.20, s * 0.03), 0.013, 0.007) for s in (1, -1)] + [((0.12, 0.06, 0.02), (0.05, 0.02, s * 0.15), 0.012, 0.007) for s in (1, -1)] + [((0.13, 0.30, 0.01), (0.12, 0.12, -0.03), 0.010, 0.005)]
    placket = lambda p: np.where(p[:, 0] > 0, np.abs(p[:, 2]) - 0.017, 1)
    B.add("chest", "cotton", line_paint(shirt, "8c8068", placket), grid(lambda u, v: trunk(u * 2 * PI, -0.10 + 0.74 * v), 150, 110, bend=lambda P, u, v: creases(P, pull, 1) + 0.004 * (np.abs(P[..., 2]) < 0.017) * (P[..., 0] > 0)), "sc", wear=0.2)
    for i in range(6): B.add("chest", "steel", "f3ecd8", slab((0.004, 0.0075, 0.0075), (float(front(0.02 + i * 0.09)) + 0.010, 0.02 + i * 0.09, 0), soft=0.7, n=3), inked=False)
    # Neck: two cords running from behind the ears to the collar bone
    B.add("chest", "skin", flesh, grid(lambda u, v: ((0.064 + 0.012 * (1 - v) ** 2) * np.cos(u * 2 * PI) - 0.012 + 0.034 * v, 0.56 + 0.22 * v, (0.064 + 0.018 * (1 - v) ** 2) * np.sin(u * 2 * PI)), 56, 26, bend=lambda P, u, v: 0.007 * bump(np.abs(np.mod(u + 0.5, 1) - 0.5) * 2 * PI, 0.5 + 0.9 * v, 0.24) + 0.006 * bump(u, 0, 0.03) * bump(v, 0.45, 0.14) + 0.006 * bump(u, 1, 0.03) * bump(v, 0.45, 0.14)), wear=0.1)
    # Shirt collar: two crisp points folded over a knotted neckerchief
    for s in (1, -1):
        def collar(u, v, s=s):
            a = 0.30 + u * (PI - 0.28); r = 0.080 + 0.030 * v + 0.010 * np.sin(PI * v); point = np.exp(-(u / 0.20) ** 2); return r * np.cos(a) * 1.02 - 0.004 + 0.020 * v * point, 0.655 - v * (0.052 + 0.062 * point) + 0.018 * (1 - np.cos(a)) * 0.5, s * (r * np.sin(a) + 0.014 * v * point)
        B.add("chest", "cotton", shirt, grid(collar, 46, 12, False, thick=0.007), "s", wear=0.5)
        B.add("chest", "cotton", "8e2b2c", grid(lambda u, v, s=s: (0.096 + 0.020 * np.sin(v * PI) - 0.004 * v + 0.012 * v, 0.605 - 0.135 * v - 0.012 * np.abs(u - 0.5), s * (0.010 + 0.030 * v) + (u - 0.5) * (0.030 + 0.060 * v)), 12, 22, False, bend=lambda P, u, v: 0.006 * np.sin(u * 14 + v * 3), thick=0.007, flip=False), "", wear=0.4)
    B.add("chest", "cotton", "a23434", slab((0.018, 0.022, 0.024), (0.102, 0.600, 0), soft=0.7), wear=0.5)
    # The gilet: heavy waxed cotton, hanging open, with a quilted yoke, storm flap, piping and square pockets
    gap = lambda y: curve(y, (-0.20, 0.62), (0.05, 0.40), (0.30, 0.44), (0.50, 0.62), (0.62, 0.95)); lay = lambda P: 0.010 * bump(P[..., 1], 0.02, 0.05) * np.sin(P[..., 2] * 34) + creases(P, [((-0.02, 0.42, s * 0.22), (0.10, 0.14, s * 0.15), 0.016, 0.011) for s in (1, -1)] + [((-0.12, 0.20, s * 0.02), (-0.05, 0.05, s * 0.17), 0.016, 0.011) for s in (1, -1)] + [((0.12, 0.10, s * 0.09), (0.02, 0.01, s * 0.18), 0.013, 0.010) for s in (1, -1)] + [((-0.13, 0.36, 0.03), (-0.10, 0.12, -0.12), 0.015, 0.009), ((-0.13, 0.34, -0.04), (-0.10, 0.08, 0.11), 0.014, 0.008)], 3)
    def gilet(u, v): y = -0.19 + 0.785 * v; g = gap(y); a = g + u * (2 * PI - 2 * g); flare = 0.030 * np.clip(-y / 0.19, 0, 1) ** 1.5; return trunk(a, y, 0.020 + flare)
    side = lambda p: np.abs(p[:, 0] + 0.01) + 10 * (np.abs(p[:, 2]) < 0.1); yoke = lambda p: np.where(p[:, 0] < 0, p[:, 1] - 0.41 + 0.05 * bump(p[:, 2], 0, 0.1), 1); hem = lambda p: p[:, 1] + 0.165; back = lambda p: np.where((p[:, 0] < 0) & (p[:, 1] < 0.4), p[:, 2], 1)
    B.add("chest", "waxed", line_paint(wax, waxdark, side, yoke, hem, back), grid(gilet, 190, 120, False, bend=lambda P, u, v: lay(P), thick=0.012), "s", wear=0.75)
    for s in (1, -1):
        # Piped front edges, brass studs, and the storm flap on the right shoulder
        ys = np.linspace(-0.185, 0.56, 40); B.add("chest", "leather", cord, pipe([(lambda q: (float(q[0]), float(q[1]), float(q[2]) * s))(trunk(gap(y), y, 0.024 + 0.030 * max(0, -y / 0.19) ** 1.5)) for y in ys], 0.0085), wear=0.8)
        for y in (-0.10, 0.02, 0.14, 0.26):
            q = trunk(gap(y) + 0.13, y, 0.032 + 0.030 * max(0, -y / 0.19) ** 1.5); B.add("chest", "steel", brass, slab((0.006, 0.010, 0.010), (float(q[0]), y, float(q[2]) * s), s * float(gap(y) + 0.13), 0.6, 4), wear=0.8)
        def pocket(u, v, s=s, lift=0.030): y = -0.135 + 0.135 * v; q = trunk(0.92 + 0.62 * u, y, lift + 0.026 * np.clip(-y / 0.19, 0, 1) ** 1.5 + 0.012 * np.minimum(1, 6 * np.minimum(np.minimum(u, 1 - u), np.minimum(v, 1 - v)))); return q[0], q[1], q[2] * s
        B.add("chest", "waxed", line_paint(wax, waxdark), grid(pocket, 26, 20, False, thick=0.010), "s", wear=0.8)
        def flap(u, v, s=s): y = 0.012 - (0.050 + 0.016 * np.sin(PI * u)) * v; q = trunk(0.89 + 0.68 * u, y, 0.046 + 0.010 * v); return q[0], q[1], q[2] * s
        B.add("chest", "waxed", waxdark, grid(flap, 26, 10, False, thick=0.010), "s", wear=0.9); q = trunk(1.23, -0.036, 0.062); B.add("chest", "steel", brass, slab((0.006, 0.010, 0.010), (float(q[0]), -0.036, float(q[2]) * s), s * 1.23, 0.6, 4), wear=0.8)
        # Arm holes: a thick rolled edge
        B.add("chest", "leather", cord, grid(lambda u, v, s=s: ((0.096 + 0.010 * np.cos(v * 2 * PI)) * np.cos(u * 2 * PI) - 0.004, 0.508 + (0.112 + 0.010 * np.cos(v * 2 * PI)) * np.sin(u * 2 * PI), s * (0.212 - 0.050 * np.sin(u * 2 * PI) + 0.012 * np.sin(v * 2 * PI))), 60, 10), wear=0.7)
        # Turned-down cord collar
        def neck(u, v, s=s): a = 0.55 + u * (PI - 0.53); r = 0.098 + 0.042 * v + 0.012 * np.sin(PI * v); p = np.exp(-(u / 0.22) ** 2); return r * np.cos(a) * 1.05 - 0.008 + 0.018 * p * v, 0.642 - 0.070 * v - 0.055 * p * v + 0.026 * (1 - np.cos(a)) * 0.5, s * (r * np.sin(a) * 1.08 + 0.020 * p * v)
        B.add("chest", "twill", cord, grid(neck, 60, 14, False, bend=lambda P, u, v: 0.0022 * np.sin(u * 190), thick=0.013), wear=0.8)
    def yokeflap(u, v): a = 0.70 + 0.95 * u; y = 0.55 - (0.13 + 0.05 * u) * v; q = trunk(a, y, 0.040 + 0.010 * v); return q
    B.add("chest", "waxed", waxdark, grid(yokeflap, 34, 18, False, thick=0.010), "s", wear=0.9)
    # A strap across the chest that carries the sheaths, with a buckle
    def strap(u, v): a = u * 2 * PI; y = 0.235 + 0.215 * np.sin(a + 0.10) + (v - 0.5) * 0.038; q = trunk(a, y, 0.040); return q[0], q[1], q[2]
    B.add("chest", "leather", line_paint("6a4024", "2c180c"), grid(strap, 150, 7, bend=lambda P, u, v: 0.003 * np.sin(v * PI), thick=0.009), wear=0.9)
    q = trunk(0.22, 0.235 + 0.215 * math.sin(0.32), 0.056); at = [float(t) for t in q]; frame = [(at[0] + 0.004, at[1] + y, at[2] + z) for y, z in ((0.030, -0.024), (0.034, 0.020), (-0.022, 0.026), (-0.028, -0.018), (0.030, -0.024))]; B.add("chest", "steel", brass, pipe(frame, 0.0055, 7), wear=0.9); B.add("chest", "steel", brass, pipe([frame[0], tuple((np.array(frame[2]) + frame[1]) / 2)], 0.0035, 6), wear=0.9)

    # Hips, belt and the sheaths
    eggs = [heads.blob((-0.006, 0.075, 0), (0.128, 0.100, 0.176)), heads.blob((-0.030, -0.005, 0.082), (0.124, 0.118, 0.106)), heads.blob((-0.030, -0.005, -0.082), (0.124, 0.118, 0.106)), heads.blob((0.030, 0.000, 0), (0.080, 0.085, 0.080))]
    pelvis = heads.weld("x", eggs, 0.010, 6, 0); pin = [((0.10, 0.03, s * 0.02), (0.07, -0.04, s * 0.15), 0.013, 0.011) for s in (1, -1)] + [((0.09, -0.03, s * 0.02), (0.09, 0.05, s * 0.12), 0.012, 0.009) for s in (1, -1)]
    co = np.array([tuple(heads.back(v.co)) for v in pelvis.data.vertices]); nn = np.array([tuple(heads.back(v.normal)) for v in pelvis.data.vertices]); co = co + nn * creases(co, pin, 5)[:, None]
    for v, q in zip(pelvis.data.vertices, co): v.co = heads.put(q)
    B.add("hips", "twill", line_paint(trouser, "2c1e12", lambda p: np.where((p[:, 0] > 0), p[:, 2] - 0.012 * (p[:, 1] < 0.09), 1), lambda p: np.where(p[:, 0] > -0.05, (np.abs(p[:, 2]) - 0.105) - 0.5 * (p[:, 1] - 0.08), 1) + 5 * (p[:, 1] < 0.02), lambda p: np.where((p[:, 0] < 0), p[:, 2], 1)), pelvis, wear=0.5)
    belt = lambda u, v, y0=0.112, h=0.044, f=0.0: (lambda q: (q[0], np.broadcast_to(y0 + h * v, u.shape), q[2]))(trunk(u * 2 * PI, y0 + h * v - 0.12, 0.024 + f)); B.add("hips", "leather", "4a2c18", grid(belt, 110, 6, bend=lambda P, u, v: 0.003 * np.sin(v * PI), thick=0.010), wear=0.9)
    x = 0.112 + 0.030; B.add("hips", "steel", brass, pipe([(x, 0.106, -0.030), (x, 0.162, -0.030), (x, 0.162, 0.030), (x, 0.106, 0.030), (x, 0.106, -0.030)], 0.006, 7), wear=0.9); B.add("hips", "steel", brass, pipe([(x + 0.004, 0.134, -0.030), (x + 0.002, 0.134, 0.028)], 0.004, 6), wear=0.9)
    for s in (1, -1):
        for a in (0.55, 1.35, 2.5): q = trunk(a, 0.0, 0.036); B.add("hips", "twill", trouser, slab((0.006, 0.036, 0.012), (float(q[0]), 0.134, float(q[2]) * s), s * a, 0.35, 4), wear=0.6)
        def sheath(u, v, s=s): w = 0.030 * (1 - 0.45 * v ** 2) * np.minimum(1, (1 - v) * 9 + 0.05); return np.cos(u * 2 * PI) * w - 0.030 - 0.10 * v, 0.10 - 0.33 * v, s * (0.212 + 0.012 * v) + np.sin(u * 2 * PI) * 0.013
        B.add("hips", "leather", "6a4024", grid(sheath, 24, 40, ends=True), wear=0.9); B.add("hips", "steel", brass, grid(lambda u, v, s=s: (np.cos(u * 2 * PI) * 0.034 - 0.031, 0.075 + 0.026 * v, s * 0.213 + np.sin(u * 2 * PI) * 0.0165), 24, 4), wear=0.9)

    def arm(j, s):
        # Shoulder, upper arm and forearm as muscles under rolled sleeves
        def shape(a, y, fat=0.0):
            d = -y; r = curve(d, (-0.085, 0.004), (-0.07, 0.044), (-0.04, 0.072), (0.02, 0.087), (0.10, 0.078), (0.20, 0.067), (0.31, 0.054), (0.37, 0.052), (0.44, 0.058), (0.52, 0.052), (0.62, 0.037), (0.71, 0.031)); c = np.cos(a); z = np.sin(a) * s
            r = r + 0.014 * np.clip(c, 0, 1) ** 2 * bump(d, 0.20, 0.08) + 0.010 * np.clip(-c, 0, 1) ** 2 * bump(d, 0.13, 0.09) + 0.012 * np.clip(z, 0, 1) ** 2 * bump(d, 0.05, 0.07) + 0.011 * np.clip(z * 0.8 + c * 0.5, 0, 1) ** 2 * bump(d, 0.43, 0.06) + 0.008 * np.clip(-c, 0, 1) ** 4 * bump(d, 0.375, 0.025) - 0.006 * bump(np.abs(a - 1.0), 0, 0.3) * bump(d, 0.12, 0.05)
            return (r + fat) * c * (1 + 0.10 * step(0.55, 0.7, d)), y, (r + fat) * np.sin(a) * (1 - 0.14 * step(0.55, 0.7, d))
        B.add(j, "skin", flesh, grid(lambda u, v: shape(u * 2 * PI, -0.34 - 0.37 * v), 48, 60, bend=lambda P, u, v: 0.0035 * bump(np.mod(u * 2 * PI, 2 * PI), 1.2 + 1.5 * v, 0.12) * np.sin(PI * v)), wear=0.15)
        folds = [((0.07, -0.02, 0.02 * s), (-0.03, -0.12, 0.075 * s), 0.012, 0.010), ((0.03, 0.02, 0.07 * s), (0.06, -0.14, 0.05 * s), 0.012, 0.009), ((-0.07, -0.05, 0), (0.0, -0.17, -0.07 * s), 0.013, 0.010), ((0.075, -0.20, -0.02 * s), (-0.02, -0.27, 0.07 * s), 0.011, 0.012), ((0.07, -0.26, 0.03 * s), (-0.05, -0.23, 0.05 * s), 0.010, 0.010), ((0.07, -0.25, 0), (-0.02, -0.31, -0.065 * s), 0.010, 0.011), ((-0.065, -0.30, 0), (0.03, -0.33, 0.055 * s), 0.009, 0.010)]
        B.add(j, "cotton", shirt, grid(lambda u, v: shape(u * 2 * PI, 0.092 - 0.435 * v, (0.011 + 0.009 * v) * np.minimum(1, v / 0.07) - 0.004 * (v == 0)), 90, 90, bend=lambda P, u, v: creases(P, folds, 7 + s) * step(0.0, 0.2, v)), "sc", wear=0.4)
        for k in range(3): B.add(j, "cotton", shirt, grid(lambda u, v, k=k: shape(u * 2 * PI, -0.300 - 0.026 * k - (0.030 + 0.003 * np.sin(u * 13 + k)) * v, 0.026 + 0.009 * np.sin(PI * v) - 0.002 * k), 60, 8, bend=lambda P, u, v: 0.003 * np.sin(u * 25 + k * 2 + v * 2), thick=0.006), "sc", wear=0.6)
        # A leather wrist strap with a small buckle
        B.add(j, "leather", "5a3420", grid(lambda u, v: shape(u * 2 * PI, -0.615 - 0.050 * v, 0.007), 44, 6, thick=0.006), wear=0.9); q = shape(np.array(0.3), -0.64, 0.016); B.add(j, "steel", brass, slab((0.005, 0.016, 0.012), (float(q[0]), -0.64, float(q[2])), 0.3, 0.3, 4), wear=0.9)
    B.both("arm", arm)

    def hand(j, s):
        # A fist round the handle, knuckles forwards: palm, four jointed fingers and the thumb laid along the grip
        y = -FORE - 0.055; parts = [heads.blob((-0.020, y + 0.004, 0.004 * s), (0.027, 0.050, 0.040), (0, 0, 0)), heads.blob((-0.012, y + 0.044, 0), (0.030, 0.034, 0.032)), heads.blob((-0.008, y + 0.020, -0.028 * s), (0.026, 0.034, 0.020))]
        for i in range(4):
            fy = y + 0.026 - i * 0.0225; r = 0.0132 - 0.0008 * abs(i - 1.3); path = [(-0.026, fy + 0.004, 0.036 * s), (0.004, fy, 0.046 * s), (0.032, fy - 0.003, 0.036 * s), (0.043, fy - 0.004, 0.008 * s), (0.030, fy - 0.004, -0.018 * s), (0.010, fy - 0.002, -0.022 * s)]
            parts.append(pipe([V(path[k]).lerp(V(path[k + 1]), t) for k in range(5) for t in (0, .5)] + [V(path[-1])], [r * (1.10 if k % 2 == 0 else 0.95) for k in range(10)] + [r * 0.7], 10))
        parts.append(pipe([(-0.004, y + 0.034, -0.036 * s), (0.022, y + 0.030, -0.034 * s), (0.042, y + 0.012, -0.022 * s), (0.050, y - 0.012, -0.006 * s)], [0.018, 0.0165, 0.0155, 0.011], 12)); o = heads.weld("x", parts, 0.0036, 3, 0); B.add(j, "skin", flesh, o, wear=0.3)
    B.both("fore", hand)

    def leg(j, s):
        def shape(a, y, fat=0.0):
            d = -y; c = np.cos(a); z = np.sin(a) * s; r = curve(d, (-0.06, 0.075), (0.0, 0.112), (0.12, 0.108), (0.28, 0.090), (0.44, 0.072), (0.53, 0.066), (0.62, 0.068), (0.72, 0.066), (0.86, 0.050), (1.0, 0.044))
            r = r + 0.016 * np.clip(c * 0.9 + z * 0.4, 0, 1) ** 2 * bump(d, 0.24, 0.14) + 0.012 * np.clip(-c, 0, 1) ** 2 * bump(d, 0.20, 0.14) + 0.012 * np.clip(c, 0, 1) ** 3 * bump(d, 0.52, 0.035) + 0.022 * np.clip(-c, 0, 1) ** 2 * bump(d, 0.68, 0.09); return (r + fat) * c - 0.012 * step(0.5, 0.75, d), y, (r + fat) * np.sin(a)
        folds = [((0.10, -0.02, -0.05 * s), (0.04, -0.14, 0.11 * s), 0.016, 0.013), ((0.11, -0.07, -0.04 * s), (0.03, -0.22, 0.09 * s), 0.014, 0.010), ((-0.10, -0.10, 0), (0.0, -0.20, 0.10 * s), 0.016, 0.011), ((-0.07, -0.47, -0.03 * s), (0.05, -0.41, 0.06 * s), 0.013, 0.014), ((-0.07, -0.51, 0.03 * s), (0.05, -0.47, -0.06 * s), 0.012, 0.012), ((-0.075, -0.54, 0), (0.05, -0.60, 0.05 * s), 0.013, 0.014), ((-0.08, -0.57, -0.02 * s), (0.05, -0.63, -0.05 * s), 0.012, 0.012), ((0.07, -0.66, 0.02 * s), (-0.07, -0.72, 0.05 * s), 0.012, 0.012), ((0.06, -0.72, -0.03 * s), (-0.07, -0.76, 0.02 * s), 0.011, 0.012), ((0.065, -0.76, 0.03 * s), (-0.06, -0.79, -0.04 * s), 0.010, 0.012)]
        seam = lambda p: np.where(p[:, 2] * s > 0, p[:, 0] + 0.012, 1); inner = lambda p: np.where(p[:, 2] * s < 0, p[:, 0] + 0.012, 1)
        B.add(j, "twill", line_paint(trouser, "2c1e12", seam, inner), grid(lambda u, v: shape(u * 2 * PI, 0.055 - 0.875 * v, 0.010 + 0.014 * step(0.6, 0.95, v)), 90, 150, bend=lambda P, u, v: creases(P, folds, 11 + s)), wear=0.6)
        # Leather knee patches, stitched on
        def patch(u, v): a = (u - 0.5) * 1.9; y = -0.425 - 0.185 * v; return shape(a * (1 - 0.18 * np.abs(2 * v - 1) ** 4), y, 0.026 + 0.004 * np.minimum(1, 8 * np.minimum(np.minimum(u, 1 - u), np.minimum(v, 1 - v))))
        B.add(j, "leather", "7a5230", grid(patch, 30, 30, False, bend=lambda P, u, v: creases(P, folds, 11 + s), thick=0.007), wear=0.9)
        # Thick wool socks rolled over the boot
        B.add(j, "cotton", "cfc3a4", grid(lambda u, v: shape(u * 2 * PI, -0.775 - 0.075 * v, 0.022 + 0.016 * np.sin(PI * v)), 72, 14, bend=lambda P, u, v: 0.0035 * np.sin(u * 2 * PI * 26), thick=0.008), wear=0.5)
    B.both("leg", leg)

    def boot(j, s):
        f = -SHIN; x0 = -0.010; g = heads.blob
        parts = [g((x0 - 0.040, f + 0.075, 0), (0.062, 0.070, 0.050)), g((x0 + 0.030, f + 0.078, 0), (0.085, 0.066, 0.052)), g((x0 + 0.120, f + 0.056, 0.004 * s), (0.078, 0.046, 0.056)), g((x0 + 0.172, f + 0.052, 0.002 * s), (0.046, 0.040, 0.049)), pipe([(x0 - 0.012, f + 0.29, 0), (x0 - 0.012, f + 0.20, 0), (x0 - 0.004, f + 0.10, 0)], [0.066, 0.060, 0.064], 24)]
        o = heads.weld("x", parts, 0.0055, 5, 0)
        toe = lambda p: (p[:, 0] - 0.130) + 0.9 * (p[:, 2]) ** 2 * 10; heel = lambda p: np.where(p[:, 1] < f + 0.15, p[:, 0] + 0.045 - 0.3 * (p[:, 1] - f), 1); quarter = lambda p: np.where((p[:, 0] < 0.09) & (p[:, 1] < f + 0.22), (p[:, 1] - f - 0.150) + 0.75 * (p[:, 0] - 0.01), 1)
        def paint(p): c = line_paint(hide, "4a2a12", toe, heel, quarter)(p); m = np.clip((f + 0.050 - p[:, 1]) / 0.05 + (noise(p * 40) - 0.5) * 0.9, 0, 0.8)[:, None]; return c * (1 - m) + rgb("4a3826") * m
        B.add(j, "leather", paint, o, wear=0.9)
        B.add(j, "leather", dark, grid(lambda u, v: ((0.072 + 0.010 * np.sin(PI * v)) * np.cos(u * 2 * PI) + x0 - 0.012, f + 0.262 + 0.044 * v, (0.069 + 0.010 * np.sin(PI * v)) * np.sin(u * 2 * PI)), 48, 8, thick=0.012), wear=0.7)
        def sole(u, v, lo=0.0, hi=0.030, fat=0.0):
            a = u * 2 * PI; c, sn = np.cos(a), np.sin(a); x = 0.046 + (0.166 + fat) * np.sign(c) * np.abs(c) ** 0.8; w = curve(x, (-0.13, 0.046), (-0.05, 0.053), (0.02, 0.047), (0.11, 0.063), (0.19, 0.052), (0.22, 0.040)); return x + x0, f + lo + (hi - lo) * v, (w + fat) * np.sign(sn) * np.abs(sn) ** 0.7 + 0.002 * s
        B.add(j, "leather", "d8c49a", grid(lambda u, v: sole(u, v, 0.022, 0.040, 0.006), 70, 4, ends=True), wear=0.5); B.add(j, "leather", "2b1c12", grid(lambda u, v: sole(u, v, 0.010, 0.026, 0.004), 70, 4, ends=True), wear=0.6)
        for i in range(8): B.add(j, "leather", "2b1c12", slab((0.012, 0.010, 0.050 if 1 < i else 0.044), (x0 - 0.095 + i * 0.041, f + 0.009, 0.002 * s), soft=0.2, n=3), inked=False)
        # Laces criss-crossed up brass eyelets, and a bow
        def at(i, z): t = i / 5; return (x0 + 0.092 - 0.044 * t ** 0.7 + 0.012 * (1 - (z / 0.03) ** 2) * 0.6, f + 0.118 + 0.135 * t, z)
        for i in range(6):
            for k in (1, -1):
                B.add(j, "steel", brass, slab((0.005, 0.0065, 0.0065), at(i, 0.027 * k), soft=0.7, n=3), inked=False)
                if i < 5: a, b = at(i, 0.027 * k), at(i + 1, -0.027 * k); m = tuple((np.array(a) + b) / 2 + (0.011, 0.004 * k, 0)); B.add(j, "cotton", "d9cba8", pipe([a, m, b], 0.0045, 6), inked=False)
        for k in (1, -1): a = np.array(at(5, 0)); B.add(j, "cotton", "d9cba8", pipe([a + (0.010, 0.004, 0), a + (0.022, 0.016, 0.026 * k), a + (0.020, -0.004, 0.044 * k), a + (0.016, -0.014, 0.022 * k), a + (0.010, 0.002, 0)], 0.0045, 6), inked=False); B.add(j, "cotton", "d9cba8", pipe([a + (0.010, 0, 0), a + (0.018, -0.03, 0.014 * k), a + (0.020, -0.065, 0.018 * k)], 0.0042, 6), inked=False)
    B.both("shin", boot)

    def knife(j, s):
        # A hunting knife: clipped point, ground bevel, fuller, brass guard, riveted walnut handle
        L = 0.46; top = -0.075
        def blade(u, v):
            y = top - L * v; back = curve(v, (0, -0.026), (0.62, -0.027), (0.80, -0.019), (1, 0.013)); edge = curve(v, (0, 0.024), (0.10, 0.027), (0.45, 0.029), (0.72, 0.035), (0.90, 0.027), (1, 0.014)); k = np.abs(u * 2 - 1); t = np.where(k < 0.5, k / 0.5, 1); x = np.where(k < 0.5, edge + (back * 0.1 + edge * 0.2 - edge) * (k / 0.5), (back * 0.1 + edge * 0.2) + (back - back * 0.1 - edge * 0.2) * ((k - 0.5) / 0.5)); w = np.where(k < 0.5, 0.0075 * (k / 0.5), 0.0075) * (1 - 0.6 * v ** 4); w = w - 0.0035 * bump(k, 0.80, 0.07) * (1 - step(0.55, 0.62, v)); return x, y, w * np.sign(u - 0.5) * np.where(k > 0.999, 0, 1) * 1.6
        def tone(p): v = (top - p[:, 1]) / L; edge = curve(v, (0, 0.024), (0.10, 0.027), (0.45, 0.029), (0.72, 0.035), (0.90, 0.027), (1, 0.014)); k = step(0.026, 0.018, edge - p[:, 0])[:, None]; return rgb("8f9cab") * (1 - k) + rgb("eef4fa") * k
        B.add(j, "steel", tone, grid(blade, 41, 70, False), wear=0.6, sharp=True)
        B.add(j, "steel", brass, slab((0.052, 0.011, 0.017), (0, top + 0.006, 0), soft=0.45), wear=0.9)
        B.add(j, "wood", "5a2f1a", grid(lambda u, v: (np.cos(u * 2 * PI) * curve(v, (0, 0.017), (0.3, 0.021), (0.6, 0.017), (0.9, 0.022), (1, 0.014)), top + 0.012 + 0.150 * v, np.sin(u * 2 * PI) * 0.0145), 24, 30, ends=True), wear=0.8); B.add(j, "steel", brass, slab((0.024, 0.010, 0.017), (0, top + 0.165, 0), soft=0.5), wear=0.9)
    B.both("knife", knife)

    # The head: a grown face with cut planes, and hair in thick shaped locks swept across the brow
    p = dict(iris="5f8a96", adult=1.0, skin="e3a887", rosy="c96a55", stubble="a07252", lip="ad564e", shadow=0.55, wide=0.96, long=0.030, face=(0.056, 0.116, 0.130, 0.147, 0.152), square=2.65, jaw_y=0.006, chin=1, ridge=1, ears=0.9, eye=(0.160, 0.200, 0.068), eye_size=0.034, lid=0.46, lidcolour="cf9274", nose=dict(len=1.10, wide=0.80, down=0.004),
        brow=dict(colour="7a5330", y=0.243, arch=0.007, thick=0.0085, slant=0.006), mouth=dict(wide=0.052, curve=0.004, tilt=0.004, lips=0.85, y=0.040))
    skull = heads.skull(p); f = heads.Face(skull); tone = heads.skin_colour(p)
    def face_paint(q):
        c = tone(q); b, y = abs(q.z), q.y; front = max(0, min(1, (q.x - 0.03) / 0.08)); m = heads.mix; g = heads.bump
        c = m(c, heads.linear("9c5a48"), front * min(1, 0.50 * g(b, 0.112, 0.026) * g(y, 0.085, 0.034) + 0.55 * g(b, 0.066, 0.034) * g(y, 0.222, 0.012) + 0.40 * g(b, 0.030, 0.010) * g(y, 0.165, 0.045) + 0.45 * g(b, 0, 0.032) * g(y, 0.022, 0.007)))
        return m(c, heads.linear("ffd9b8"), front * min(1, 0.45 * g(b, 0.112, 0.022) * g(y, 0.158, 0.012) + 0.45 * g(b, 0, 0.007) * g(y, 0.175, 0.050) + 0.30 * g(b, 0, 0.05) * g(y, 0.285, 0.03) + 0.35 * g(b, 0, 0.022) * g(y, -0.030, 0.016)))
    heads.paint(skull, face_paint); B.add("head", "skin", None, skull, "", wear=0.15)
    for o in heads.mouth(p, f): B.add("head", "skin", None, o, "mouth", False, 0)
    lids, shut = heads.lids(p, f); B.add("head", "eye", None, lids, "lids", False, 0); B.add("head", "eye", None, shut, "shut", False, 0)
    for s, side in ((1, "brow_r"), (-1, "brow_l")):
        parts = []
        for k in range(3):
            pts = [f.at((0.022 + 0.088 * t) * s, 0.236 + (k - 1) * 0.0050 * (1 - t) + 0.017 * math.sin(math.pi * min(1, t * 0.72 + 0.05)) - 0.004, 0.005) for t in [i / 9 for i in range(10)]]; parts.append(heads.tube(pts, [0.0072 * (0.75 + 0.4 * math.sin(math.pi * min(1, i / 9 + 0.25))) * (1 - 0.7 * max(0, i / 9 - 0.6) / 0.4) for i in range(10)], n=6))
        o = heads.weld(side, parts, 0.0028, 1, 0); heads.paint(o, lambda q: heads.linear("7a5330")); heads.pivot(o, f.at(0.066 * s, 0.240)); B.add("head", "hair", None, o, side, False, 0.2)
    # Hair sculpted in thick clumps: short sides, and a long top swept forwards and across, so the ends hang over one brow
    def sweep(q, start, t): f = max(0, min(1, (q.x - 0.02) / 0.13)); return (0.95 - 0.80 * f, 0.16 - 0.95 * f * (0.25 + 1.1 * t), 0.55 + 0.25 * f)
    def swept_back(q, start, t): return (-0.55, -0.70, 0.35 * (1 if start.z > 0 else -1))
    look = dict(p, hair=dict(dark="6b4826", light="e2b66c", seed=9, close=0.012, cell=0.0042, smooth=1, faces=26000, line=[(0, 0.332), (35, 0.318), (62, 0.265), (74, 0.205), (100, 0.215), (125, 0.12), (180, 0.03)], locks=[
        dict(n=46, a=(-58, 30), y=(0.378, 0.430), r=0.0165, len=0.195, lift=0.050, flat=0.62, flow=sweep, messy=0.10, both=False), dict(n=34, a=(-80, 40), y=(0.430, 0.462), r=0.0185, len=0.250, lift=0.066, flat=0.62, flow=sweep, messy=0.10, both=False),
        dict(n=40, a=(60, 180), y=(0.38, 0.458), r=0.0170, len=0.170, lift=0.034, flat=0.6, flow=swept_back, messy=0.14), dict(n=64, a=(72, 180), y=(0.13, 0.37), r=0.0115, len=0.085, lift=0.007, flat=0.6, flow=heads.sides, messy=0.10)]))
    B.add("head", "hair", None, heads.hair(look), "", wear=0.8)

    head = (0.022, 0.745, 0); places = dict(chest=(0, 0.12, 0), hips=(0, 0, 0), head=(0.022, 0.865, 0))
    for s, k in ((1, "r"), (-1, "l")): places.update({"arm_" + k: (0, 0.12 + SH[1], s * (SH[2] + 0.10)), "fore_" + k: (0, 0.12 + SH[1] - UPPER, s * (SH[2] + 0.10)), "knife_" + k: (0, 0.12 + SH[1] - UPPER - FORE - 0.05, s * (SH[2] + 0.10)), "leg_" + k: (0, 0, s * 0.10), "shin_" + k: (0, -THIGH, s * 0.10)})
    B.finish("perfect_tom", places)


if __name__ == "__main__":
    want = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else ["perfect_tom"]
    for name in want: globals()[name]()
