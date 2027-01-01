# Hair as a few hundred thin cards with painted strands, combed over the skull the way a hairdresser would describe it.
import bpy, math, numpy as np
from mathutils import Matrix, Vector as V, noise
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
def locks(name, verts, faces, eye, style):
    """Hair as a polished fighting game has it: a few hundred solid, tapered locks that overlap like feathers."""
    rng = np.random.default_rng(style.get("seed", 1)); T = BVHTree.FromPolygons([V(v) for v in verts], faces); head = verts[verts[:, 2] > eye - 0.02]; cen = V((0, (head[:, 1].min() + 0.02 + head[:, 1].max()) / 2, eye + 0.035)); top = verts[:, 2].max()
    az = lambda p: math.degrees(math.atan2(abs(p[0]), -(p[1] - cen.y))); line = style["line"]; c = style["crown"]; u0 = V((c[0], c[1], 0.3)).normalized(); crown, _, _, _ = T.ray_cast(cen + u0 * 0.5, -u0)
    def near(p): a, n, _, _ = T.find_nearest(p); n = V(n); return a, (n if n.dot(a - cen) > 0 else -n)
    roots = []
    for _ in range(26000):      # evenly spread, never two in one place
        d = V(rng.normal(size=3)).normalized(); d.z = abs(d.z) * 1.5 - 0.75; h, _, _, _ = T.ray_cast(cen + d.normalized() * 0.5, -d.normalized())
        if h is None: continue
        a = az(h); hh = h.z - eye - interp(a, line)
        if hh < 0.001: continue
        up = min(1, max(0, (h.z - eye - 0.045) / (top - eye - 0.045))); k = style["lock"](a, up, h.x, hh); gap = k["gap"]
        if all((h - q[0]).length > (gap + q[1]) / 2 for q in roots): roots.append((h, gap, a, up, hh, k))
    P, F, UV, C = [], [], [], []; lo, hi = [np.array(q) for q in style["colour"]]; roots.sort(key=lambda r: (r[0] - crown).length, reverse=True); SEG, RING = 9, 7
    for q, gap, a, up, hh, k in roots:
        vy = k.get("vary", 0.2); sz = rng.uniform(1 - vy, 1 + vy * 0.8); L = k["long"] * (0.45 + 0.55 * sz) * rng.uniform(0.9, 1.1); big = noise.noise(q * 38 + V((3, 1, 7))); _, n = near(q); p = q - n * 0.004; d = None; pts, nor = [p], [n]; step = L / SEG
        for s in range(SEG):
            _, m = near(p); flow = p - crown; flow -= m * flow.dot(m); flow = flow.normalized() if flow.length > 0.006 else V((0.2, -1, 0)); w = V(k.get("sweep", (0, 0, 0))); flow += w - m * w.dot(m); side = m.cross(flow); flow = (flow + side * (k.get("mess", 0.2) * (big * 2.0 + rng.normal(0, 0.12)))).normalized(); t = s / SEG
            want = (flow + m * (k["lift"] * (1 - t) ** 1.2 - k.get("fall", 0.3) * t) + V((0, 0, -1)) * k.get("heavy", 0) * t).normalized(); d = want if d is None else (d * 0.5 + want * 0.5).normalized(); p = p + d * step; g, m = near(p); gap_ = (p - g).dot(m); need = k["body"] * (0.35 + 0.5 * math.sin(math.pi * min(1, t * 1.1)))
            if gap_ < need: p = p + m * (need - gap_)
            pts.append(p.copy()); nor.append(m)
        b = len(P); shade = rng.uniform(0.25, 0.8); flip = rng.uniform(0, 1)
        for i, p in enumerate(pts):
            t = i / SEG; d = (pts[min(i + 1, SEG)] - pts[max(i - 1, 0)]).normalized(); s = d.cross(nor[i]).normalized(); u = s.cross(d).normalized(); fat = (0.62 + 0.38 * min(1, t * 4)) * (1 - max(0, (t - 0.25) / 0.75) ** 1.35); wd = k["wide"] * sz * fat / 2 + 0.0002; th = k["body"] * (0.55 + 0.45 * fat) * (1 - t ** 3) / 2 + 0.0002
            for j in range(RING):
                g = 2 * math.pi * j / RING; x, y = math.cos(g), math.sin(g); ridge = 1 + 0.16 * math.cos(3 * g); P.append(p + s * x * wd + u * y * th * ridge); tone = lo * (1 - shade) + hi * shade; C.append(tone * (0.50 + 0.50 * min(1, t * 2.2)) * (0.72 + 0.28 * max(-0.6, y)) * (1 + 0.16 * t)); 
                if i:
                    j2 = (j + 1) % RING; a0 = b + (i - 1) * RING; a1 = b + i * RING; F.append((a0 + j, a0 + j2, a1 + j2, a1 + j)); UV.append([((j + 0) / RING + flip, (i - 1) / SEG), ((j + 1) / RING + flip, (i - 1) / SEG), ((j + 1) / RING + flip, i / SEG), (j / RING + flip, i / SEG)])
    me = bpy.data.meshes.new(name); me.from_pydata(P, [], F); uv = me.uv_layers.new(name="UVMap"); col = me.color_attributes.new("Col", "FLOAT_COLOR", "POINT"); flat = [q for f in UV for q in f]
    for i in range(len(me.loops)): uv.data[i].uv = flat[i]
    for i, c in enumerate(C): col.data[i].color = (*c, 1)
    me.polygons.foreach_set("use_smooth", [True] * len(me.polygons)); o = bpy.data.objects.new(name, me); bpy.context.collection.objects.link(o); me.update(); import bmesh; bm = bmesh.new(); bm.from_mesh(me); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.to_mesh(me); bm.free(); print("hair locks", len(roots), "triangles", len(F) * 2); return o
