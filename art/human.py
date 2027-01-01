# Real human heads: MakeHuman's base body and its body-shape files (public domain, CC0), shaped for each fighter.
# The files sit in tools/makehuman/files (see README). Directions are the game's: x forwards, y up, z to the right hand.
import bpy, math, os
import numpy as np
import heads
from functools import lru_cache
from mathutils import Vector as V
from mathutils.bvhtree import BVHTree

DIR = os.path.join(heads.ROOT, "tools", "makehuman", "files")


@lru_cache(None)
def base():
    verts, faces, groups, now = [], [], {}, None
    for line in open(os.path.join(DIR, "3dobjs", "base.obj"), encoding="utf8"):
        k = line.split()
        if not k: continue
        if k[0] == "v": verts.append([float(q) for q in k[1:4]])
        elif k[0] == "g": now = k[1]
        elif k[0] == "f": f = [int(q.split("/")[0]) - 1 for q in k[1:]]; faces.append(f); groups.setdefault(now, []).append(len(faces) - 1)
    return np.array(verts), faces, groups


@lru_cache(None)
def target(name):
    i, d = [], []
    for line in open(os.path.join(DIR, "targets", *name.split("/")) + ".target", encoding="utf8"):
        k = line.split()
        if len(k) == 4 and k[0][0] != "#": i.append(int(k[0])); d.append([float(q) for q in k[1:]])
    return np.array(i, int), np.array(d).reshape(-1, 3)


def add(v, name, much):
    if abs(much) > 1e-6: i, d = target(name); v[i] += d * much


def person(sex="male", muscle=0.5, weight=0.5, eth=None, old=0.0, detail=None):
    """Every body: muscle and weight from 0 to 1 with 0.5 the average, eth the share of each ancestry, detail the finer shapes by file name. 'both/' does left and right."""
    v = base()[0].copy(); eth = eth or dict(caucasian=1)
    def mix(x, names): return {names[1]: 1 - abs(x - 0.5) * 2, (names[0] if x < 0.5 else names[2]): abs(x - 0.5) * 2}
    for age, a in (("young", 1 - old), ("old", old)):
        for e, w in eth.items(): add(v, f"macrodetails/{e}-{sex}-{age}", w * a / sum(eth.values()))
        for m, mw in mix(muscle, ("minmuscle", "averagemuscle", "maxmuscle")).items():
            for g, gw in mix(weight, ("minweight", "averageweight", "maxweight")).items(): add(v, f"macrodetails/universal-{sex}-{age}-{m}-{g}", a * mw * gw)
    for name, much in (detail or {}).items():
        if much < 0: name = name.replace("-incr", "-decr") if "-incr" in name else name; much = -much
        for n in ([name.replace("both/", ""), ] if "both/" not in name else [name.replace("both/", "").replace("*", s) for s in "lr"]): add(v, n, much)
    return v


def centre(v, group): _, faces, groups = base(); i = sorted({q for f in groups[group] for q in faces[f]}); return v[i].mean(0), i
game = lambda v: np.stack([v[..., 2], v[..., 1], -v[..., 0]], -1)


EXPRESS = dict(blink={"eye-left-closure": 1, "eye-right-closure": 1},
    shout={"mouth-open": 1.0, "mouth-corner-puller": 0.35, "eyebrows-left-down": 0.9, "eyebrows-right-down": 0.9, "nose-left-elevation": 0.5, "nose-right-elevation": 0.5, "eye-left-slit": 0.25, "eye-right-slit": 0.25},
    hurt={"eye-left-closure": 1, "eye-right-closure": 1, "mouth-open": 0.55, "mouth-retraction": 0.6, "eyebrows-left-inner-up": 1, "eyebrows-right-inner-up": 1},
    strain={"eyebrows-left-down": 1, "eyebrows-right-down": 1, "mouth-compression": 0.6, "eye-left-slit": 0.4, "eye-right-slit": 0.4},
    worn={"eyebrows-left-inner-up": 0.9, "eyebrows-right-inner-up": 0.9, "mouth-depression": 0.5})


