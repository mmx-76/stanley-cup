# Builds the fighters' heads in Blender and saves them for the game.
#   tools\blender\blender.exe -b --factory-startup -P art\heads.py -- tom luc      (no names: all of them)
# Each person is one entry in PEOPLE below. The .blend files land in art\blend, the game's copies in models\.
# Everything here is in the game's directions: x forwards, y up, z to the side. put() turns that into Blender's.
import bpy, bmesh, math, os, random, sys
from mathutils import Vector, noise
from mathutils.bvhtree import BVHTree

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
V = Vector


def put(p): return V((p[0], -p[2], p[1]))
def back(p): return V((p[0], p[2], -p[1]))
def bump(x, at, wide): return math.exp(-((x - at) / wide) ** 2)
def mix(a, b, t): return [p + (q - p) * t for p, q in zip(a, b)]
def linear(h):
    c = [int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)]
    return [x / 12.92 if x <= 0.04045 else ((x + 0.055) / 1.055) ** 2.4 for x in c]


# ------------------------------------------------------------------ building blocks

DETAIL = 1.0
def new_mesh(name, verts, faces):
    m = bpy.data.meshes.new(name); m.from_pydata([put(v) for v in verts], [], faces); m.update()
    o = bpy.data.objects.new(name, m); bpy.context.collection.objects.link(o); return o


def blob(c, r, turn=(0, 0, 0)):
    from mathutils import Euler
    e = Euler([math.radians(t) for t in turn]).to_matrix(); verts, faces = [], []; n, k = 28, 16
    for j in range(k + 1):
        t = math.pi * j / k
        for i in range(n):
            a = math.tau * i / n; verts.append(V(c) + e @ V((r[0] * math.sin(t) * math.cos(a), r[1] * math.cos(t), r[2] * math.sin(t) * math.sin(a))))
    for j in range(k):
        for i in range(n): faces.append((j * n + i, j * n + (i + 1) % n, (j + 1) * n + (i + 1) % n, (j + 1) * n + i))
    return verts, faces


def tube(points, radii, flat=1.0, out=None, n=8):
    """A tapering tube through some points. flat squashes it towards 'out', like a lock of hair lying on the head."""
    verts, faces = [], []
    for i, p in enumerate(points):
        d = (points[min(i + 1, len(points) - 1)] - points[max(i - 1, 0)]).normalized()
        o = (out(p) if out else V((1, 0, 0))); o = (o - d * o.dot(d)); o = o.normalized() if o.length > 1e-6 else d.orthogonal().normalized(); s = d.cross(o)
        for k in range(n):
            a = math.tau * k / n; verts.append(p + (s * math.cos(a) + o * math.sin(a) * flat) * radii[i])
    for i in range(len(points) - 1):
        for k in range(n): faces.append((i * n + k, i * n + (k + 1) % n, (i + 1) * n + (k + 1) % n, (i + 1) * n + k))
    faces.append(tuple(reversed(range(n)))); faces.append(tuple(range((len(points) - 1) * n, len(points) * n)))
    return verts, faces


def join(parts):
    verts, faces = [], []
    for v, f in parts:
        b = len(verts); verts += v; faces += [tuple(i + b for i in q) for q in f]
    return verts, faces


def weld(name, parts, voxel, smooth, keep):
    """Melts the parts into one skin, smooths it and thins it out."""
    o = new_mesh(name, *join(parts))
    m = o.modifiers.new("weld", "REMESH"); m.mode = "VOXEL"; m.voxel_size = voxel
    if smooth: s = o.modifiers.new("smooth", "SMOOTH"); s.factor = 0.5; s.iterations = smooth
    return bake(o)


def bake(o):
    d = bpy.context.evaluated_depsgraph_get(); m = bpy.data.meshes.new_from_object(o.evaluated_get(d)); old = o.data; o.modifiers.clear(); o.data = m; bpy.data.meshes.remove(old); return o


def thin(o, faces):
    if len(o.data.polygons) * 2 > faces: m = o.modifiers.new("thin", "DECIMATE"); m.ratio = min(1, faces / (len(o.data.polygons) * 2)); bake(o)
    return o


def move(o, f):
    for v in o.data.vertices: v.co = put(f(back(v.co)))
    o.data.update()


def paint(o, f):
    o.data.materials.clear(); a = o.data.color_attributes.new("Col", "FLOAT_COLOR", "POINT")
    for i, v in enumerate(o.data.vertices): a.data[i].color = (*f(back(v.co)), 1)
    o.data.polygons.foreach_set("use_smooth", [True] * len(o.data.polygons)); return o


class Face:
    """Looks up where the skin is, so lips and brows can lie on it."""
    def __init__(self, o): d = bpy.context.evaluated_depsgraph_get(); self.t = BVHTree.FromObject(o, d)
    def at(self, z, y, lift=0):
        hit, n, _, _ = self.t.ray_cast(put((1, y, z)), put((-1, 0, 0)))
        if hit is None: return V((0.12, y, z))
        n = back(n); return back(hit) + (n if n.x > 0 else V((1, 0, 0))) * lift
    def patch(self, name, f, lift, n=24, k=5, puff=0):
        verts, faces = [], []
        for j in range(k + 1):
            for i in range(n + 1):
                s, t = i / n * 2 - 1, j / k; z, y = f(s, t); verts.append(self.at(z, y, lift + puff * math.sqrt(max(0, 4 * t * (1 - t))) * (1 - abs(s) ** 3)))
        for j in range(k):
            for i in range(n): q = j * (n + 1) + i; faces.append((q, q + 1, q + n + 2, q + n + 1))
        o = new_mesh(name, verts, faces); b = bmesh.new(); b.from_mesh(o.data)
        b.normal_update()
        if sum((back(q.normal).x for q in b.faces)) < 0: bmesh.ops.reverse_faces(b, faces=b.faces)
        b.to_mesh(o.data); b.free(); return o


# ------------------------------------------------------------------ a head

def skull(p):
    w, long = p.get("wide", 1), p.get("long", 0); n = p.get("nose", {}); nl, nw, nd = n.get("len", 1), n.get("wide", 1), n.get("down", 0)
    chin, jaw_y, square = p.get("chin", 0), p.get("jaw_y", 0.03) - long * 0.7, p.get("square", 2.3)
    # The face is one smooth surface from the chin to the forehead. "face" gives its half widths: chin, jaw corner, mouth, cheekbone, temple
    c, j, m, k, t = p["face"]; low = -0.060 - long
    wide = [(low, c * 0.55), (low + 0.022, c), (jaw_y, j), (0.075, m), (0.150, k), (0.230, t), (0.335, t * 0.93)]
    front = [(low, 0.128), (low + 0.018, 0.168 + 0.010 * chin), (low + 0.042, 0.176 + 0.010 * chin), (0.012 - long * 0.5, 0.171), (0.055, 0.184), (0.130, 0.190), (0.200, 0.187), (0.290, 0.182), (0.335, 0.165)]
    rear = [(low, 0.060), (low + 0.03, 0.020), (jaw_y, -0.050), (0.110, -0.100), (0.335, -0.130)]
    def along(keys, y):
        """A smooth curve through the keys that never overshoots them."""
        if y <= keys[0][0]: return keys[0][1]
        for (y0, v0), (y1, v1) in zip(keys, keys[1:]):
            if y <= y1:
                n = keys.index((y1, v1)); slope = (v1 - v0) / (y1 - y0); before = (v0 - keys[n - 2][1]) / (y0 - keys[n - 2][0]) if n > 1 else slope; after = (keys[n + 1][1] - v1) / (keys[n + 1][0] - y1) if n + 1 < len(keys) else slope
                a = 2 * before * slope / (before + slope) if before * slope > 0 else 0; b = 2 * after * slope / (after + slope) if after * slope > 0 else 0; u, h = (y - y0) / (y1 - y0), y1 - y0
                return (2 * u ** 3 - 3 * u * u + 1) * v0 + (u ** 3 - 2 * u * u + u) * h * a + (3 * u * u - 2 * u ** 3) * v1 + (u ** 3 - u * u) * h * b
        return keys[-1][1]
    verts, faces, n, rows = [], [], 64, 48
    for a in range(rows + 1):
        y = low + (0.335 - low) * a / rows; w2, f2, b2 = along(wide, y), along(front, y), along(rear, y); mid, half = (f2 + b2) / 2, (f2 - b2) / 2; e = 2 / (square + (2.1 - square) * max(0, min(1, (y - 0.08) / 0.12)))
        for i in range(n): g = math.tau * i / n; x, z = math.cos(g), math.sin(g); verts.append(V((mid + half * math.copysign(abs(x) ** e, x), y, w2 * math.copysign(abs(z) ** e, z))))
    for a in range(rows):
        for i in range(n): faces.append((a * n + i, a * n + (i + 1) % n, (a + 1) * n + (i + 1) % n, (a + 1) * n + i))
    faces += [tuple(range(n))[::-1], tuple(range(rows * n, rows * n + n))]
    parts = [blob((-0.025, 0.255, 0), (0.205, 0.205, 0.182 * w)), (verts, faces)]
    for s in (-1, 1):
        parts.append(blob((0.140, 0.254, 0.054 * s), (0.044, 0.018 + 0.006 * p.get("ridge", 0), 0.062)))
        e = p.get("ears", 1); parts += [blob((-0.022, 0.165, (0.180 * w + 0.022 * e) * s), (0.040, 0.062, 0.020), (0, (24 + 12 * e) * s, -8)), blob((-0.012, 0.124, (0.170 * w + 0.014 * e) * s), (0.020, 0.024, 0.014))]
        parts.append(blob((0.184 + 0.010 * nl, 0.115 - nd, 0.022 * s * nw), (0.022, 0.016, 0.017)))
    top, tip = V((0.186, 0.232, 0)), V((0.190 + 0.021 * nl, 0.127 - nd, 0)); parts.append(tube([top.lerp(tip, t) for t in (0, .25, .5, .75, 1)], [0.014, 0.016, 0.0185 * nw, 0.0225 * nw, 0.0245 * nw], n=16)); parts.append(blob(tip, (0.026, 0.0235, 0.0265 * nw)))
    o = weld("skin", parts, 0.0065, 7, 0); eye = p["eye"]

    def shape(q):
        x, y, z = q; f = max(0, min(1, (x - 0.06) / 0.08)); b = abs(z); y0 = eye[1]
        d = -0.030 * bump(b, eye[2], 0.040) * bump(y, y0 - 0.002, 0.030)               # eye sockets
        d += -0.007 * bump(b, 0.052, 0.012) * bump(y, 0.075, 0.03) + 0.004 * bump(b, 0.082, 0.02) * bump(y, 0.075, 0.03)   # smile lines
        d += -0.006 * bump(b, 0, 0.010) * bump(y, 0.082 - nd, 0.014) - 0.008 * bump(b, 0, 0.05) * bump(y, 0.008 - long * 0.5, 0.012)
        if p.get("adult"):
            # Planes of a grown face: cheekbones, hollows under them, a brow that shades the eyes, a cut jaw
            g = p["adult"]; d += g * (0.008 * bump(b, 0.112, 0.026) * bump(y, 0.150, 0.020) - 0.013 * bump(b, 0.108, 0.026) * bump(y, 0.078, 0.030) + 0.007 * bump(b, 0.060, 0.034) * bump(y, 0.240, 0.012) - 0.006 * bump(b, 0, 0.018) * bump(y, 0.238, 0.014) - 0.006 * bump(b, 0.060, 0.016) * bump(y, 0.125, 0.030) + 0.008 * bump(b, 0, 0.032) * bump(y, -0.030 - long, 0.022))
        ear = max(0, min(1, (b - 0.186 * w) / 0.012)) * bump(y, 0.17, 0.034) * bump(x, -0.012, 0.020)
        return V((x + d * f, y, z - math.copysign(0.014 * ear, z)))
    move(o, shape); return thin(o, 9000)