def sheets(name, verts, faces, eye, style):
    """Layered hair as the big fighting games build it: broad curved sheets over one another, each painted with fine strands
    that part into points. style["layer"](a, up, x, h, n) gives the sheet for a place on the head in layer n, or None."""
    rng = np.random.default_rng(style.get("seed", 1)); T = BVHTree.FromPolygons([V(v) for v in verts], faces); head = verts[verts[:, 2] > eye - 0.02]; cen = V((0, (head[:, 1].min() + 0.02 + head[:, 1].max()) / 2, eye + 0.035)); top = verts[:, 2].max()
    az = lambda p: math.degrees(math.atan2(abs(p[0]), -(p[1] - cen.y))); line = style["line"]; c = style["crown"]; u0 = V((c[0], c[1], 0.3)).normalized(); crown, _, _, _ = T.ray_cast(cen + u0 * 0.5, -u0)
    def near(p): a, n, _, _ = T.find_nearest(p); n = V(n); return a, (n if n.dot(a - cen) > 0 else -n)
    spots = []
    for _ in range(9000):
        d = V(rng.normal(size=3)).normalized(); d.z = abs(d.z) * 1.5 - 0.75; h, _, _, _ = T.ray_cast(cen + d.normalized() * 0.5, -d.normalized())
        if h is None: continue
        a = az(h); hh = h.z - eye - interp(a, line)
        if hh > 0.002: spots.append((h, a, min(1, max(0, (h.z - eye - 0.045) / (top - eye - 0.045))), hh))
    P, F, UV, C, N = [], [], [], [], []; lo, hi = [np.array(q) for q in style["colour"]]; SEG, X = 11, (-1, -0.5, 0, 0.5, 1); count = []; VV = lambda i: 0.006 + 0.975 * i / SEG
    for n in range(style.get("layers", 3)):
        roots = []
        for h, a, up, hh in spots:
            k = style["layer"](a, up, h.x, hh, n)
            if k and all((h - q[0]).length > k["gap"] for q in roots): roots.append((h, k))
        count.append(len(roots))
        for q, k in roots:
            L = k["long"] * rng.uniform(0.82, 1.15); wd = k["wide"] * rng.uniform(0.8, 1.15); _, m0 = near(q); big = noise.noise(q * 30 + V((3, 1, 7 + n))); p = q - m0 * 0.002; pts, nor = [p], [m0]; d = None; step = L / SEG; twist = rng.normal(0, 0.10)
            for s in range(SEG):
                t = s / SEG; _, m = near(p); flow = p - crown; flow -= m * flow.dot(m); flow = flow.normalized() if flow.length > 0.006 else V((0.3, -1, 0)); w = V(k.get("sweep", (0, 0, 0))); flow += w - m * w.dot(m); side = m.cross(flow); flow = (flow + side * (k.get("mess", 0.2) * big * 2 + twist)).normalized()
                want = (flow + m * (k["lift"] * (1 - t) ** 1.3 - k.get("fall", 0.3) * t + k.get("flick", 0) * max(0, t - 0.55) * 2) + V((0, 0, -1)) * k.get("heavy", 0) * t).normalized(); d = want if d is None else ((Matrix.Rotation(k["curl"] / SEG, 3, spin) @ d).normalized() if k.get("curl") else (d * 0.6 + want * 0.4).normalized())
                if k.get("curl") and s == 0: ph = rng.uniform(-1.1, 1.1); spin = (d.cross(m).normalized() * -math.cos(ph) + m * math.sin(ph)).normalized()
                p = p + d * step; g, m = near(p); need = k["off"] * min(1, 0.25 + t * 2.2); gap_ = (p - g).dot(m)
                if gap_ < need: p = p + m * (need - gap_)
                elif k.get("hug") and gap_ > k["off"] + k["hug"]: p = p - m * (gap_ - k["off"] - k["hug"]); d = (p - pts[-1]).normalized()
                pts.append(p.copy()); nor.append(m)
            if k.get("hug") and max((p - T.find_nearest(p)[0]).length for p in pts) > k["off"] + 0.016: continue      # the ears are not in the surface it follows
            tile = int(rng.choice(k.get("tiles", (0, 1, 2)))); flip = rng.random() < 0.5; b = len(P); tone = lo * (1 - (sh := rng.uniform(0.35, 0.95))) + hi * sh
            for i, p in enumerate(pts):
                t = i / SEG; d = (pts[min(i + 1, SEG)] - pts[max(i - 1, 0)]).normalized(); s = d.cross(nor[i]).normalized(); u = s.cross(d).normalized()
                for x in X:
                    o = p + s * x * wd * min(1, 0.40 + 2.4 * t) / 2 - u * (x * x * wd * k.get("cup", 0.20)); g, m = near(o); low = (o - g).dot(m); need = k["off"] * min(1, 0.25 + t * 2.2) * (1 - 0.25 * x * x)
                    if low < need: o = o + m * (need - low)
                    P.append(o); N.append((u + s * x * 0.55 + (o - cen).normalized() * 0.9).normalized()); C.append(tone * k.get("shade", 1.0) * (0.62 + 0.38 * min(1, t * 3)))
                if i:
                    for j in range(4):
                        a0 = b + (i - 1) * 5 + j; a1 = b + i * 5 + j; F.append((a0, a0 + 1, a1 + 1, a1)); f = lambda x: (tile + 0.02 + 0.96 * ((1 - x) if flip else x)) / 4; UV.append([(f(j / 4), 1 - VV(i - 1)), (f((j + 1) / 4), 1 - VV(i - 1)), (f((j + 1) / 4), 1 - VV(i)), (f(j / 4), 1 - VV(i))])
    me = bpy.data.meshes.new(name); me.from_pydata(P, [], F); uv = me.uv_layers.new(name="UVMap"); col = me.color_attributes.new("Col", "FLOAT_COLOR", "POINT"); flat = [q for f in UV for q in f]
    for i in range(len(me.loops)): uv.data[i].uv = flat[i]
    for i, c in enumerate(C): col.data[i].color = (*c, 1)
    me.polygons.foreach_set("use_smooth", [True] * len(me.polygons))
    flipf = sum(me.polygons[i].normal.dot(N[me.polygons[i].vertices[0]]) for i in range(len(me.polygons))) < 0
    if flipf: me.flip_normals()
    me.normals_split_custom_set_from_vertices([tuple(q) for q in N]); o = bpy.data.objects.new(name, me); bpy.context.collection.objects.link(o); me.update(); print("hair locks: sheets per layer", count, "triangles", len(F) * 2); return o