def head(B, p, who, rest=None, tall=0.525, low=-0.074, squash=1.0, neck=0.15, thick=1.0):
    """Puts a human head on joint 'head'. who is given to person(), rest is the look on the face when nothing happens, tall and low place it from chin to crown.
    p: skin, rosy, lip, stubble, shadow, iris, brow (colour, thick, high, slant). Gives back a Face to lay hair and glasses on."""
    import bodies
    v0 = person(**who); _, faces, groups = base(); unit = f"expression/units/{max(who.get('eth') or dict(caucasian=1), key=(who.get('eth') or dict(caucasian=1)).get)}/"
    for n, m in (rest or {}).items(): add(v0, unit + n, m)
    jaw = centre(v0, "joint-head")[0]; body = groups["body"]; used = sorted({q for f in body for q in faces[f]}); g0 = game(v0)
    eye_r, ids_r = centre(v0, "helper-r-eye"); eye_l, ids_l = centre(v0, "helper-l-eye"); eyes = [game(eye_r), game(eye_l)]
    near = np.array(used); h = g0[near]; top = h[:, 1].max(); mid = eyes[0][1]; front = h[(np.abs(h[:, 2]) < 0.12) & (h[:, 1] < mid - 0.5) & (h[:, 1] > mid - 1.4)]
    # The chin is the lowest point that still sticks out at the front
    ys = np.linspace(mid - 1.35, mid - 0.6, 60); out = np.array([front[np.abs(front[:, 1] - y) < 0.06][:, 0].max(initial=-9) for y in ys]); chin = ys[np.argmax(out > out.max() - 0.16)]
    k = tall / (top - chin); skull = h[(h[:, 1] > mid) & (np.abs(h[:, 0] - eyes[0][0]) < 9)]; back = (skull[:, 0].min() + skull[:, 0].max()) / 2
    def place(q):
        q = (game(q) - [back, chin, 0]) * k; q[..., 1] += low; q[..., 0] += -0.018; q[..., 2] *= squash
        # The neck stays slim all the way down, so that it goes inside the collar and not over the shoulders
        cx = -0.040; d = np.hypot(q[..., 0] - cx, q[..., 2]); most = np.interp(q[..., 1], [low - neck, low - 0.02, low + 0.05], [0.112 * thick, 0.128 * thick, 0.40]); s = np.where((q[..., 0] < 0.06) & (q[..., 1] < low + 0.05), np.minimum(1, most / np.maximum(d, 1e-6)), 1.0); q[..., 0] = cx + (q[..., 0] - cx) * s; q[..., 2] *= s; return q
    P0 = place(v0); cut = low - neck; keep = [f for f in body if min(P0[q][1] for q in faces[f]) > cut]
    ids = sorted({q for f in keep for q in faces[f]}); at = {q: i for i, q in enumerate(ids)}; poly = [[at[q] for q in faces[f]] for f in keep]
    def fine(v):
        o = heads.new_mesh("x", [tuple(q) for q in place(v)[ids]], poly); m = o.modifiers.new("s", "SUBSURF"); m.levels = m.render_levels = 1; heads.bake(o); return o
    o = fine(v0); n = len(o.data.vertices); print("head", n, "scale", round(k, 4), "chin", round(float(chin), 2), "eyes", [tuple(np.round(place((eye_r if i == 0 else eye_l)), 3)) for i in range(2)])
    def spread(name):      # how much a shape file moves each fine point: a way to know which points are lips
        i, d = target(name); w = np.zeros((len(v0), 3)); w[i, 1] = np.linalg.norm(d, axis=1); w[:, 1] /= w[:, 1].max() + 1e-9; keep_v = w.copy(); t = heads.new_mesh("t", [tuple(heads.back(V((a, b, c)))) if False else (a, b, c) for a, b, c in keep_v[ids]], poly); m = t.modifiers.new("s", "SUBSURF"); m.subdivision_type = "SIMPLE"; m.levels = 1; heads.bake(t)
        r = np.array([heads.back(q.co).y for q in t.data.vertices]); bpy.data.objects.remove(t, do_unlink=True); return r
    lips = np.clip(np.maximum(spread("mouth/mouth-upperlip-volume-incr"), spread("mouth/mouth-lowerlip-volume-incr")) * 2.2 - 0.25, 0, 1)
    co = np.array([tuple(heads.back(q.co)) for q in o.data.vertices]); E = [place(eye_r), place(eye_l)]; R = [np.linalg.norm(place(v0[i]) - e, axis=1).max() for i, e in ((ids_r, E[0]), (ids_l, E[1]))]
    L = lambda c: np.array(heads.linear(c)); skin, rosy, lip, beard = L(p["skin"]), L(p["rosy"]), L(p["lip"]), L(p["stubble"]); bump, step, noise = bodies.bump, bodies.step, bodies.noise; c = np.tile(skin, (n, 1)); x, y, z = co.T; b = np.abs(z)
    def lay(colour, w): nonlocal c; w = np.clip(w, 0, 1)[:, None]; c = c * (1 - w) + colour * w
    ey, ez = E[0][1], abs(E[0][2]); nose = co[np.argmax(np.where(b < 0.03, x, -9))]; ly = float((co[lips > 0.6][:, 1]).mean()) if (lips > 0.6).any() else low + 0.14; face = step(0.02, 0.09, x)
    lay(rosy, face * (0.45 * bump(b, ez * 1.35, 0.045) * bump(y, nose[1] + 0.01, 0.045) + 0.45 * bump(b, 0, 0.035) * bump(y, nose[1], 0.03)) + 0.4 * step(0.155, 0.175, b) * bump(y, nose[1] + 0.03, 0.07))
    jawline = step(ly + 0.05, ly + 0.01, y) * step(-0.05, 0.03, x) * step(low - 0.05, low + 0.005, y) + bump(y, (ly + nose[1]) / 2 - 0.004, 0.016) * bump(b, 0, 0.06) * (x > 0.1); lay(beard, p.get("shadow", 0) * jawline * (0.75 + 0.5 * noise(co * 130)))
    lay(skin * 0.82, 0.35 * (noise(co * 26) - 0.5) + 0.25 * (noise(co * 80) - 0.5)); lay(lip, 0.92 * lips * (x > 0.08))
    for e, r in zip(E, R): d = np.linalg.norm(co - e, axis=1); lay(skin * np.array([0.62, 0.52, 0.50]), 0.55 * step(r * 1.55, r * 1.12, d) * (x > e[0])); lay(L("1a100d"), 0.95 * step(r * 1.13, r * 1.06, d) * (co[:, 1] > e[1] - r * 0.1) + 0.45 * step(r * 1.11, r * 1.05, d))
    up = co[(y > ey + 0.06) & (b < 0.15 * 1.4)]; mid = V(((up[:, 0].min() + up[:, 0].max()) / 2, ey + 0.065, 0)); size = V(((up[:, 0].max() - up[:, 0].min()) / 2 + 0.004, y.max() - mid.y + 0.004, np.abs(up[:, 2]).max() + 0.004)); print("scalp", mid, size)
    if p.get("hairline"):      # the scalp is dark where hair grows, so nothing bald shows between curls
        edge = np.interp(np.degrees(np.abs(np.arctan2(z, x - mid.x))), [q[0] for q in p["hairline"]], [q[1] for q in p["hairline"]]); lay(L(p["scalp"]), 0.96 * step(-0.012, 0.014, y - edge + 0.016 * (noise(co * 60) - 0.5)) * (1 - step(size.z - 0.002, size.z + 0.010, b) * (y < ey + 0.06)))
    # Inside the mouth it is dark: every point near the lips with skin in front of it
    tree = heads.Face(o).t; inside = np.zeros(n); reach = abs(co[lips > 0.5][:, 2]).max() * 1.25
    for i in np.where((b < reach) & (np.abs(y - ly) < 0.075) & (x > -0.08))[0]:
        hit = tree.ray_cast(heads.put((1, y[i], z[i])), heads.put((-1, 0, 0)))[0]
        if hit is not None and heads.back(hit).x - x[i] > 0.014 and y[i] < nose[1] - 0.030: inside[i] = 1
    lay(L("1c0808"), inside)
    a = o.data.color_attributes.new("Col", "FLOAT_COLOR", "POINT"); a.data.foreach_set("color", np.concatenate([np.clip(c, 0, 1), np.ones((n, 1))], 1).astype(np.float32).ravel())
    B.add("head", "skin", None, o, "m", False, 0.0)
    o.shape_key_add(name="Basis", from_mix=False); rest_at = np.array([tuple(q.co) for q in o.data.vertices]); moved = {}
    for name, parts in EXPRESS.items():
        w = v0.copy(); [add(w, unit + q, m) for q, m in parts.items()]; t = fine(w); s = o.shape_key_add(name=name, from_mix=False); buf = np.empty(n * 3, np.float32); t.data.vertices.foreach_get("co", buf); s.data.foreach_set("co", buf); moved[name] = buf.reshape(-1, 3) - rest_at; bpy.data.objects.remove(t, do_unlink=True)
    # Inside the mouth, for when it opens, and the teeth
    for group, colour in (("helper-upper-teeth", "d9cfbc"), ("helper-lower-teeth", "a89d8a"), ("helper-tongue", "6e2c2b")):
        f2 = [faces[f] for f in groups[group]]; i2 = sorted({q for f in f2 for q in f}); a2 = {q: i for i, q in enumerate(i2)}; t = heads.new_mesh("t", [tuple(q) for q in place(v0)[i2]], [[a2[q] for q in f] for f in f2]); B.add("head", "cotton", colour, t, "m", False, 0); t.shape_key_add(name="Basis", from_mix=False)
        for name, parts in EXPRESS.items():
            w = v0.copy(); [add(w, unit + q, m) for q, m in parts.items()]; s = t.shape_key_add(name=name, from_mix=False); s.data.foreach_set("co", np.array([tuple(heads.put(q)) for q in place(w)[i2]], np.float32).ravel())
    iris = L(p["iris"])
    for e, r, s in ((E[0], R[0], 1), (E[1], R[1], -1)):
        def ball(u, w, e=e, r=r): t = w * math.pi * 0.62; a = u * 2 * math.pi; d = np.stack([np.cos(t), np.sin(t) * np.sin(a), np.sin(t) * np.cos(a)]); g = 1.0 + 0.035 * np.exp(-(t / 0.42) ** 4); return e[0] + d[0] * r * g * 0.985, e[1] + d[1] * r * g * 0.985, e[2] + d[2] * r * g * 0.985
        def paint(q, e=e, r=r):
            d = (q - e) / (np.linalg.norm(q - e, axis=1, keepdims=True) + 1e-9); t = np.degrees(np.arccos(np.clip(d[:, 0], -1, 1))); a = np.arctan2(d[:, 1], d[:, 2]); c = np.tile(L("e9e4da"), (len(q), 1)); c = c * (1 - 0.25 * step(30, 70, t))[:, None]
            rays = 0.75 + 0.5 * noise(np.stack([np.cos(a) * 9, np.sin(a) * 9, t * 0.12], 1)); big = p.get("iris_size", 27); m = step(big + 2, big - 1, t)[:, None]; c = c * (1 - m) + (iris * rays[:, None] * (0.45 + 0.75 * step(big, big * 0.55, t))[:, None]) * m; m = step(12.5, 11, t)[:, None]; c = c * (1 - m) + 0.006 * m; hi = np.exp(-(((d[:, 1] - 0.19) / 0.055) ** 2 + ((d[:, 2] + 0.13) / 0.055) ** 2))[:, None]; return c * (1 - hi) + hi
        B.add("head", "eye", paint, bodies.grid(ball, 64, 60), "", False, 0)
    f = heads.Face(o); w = p["brow"]; ridge = ey + R[0] * w.get("high", 2.15)
    for s, side in ((1, "brow_r"), (-1, "brow_l")):
        parts = []; rng = np.random.default_rng(4)
        for i in range(w.get("hairs", 70)):      # a brow is short hairs that lie outwards and up, not a strip
            t = rng.random(); u = rng.random() - 0.5; zz = ez * (0.42 + 1.18 * t); thick = w["thick"] * (1 - 0.72 * max(0, t - 0.45) / 0.55) * (0.7 + 0.3 * min(1, t / 0.15)); yy = ridge + w.get("arch", 0.012) * math.sin(math.pi * min(1, t * 0.78 + 0.05)) + w.get("slant", 0) * t - 0.010 * max(0, t - 0.7) / 0.3 + u * thick * 2
            lean = math.radians(62 - 74 * min(1, t * 1.5) + 22 * (rng.random() - 0.5)); long = 0.017 * (0.8 + 0.4 * rng.random()); pts = [f.at((zz + math.cos(lean) * long * q) * s, yy + math.sin(lean) * long * q * (0.6 if u < 0 else 0.3), 0.0012 + 0.0025 * math.sin(math.pi * q)) for q in (0, 0.5, 1)]; parts.append(heads.tube(pts, [0.0026, 0.0024, 0.0008], n=4))
        vs, fs = [], []
        for a, b2 in parts: k2 = len(vs); vs += list(a); fs += [tuple(k2 + q for q in t) for t in b2]
        q = heads.new_mesh(side, vs, fs); here = np.array([tuple(c.co) for c in q.data.vertices]); near = [int(np.argmin(((rest_at - c) ** 2).sum(1))) for c in here]; heads.pivot(q, f.at(ez * s, ridge)); B.add("head", "hair", w["colour"], q, side, False, 0)
        q.shape_key_add(name="Basis", from_mix=False); own = np.array([tuple(c.co) for c in q.data.vertices])      # the brows go where the skin under them goes
        for name, d in moved.items(): q.shape_key_add(name=name, from_mix=False).data.foreach_set("co", (own + d[near]).astype(np.float32).ravel())
    f.centre, f.size = mid, size; return f