def skin_colour(p):
    base, rosy, shade, lip = [linear(p[k]) for k in ("skin", "rosy", "stubble", "lip")]; amount = p.get("shadow", 0); long = p.get("long", 0)
    def f(q):
        x, y, z = q; b = abs(z); c = base
        c = mix(c, rosy, 0.75 * bump(b, 0.105, 0.045) * bump(y, 0.125, 0.045) * (x > 0.03) + 0.45 * bump(b, 0, 0.03) * bump(y, 0.12, 0.03) * (x > 0.2))
        if b > 0.176: c = mix(c, rosy, 0.6 * bump(y, 0.16, 0.06) * bump(x, -0.02, 0.05))
        beard = max(0, min(1, (0.07 - y) / 0.035)) * max(0, min(1, (x + 0.02) / 0.06)) * (y > -0.09 - long); lipside = bump(b, 0, 0.055) * bump(y, 0.09, 0.012) * (x > 0.15)
        return mix(c, shade, amount * max(beard, lipside))
    return f


def hair(p, centre=V((-0.025, 0.25, 0)), r=V((0.212, 0.212, 0.190))):
    h = p["hair"]; rng = random.Random(h.get("seed", 3)); w = p.get("wide", 1); r = V((r.x, r.y, r.z * w)); parts = []
    out = lambda q: V(((q.x - centre.x) / r.x ** 2, (q.y - centre.y) / r.y ** 2, (q.z - centre.z) / r.z ** 2)).normalized()
    def level(q): d = q - centre; return math.sqrt((d.x / r.x) ** 2 + (d.y / r.y) ** 2 + (d.z / r.z) ** 2)
    line = h["line"]         # how low the hair comes, by angle from the front
    def low(a): a = abs(math.degrees(a)); return next((y0 + (y1 - y0) * (a - a0) / (a1 - a0) for (a0, y0), (a1, y1) in zip(line, line[1:]) if a0 <= a <= a1), line[-1][1])
    # Close layer over the scalp
    n, k = 72, 26; verts, faces = [], []; close = h.get("close", 0.012)
    for j in range(k + 1):
        for i in range(n):
            a = math.tau * i / n - math.pi; y0 = low(a); y1 = centre.y + r.y; y = y0 + (y1 - y0) * math.sin(j / k * math.pi / 2); g = min(1, j / 4)
            s = math.sqrt(max(0, 1 - ((y - centre.y) / r.y) ** 2)); d = V((math.cos(a) * r.x * s, y - centre.y, math.sin(a) * r.z * s)); verts.append(centre + d + out(centre + d) * (close * g - 0.006) if d.length > 1e-6 else centre + d)
    for j in range(k):
        for i in range(n): faces.append((j * n + i, j * n + (i + 1) % n, (j + 1) * n + (i + 1) % n, (j + 1) * n + i))
    b = len(verts); verts.append(centre + V((0, -0.02, 0))); faces += [(b, (i + 1) % n, i) for i in range(n)]
    parts.append((verts, faces))
    # Locks: each starts on the scalp and is combed along by flow(position, start) while lying on the head
    for lock in h["locks"]:
        for _ in range(lock["n"]):
            a = math.radians(rng.uniform(*lock["a"])) * (rng.choice((-1, 1)) if lock.get("both", True) else 1); up = rng.uniform(*lock["y"]); s = math.sqrt(max(0, 1 - ((up - centre.y) / r.y) ** 2))
            q = centre + V((math.cos(a) * r.x * s, up - centre.y, math.sin(a) * r.z * s)); start = q.copy(); size = lock["r"] * rng.uniform(0.75, 1.25); length = lock["len"] * rng.uniform(0.8, 1.2); steps = 12; pts = []; curl = rng.uniform(0, 6.28); d = None; lift = lock.get("lift", 0.012)
            for i in range(steps):
                t = i / (steps - 1); pts.append(q.copy()); want = V(lock["flow"](q, start, t)); wave = lock.get("wave", 0)
                want = want.normalized() + V((0, 0, 1)).cross(want).normalized() * 0 + V((rng.uniform(-1, 1), rng.uniform(-1, 1), rng.uniform(-1, 1))) * lock.get("messy", 0.12)
                if wave: side = out(q).cross(want).normalized(); want += side * math.sin(curl + t * lock.get("turns", 7)) * wave
                d = want.normalized() if d is None else (d * 0.45 + want.normalized() * 0.55).normalized(); q = q + d * length / steps
                deep = 1 + lift * (0.4 + 1.2 * math.sin(math.pi * min(1, t * 1.15))) / 0.2; l = level(q)
                if l < deep: q = centre + (q - centre) * (deep / l)
                elif not lock.get("free") and l > deep: q = centre + (q - centre) * ((deep + (l - deep) * 0.5) / l)
            parts.append(tube(pts, [size * (0.75 + 0.5 * math.sin(math.pi * min(1, i / steps * 1.3))) * (1 if i < steps * 0.55 else max(0.10, 1 - (i / steps - 0.55) / 0.47)) for i in range(steps)], lock.get("flat", 0.6), out))
    if "coils" in h:
        # Ringlets: each springs out of the scalp, turns over and hangs, winding round its own middle line. They stay separate, not melted together
        for c in h["coils"]:
            for i in range(c["n"]):
                a = math.radians(c["a"][0] + (c["a"][1] - c["a"][0]) * ((i * 0.618034) % 1)) * (1 if i % 2 else -1); up = c["y"][0] + (c["y"][1] - c["y"][0]) * ((i * 0.754878 + 0.3) % 1); s = math.sqrt(max(0, 1 - ((up - centre.y) / r.y) ** 2))
                q = centre + V((math.cos(a) * r.x * s, up - centre.y, math.sin(a) * r.z * s)); n = out(q); far, fall = c["out"] * rng.uniform(0.8, 1.2), c["fall"] * rng.uniform(0.75, 1.25); flat = V((n.x, 0, n.z)); flat = flat.normalized() if flat.length > 0.05 else V((1, 0, 0)); ph = rng.uniform(0, 6.28); steps = 40; pts = []
                line = lambda t: q + n * far * math.sin(t * 1.9) + flat * far * 0.45 * t + V((0, -1, 0)) * fall * t * t
                # A flat ribbon wound round the middle line, each turn touching the next, so a lock reads as one fat curl that narrows to a tip
                faces_out = []
                for k in range(steps):
                    t = k / (steps - 1); p0 = line(t); d = (line(t + 0.02) - line(t - 0.02)).normalized(); side = d.cross(V((0.3, 0.1, 1))).normalized(); w = d.cross(side); g = ph + t * c["turns"] * math.tau; e = c["wide"] * (0.45 + 0.55 * min(1, t * 4)) * (1 - 0.75 * max(0, (t - 0.45) / 0.55) ** 1.5); ray = side * math.cos(g) + w * math.sin(g); pts.append(p0 + ray * e); faces_out.append(ray)
                look = {tuple(p): o for p, o in zip(pts, faces_out)}
                parts.append(tube(pts, [c["r"] * (1 - 0.85 * max(0, (k / (steps - 1) - 0.5) / 0.5) ** 1.6) for k in range(steps)], c.get("flat", 0.5), lambda p: look[tuple(p)], n=8))
        o = new_mesh("hair", *join(parts)); dark, light = linear(h["dark"]), linear(h["light"]); return paint(o, lambda q: mix(dark, light, max(0, min(1, (level(q) - 1.10) / 0.5 + 0.35 * noise.noise(q * 30)))))
    o = weld("hair", parts, h.get("cell", 0.0055), h.get("smooth", 2), 0); thin(o, h.get("faces", 15000)); dark, light = linear(h["dark"]), linear(h["light"])
    # Lighter where a lock sticks out, darker in the gaps and at the roots
    return paint(o, lambda q: mix(dark, light, max(0, min(1, (level(q) - 1.03) / 0.16 + 0.35 * noise.noise(V((q.x * 40, q.y * 14, q.z * 40))) - h.get("roots", 0) * max(0, min(1, (q.y - 0.30) / 0.12))))))


