# Hair as a few hundred thin cards with painted strands, combed over the skull the way a hairdresser would describe it.
import bpy, math, numpy as np
from mathutils import Vector as V, noise
from mathutils.bvhtree import BVHTree
def interp(x, keys): return float(np.interp(x, [k[0] for k in keys], [k[1] for k in keys]))
def grow(name, verts, faces, eye, style, atlas):
    """verts, faces: the bald head. eye: height between the eyes. style: see people.py."""
    rng = np.random.default_rng(style.get("seed", 1)); T = BVHTree.FromPolygons([V(v) for v in verts], faces); head = verts[verts[:, 2] > eye - 0.02]; cen = V((0, (head[:, 1].min() + 0.02 + head[:, 1].max()) / 2, eye + 0.035)); top = verts[:, 2].max()
    az = lambda p: math.degrees(math.atan2(abs(p[0]), -(p[1] - cen.y)))      # 0 at the front, 180 at the back
    line = style["line"]; c = style["crown"]; out, _, _, _ = T.ray_cast(cen + (V((c[0], c[1], 0.3)) - V((0, 0, 0))).normalized() * 0.5, -(V((c[0], c[1], 0.3))).normalized()); crown = out
    tri = np.array([t for f in faces for t in ((f[0], f[1], f[2]), (f[0], f[2], f[-1])) ]); tc = verts[tri].mean(1); keep = (tc[:, 2] > eye - 0.12) & (np.linalg.norm(tc - np.array(cen), axis=1) < 0.2); tri = tri[keep]; ar = np.linalg.norm(np.cross(verts[tri[:, 1]] - verts[tri[:, 0]], verts[tri[:, 2]] - verts[tri[:, 0]]), axis=1) / 2; total = ar.sum()
    P, F, UV, N, C = [], [], [], [], []; lo, hi = [np.array(q) for q in style["colour"]]; made = 0; cards = []
    want = int(total * style.get("dense", 30000)); pick = rng.choice(len(tri), want, p=ar / total); r1, r2 = np.sqrt(rng.random(want)), rng.random(want); roots = verts[tri[pick, 0]] * (1 - r1)[:, None] + verts[tri[pick, 1]] * (r1 * (1 - r2))[:, None] + verts[tri[pick, 2]] * (r1 * r2)[:, None]
    for q in roots:
        q = V(q); a = az(q); h = q.z - eye - interp(a, line)
        if h < rng.uniform(-0.003, 0.004): continue
        up = min(1, max(0, (q.z - eye - 0.045) / (top - eye - 0.045))); k = style["zone"](a, up, q.x, h); cards.append((k["layer"] * rng.uniform(0.5, 1) , q, a, up, h, k))
    cards.sort(key=lambda c: c[0])
    for lay, q, a, up, h, k in cards:
        hit, n, _, _ = T.find_nearest(q); n = V(n); n = n if n.dot(q - cen) > 0 else -n
        if (q - cen).normalized().dot(n) < 0.25: continue      # not behind or inside the ears
        big = noise.noise(q * 42 + V((3, 1, 7))); big2 = noise.noise(q * 42 + V((31, 11, 2))); L = k["long"] * rng.uniform(0.82, 1.12) * (1 + 0.25 * big); seg = 6 if L > 0.03 else 3; step = L / seg; p = q - n * 0.002; d = None; pts = [p]; nor = [n]
        for s in range(seg):
            near, m, _, _ = T.find_nearest(p); m = V(m); m = m if m.dot(p - cen) > 0 else -m; flow = (p - crown); flow = (flow - m * flow.dot(m)); flow = flow.normalized() if flow.length > 0.004 else V((0.3, -1, 0)); w = V(k.get("sweep", (0, 0, 0))); flow = flow + (w - m * w.dot(m)); side = m.cross(flow); flow = (flow + side * (k.get("mess", 0.25) * big2 * 1.6 + rng.normal(0, k.get("mess", 0.25) * 0.25))).normalized()
            t = s / seg; lift = k["lift"] * (1 - t) ** 1.3 - k.get("fall", 0.12) * t; want_d = (flow + m * lift + V((0, 0, -1)) * k.get("heavy", 0.0) * t).normalized(); d = want_d if d is None else (d * 0.45 + want_d * 0.55).normalized(); p = p + d * step
            near, m, _, _ = T.find_nearest(p); m = V(m); m = m if m.dot(near - cen) > 0 else -m; gap = (p - near).dot(m); need = lay * min(1, (s + 1) / seg * 2.2) + 0.0015
            if gap < need: p = p + m * (need - gap)
            pts.append(p.copy()); nor.append(m)
        wide = k["wide"] * rng.uniform(0.8, 1.2); lane = int(rng.integers(*k.get("lanes", (0, 6)))); b = len(P); shade = rng.random() ** 1.2; tint = lo * (1 - shade) + hi * shade; flip = rng.random() < 0.5; roll = rng.normal(0, 0.22)
        for i, p in enumerate(pts):
            d = (pts[min(i + 1, seg)] - pts[max(i - 1, 0)]).normalized(); s = d.cross(nor[i]).normalized(); s = (s * math.cos(roll) + nor[i] * math.sin(roll)); t = i / seg; w = wide * (0.75 + 0.35 * math.sin(math.pi * min(1, t * 1.3))) * (1 - 0.25 * t); deep = 0.50 + 0.50 * min(1, lay / max(style.get("deep", 0.012), 1e-4)) ; soft = (nor[i] * 0.72 + (p - cen).normalized() * 0.28 + s * 0).normalized()
            for e in (-1, 1): P.append(p + s * w / 2 * e); N.append((soft + s * 0.35 * e).normalized()); UV.append(((lane + (0.02 + 0.96 * ((e + 1) / 2 if not flip else (1 - e) / 2))) / 8, 1 - t * 0.985 - 0.005)); C.append(tint * deep * (0.72 + 0.28 * min(1, t * 2.5)))
            if i: j = b + i * 2; F.append((j - 2, j - 1, j + 1, j))
        made += 1
    me = bpy.data.meshes.new(name); me.from_pydata(P, [], F); uv = me.uv_layers.new(name="UVMap"); col = me.color_attributes.new("Col", "FLOAT_COLOR", "POINT")
    for i, l in enumerate(me.loops): uv.data[i].uv = UV[l.vertex_index]
    for i, c in enumerate(C): col.data[i].color = (*c, 1)
    me.polygons.foreach_set("use_smooth", [True] * len(me.polygons)); me.normals_split_custom_set_from_vertices(N); o = bpy.data.objects.new(name, me); bpy.context.collection.objects.link(o); print("hair cards", made, "triangles", len(F) * 2); return o