def mouth(p, f):
    m = p["mouth"]; w, y0, curve, tilt = m["wide"], m.get("y", 0.048) - p.get("long", 0) * 0.4, m["curve"], m.get("tilt", 0); lip = linear(p["lip"]); teeth = m.get("teeth", 0); fat = m.get("lips", 1); out = []
    mid = lambda s: y0 + curve * s * s + tilt * s
    top = lambda s: mid(s) + teeth * 0.35 * (1 - s * s) ** 0.7; low = lambda s: mid(s) - teeth * 0.65 * (1 - s * s) ** 0.7
    if teeth:
        out.append(paint(f.patch("teeth", lambda s, t: (s * w * 0.97, low(s) + (top(s) - low(s)) * t), 0.0025, 30, 4), lambda q: linear("fffdf6")))
        out.append(paint(f.patch("gap", lambda s, t: (s * w * 1.0, low(s) - 0.001 + 0.0055 * (1 - s * s) * t), 0.0032, 30, 1), lambda q: linear("7a2632")))
    else: out.append(paint(f.patch("gap", lambda s, t: (s * w * 1.05, mid(s) - 0.0016 + 0.0035 * t), 0.0075, 30, 1), lambda q: linear("7c3437")))
    bow = lambda s: 0.0085 * fat * (1 - abs(s) ** 2.2) * (1 - 0.28 * bump(s, 0, 0.16))
    out.append(paint(f.patch("lip", lambda s, t: (s * w * 1.04, top(s) + bow(s) * t), 0.002, 30, 5, 0.006 * fat), lambda q: lip))
    out.append(paint(f.patch("lip", lambda s, t: (s * w * 0.98, low(s) - 0.0115 * fat * (1 - abs(s) ** 2.4) * t), 0.002, 30, 5, 0.007 * fat), lambda q: mix(lip, [1, 0.75, 0.72], 0.12)))
    return out


def group(name, objs):
    bpy.ops.object.select_all(action="DESELECT")
    for o in objs: o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    if len(objs) > 1: bpy.ops.object.join()
    o = bpy.context.view_layer.objects.active; o.name = o.data.name = name; return o


def pivot(o, at):
    c = put(at)
    for v in o.data.vertices: v.co -= c
    o.location = c


def outwards(o, centre):
    b = bmesh.new(); b.from_mesh(o.data); b.normal_update()
    if sum(back(q.normal).dot(back(q.calc_center_median()) - centre) for q in b.faces) < 0: bmesh.ops.reverse_faces(b, faces=b.faces)
    b.to_mesh(o.data); b.free(); return o


def lids(p, f):
    """Skin over the top of each eye with a dark lash line, and the shut version for blinking."""
    x, y, z = p["eye"]; e = p["eye_size"]; heavy = p.get("lid", 0.25); skin, lash = linear(p.get("lidcolour", p["skin"])), linear("2a1a18"); open_, shut = [], []; tint = skin if "lidcolour" in p else mix(skin, linear(p["rosy"]), 0.3)
    for s in (-1, 1):
        def shell(name, a0, a1, grow, colour, n=20, k=6):
            verts, faces = [], []
            for j in range(k + 1):
                for i in range(n + 1):
                    u, t = (i / n * 2 - 1) * 1.45, a0 + (a1 - a0) * j / k; c = V((math.cos(t) * math.cos(u) * e * 0.80 * grow, math.sin(t) * e * 0.86 * grow, math.sin(u) * math.cos(t * 0.55) * e * 1.06 * grow))
                    g = math.radians(-14 * s); c = V((c.x * math.cos(g) + c.z * math.sin(g), c.y, -c.x * math.sin(g) + c.z * math.cos(g))); verts.append(V((x, y, z * s)) + c)
            for j in range(k):
                for i in range(n): q = j * (n + 1) + i; faces.append((q, q + n + 1, q + n + 2, q + 1))
            return paint(outwards(new_mesh(name, verts, faces), V((x, y, z * s))), lambda q: colour)
        def cap(name, grow, wide, colour, up=0.0, over=0.0):
            """A round patch on the eyeball: the iris, the pupil, the glint."""
            verts, faces = [], []; g = math.radians(-14 * s)
            for j in range(6):
                for i in range(20):
                    t, a = wide * j / 5, math.tau * i / 20; d = V((1, 0, 0)) * math.cos(t) + V((0, math.sin(a), math.cos(a))) * math.sin(t); d = (d + V((0, up, over))).normalized()
                    d = V((d.x * math.cos(-g * 0.6) + d.z * math.sin(-g * 0.6), d.y, -d.x * math.sin(-g * 0.6) + d.z * math.cos(-g * 0.6))); c = V((d.x * e * 0.80, d.y * e * 0.86, d.z * e * 1.06)) * grow
                    c = V((c.x * math.cos(g) + c.z * math.sin(g), c.y, -c.x * math.sin(g) + c.z * math.cos(g))); verts.append(V((x, y, z * s)) + c)
            for j in range(5):
                for i in range(20): faces.append((j * 20 + i, (j + 1) * 20 + i, (j + 1) * 20 + (i + 1) % 20, j * 20 + (i + 1) % 20))
            return paint(outwards(new_mesh(name, verts, faces), V((x, y, z * s))), lambda q: colour)
        iris = linear(p["iris"]); open_ += [cap("white", 1.0, 1.5, linear("fbf8f3")), cap("ring", 1.015, 0.64, [c * 0.35 for c in iris], -0.03), cap("iris", 1.03, 0.55, iris, -0.03), cap("pupil", 1.045, 0.26, linear("120d10"), -0.03), cap("glint", 1.06, 0.10, [1, 1, 1], 0.22, 0.2)]
        a = 1.0 - heavy * 1.3
        open_ += [shell("lid", a, 1.75, 1.10, tint), shell("lash", a - 0.10, a + 0.05, 1.14, lash, k=2), shell("under", -1.6, -0.78, 1.07, tint)]
        shut += [shell("lid", -1.5, 1.75, 1.10, tint, k=12), shell("lash", -0.42, -0.24, 1.15, lash, k=2)]
    return group("lids", open_), group("shut", shut)


def tache(p, f):
    t = p["tache"]; rng = random.Random(9); locks = []; dark, light = linear(t["dark"]), linear(t["light"])
    for i in range(90):
        s = rng.uniform(-1, 1); z = s * t["wide"]; y = t["y"] - 0.010 * abs(s) ** 1.6 + rng.uniform(-0.5, 0.9) * t["thick"]; sg = 1 if s >= 0 else -1
        g = [f.at(z + sg * u * 0.024, y - u * (0.012 + 0.010 * abs(s)), 0.005 + 0.006 * math.sin(math.pi * min(1, u + 0.2))) for u in (0, 0.33, 0.66, 1)]; locks.append(tube(g, [0.0045, 0.0055, 0.0042, 0.0014], n=6))
    o = weld("tache", locks, 0.0030, 1, 0); thin(o, 4000); return paint(o, lambda q: mix(dark, light, max(0, min(1, 0.5 + noise.noise(V((q.x * 60, q.y * 40, q.z * 90)))))))


def build(name, p):
    bpy.ops.wm.read_factory_settings(use_empty=True); random.seed(1)
    head = skull(p); f = Face(head); head = paint(head, skin_colour(p)); pieces = [group("skin", [head]), hair(p)]
    pieces.append(group("mouth", mouth(p, f))); pieces += lids(p, f)
    if "extra" in p: pieces += p["extra"](p, f)
    b = p["brow"]; bc = linear(b["colour"])
    for s, side in ((1, "brow_r"), (-1, "brow_l")):
        rng = random.Random(5); locks = []; x0, x1 = b.get("from", 0.026), b.get("to", 0.128)
        for i in range(b.get("n", 26)):
            t = i / (b.get("n", 26) - 1); z = x0 + (x1 - x0) * t; y = b["y"] + b["arch"] * math.sin(math.pi * min(1, t * 0.8 + 0.12)) - 0.016 * max(0, t - 0.6) + b.get("slant", 0) * t; thick = b["thick"] * (0.75 + 0.5 * math.sin(math.pi * min(1, t + 0.2))) * (1 - 0.55 * max(0, t - 0.55) / 0.45)
            for k in range(3):
                dy = (k - 1) * thick * 0.55 + rng.uniform(-1, 1) * thick * 0.15; g = [f.at((z + u * 0.020) * s, y + dy + u * 0.007 * (1 - 1.7 * t), 0.004) for u in (0, 0.33, 0.66, 1)]; locks.append(tube(g, [thick * 0.42, thick * 0.46, thick * 0.34, thick * 0.12], n=6))
        o = weld(side, locks, 0.003, 1, 0); thin(o, 1200); paint(o, lambda q: bc); pivot(o, f.at((x0 + x1) / 2 * s, b["y"])); pieces.append(o)
    if "tache" in p: pieces.append(tache(p, f))
    if "glasses" in p:
        g = p["glasses"]; x, y, z = g["at"]; parts = []; rad = g["r"]; turn = math.radians(10)
        for s in (-1, 1):
            ring = [V((x - 0.02 - abs(rad * math.cos(a)) * 0 + math.cos(a) * s * rad * -math.sin(turn) * s, y + math.sin(a) * rad * 0.96, z * s + math.cos(a) * rad)) for a in [math.tau * i / 32 for i in range(33)]]
            parts.append(tube(ring, [0.0062] * 33, n=8)); parts.append(tube([V((x - 0.028, y + 0.012, (z + rad) * s)), V((0.09, y + 0.014, 0.196 * s)), V((-0.02, y + 0.012, 0.206 * s)), V((-0.075, y - 0.02, 0.200 * s))], [0.0062, 0.006, 0.0055, 0.004], n=8))
        parts.append(tube([V((x - 0.012, y + 0.012, -(z - rad))), V((x + 0.004, y + 0.022, 0)), V((x - 0.012, y + 0.012, z - rad))], [0.006] * 3, n=8))
        pieces.append(paint(new_mesh("glasses", *join(parts)), lambda q: linear(g["colour"])))
    if "studs" in p:
        balls = [new_mesh("stud", *blob(q if len(q) == 3 else f.at(q[0], q[1], 0.004), (0.0075,) * 3)) for q in p["studs"]]
        pieces.append(paint(group("studs", balls), lambda q: linear("e6ebf2")))
    os.makedirs(f"{ROOT}/art/blend", exist_ok=True); os.makedirs(f"{ROOT}/models", exist_ok=True)
    for o in pieces: o.data.polygons.foreach_set("use_smooth", [True] * len(o.data.polygons))
    bpy.ops.wm.save_as_mainfile(filepath=f"{ROOT}/art/blend/{name}.blend", compress=True)
    bpy.ops.export_scene.gltf(filepath=f"{ROOT}/models/{name}.glb", export_format="GLB", export_yup=True, export_materials="NONE", export_vertex_color="ACTIVE", export_all_vertex_colors=False, export_animations=False, export_normals=True)
    print("BUILT", name, sum(len(o.data.polygons) for o in pieces), "faces")


# ------------------------------------------------------------------ hair styles

def crown(q): return max(0, min(1, (q.y - 0.33) / 0.12))
def fringe(side=0.0, down=1.0):
    """Combed forward off the crown and down over the forehead."""
    return lambda q, s, t: (0.9 * (0.35 + crown(q)), -0.25 - down * (q.x > 0.10) * 1.1, side + 0.5 * s.z)
def sides(q, s, t): return (0.10, -1, 0.12 * math.copysign(1, s.z))
def nape(q, s, t): return (-0.12, -1, 0)
def curtain(reach=1.0):
    """Falls away from a middle parting, round the forehead and down past the temple."""
    return lambda q, s, t: (0.30 - 0.75 * t, 0.42 - 2.1 * t ** 0.8, math.copysign(1.05 * reach * (1.15 - t), s.z if abs(s.z) > 1e-3 else 1))


# ------------------------------------------------------------------ James, from max's own drawing

def slab(name, outline, thick, place, colour):
    """A flat shape with some thickness. outline is a list of (u, v); place turns (u, v, depth) into a position."""
    n = len(outline); verts = [place(u, v, d) for d in (-thick / 2, thick / 2) for u, v in outline]; faces = [tuple(range(n)), tuple(range(n, 2 * n))[::-1]] + [(i, i + n, (i + 1) % n + n, (i + 1) % n) for i in range(n)]
    o = new_mesh(name, verts, faces); b = bmesh.new(); b.from_mesh(o.data); bmesh.ops.triangulate(b, faces=[f for f in b.faces if len(f.verts) > 4]); bmesh.ops.recalc_face_normals(b, faces=b.faces); b.to_mesh(o.data); b.free()
    return sharp(o, colour)


def sharp(o, colour):
    """Hard edges, by giving every face its own corners."""
    b = bmesh.new(); b.from_mesh(o.data); bmesh.ops.split_edges(b, edges=[e for e in b.edges if len(e.link_faces) == 2 and e.calc_face_angle(0) > 0.6]); b.to_mesh(o.data); b.free()
    return paint(o, colour if callable(colour) else lambda q: linear(colour))


NAVY, GOLD, CYAN = "241d4c", "ffb400", "12f0e6"


def james_extra(p, f):
    out = []; dark = linear("0b090f"); brown = linear("4a2a18")
    # The mask wraps round the face, wider at the eyes
    d = bpy.context.evaluated_depsgraph_get(); verts, faces = [], []; n, k = 56, 8
    for j in range(k + 1):
        for i in range(n + 1):
            a = math.radians(-112 + 224 * i / n); y = 0.206 + (j / k - 0.5) * (0.112 * (1 - 0.55 * abs(a / 1.95) ** 1.5)) + 0.010 * abs(a); far = V((math.cos(a), 0, math.sin(a))); c = V((0, y, 0))
            hit, nn, _, _ = f.t.ray_cast(put(c + far), put(-far)); verts.append((back(hit) if hit else c + far * 0.18) + far * 0.0055)
    for j in range(k):
        for i in range(n): q = j * (n + 1) + i; faces.append((q, q + 1, q + n + 2, q + n + 1))
    out.append(paint(outwards(new_mesh("mask", verts, faces), V((0, 0.2, 0))), lambda q: dark))
    # Two curled halves of a moustache, and a jagged goatee
    locks = []
    for s in (-1, 1): locks.append(tube([f.at(z * s, y, 0.008) for z, y in ((0.022, 0.082), (0.036, 0.074), (0.056, 0.074), (0.076, 0.084), (0.092, 0.102))], [0.005, 0.0125, 0.0135, 0.0095, 0.002], flat=0.7, out=lambda q: V((1, 0, 0)), n=10))
    for z, down, w in ((0, 0.115, 0.032), (-0.030, 0.080, 0.024), (0.030, 0.080, 0.024), (-0.052, 0.048, 0.018), (0.052, 0.048, 0.018)):
        top = f.at(z, 0.012 if abs(z) < 0.04 else 0.018, 0.0); locks.append(tube([top + V((-0.012, 0.012, 0)), top + V((0.004, -0.02, 0)), top + V((0.008, -0.02 - down * 0.5, 0)), top + V((0.004, -0.02 - down, z * 0.1))], [w * 0.7, w, w * 0.62, 0.002], flat=0.6, out=lambda q: V((1, 0, 0)), n=10))
    out.append(paint(weld("tache", locks, 0.0035, 1, 0), lambda q: brown))
    # Hat. The brim is a pointed diamond that dips at the front, navy on top with a gold edge underneath and round the rim
    tilt = math.radians(7)
    def hat(q): x, y, z = q; x2, y2 = x * math.cos(0.05) + y * math.sin(0.05), -x * math.sin(0.05) + y * math.cos(0.05); return V((x2 - 0.02, 0.325 + y2 * math.cos(tilt) - z * math.sin(tilt) * -1, z * math.cos(tilt) + y2 * -math.sin(tilt)))
    def brim(a, t):
        c, s = abs(math.cos(a)), abs(math.sin(a)); front = math.cos(a) > 0; rx, rz = (0.315 if front else 0.31), 0.54; m = 1.18; rad = (c ** m / rx ** m + s ** m / rz ** m) ** (-1 / m); r0 = 0.175; rr = r0 + (rad - r0) * t
        return V((math.cos(a) * rr, 0.035 - 0.030 * t * (c if front else 0.3) + 0.045 * s ** 2 * t, math.sin(a) * rr))
    n = 96; rows = [(0.0, 0.012), (0.3, 0.012), (0.6, 0.012), (0.8, 0.012), (0.85, 0.011), (1.0, 0.004), (1.0, -0.010), (0.8, -0.012), (0.4, -0.012), (0.0, -0.012)]; verts, faces, cols = [], [], []
    for t, up in rows:
        for i in range(n): verts.append(hat(brim(math.tau * i / n, t) + V((0, up, 0))))
    for j in range(len(rows) - 1):
        for i in range(n): faces.append((j * n + i, j * n + (i + 1) % n, (j + 1) * n + (i + 1) % n, (j + 1) * n + i))
    o = new_mesh("hat", verts, faces); b = bmesh.new(); b.from_mesh(o.data); b.verts.ensure_lookup_table(); b.faces.ensure_lookup_table(); lay = {}
    for i, q in enumerate(b.faces): lay[i] = i // n
    navy, gold, cyan, parts = linear(NAVY), linear(GOLD), linear(CYAN), []; bpy.data.objects.remove(o); b.free()
    def strip(js, colour):
        vs, fs = [], []
        for x, j in enumerate(js): vs += [verts[j * n + i] for i in range(n)]
        for x in range(len(js) - 1):
            for i in range(n): fs.append((x * n + i, x * n + (i + 1) % n, (x + 1) * n + (i + 1) % n, (x + 1) * n + i))
        o = new_mesh("hat", vs, fs); up = js[0] < 6; b = bmesh.new(); b.from_mesh(o.data); b.normal_update()
        if (sum(back(q.normal).y for q in b.faces) > 0) != up: bmesh.ops.reverse_faces(b, faces=b.faces)
        b.to_mesh(o.data); b.free(); return paint(o, colour)
    glow = lambda base: lambda q: cyan if q.z > 0.44 else base
    parts += [strip([0, 1, 2, 3, 4], glow(navy)), strip([4, 5, 6], glow(gold)), strip([6, 7, 8, 9], lambda q: mix(gold, [0.5, 0.18, 0], 0.35))]
    # Crown: flares towards the top, with a round bite out of the front corner
    m, kk = 72, 14; cv, cf = [], []
    def rim(a):
        g = math.degrees(math.atan2(math.sin(a), math.cos(a))); bite = max(0, 1 - ((g - 38) / 34) ** 2) ** 0.5
        return 0.315 - 0.125 * bite + (0.030 * bump(g, 78, 12) + 0.030 * bump(g, 0, 10)) - 0.02 * bump(g, -60, 40)
    for side, inn in ((0, 0), (1, 0.016)):
        for j in range(kk + 1):
            jj = j if side == 0 else kk - j
            for i in range(m):
                a = math.tau * i / m; t = jj / kk; h = (0.02 if side == 0 else 0.10) + (rim(a) - (0.02 if side == 0 else 0.10)) * t; rr = 0.176 + 0.030 * (h / 0.3) - inn; cv.append(hat((math.cos(a) * rr * 1.04, h + 0.02, math.sin(a) * rr)))
    for j in range(2 * kk + 1):
        for i in range(m): cf.append((j * m + i, j * m + (i + 1) % m, (j + 1) * m + (i + 1) % m, (j + 1) * m + i))
    cf.append(tuple(range((2 * kk + 1) * m, (2 * kk + 2) * m))); o = new_mesh("hat", cv, cf); b = bmesh.new(); b.from_mesh(o.data); bmesh.ops.recalc_face_normals(b, faces=b.faces); b.to_mesh(o.data); b.free(); parts.append(paint(o, lambda q: cyan if q.z > 0.165 else navy))
    bv, bf = [], []
    for y, rr in ((0.030, 0.178), (0.034, 0.191), (0.108, 0.201), (0.112, 0.186)):
        for i in range(m): a = math.tau * i / m; bv.append(hat((math.cos(a) * rr * 1.04, y + 0.012, math.sin(a) * rr)))
    for j in range(3):
        for i in range(m): bf.append((j * m + i, j * m + (i + 1) % m, (j + 1) * m + (i + 1) % m, (j + 1) * m + i))
    parts.append(paint(outwards(new_mesh("hat", bv, bf), hat((0, 0.07, 0))), lambda q: mix(gold, [1, 0.8, 0.05], 0.5) if q.y > 0.41 else gold))
    # Badge: a gold disc with the white mask face, a little to the right hand side of the front
    ba = math.radians(24); spot = V((math.cos(ba) * 0.215, 0.105, math.sin(ba) * 0.206)); side = V((-math.sin(ba), 0, math.cos(ba))); face = V((math.cos(ba), 0, math.sin(ba)))
    at = lambda lift: (lambda u, v, dd: hat(spot + side * u + V((0, v, 0)) + face * (lift + dd)))
    circle = lambda r: [(math.cos(math.tau * i / 36) * r, math.sin(math.tau * i / 36) * r) for i in range(36)]
    parts += [slab("hat", circle(0.070), 0.020, at(0.004), "ffd21f"), slab("hat", circle(0.059), 0.022, at(0.007), GOLD)]
    parts.append(slab("hat", [(0.044, 0.030), (0.0, 0.022), (-0.044, 0.036), (-0.046, 0.002), (-0.024, -0.012), (-0.019, -0.040), (0.017, -0.043), (0.022, -0.016), (0.045, -0.004)], 0.022, at(0.012), "ffffff"))
    parts += [slab("hat", [(0.032, 0.006), (0.020, 0.0115), (0.008, 0.004), (0.020, 0.006)], 0.022, at(0.0145), "1a1430"), slab("hat", [(-0.034, 0.012), (-0.021, 0.0135), (-0.008, 0.004), (-0.021, 0.008)], 0.022, at(0.0145), "1a1430")]
    # Red feather, curling to a point
    fa = math.radians(-34); root = V((math.cos(fa) * 0.205, 0.10, math.sin(fa) * 0.200)); fs = V((-math.sin(fa), 0, math.cos(fa))); ff = V((math.cos(fa), 0, math.sin(fa)))
    shape = [(0.030, 0.0), (0.052, 0.050), (0.056, 0.100), (0.030, 0.142), (-0.020, 0.172), (-0.072, 0.206), (-0.105, 0.262), (-0.108, 0.200), (-0.100, 0.140), (-0.076, 0.092), (-0.034, 0.058), (0.004, 0.034), (0.008, 0.0)]
    parts.append(slab("hat", shape, 0.028, lambda u, v, dd: hat(root + fs * u + V((0, v, 0)) + ff * (0.010 + dd + 0.03 * v / 0.26)), lambda q: mix(linear("cf1020"), linear("ff6a7a"), max(0, min(1, (q.z + 0.02) / 0.05 * 0.6)))))
    # Gold ring through the brim
    rc = brim(math.radians(62), 0.90); ring = [hat(rc + V((0.015 * math.sin(a) * 0, math.sin(a) * 0.048 - 0.018, 0)) + V((math.cos(a) * 0.036, 0, math.cos(a) * 0.024))) for a in [math.tau * i / 28 for i in range(29)]]; parts.append(paint(new_mesh("hat", *tube(ring, [0.0115] * 29, n=10)), lambda q: linear("ffd21f")))
    out.append(group("hat", parts)); return out


def round_hat(at, n=72):
    """Marcus's hat: a perfectly round, flat brim as wide as his shoulders with a bound edge, and a low round crown. at(a, r, y) puts a point on his head."""
    rows = [(0.150, 0.010), (0.250, 0.012), (0.350, 0.010), (0.432, 0.010), (0.446, 0.004), (0.446, -0.010), (0.432, -0.016), (0.300, -0.010), (0.200, -0.008), (0.150, -0.008)]
    crown = [(0.176, 0.006), (0.176, 0.040), (0.172, 0.085), (0.158, 0.112), (0.120, 0.128), (0.060, 0.133), (0.001, 0.134)]
    out = []
    for name, rr in (("brim", rows), ("crown", crown)):
        v, f = [], []
        for r, y in rr: v += [at(math.tau * i / n, r, y) for i in range(n)]
        for j in range(len(rr) - 1):
            for i in range(n): f.append((j * n + i, j * n + (i + 1) % n, (j + 1) * n + (i + 1) % n, (j + 1) * n + i))
        out.append((name, v, f))
    return out

def hat_seat(a, r, y, back=0.20):
    """Worn tipped back, so that the brim frames the face instead of hiding it."""
    x, z = r * math.cos(a), r * math.sin(a); c, s = math.cos(back), math.sin(back); return V((x * c - y * s - 0.028, 0.372 + x * s + y * c, z))

def marcus_extra(p, f):
    felt, edge = linear("1d1b22"), linear("3a3642"); parts = []
    for name, v, faces in round_hat(hat_seat): parts.append(paint(outwards(new_mesh("hat", v, faces), V((-0.03, 0.40, 0))), lambda q, name=name: edge if name == "brim" and math.hypot(q.x + 0.03, q.z) > 0.424 else felt))
    band = [hat_seat(math.tau * i / 48, 0.180, 0.030) for i in range(49)]; parts.append(paint(weld("band", [tube(band, [0.015] * 49, n=8)], 0.004, 1, 0), lambda q: linear("8c1a22")))
    return [group("hat", parts)]


def alex_extra(p, f):
    """A short goatee and a patch under the lip, glasses that are flat along the top and round below, and silver rings in the ears."""
    rng = random.Random(21); locks = []; t = p["beard"]; dark, light = linear(t["dark"]), linear(t["light"]); parts = []; g = p["specs"]
    for i in range(t.get("n", 170)):
        s = rng.uniform(-1, 1); z = s * t["wide"]; y = t["y"] - rng.uniform(0, 1) * t["tall"] + 0.012 * s * s; locks.append(tube([f.at(z * (1 - 0.15 * u), y - u * 0.016, 0.003 + 0.006 * math.sin(math.pi * min(1, u + 0.25))) for u in (0, 0.33, 0.66, 1)], [0.0040, 0.0050, 0.0036, 0.0012], n=6))
    for i in range(26): z = rng.uniform(-1, 1) * 0.013; y = t["patch"] - rng.uniform(0, 1) * 0.014; locks.append(tube([f.at(z, y - u * 0.012, 0.003 + 0.003 * u) for u in (0, 0.5, 1)], [0.0034, 0.0038, 0.0012], n=6))
    o = weld("goatee", locks, 0.0030, 1, 0); thin(o, 5000); out = [paint(o, lambda q: mix(dark, light, max(0, min(1, 0.5 + noise.noise(V((q.x * 60, q.y * 50, q.z * 90)))))))]
    x, y, z = g["at"]; rad = g["r"]; rim = g.get("rim", 0.0066)
    def edge(a, s):
        c, k = math.cos(a), math.sin(a); flat = abs(c) ** 0.72 * math.copysign(1, c) if k > 0 else c; tall = 0.80 * abs(k) ** 0.62 if k > 0 else 0.98 * k
        zz = z + flat * rad * (1.06 if k > 0 else 1.0); return V((x - 0.30 * max(0, zz - 0.04) ** 1.15, y + tall * rad, zz * s))
    for s in (-1, 1):
        parts.append(tube([edge(math.tau * i / 48, s) for i in range(49)], [rim * (1.25 if 0 < i < 24 else 0.85) for i in range(49)], n=8)); far = edge(0.35, s); parts.append(tube([far, V((far.x - 0.05, y + 0.030, 0.186 * s)), V((0.01, y + 0.028, 0.200 * s)), V((-0.060, y - 0.010, 0.196 * s))], [rim, rim * 1.05, rim * 0.95, rim * 0.7], n=8))
    a, b = edge(math.pi - 0.45, -1), edge(math.pi - 0.45, 1); parts.append(tube([a, V((x + 0.010, a.y + 0.006, 0)), b], [rim * 1.1] * 3, n=8)); top, low = linear(g["colour"]), linear(g["low"])
    out.append(paint(new_mesh("glasses", *join(parts)), lambda q: mix(low, top, max(0, min(1, (q.y - y + 0.03) / 0.05)))))
    rings = []
    for s in (-1, 1):
        ex, ey, ez = p["lobe"]
        for dx, r in ((0.0, 0.017), (-0.012, 0.014)): rings.append(new_mesh("ring", *tube([V((ex + dx + 0.25 * r * math.cos(a), ey - r * 0.6 + r * math.sin(a), (ez + r * math.cos(a)) * s)) for a in [math.tau * i / 20 for i in range(21)]], [0.0040] * 21, n=6)))
        if s < 0: rings.append(new_mesh("ring", *tube([V((ex, ey - 0.028, (ez + 0.004) * s)), V((ex, ey - 0.062, (ez + 0.006) * s))], [0.0030, 0.0062], n=6)))
    out.append(paint(group("studs", rings), lambda q: linear("e6ebf2"))); return out


PEOPLE = {
    "james": dict(iris="0d0a12", lidcolour="0b090f", extra=james_extra,
        skin="dcaa7a", rosy="d2986a", stubble="c4925f", lip="b97a55", shadow=0, wide=0.96, long=0.012, face=(0.04, 0.098, 0.12, 0.146, 0.156), square=2.2, jaw_y=0.03, chin=0.4, ears=1.7, eye=(0.146, 0.205, 0.074), eye_size=0.046, lid=0.52, nose=dict(len=0.95, wide=1.0),
        brow=dict(colour="0b090f", y=0.250, arch=0.0, thick=0.006), mouth=dict(wide=0.020, curve=-0.001, lips=0.05, y=0.046),
        hair=dict(dark="2b170d", light="5d3820", seed=6, line=[(0, 0.345), (40, 0.33), (62, 0.27), (74, 0.20), (100, 0.20), (125, 0.10), (180, 0.02)], faces=14000, locks=[
            dict(n=9, a=(78, 104), y=(0.24, 0.30), r=0.050, len=0.36, lift=0.02, free=True, flat=0.55, flow=lambda q, s, t: (-0.10, -1.0 + 0.35 * t, (0.15 + 1.2 * t) * math.copysign(1, s.z)), messy=0.10), dict(n=12, a=(104, 180), y=(0.20, 0.32), r=0.055, len=0.34, lift=0.02, free=True, flat=0.6, flow=lambda q, s, t: (-0.25 - 0.8 * t, -1.0 + 0.3 * t, 0.9 * t * math.copysign(1, s.z)), messy=0.12), dict(n=6, a=(70, 80), y=(0.27, 0.31), r=0.026, len=0.20, lift=0.012, flow=lambda q, s, t: (0.15, -1, 0.25 * math.copysign(1, s.z)), messy=0.08)])),
    "perfect_tom": dict(iris="6f8a86",
        skin="f3bd9b", rosy="ee8a78", stubble="d9a489", lip="d97a74", shadow=0.12, wide=1.02, long=0.0, face=(0.06, 0.122, 0.138, 0.154, 0.162), square=2.4, jaw_y=0.022, chin=0.5, ears=1.5, eye=(0.146, 0.200, 0.074), eye_size=0.045, lid=0.36, nose=dict(len=0.95, wide=1.12),
        brow=dict(colour="a87c48", y=0.254, arch=0.010, thick=0.0085), mouth=dict(wide=0.065, curve=0.015, tilt=0.004, lips=0.95),
        hair=dict(dark="8a6338", light="d6aa68", seed=4, line=[(0, 0.335), (35, 0.325), (62, 0.27), (74, 0.20), (100, 0.215), (125, 0.12), (180, 0.03)], locks=[
            dict(n=70, a=(0, 62), y=(0.40, 0.455), r=0.017, len=0.21, lift=0.026, flow=fringe(0.22), messy=0.22), dict(n=46, a=(60, 180), y=(0.36, 0.455), r=0.017, len=0.15, lift=0.020, flow=lambda q, s, t: (0.25, -0.5, 0.5 * s.z / 0.1), messy=0.35), dict(n=60, a=(80, 180), y=(0.16, 0.36), r=0.011, len=0.09, lift=0.006, flow=sides, messy=0.1)])),
    "luc": dict(iris="6d8794",
        skin="f1bd9c", rosy="ec9180", stubble="c79a78", lip="d47f78", shadow=0.30, wide=0.97, long=0.014, face=(0.048, 0.104, 0.122, 0.144, 0.154), square=2.25, jaw_y=0.032, ears=1.0, eye=(0.146, 0.198, 0.072), eye_size=0.044, lid=0.26, nose=dict(len=1.25, wide=1.05, down=0.004),
        brow=dict(colour="8b6239", y=0.253, arch=0.012, thick=0.0075), mouth=dict(wide=0.074, curve=0.020, teeth=0.026, lips=0.8, y=0.044),
        tache=dict(dark="8a6238", light="c79a60", wide=0.066, y=0.082, thick=0.0075),
        hair=dict(dark="5b3b22", light="b07f4c", seed=8, line=[(0, 0.375), (30, 0.355), (55, 0.30), (72, 0.20), (100, 0.20), (125, 0.10), (180, 0.02)], faces=17000, locks=[
            dict(n=58, a=(5, 60), y=(0.42, 0.458), r=0.016, len=0.36, lift=0.040, flow=curtain(), messy=0.05), dict(n=70, a=(50, 150), y=(0.36, 0.45), r=0.016, len=0.27, lift=0.030, flow=lambda q, s, t: (-0.30, -1, 0.75 * (1 - t) * math.copysign(1, s.z)), messy=0.06), dict(n=50, a=(120, 180), y=(0.18, 0.42), r=0.015, len=0.20, lift=0.016, flow=nape, messy=0.08)])),
    "cal": dict(iris="7a94a0",
        skin="f0b797", rosy="e98a7c", stubble="b98d76", lip="d4767a", shadow=0.38, wide=0.98, long=0.022, face=(0.07, 0.134, 0.14, 0.148, 0.156), square=2.8, jaw_y=0.012, chin=1, ridge=1, ears=0.9, eye=(0.146, 0.198, 0.074), eye_size=0.045, lid=0.40, nose=dict(len=1.0, wide=1.02),
        brow=dict(colour="35221b", y=0.250, arch=0.007, thick=0.0125, slant=0.006), mouth=dict(wide=0.060, curve=0.004, lips=1.35, y=0.046),
        hair=dict(dark="24160f", light="5e3f2c", seed=12, line=[(0, 0.345), (35, 0.33), (60, 0.27), (74, 0.19), (100, 0.20), (125, 0.11), (180, 0.03)], faces=17000, locks=[
            dict(n=64, a=(0, 75), y=(0.40, 0.456), r=0.0165, len=0.225, lift=0.044, flow=lambda q, s, t: (0.9 * (0.3 + crown(q)), -0.10 - 0.9 * (q.x > 0.11), 2.1 * (s.z + 0.02) / 0.12 * (0.35 + t)), messy=0.30, wave=0.25), dict(n=60, a=(65, 180), y=(0.33, 0.455), r=0.018, len=0.19, lift=0.034, flow=lambda q, s, t: (0.12, -0.8, 0.6 * math.copysign(1, s.z)), messy=0.28, wave=0.2), dict(n=50, a=(80, 180), y=(0.15, 0.34), r=0.013, len=0.12, lift=0.010, flow=sides, messy=0.14)])),
    "freddy": dict(iris="6a5136",
        skin="f2be9c", rosy="ea9582", stubble="d5a88c", lip="d98481", shadow=0.08, wide=0.94, long=0.01, face=(0.044, 0.098, 0.126, 0.154, 0.158), square=2.1, jaw_y=0.042, ears=1.35, eye=(0.146, 0.200, 0.071), eye_size=0.044, lid=0.34, nose=dict(len=0.95, wide=0.95),
        brow=dict(colour="3c281c", y=0.253, arch=0.006, thick=0.0115), mouth=dict(wide=0.067, curve=0.016, teeth=0.018, lips=0.9, y=0.047), studs=[(0.106, 0.258), (0.118, 0.249), (-0.012, 0.103, 0.186), (-0.012, 0.103, -0.186)],
        hair=dict(dark="4d3322", light="9c7049", seed=21, close=0.017, line=[(0, 0.332), (40, 0.322), (62, 0.27), (74, 0.19), (100, 0.20), (125, 0.11), (180, 0.03)], faces=22000, locks=[
            # Short and even all over: every tuft is the same small size and lies the way the hair grows from the crown
            dict(n=230, a=(0, 180), y=(0.33, 0.458), r=0.0085, len=0.075, lift=0.012, flat=0.7, flow=lambda q, s, t: (s.x + 0.06, -0.25 - 0.5 * (1 - crown(q)), s.z), messy=0.30), dict(n=60, a=(0, 180), y=(0.435, 0.460), r=0.0085, len=0.080, lift=0.012, flow=lambda q, s, t: (s.x + 0.05, -0.1, s.z), messy=0.35),
            dict(n=46, a=(0, 62), y=(0.335, 0.365), r=0.0075, len=0.045, lift=0.012, flow=lambda q, s, t: (0.35, -0.55, 0.3 * s.z / 0.1), messy=0.25), dict(n=110, a=(66, 180), y=(0.10, 0.34), r=0.0075, len=0.055, lift=0.007, flow=sides, messy=0.18)])),
    "arun": dict(iris="4a2d1b",
        skin="a9713f", rosy="9a5835", stubble="70472c", lip="8e4c42", shadow=0.12, wide=0.99, long=0.024, face=(0.054, 0.108, 0.126, 0.142, 0.15), square=2.25, jaw_y=0.026, ears=0.9, eye=(0.146, 0.200, 0.075), eye_size=0.045, lid=0.30, nose=dict(len=1.12, wide=1.22, down=0.003),
        brow=dict(colour="1c1412", y=0.253, arch=0.009, thick=0.0120), mouth=dict(wide=0.078, curve=0.021, teeth=0.025, lips=1.05, y=0.046),
        # A wolf cut: short choppy layers over the crown, a parted fringe, pieces in front of the ears, and long ends that flick out over the collar.
        # Wide flat locks underneath fill it out, so that the fine pointed ones on top read as one head of hair and not as separate ropes
        hair=dict(dark="080607", light="2b2023", seed=34, close=0.046, line=[(0, 0.352), (30, 0.337), (55, 0.28), (72, 0.19), (100, 0.17), (125, 0.06), (180, -0.02)], faces=22000, locks=[
            dict(n=30, a=(96, 180), y=(0.10, 0.34), r=0.046, len=0.31, lift=0.024, free=True, flat=0.24, flow=lambda q, s, t: (-0.14 - 0.9 * max(0, t - 0.6), -1, 0.9 * s.z + math.copysign(0.8 * max(0, t - 0.6), s.z)), messy=0.03),
            dict(n=8, a=(70, 96), y=(0.28, 0.36), r=0.036, len=0.25, lift=0.034, free=True, flat=0.26, flow=lambda q, s, t: (-0.05, -1, math.copysign(0.05, s.z)), messy=0.03),
            dict(n=84, a=(92, 180), y=(0.10, 0.38), r=0.0135, len=0.35, lift=0.040, free=True, flat=0.6, flow=lambda q, s, t: (-0.14 - 2.2 * max(0, t - 0.62), -1, 0.9 * s.z + math.copysign(2.0 * max(0, t - 0.62), s.z)), messy=0.07),
            dict(n=26, a=(58, 94), y=(0.31, 0.39), r=0.0125, len=0.28, lift=0.044, free=True, flat=0.6, flow=lambda q, s, t: (0.06 - 1.1 * max(0, t - 0.5), -1, math.copysign(0.03 + 1.0 * max(0, t - 0.62), s.z)), messy=0.06),
            dict(n=100, a=(56, 180), y=(0.38, 0.445), r=0.0140, len=0.215, lift=0.064, free=True, flat=0.6, flow=lambda q, s, t: (1.8 * s.x * (1 - t) - 1.0 * max(0, t - 0.6), -1, 1.6 * s.z * (1 - t) + math.copysign(2.6 * max(0, t - 0.6), s.z)), messy=0.09),
            dict(n=84, a=(30, 180), y=(0.435, 0.459), r=0.0135, len=0.185, lift=0.078, free=True, flat=0.6, flow=lambda q, s, t: (3.0 * (s.x + 0.05) - 0.4 * t, 0.10 - 1.4 * t + 1.6 * max(0, t - 0.7), 3.4 * s.z + math.copysign(1.2 * max(0, t - 0.6), s.z)), messy=0.12),
            dict(n=58, a=(2, 60), y=(0.405, 0.452), r=0.0125, len=0.265, lift=0.060, flat=0.6, flow=lambda q, s, t: (0.9 * (0.30 + crown(q)) - 0.3 * t, -0.05 - 1.5 * t, (0.30 + 0.85 * t) * math.copysign(1, s.z + 0.012)), messy=0.08)])),
    "gog": dict(iris="7d939c",
        skin="f3bfa0", rosy="ea8877", stubble="dba98d", lip="d9807c", shadow=0.05, wide=0.98, long=0.016, face=(0.066, 0.124, 0.142, 0.156, 0.158), square=2.05, jaw_y=0.012, chin=0.3, ears=1.3, eye=(0.146, 0.200, 0.073), eye_size=0.043, lid=0.36, nose=dict(len=0.92, wide=1.12),
        brow=dict(colour="7c5a3e", y=0.262, arch=0.011, thick=0.0085), mouth=dict(wide=0.067, curve=0.019, teeth=0.019, lips=0.9, y=0.046), glasses=dict(at=(0.232, 0.203, 0.074), r=0.058, colour="cfd6da"),
        hair=dict(dark="4b3222", light="a07650", seed=41, line=[(0, 0.345), (35, 0.33), (60, 0.27), (74, 0.19), (100, 0.20), (125, 0.10), (180, 0.02)], faces=19000, locks=[
            dict(n=70, a=(0, 75), y=(0.40, 0.456), r=0.0165, len=0.25, lift=0.044, flow=fringe(0.0, 0.8), messy=0.22, wave=1.25, turns=17), dict(n=80, a=(60, 180), y=(0.30, 0.455), r=0.0165, len=0.20, lift=0.040, flow=lambda q, s, t: (0.08, -0.8, 0.6 * math.copysign(1, s.z)), messy=0.25, wave=1.2, turns=17), dict(n=46, a=(82, 180), y=(0.13, 0.32), r=0.013, len=0.12, lift=0.014, flow=sides, messy=0.2, wave=0.8, turns=12)])),
    # Arun's brother: the same skin, a rounder face, and a great deal of curly hair
    "ajay": dict(iris="3f2616",
        skin="a9713f", rosy="9a5835", stubble="70472c", lip="8e4c42", shadow=0.16, wide=1.0, long=0.014, face=(0.056, 0.112, 0.132, 0.148, 0.152), square=2.2, jaw_y=0.030, ears=0.9, eye=(0.146, 0.200, 0.075), eye_size=0.046, lid=0.30, nose=dict(len=1.05, wide=1.18, down=0.002),
        brow=dict(colour="17100e", y=0.254, arch=0.011, thick=0.0130), mouth=dict(wide=0.072, curve=0.018, teeth=0.020, lips=1.1, y=0.046),
        hair=dict(dark="0d0908", light="3c2720", seed=52, close=0.030, line=[(0, 0.350), (30, 0.335), (55, 0.28), (72, 0.20), (100, 0.19), (125, 0.10), (180, 0.03)], locks=[], coils=[
            dict(n=58, a=(0, 180), y=(0.38, 0.462), out=0.100, fall=0.19, turns=3.0, wide=0.027, r=0.030, flat=0.72), dict(n=38, a=(60, 180), y=(0.24, 0.39), out=0.074, fall=0.19, turns=2.9, wide=0.027, r=0.030, flat=0.72), dict(n=26, a=(88, 180), y=(0.10, 0.25), out=0.046, fall=0.12, turns=2.1, wide=0.025, r=0.029, flat=0.72),
            dict(n=13, a=(0, 62), y=(0.365, 0.40), out=0.060, fall=0.080, turns=1.9, wide=0.023, r=0.026, flat=0.72), dict(n=15, a=(0, 180), y=(0.445, 0.4635), out=0.105, fall=0.11, turns=2.4, wide=0.028, r=0.031, flat=0.72)])),
    # Rides Luc's sled: long straight hair under a plain cap
    "amelia": dict(iris="6b6a48",
        skin="f3c5a6", rosy="ee9a8b", stubble="f3c5a6", lip="d9777a", shadow=0.0, wide=0.94, long=0.004, face=(0.040, 0.092, 0.122, 0.146, 0.150), square=2.0, jaw_y=0.040, ears=0.8, eye=(0.146, 0.200, 0.072), eye_size=0.047, lid=0.22, nose=dict(len=0.88, wide=0.86),
        brow=dict(colour="3a261b", y=0.256, arch=0.012, thick=0.0068), mouth=dict(wide=0.070, curve=0.024, teeth=0.024, lips=1.0, y=0.046),
        hair=dict(dark="2a1a12", light="6a442c", seed=61, close=0.024, line=[(0, 0.36), (30, 0.345), (55, 0.29), (72, 0.20), (100, 0.19), (125, 0.09), (180, 0.0)], faces=20000, locks=[
            dict(n=54, a=(3, 74), y=(0.365, 0.41), r=0.014, len=0.34, lift=0.022, flow=curtain(), messy=0.02), dict(n=70, a=(4, 64), y=(0.40, 0.457), r=0.014, len=0.36, lift=0.020, flow=curtain(), messy=0.03), dict(n=80, a=(70, 125), y=(0.28, 0.42), r=0.015, len=0.42, lift=0.022, free=True, flow=lambda q, s, t: (-0.10, -1, 0.12 * math.copysign(1, s.z)), messy=0.04), dict(n=90, a=(115, 180), y=(0.26, 0.44), r=0.016, len=0.50, lift=0.022, free=True, flow=lambda q, s, t: (-0.12, -1, 0.05 * s.z), messy=0.04)])),
    # Short, blonde and up to something: straight hair to the shoulders from a middle parting, darker at the roots
    "zogggy": dict(iris="6f8ea6",
        skin="f6cbb0", rosy="ee8a80", stubble="f6cbb0", lip="d8717a", shadow=0.0, wide=1.0, long=-0.004, face=(0.044, 0.100, 0.130, 0.150, 0.152), square=2.0, jaw_y=0.036, ears=0.8, eye=(0.146, 0.198, 0.075), eye_size=0.047, lid=0.19, nose=dict(len=0.86, wide=0.95),
        brow=dict(colour="86705a", y=0.264, arch=0.016, thick=0.0072), mouth=dict(wide=0.074, curve=0.028, teeth=0.028, lips=1.0, y=0.044), studs=[(0.012, 0.128, 0.166), (0.012, 0.128, -0.166)],
        hair=dict(dark="7f6d55", light="ecd29a", roots=0.55, seed=77, line=[(0, 0.36), (30, 0.345), (55, 0.29), (72, 0.20), (100, 0.19), (125, 0.09), (180, 0.0)], faces=20000, locks=[
            dict(n=64, a=(6, 60), y=(0.40, 0.455), r=0.0145, len=0.36, lift=0.026, flow=curtain(), messy=0.04), dict(n=84, a=(70, 125), y=(0.28, 0.42), r=0.0155, len=0.36, lift=0.024, free=True, flow=lambda q, s, t: (-0.06, -1, 0.16 * math.copysign(1, s.z)), messy=0.05), dict(n=90, a=(115, 180), y=(0.26, 0.44), r=0.016, len=0.38, lift=0.024, free=True, flow=lambda q, s, t: (-0.12, -1, 0.06 * s.z), messy=0.05)])),
    # Light brown with blonde through it, dead straight and down past her elbows, and one eyebrow already raised
    "hannah": dict(iris="5d8cb4",
        skin="f6cdb6", rosy="ee8f88", stubble="f6cdb6", lip="d76c78", shadow=0.0, wide=0.95, long=0.008, face=(0.040, 0.092, 0.122, 0.146, 0.151), square=2.0, jaw_y=0.040, ears=0.8, eye=(0.146, 0.199, 0.073), eye_size=0.047, lid=0.27, nose=dict(len=0.92, wide=0.88),
        brow=dict(colour="6d4e36", y=0.257, arch=0.013, thick=0.0074, slant=0.006), mouth=dict(wide=0.066, curve=0.014, tilt=0.008, lips=1.1, y=0.046),
        hair=dict(dark="6b4a30", light="cfa878", roots=0.20, seed=163, close=0.024, line=[(0, 0.36), (30, 0.345), (55, 0.29), (72, 0.20), (100, 0.19), (125, 0.09), (180, 0.0)], faces=21000, locks=[
            dict(n=54, a=(3, 74), y=(0.365, 0.41), r=0.014, len=0.36, lift=0.022, flow=curtain(), messy=0.02), dict(n=70, a=(4, 64), y=(0.40, 0.457), r=0.014, len=0.40, lift=0.020, flow=curtain(), messy=0.025), dict(n=84, a=(70, 125), y=(0.28, 0.42), r=0.015, len=0.52, lift=0.022, free=True, flow=lambda q, s, t: (-0.12, -1, 0.10 * math.copysign(1, s.z)), messy=0.03), dict(n=94, a=(115, 180), y=(0.26, 0.44), r=0.016, len=0.62, lift=0.022, free=True, flow=lambda q, s, t: (-0.12, -1, 0.05 * s.z), messy=0.03)])),
    # Faded at the sides, and a few wet strands over the forehead
    "dan": dict(iris="5f86ab",
        skin="f2c0a2", rosy="ea8270", stubble="b98a70", lip="cf7772", shadow=0.26, wide=0.99, long=0.020, face=(0.060, 0.120, 0.136, 0.148, 0.154), square=2.55, jaw_y=0.016, chin=0.5, ears=1.15, eye=(0.146, 0.198, 0.073), eye_size=0.044, lid=0.34, nose=dict(len=1.22, wide=1.05, down=0.002),
        brow=dict(colour="2a1b13", y=0.250, arch=0.007, thick=0.0125), mouth=dict(wide=0.070, curve=0.012, teeth=0.018, lips=0.95, y=0.046),
        hair=dict(dark="1d120c", light="553624", seed=141, close=0.012, line=[(0, 0.345), (35, 0.33), (60, 0.27), (74, 0.19), (100, 0.20), (125, 0.11), (180, 0.03)], faces=19000, locks=[
            dict(n=11, a=(0, 34), y=(0.37, 0.40), r=0.0100, len=0.135, lift=0.020, flow=lambda q, s, t: (0.25, -1.0, 0.25 * s.z / 0.1), messy=0.26), dict(n=90, a=(0, 180), y=(0.38, 0.458), r=0.0130, len=0.125, lift=0.020, flow=lambda q, s, t: (0.45, -0.45, 0.6 * s.z / 0.1), messy=0.28), dict(n=120, a=(76, 180), y=(0.19, 0.36), r=0.0068, len=0.042, lift=0.004, flow=sides, messy=0.14)])),
    # Dark brown waves pushed up and forward with loose ends over the forehead, heavy eyebrows, glasses, a moustache and a small goatee
    "alex": dict(iris="3b2517", extra=alex_extra, lobe=(-0.014, 0.100, 0.172), specs=dict(at=(0.232, 0.196, 0.076), r=0.060, colour="1b2a3a", low="5f7470"), beard=dict(dark="1c120d", light="4a3222", wide=0.046, y=0.006, tall=0.026, patch=0.030),
        skin="eebb95", rosy="e07f6c", stubble="a87d5c", lip="cf766c", shadow=0.34, wide=0.98, long=0.016, face=(0.050, 0.106, 0.128, 0.146, 0.153), square=2.35, jaw_y=0.018, chin=0.4, ears=1.1, eye=(0.146, 0.198, 0.073), eye_size=0.043, lid=0.36, nose=dict(len=1.18, wide=1.08),
        brow=dict(colour="1d120d", y=0.258, arch=0.008, thick=0.0150), mouth=dict(wide=0.066, curve=0.014, teeth=0.016, lips=1.05, y=0.046), tache=dict(dark="20140e", light="553a28", wide=0.046, y=0.082, thick=0.0078),
        hair=dict(dark="1f130e", light="5c3826", seed=233, close=0.016, line=[(0, 0.352), (35, 0.338), (58, 0.28), (72, 0.19), (100, 0.19), (125, 0.09), (180, 0.02)], faces=21000, locks=[
            dict(n=40, a=(0, 56), y=(0.375, 0.42), r=0.0125, len=0.175, lift=0.046, flow=lambda q, s, t: (1.0 - 1.1 * t, 0.75 - 2.1 * t, 0.55 - 0.2 * t), messy=0.26), dict(n=110, a=(0, 180), y=(0.39, 0.458), r=0.0140, len=0.165, lift=0.044, flow=lambda q, s, t: (0.85, 0.30 - 1.0 * t, 0.45 + 0.8 * s.z), messy=0.34), dict(n=9, a=(0, 44), y=(0.37, 0.40), r=0.0085, len=0.15, lift=0.022, flow=lambda q, s, t: (0.25, -1.0, 0.4 - 0.9 * t), messy=0.28), dict(n=90, a=(58, 180), y=(0.30, 0.43), r=0.0115, len=0.105, lift=0.016, flow=lambda q, s, t: (0.35 - 0.3 * t, -0.8, 0.22 * math.copysign(1, s.z)), messy=0.30), dict(n=110, a=(74, 180), y=(0.10, 0.32), r=0.0100, len=0.080, lift=0.008, flow=lambda q, s, t: (0.15, -1, 0.1 * s.z), messy=0.22)])),
    # Brown, cut by the wind: a loose fringe, longer at the neck, and a smile that means he has thought of a reply
    "kieran": dict(iris="7d8f86",
        skin="f2c0a4", rosy="ec8273", stubble="b58a68", lip="d4766f", shadow=0.30, wide=1.03, long=0.004, face=(0.064, 0.126, 0.144, 0.155, 0.157), square=2.25, jaw_y=0.014, chin=0.3, ears=1.1, eye=(0.146, 0.198, 0.074), eye_size=0.043, lid=0.36, nose=dict(len=1.08, wide=1.18),
        brow=dict(colour="4f3826", y=0.252, arch=0.009, thick=0.0112), mouth=dict(wide=0.082, curve=0.022, teeth=0.014, lips=0.95, y=0.047),
        hair=dict(dark="38261a", light="8d6a48", seed=207, close=0.020, line=[(0, 0.350), (35, 0.335), (60, 0.28), (74, 0.20), (100, 0.19), (125, 0.08), (180, 0.0)], faces=21000, locks=[
            dict(n=34, a=(0, 58), y=(0.385, 0.43), r=0.0115, len=0.205, lift=0.030, flow=lambda q, s, t: (0.30 - 0.1 * t, -0.45 - 0.9 * t, 0.75 - 0.3 * t), messy=0.22), dict(n=90, a=(0, 180), y=(0.40, 0.458), r=0.0135, len=0.17, lift=0.034, flow=lambda q, s, t: (1.1 * (s.x + 0.04), -0.45, 1.3 * s.z + 0.25), messy=0.32), dict(n=70, a=(62, 180), y=(0.28, 0.42), r=0.0140, len=0.17, lift=0.026, flow=lambda q, s, t: (-0.15, -1, 0.35 * math.copysign(1, s.z)), messy=0.24), dict(n=52, a=(108, 180), y=(0.10, 0.28), r=0.0125, len=0.17, lift=0.016, free=True, flow=lambda q, s, t: (-0.12 - 0.7 * max(0, t - 0.6), -1, 0.2 * s.z), messy=0.18)])),
    # A black wig to the shoulders with the fringe swept across, under the widest hat in the game. The beard is his own, and lighter
    "marcus": dict(iris="7c9484", extra=marcus_extra,
        skin="f2c4a6", rosy="e39582", stubble="a5764c", lip="c97c74", shadow=0.62, wide=0.95, long=0.016, face=(0.048, 0.100, 0.122, 0.142, 0.150), square=2.3, jaw_y=0.026, ears=0.9, eye=(0.146, 0.198, 0.072), eye_size=0.045, lid=0.27, nose=dict(len=1.12, wide=0.98),
        brow=dict(colour="3a281d", y=0.250, arch=0.007, thick=0.0118), mouth=dict(wide=0.066, curve=0.014, teeth=0.018, lips=0.9, y=0.045), tache=dict(dark="7a5230", light="b98a58", wide=0.062, y=0.082, thick=0.0075),
        hair=dict(dark="0b0a0d", light="38363f", seed=91, line=[(0, 0.350), (30, 0.330), (55, 0.27), (72, 0.20), (100, 0.19), (125, 0.09), (180, 0.0)], faces=21000, locks=[
            dict(n=52, a=(0, 58), y=(0.38, 0.44), r=0.0145, len=0.25, lift=0.022, flow=lambda q, s, t: (0.35 - 0.6 * t, -0.35 - 1.2 * t, (0.75 if s.z > -0.035 else -1.0) * (1.1 - 0.5 * t)), messy=0.08),
            dict(n=84, a=(62, 125), y=(0.28, 0.42), r=0.0225, len=0.36, lift=0.030, free=True, flow=lambda q, s, t: (0.10 * (t > 0.75), -1, (0.24 if t < 0.35 else -0.05 if t < 0.72 else 0.55) * math.copysign(1, s.z)), messy=0.10), dict(n=80, a=(115, 180), y=(0.26, 0.42), r=0.0225, len=0.36, lift=0.028, free=True, flow=lambda q, s, t: (-0.12 - 0.35 * (t > 0.75), -1, 0.06 * s.z), messy=0.07)])),
    # Curtains from a middle parting that flick out over the collar, and eyes that are never in a hurry
    "ethan": dict(iris="3a261a",
        skin="f4c6aa", rosy="ea8d7e", stubble="c99a80", lip="cf7d78", shadow=0.16, wide=1.04, long=0.004, face=(0.062, 0.122, 0.142, 0.156, 0.156), square=2.15, jaw_y=0.018, ears=1.05, eye=(0.146, 0.198, 0.073), eye_size=0.044, lid=0.42, nose=dict(len=1.02, wide=1.08),
        brow=dict(colour="2c1c15", y=0.252, arch=0.008, thick=0.0112), mouth=dict(wide=0.064, curve=0.010, teeth=0.016, lips=1.1, y=0.047),
        hair=dict(dark="24150f", light="5f3f2d", seed=96, line=[(0, 0.372), (30, 0.350), (55, 0.29), (72, 0.215), (100, 0.20), (125, 0.10), (180, 0.02)], faces=20000, locks=[
            dict(n=72, a=(3, 64), y=(0.405, 0.452), r=0.0175, len=0.34, lift=0.024, flow=lambda q, s, t: (0.40 - 0.75 * t, -0.35 - 1.0 * t, (1.05 if t < 0.6 else 0.30) * math.copysign(1, s.z if abs(s.z) > 1e-3 else 1)), messy=0.05), dict(n=80, a=(55, 150), y=(0.35, 0.45), r=0.0165, len=0.28, lift=0.036, flow=lambda q, s, t: (-0.22, -1, (0.55 if t < 0.7 else 1.0) * math.copysign(1, s.z)), messy=0.12), dict(n=62, a=(105, 180), y=(0.16, 0.40), r=0.0150, len=0.25, lift=0.018, free=True, flow=lambda q, s, t: (-0.10 - 0.6 * (t > 0.62), -1, (0.10 if t < 0.62 else 0.75) * math.copysign(1, s.z)), messy=0.14)])),
}

if __name__ == "__main__":
    want = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    for name in want or PEOPLE: build(name, PEOPLE[name])
