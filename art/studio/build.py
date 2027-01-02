# Builds one friend as a finished fighter: body, face shapes, clothes, hair, skeleton. build.py <person>
from mh import *; import cloth, hair, gzip; from people import PEOPLE, lin; from mathutils import Matrix, Vector as V
from mathutils.bvhtree import BVHTree
who = args[0]; P = PEOPLE[who]; OUT = LAB + "/out/" + who; os.makedirs(OUT, exist_ok=True); SRGB = cloth.srgb = lambda c: np.where(np.asarray(c) < 0.0031308, np.asarray(c) * 12.92, 1.055 * np.clip(c, 1e-6, None) ** (1 / 2.4) - 0.055)
clear(); o = person(dict(P["body"])); z = np.load(LAB + f"/fit_{P['fit']}.npz"); b = np.empty(len(z["delta"]) * 3); o.data.shape_keys.key_blocks[0].data.foreach_get("co", b); k = o.shape_key_add(name="fit", from_mix=False); B0_ = b.reshape(-1, 3); more = np.zeros_like(B0_); TG = LS.get_mpfb_data("targets")
def raw(n):
    d = np.zeros((len(B0_), 3))
    for l in gzip.open(f"{TG}/{n}.target.gz", "rt", encoding="utf8"):
        q = l.split()
        if len(q) == 4 and q[0][0] != "#": x, y, zz = [float(a) for a in q[1:]]; d[int(q[0])] = (x * 0.1, -zz * 0.1, y * 0.1)
    return d
for n, m_ in P.get("shape", {}).items():
    for q in ([n.replace("*", "l"), n.replace("*", "r")] if "*" in n else [n]): more += raw(q) * m_
shaped = B0_ + z["delta"] * P.get("caricature", 1.0) + more; shaped[:, 2] += (B0_[:13380, 2].min() - shaped[:13380, 2].min()) if P.get("outfit") else 0; neck0 = (shaped if P.get("outfit") else B0_)[:13380, 2].max() - 0.235; hs = P.get("head_size", 1.0); wz = np.clip((shaped[:, 2] - neck0 + 0.03) / 0.07, 0, 1); wz = (wz * wz * (3 - 2 * wz) * (np.abs(shaped[:, 0]) < 0.14))[:, None]; cn = np.array([0, shaped[:13380][shaped[:13380, 2] > neck0 + 0.05][:, 1].mean(), neck0]); shaped = shaped + (shaped - cn) * (hs - 1) * wz
k.data.foreach_set("co", shaped.ravel()); k.value = 1
if P.get("belly"):      # a belly that is one round shape from the chest to under the waistband
    (cy_, cz_), (rx_, ry_, rz_) = P["belly"]; now_ = coords(o); cz_ += now_[:13380, 2].min(); q_ = np.clip(1 - (now_[:, 0] / rx_) ** 2 - ((now_[:, 2] - cz_) / rz_) ** 2, 0, 1); yt_ = cy_ - ry_ * np.sqrt(q_); g_ = 0.02; d_ = now_[:, 1] - yt_; on_ = (q_ > 0) & (now_[:, 1] < cy_ + 0.06); print("belly filled out by mm", round(float(d_[:13380][on_[:13380]].max()) * 1000)); shaped[:, 1] -= np.where(on_, (d_ + np.sqrt(d_ * d_ + g_ * g_)) / 2 * np.clip(q_ / 0.12, 0, 1), 0); k.data.foreach_set("co", shaped.ravel())
HS.add_builtin_rig(o, "game_engine"); arm = [x for x in bpy.data.objects if x.type == "ARMATURE"][0]; base = coords(o); NB = 13380
before = set(bpy.data.objects); parts = {}
for kind, name in [("eyes", "high-poly"), ("eyebrows", P.get("brows", "eyebrow001")), ("eyelashes", "eyelashes01"), ("teeth", "teeth_base"), ("tongue", "tongue01")] + [("clothes", c) for c in P["clothes"]]:
    wear(o, kind, name); new = [x for x in bpy.data.objects if x not in before and x.type == "MESH"]; before |= set(new); parts[kind] = (new[0], os.path.join(MH, kind, name))
# ---------------------------------------------------------------- faces
T = LS.get_mpfb_data("targets"); EXPRESS = dict(blink={"eye-left-closure": 1, "eye-right-closure": 1}, shout={"mouth-open": P.get("open_wide", 0.9), "mouth-corner-puller": 0.3, "eyebrows-left-down": 0.9, "eyebrows-right-down": 0.9, "nose-left-elevation": 0.5, "nose-right-elevation": 0.5, "eye-left-slit": 0.25, "eye-right-slit": 0.25},
    hurt={"eye-left-closure": 1, "eye-right-closure": 1, "mouth-open": 0.5, "mouth-retraction": 0.6, "eyebrows-left-inner-up": 1, "eyebrows-right-inner-up": 1}, strain={"eyebrows-left-down": 1, "eyebrows-right-down": 1, "mouth-compression": 0.6, "eye-left-slit": 0.4, "eye-right-slit": 0.4}, worn={"eyebrows-left-inner-up": 0.9, "eyebrows-right-inner-up": 0.9, "mouth-depression": 0.5}, smile={"mouth-corner-puller": 0.75, "eye-left-slit": 0.25, "eye-right-slit": 0.25, "mouth-elevation": 0.2})
race = max(P["body"].get("race", dict(caucasian=1)), key=P["body"].get("race", dict(caucasian=1)).get)
def target(n):
    d = np.zeros((len(base), 3))
    for l in gzip.open(f"{T}/expression/units/{race}/{n}.target.gz", "rt", encoding="utf8"):
        q = l.split()
        if len(q) == 4 and q[0][0] != "#": x, y, zz = [float(a) for a in q[1:]]; d[int(q[0])] = (x * 0.1, -zz * 0.1, y * 0.1)
    return d
moves = {n: sum(target(q) * m for q, m in e.items()) for n, e in EXPRESS.items()}; rest = P.get("rest", {}); base = base + sum((target(q) * m for q, m in rest.items()), np.zeros_like(base))
if 'view0' in z: P0 = np.load(LAB + '/plain.npz')['v']; moves['photo'] = (z['view0'] - P0 - z['delta']) - sum((target(q) * m for q, m in rest.items()), np.zeros_like(base))      # the face pulled in the photo, only to compare
GF = P.get("game"); AN = None if GF else P.get("anime"); F = None
if GF:      # the person's own head, tidied (gameface.py)
    import gameface; gj_ = lambda n: o.vertex_groups[n].index; jn_ = lambda n: base[[q.index for q in o.data.vertices if any(w.group == gj_(n) for w in q.groups)]].mean(0); ears_ = [q.index for q in o.data.vertices if q.index < 13380 and any(w.group == gj_("ears") for w in q.groups)]; G = gameface.Head(base, [list(p.vertices) for p in o.data.polygons if max(p.vertices) < 13380], coords(parts["eyes"][0]), [jn_("joint-l-eye"), jn_("joint-r-eye")], ears_, GF); b0_ = base + G.d; shut_k = G.shut(b0_, sum(target(q) for q in ("eye-left-closure", "eye-right-closure")), coords(parts["eyes"][0]), [list(p.vertices) for p in parts["eyes"][0].data.polygons]); more_ = (shut_k - 1) * sum(target(q) for q in ("eye-left-closure", "eye-right-closure")); moves["blink"] = moves["blink"] + more_; moves["hurt"] = moves["hurt"] + more_; n0_ = G.warp(b0_); moves = {n: G.warp(b0_ + d) - n0_ for n, d in moves.items()}; base = n0_; G.nz = base[:13380][(np.abs(base[:13380, 0]) < 0.008) & (base[:13380, 2] < G.eye - 0.015) & (base[:13380, 2] > G.eye - 0.07)]; G.nz = G.nz[G.nz[:, 1].argmin()][2]; G.settle(base, (G.warp(coords(parts["eyes"][0])), [list(p.vertices) for p in parts["eyes"][0].data.polygons]))
if AN:
    import anime; moves = {n: sum((target(q) * m for q, m in e.items() if not q.startswith(("eye-", "eyebrows", "nose-"))), np.zeros_like(base)) for n, e in EXPRESS.items()}; gi0 = lambda n: o.vertex_groups[n].index; j_ = base[[q.index for q in o.data.vertices if any(w.group == gi0("joint-l-eye") for w in q.groups)]].mean(0); eb = parts["eyes"][0]; AN = dict(AN, eye_faces=[list(p.vertices) for p in eb.data.polygons]); bf_ = [list(p.vertices) for p in o.data.polygons if max(p.vertices) < 13380]; F = anime.Face(base, bf_, coords(eb), j_[2], None, AN)
    near_ = (base[:, 2] > F.chin - 0.09) & (np.abs(base[:, 0]) < 0.14) & (np.arange(len(base)) < 13380); new_, r0_ = F.move(base, F.out); mv = {}
    SHUT = dict(blink=1.0, hurt=1.0, shout=0.16, strain=0.26, smile=0.12, worn=0.18); ei_ = [q.index for q in o.data.vertices if q.index < 13380 and any(w.group == gi0("ears") for w in q.groups)]
    for sd_ in (1, -1): e_ = np.array([i for i in ei_ if new_[i, 0] * sd_ > 0]); c_ = np.array([np.abs(new_[e_, 0]).min() * sd_, np.median(new_[e_, 1]), np.median(new_[e_, 2])]); new_[e_] = c_ + (new_[e_] - c_) * [0.72, 0.84, 0.84]
    shut_ = {n_: anime.close(F, new_, F.out, c) for n_, c in SHUT.items()}
    for n_, d in moves.items(): q_, r1_ = F.move(base + d, F.out, old=r0_); mv[n_] = np.where(near_[:, None], np.where((np.abs(d).sum(1) > 1e-6)[:, None], q_ - new_, 0) + shut_[n_], d)
    OLD = base.copy(); base = np.where(near_[:, None], new_, base); moves = mv
def follow(folder):
    """How each point of a worn piece hangs on the body: three body points and their shares."""
    I, W, on = [], [], False
    for l in open(os.path.join(folder, [f for f in os.listdir(folder) if f.endswith(".mhclo")][0]), encoding="utf8"):
        q = l.split()
        if q and q[0] == "verts": on = True; continue
        if on:
            if not q or not (q[0].isdigit()): 
                if I: break
                continue
            if len(q) == 1: I.append([int(q[0])] * 3); W.append([1, 0, 0])
            elif len(q) >= 6: I.append([int(a) for a in q[:3]]); W.append([float(a) for a in q[3:6]])
    return np.array(I), np.array(W)
# ---------------------------------------------------------------- materials the game can read
def material(name, colour=None, image=None, normal=None, rough=0.7, alpha=False, vertex=False, orm=None):
    m = bpy.data.materials.new(name); m.use_nodes = True; n, l = m.node_tree.nodes, m.node_tree.links; B = n["Principled BSDF"]; B.inputs["Roughness"].default_value = rough
    tex = lambda im, data=False: (lambda t: (setattr(t, "image", im), setattr(im.colorspace_settings, "name", "Non-Color") if data else None, t)[2])(n.new("ShaderNodeTexImage"))
    if image:
        t = tex(image); src = t.outputs[0]
        if vertex: c = n.new("ShaderNodeVertexColor"); c.layer_name = "Col"; x = n.new("ShaderNodeMix"); x.data_type = "RGBA"; x.blend_type = "MULTIPLY"; x.inputs[0].default_value = 1; l.new(src, x.inputs[6]); l.new(c.outputs[0], x.inputs[7]); src = x.outputs[2]
        l.new(src, B.inputs["Base Color"])
        if alpha: g = n.new("ShaderNodeMath"); g.operation = "GREATER_THAN"; g.inputs[1].default_value = alpha; l.new(t.outputs[1], g.inputs[0]); l.new(g.outputs[0], B.inputs["Alpha"])
    elif vertex: c = n.new("ShaderNodeVertexColor"); c.layer_name = "Col"; l.new(c.outputs[0], B.inputs["Base Color"])
    else: B.inputs["Base Color"].default_value = (*colour, 1)
    if normal: t = tex(normal, True); q = n.new("ShaderNodeNormalMap"); l.new(t.outputs[0], q.inputs[1]); l.new(q.outputs[0], B.inputs["Normal"])
    if orm: t = tex(orm, True); s = n.new("ShaderNodeSeparateColor"); l.new(t.outputs[0], s.inputs[0]); l.new(s.outputs[1], B.inputs["Roughness"])
    return m
load = lambda p: bpy.data.images.load(p, check_existing=True)
def dress(x, m): x.data.materials.clear(); x.data.materials.append(m); x.data.polygons.foreach_set("material_index", [0] * len(x.data.polygons)); x.data.polygons.foreach_set("use_smooth", [True] * len(x.data.polygons))
def plain(name, co, faces, uvs=None, groups=None, shapes=None):
    me = bpy.data.meshes.new(name); me.from_pydata([tuple(q) for q in co], [], faces); x = bpy.data.objects.new(name, me); bpy.context.collection.objects.link(x)
    if uvs is not None: u = me.uv_layers.new(name="UVMap"); u.data.foreach_set("uv", np.asarray(uvs, np.float32).ravel())
    for g, (i, w) in (groups or {}).items():
        q = x.vertex_groups.new(name=g); [q.add([int(a)], float(b), "REPLACE") for a, b in zip(i, w) if b > 1e-4]
    if shapes:
        x.shape_key_add(name="Basis", from_mix=False)
        for n, d in shapes.items(): (lambda k: (k.data.foreach_set("co", (np.asarray(co) + d).astype(np.float32).ravel()), setattr(k, "value", 0.0)))(x.shape_key_add(name=n, from_mix=False))
    return x
bones = [b.name for b in arm.data.bones]
def take(x, keep, name, co=None, shapes=None):
    """A clean copy of part of a mesh, with its skeleton weights."""
    me = x.data; co = coords(x) if co is None else co; uv = np.empty(len(me.loops) * 2); me.uv_layers.active.data.foreach_get("uv", uv); uv = uv.reshape(-1, 2); F = [p for p in me.polygons if keep[p.index]]; ids = sorted({v for p in F for v in p.vertices}); at = {v: i for i, v in enumerate(ids)}; names = {g.index: g.name for g in x.vertex_groups if g.name in bones}; W = {}
    for v in ids:
        for g in me.vertices[v].groups:
            if g.group in names: a = W.setdefault(names[g.group], ([], [])); a[0].append(at[v]); a[1].append(g.weight)
    return plain(name, co[ids], [[at[v] for v in p.vertices] for p in F], uv[[l for p in F for l in p.loop_indices]], W, {n: d[ids] for n, d in shapes.items()} if shapes else None)
B3 = {b.name: (np.array(b.head_local), np.array(b.tail_local)) for b in arm.data.bones}; gi = lambda n: o.vertex_groups[n].index
def joint(n): g = gi(n); return base[[q.index for q in o.data.vertices if any(w.group == g for w in q.groups)]].mean(0)
eyes = [joint("joint-l-eye"), joint("joint-r-eye")]; eye = eyes[0][2]; top = base[:NB, 2].max(); bodyf = [list(p.vertices) for p in o.data.polygons if max(p.vertices) < NB]
# The inside of the mouth is a bag behind the cheeks: make it narrower, so that it never comes through them in a shout
Tm = BVHTree.FromPolygons([V(v) for v in base[:NB]], bodyf); bag = np.zeros(len(base))
for i in np.where((base[:NB, 2] < eye - 0.045) & (base[:NB, 2] > eye - 0.125) & (np.abs(base[:NB, 0]) < 0.05) & (np.abs(base[:NB, 0]) > 0.004))[0]:
    sx = 1 if base[i, 0] > 0 else -1; r = Tm.ray_cast(V(base[i]) + V((sx * 0.0008, 0, 0)), V((sx, 0, 0)), 0.09)
    if r[0] is not None: bag[i] = min(1, max(0, (r[3] - 0.003) / 0.006))
print("mouth bag", int((bag > 0.1).sum())); slim = 1 - 0.30 * bag; BAG = (bag, slim)
for q in moves: moves[q][:, 0] *= slim; moves[q][:, 0] -= 0
base[:, 0] *= slim
# ---------------------------------------------------------------- clothes: the check, and sleeves rolled to the elbow
if P.get("outfit"):      # everyone but Tom: clothes made by outfit.py
    import outfit; C = parts["clothes"][0]; skin_t = BVHTree.FromPolygons([V(q) for q in base[:NB]], bodyf); gears = o.vertex_groups["ears"].index; es_ = set(q.index for q in o.data.vertices if q.index < NB and any(w.group == gears for w in q.groups)); noears = [f for f in bodyf if not all(i in es_ for i in f)]; made, show = outfit.make(globals())
else:      # Tom
    C, folder = parts["clothes"]; im, orm, nrm, kind = cloth.recolour(C, arm, OUT + "/" + who); cc = coords(C); cen = np.array([cc[list(p.vertices)].mean(0) for p in C.data.polygons]); keep = kind != 2; cuffs = []; cut = {}
    for s in "lr":
        a, b = B3["lowerarm_" + s]; d = (b - a); ln = np.linalg.norm(d); d = d / ln; t = (cc - a) @ d / ln; far = np.linalg.norm(np.cross(cc - a, d), axis=1); arm_side = (cc[:, 0] > 0) == (s == "l"); cut[s] = (a, d, ln); beyond = arm_side & (t > P["roll"]) & (far < 0.16) & (np.abs(cc[:, 0]) > 0.25); keep &= ~np.array([all(beyond[v] for v in p.vertices) for p in C.data.polygons])
    Cn = take(C, keep, "clothes"); m = Cn.modifiers.new("s", "SUBSURF"); m.levels = m.render_levels = 1; m = Cn.modifiers.new("d", "DECIMATE"); m.ratio = 0.85; dress(Cn, material("cloth", image=im, normal=load(nrm), orm=orm, rough=0.88))
    solid = BVHTree.FromPolygons([V(q) for q in cc], [list(p.vertices) for p in C.data.polygons]); skin_t = BVHTree.FromPolygons([V(q) for q in base[:NB]], bodyf)
    for s in "lr":      # the roll: three uneven turns of cloth
        a, d, ln = cut[s]; x = V(d); y = x.orthogonal().normalized(); w = x.cross(y); rng = np.random.default_rng(7 + (s == "r")); co, fs, uvs, n = [], [], [], 40; mid0 = V(a) + x * ln * P["roll"]
        prof = [(-0.020, 0.0035), (-0.016, 0.0085), (-0.002, 0.0115), (0.012, 0.0110), (0.0155, 0.0070), (0.017, 0.0105), (0.030, 0.0125), (0.043, 0.0110), (0.0475, 0.0060), (0.045, 0.0015), (0.030, 0.0010)]; ph = rng.uniform(0, 6, 6)
        for j, (al, r) in enumerate(prof):
            for i in range(n + 1):
                g = 2 * math.pi * i / n; out = y * math.cos(g) + w * math.sin(g); c = mid0 + x * (al - 0.012 + 0.0035 * math.sin(g + ph[0]) + 0.0022 * math.sin(3 * g + ph[1] + j * 0.25)); rad = []
                for tr, far in ((solid, 0.09), (skin_t, 0.09)):
                    h = tr.ray_cast(c + out * far, -out, far); rad.append((h[0] - c).length if h[0] else 0.0)
                R = max(min(rad[0], rad[1] + 0.012), rad[1] + 0.003) if al < 0.01 else rad[1] + 0.007; co.append((i, j, c, out, R, r + 0.0018 * math.sin(4 * g + ph[2] + j * 0.9) + 0.0012 * math.sin(7 * g + ph[3] - j)))
        pts = np.zeros((len(prof), n + 1, 3)); radii = np.array([q[4] for q in co]).reshape(len(prof), n + 1); ker = np.exp(-np.linspace(-1.5, 1.5, 9) ** 2); ker /= ker.sum(); radii[:, :n] = np.stack([np.convolve(np.r_[q[n - 4:n], q[:n], q[:4]], ker, "valid") for q in radii]); radii[:, n] = radii[:, 0]
        for i, j, c, out, R, r in co: pts[j, i] = c + out * (radii[j, i] + r)
        pts[:, n] = pts[:, 0]; vs = pts[:, :n].reshape(-1, 3); fs = [(j * n + i, j * n + (i + 1) % n, (j + 1) * n + (i + 1) % n, (j + 1) * n + i) for j in range(len(prof) - 1) for i in range(n)]
        for f in fs: pass
        uvl = [];  al_ = np.cumsum([0] + [np.hypot(prof[j + 1][0] - prof[j][0], prof[j + 1][1] - prof[j][1]) for j in range(len(prof) - 1)])
        for j in range(len(prof) - 1):
            for i in range(n): uvl += [(i / n, al_[j] / 0.104), ((i + 1) / n, al_[j] / 0.104), ((i + 1) / n, al_[j + 1] / 0.104), (i / n, al_[j + 1] / 0.104)]
        t = np.arange(len(vs)); k = plain("cuff_" + s, vs, fs, uvl, {"lowerarm_" + s: (t, np.ones(len(t)))}); q = k.modifiers.new("s", "SUBSURF"); q.levels = q.render_levels = 1; cuffs.append(k)
    if P.get("gilet"):
        import gilet; sh = take(C, keep & (kind == 0), "tmp_shirt"); q = sh.modifiers.new("s", "SUBSURF"); q.levels = 1; sc = coords(sh); nm_ = [g.name for g in sh.vertex_groups]; e = sh.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh(); import mathutils.bvhtree
        me_ = sh.data; co_ = [np.array(v.co) for v in me_.vertices]; W_ = np.zeros((len(co_), len(nm_)))
        for v in me_.vertices:
            for g_ in v.groups: W_[v.index, g_.group] = g_.weight
        W_ = list(W_); tri_, ed_ = [], {}
        def mid2(a, b):
            k = (min(a, b), max(a, b))
            if k not in ed_: ed_[k] = len(co_); co_.append((co_[a] + co_[b]) / 2); W_.append((W_[a] + W_[b]) / 2)
            return ed_[k]
        weld = {}; same = [weld.setdefault(tuple(np.round(c, 5)), i) for i, c in enumerate(co_)]
        for p in me_.polygons:
            v = [same[i] for i in p.vertices]
            for t in [(v[0], v[i], v[i + 1]) for i in range(1, len(v) - 1)]: a, b_, c = t; x, y, z_ = mid2(a, b_), mid2(b_, c), mid2(c, a); tri_ += [(a, x, z_), (x, b_, y), (z_, y, c), (x, y, z_)]
        np.savez(OUT + '/shirt.npz', co=np.array(co_), tri=np.array(tri_), W=np.array(W_), nm=np.array(nm_), neck=B3['neck_01'][0])
        hipz = np.array(co_)[:, 2].min() + P["gilet"]; shc = np.array(co_); made_ = gilet.make(shc, tri_, np.array(W_), nm_, B3["neck_01"][0], hipz, shc[:, 1].mean(), 0.30); bpy.data.objects.remove(sh, do_unlink=True); Pc, Pf, Pw, Pk = [], [], [], []
        for _, a, f_, w, c in made_: b0 = len(Pc); Pc += list(a); Pf += [tuple(i + b0 for i in t) for t in f_]; Pw += list(w); Pk += list(c)
        Pw = np.array(Pw); G = plain("gilet", Pc, Pf, None, {n_: (np.where(Pw[:, i] > 1e-3)[0], Pw[:, i][Pw[:, i] > 1e-3]) for i, n_ in enumerate(nm_)}); ca = G.data.color_attributes.new("Col", "FLOAT_COLOR", "POINT"); [setattr(ca.data[i], "color", (*c, 1)) for i, c in enumerate(Pk)]; dress(G, material("gilet", vertex=True, rough=0.6)); q = G.modifiers.new("d", "DECIMATE"); q.ratio = 0.6; print("gilet triangles", len(Pf))
    g = np.linspace(0, 1, 512, endpoint=False); U, Vv = np.meshgrid(g, g); cim = cloth.save_img(OUT + f"/{who}_cuff.png", np.clip(SRGB(cloth.check(U * 0.416, Vv * 0.104 * 1)) * (1 + 0.10 * (np.random.default_rng(2).random((512, 512, 1)) - 0.5)), 0, 1)); cm = material("cuff", image=cim, rough=0.9); [dress(k, cm) for k in cuffs]
    bpy.context.view_layer.update()
    # ---------------------------------------------------------------- boots, from the pair already made for Tom in the game
    src = P.get("boots")
    if src:
        had = set(bpy.data.objects); bpy.ops.import_scene.gltf(filepath=os.path.join(LAB, "..", "models", src)); new = [x for x in bpy.data.objects if x not in had]; boot_objs = []
        for s, tag in (("r", "shin_r"), ("l", "shin_l")):
            bits = [x for x in new if x.type == "MESH" and x.name.startswith(tag)]; co, fs, cl = [], [], []
            for x in bits:
                big = len(x.data.polygons)
                if big > 3000: q = x.modifiers.new("d", "DECIMATE"); q.ratio = 4200 / big
                e = x.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh(); b0 = len(co); mw = x.matrix_world; co += [tuple(mw @ v.co) for v in e.vertices]; fs += [[i + b0 for i in p.vertices] for p in e.polygons]; a = e.color_attributes[0]; c4 = np.zeros((len(e.vertices), 3))
                if a.domain == "POINT": c4 = np.array([tuple(q.color)[:3] for q in a.data])
                else:
                    for l, q in zip(e.loops, a.data): c4[l.vertex_index] = tuple(q.color)[:3]
                cl += list(c4)
            co = np.array(co); co = np.stack([co[:, 1], -co[:, 0], co[:, 2]], 1)      # its front is x, ours is -y
            foot, ank = B3["foot_" + s][0], B3["foot_" + s][1]; sel = np.where(((base[:NB, 0] > 0) == (s == "l")) & (base[:NB, 2] < 0.05))[0]; fb = base[sel]; toe, heel = fb[fb[:, 1].argmin()], fb[fb[:, 1].argmax()]; dr = (toe - heel)[:2]; yaw = math.atan2(dr[0], -dr[1]); L = np.linalg.norm(dr); low = co[co[:, 2] < co[:, 2].min() + 0.06]; k = (L + 0.030) / np.ptp(low[:, 1]); co[:, 0] -= (low[:, 0].min() + low[:, 0].max()) / 2; co[:, 1] -= (low[:, 1].min() + low[:, 1].max()) / 2; co[:, 2] -= co[:, 2].min(); w = (np.percentile(fb @ np.array([math.cos(yaw), math.sin(yaw), 0]), 99) - np.percentile(fb @ np.array([math.cos(yaw), math.sin(yaw), 0]), 1) + 0.016) / np.ptp(low[:, 0]); co = co * [w, k, k * 0.95]; c_, s_ = math.cos(yaw), math.sin(yaw); co = np.stack([co[:, 0] * c_ - co[:, 1] * s_, co[:, 0] * s_ + co[:, 1] * c_, co[:, 2]], 1); mid = (toe + heel) / 2; co += [mid[0], mid[1], -0.022]
            # The shaft leans with the shin and stays inside the trouser leg
            ankle = B3["foot_" + s][0]; knee = B3["calf_" + s][0]; axis = (knee - ankle) / (knee - ankle)[2]; keepz = co[:, 2] < ankle[2] + 0.075; sh = np.clip((co[:, 2] - 0.085) / 0.05, 0, 1); ring = co[(co[:, 2] > ankle[2] + 0.02) & keepz][:, :2]; near = (ring.min(0) + ring.max(0)) / 2; aim = ankle[:2] + np.maximum(co[:, 2:3] - ankle[2], 0) * axis[:2] + np.array(dr / L) * 0.006; thin = min(1.0, 0.110 / np.ptp(ring, 0).max()); co[:, :2] = co[:, :2] * (1 - sh[:, None]) + sh[:, None] * (aim + (co[:, :2] - near) * thin)
            fs = [f for f in fs if all(keepz[i] for i in f)]
            ball = B3["ball_" + s][0]; fwd = (co[:, :2] - ball[:2]) @ (dr / L); toew = np.clip(fwd / 0.05 + 0.5, 0, 1) * (co[:, 2] < 0.12); leg = np.clip((co[:, 2] - ankle[2] + 0.005) / 0.05, 0, 1); i = np.arange(len(co)); x = plain("boot_" + s, co, fs, None, {"calf_" + s: (i, leg), "foot_" + s: (i, (1 - leg) * (1 - toew)), "ball_" + s: (i, (1 - leg) * toew)}); a = x.data.color_attributes.new("Col", "FLOAT_COLOR", "POINT"); a.data.foreach_set("color", np.c_[np.array(cl), np.ones(len(cl))].astype(np.float32).ravel()); boot_objs.append(x)
        bm = material("boot", vertex=True, rough=0.72); [dress(x, bm) for x in boot_objs]; [bpy.data.objects.remove(x, do_unlink=True) for x in new]
    # ---------------------------------------------------------------- what he holds
    if P.get("hold"):
        had = set(bpy.data.objects); bpy.ops.import_scene.gltf(filepath=os.path.join(LAB, "..", "models", src)); new = [x for x in bpy.data.objects if x not in had]
        for s in P["hold"]:
            co, fs, cl, rough = [], [], [], []
            for x in [x for x in new if x.type == "MESH" and x.name.startswith("knife_r")]:
                b0 = len(co); e = x.data; co += [tuple(x.matrix_world @ v.co) for v in e.vertices]; fs += [[i + b0 for i in p.vertices] for p in e.polygons]; a = e.color_attributes[0]; c4 = np.zeros((len(e.vertices), 3))
                if a.domain == "POINT": c4 = np.array([tuple(q.color)[:3] for q in a.data])
                else:
                    for l, q in zip(e.loops, a.data): c4[l.vertex_index] = tuple(q.color)[:3]
                cl += list(c4)
            co = np.array(co); co[:, 2] = np.where(co[:, 2] < -0.11, -0.11 + (co[:, 2] + 0.11) * P.get("blade", 1.0), co[:, 2]); hand, mid1 = B3["hand_" + s][0], B3["middle_01_" + s][0]; ix, pk = B3["index_01_" + s][0], B3["pinky_01_" + s][0]; up = ix - pk; up /= np.linalg.norm(up); fwd = mid1 - hand; fwd -= up * (fwd @ up); ln = np.linalg.norm(fwd); fwd /= ln; th = B3["thumb_02_" + s][0] - hand; pal = np.cross(up, fwd); pal *= np.sign(pal @ (B3["middle_03_" + s][1] - mid1) + 1e-9); blade = up * 0.97 + fwd * 0.24; blade /= np.linalg.norm(blade); wide = np.cross(pal, blade); wide /= np.linalg.norm(wide)
            k = P.get("hold_size", 1.0); at = hand + fwd * (ln * 0.96) + pal * 0.030 + (ix + pk) / 2 * 0; at = at + up * (((ix + pk) / 2 - at) @ up); p = at + (-(co[:, 2:3]) * k - 0.010) * blade + co[:, 0:1] * k * wide + co[:, 1:2] * k * np.cross(blade, wide); i = np.arange(len(p)); x = plain("held_" + s, p, fs, None, {"hand_" + s: (i, np.ones(len(i)))}); a = x.data.color_attributes.new("Col", "FLOAT_COLOR", "POINT"); a.data.foreach_set("color", np.c_[np.array(cl), np.ones(len(cl))].astype(np.float32).ravel()); dress(x, material("held", vertex=True, rough=0.35))
        [bpy.data.objects.remove(x, do_unlink=True) for x in new]
    # ---------------------------------------------------------------- skin: only what the clothes leave showing
    neck = B3["neck_01"][0]; fc = np.array([base[f].mean(0) for f in bodyf]); show = np.zeros(len(o.data.polygons), bool); idx = [p.index for p in o.data.polygons if max(p.vertices) < NB]
    for j, c in zip(idx, fc):
        ok = c[2] > neck[2] - P.get("open", 0.18) and abs(c[0]) < 0.17
        for s in "lr":
            a, d, ln = cut[s]; t = (c - a) @ d / ln
            if (c[0] > 0) == (s == "l") and abs(c[0]) > 0.3 and t > P["roll"] - 0.12: ok = True
        show[j] = ok
    tuck = np.zeros_like(base)      # skin under the collar and the shirt stays well inside them
    for i in np.where((base[:NB, 2] < neck[2] + 0.06) & (base[:NB, 2] > neck[2] - 0.30) & (np.abs(base[:NB, 0]) < 0.20))[0]:
        p_ = V(base[i]); ax_ = V((0, neck[1] + (0.02 if base[i, 2] < neck[2] - 0.05 else 0), base[i, 2])); dr = (p_ - ax_); ln_ = dr.length
        if ln_ < 0.02: continue
        dr /= ln_; r_ = solid.ray_cast(ax_, dr, ln_ + 0.012)
        if r_[0] is not None: tuck[i] = np.array(dr) * min(0, r_[3] - 0.007 - ln_)
    for _ in range(2): base[:] = base + tuck; break
    made = ["clothes", "cuff_l", "cuff_r", "boot_l", "boot_r", "held_l", "held_r", "gilet"]
size = 2048; sk = os.path.join(MH, "skins", P["skin"]); tex = cloth.linear_img(os.path.join(sk, [f for f in os.listdir(sk) if f.endswith("diffuse.png")][0]), size)[..., :3].copy()
if tex.shape[0] != size: raise SystemExit("skin size %s" % (tex.shape,))
lv = np.empty(len(o.data.loops), int); o.data.loops.foreach_get("vertex_index", lv); sel = np.array([max(p.vertices) < NB for p in o.data.polygons]); pos, hit = cloth.raster(o, size, base[lv], sel); X, Y, Zp = pos[..., 0], pos[..., 1], pos[..., 2]; h = Zp - eye; face = hit & (h > -0.2); bump = lambda q, at, w: np.exp(-((q - at) / w) ** 2); ax = np.abs(X)
nose = base[:NB][(np.abs(base[:NB, 0]) < 0.01) & (base[:NB, 2] > eye - 0.07) & (base[:NB, 2] < eye)]; nz = nose[nose[:, 1].argmin()]; front = np.clip((-Y - 0.02) / 0.05, 0, 1); rngs = np.random.default_rng(4); nois = np.kron(rngs.random((128, 128)), np.ones((16, 16)))
ears = o.vertex_groups["ears"].index; earv = base[[q.index for q in o.data.vertices if q.index < NB and any(w.group == ears for w in q.groups)]]; earset = set(q.index for q in o.data.vertices if q.index < NB and any(w.group == ears for w in q.groups)); ear = (ax > np.abs(earv[:, 0]).min() + 0.004) & (h > -0.06) & (h < 0.05)
rosy = (0.62 * bump(ax, 0.050, 0.030) * bump(Zp, nz[2] + 0.014, 0.028) * front + 0.50 * bump(ax, 0, 0.018) * bump(Zp, nz[2], 0.016) * front + 0.34 * ear) * P["rosy"] * face; tint = np.array([0.96, 0.70, 0.70]); tex = tex * (1 - rosy[..., None] * (1 - tint)); hands = hit & (ax > 0.5); tex[hands] *= [1.0, 0.95, 0.94]; tex = np.clip((tex - 0.5) * 1.04 + 0.5, 0, 1) * np.array(P.get("tone", (1, 1, 1)))
H = P["hair"]; cy = (base[:NB][base[:NB, 2] > eye - 0.02][:, 1].min() + 0.02 + base[:NB][base[:NB, 2] > eye - 0.02][:, 1].max()) / 2; az = np.degrees(np.arctan2(ax, -(Y - cy))); edge = np.interp(az, [q[0] for q in H["line"]], [q[1] for q in H["line"]]); scalp = np.clip((h - edge + 0.002) / 0.014, 0, 1) * hit * ~(ear & (h < 0.035)); tex = tex * (1 - 0.88 * scalp[..., None]) + SRGB(np.array(H["colour"][0]) * 0.80) * 0.88 * scalp[..., None]
if P.get("clean"):
    sm = tex.copy(); hw = hit.astype(float)
    for _ in range(40): sm = (sm + np.roll(sm, 2, 0) + np.roll(sm, -2, 0) + np.roll(sm, 2, 1) + np.roll(sm, -2, 1)) / 5
    keepd = np.clip(np.abs(tex - sm).max(-1) / 0.10, 0, 1)[..., None]; q_ = P["clean"] * (1 - keepd); tex = tex * (1 - q_) + sm * q_
# Brows drawn on the skin hair by hair, along the line of the add-on's own brows
import subprocess
bc = coords(parts["eyebrows"][0]); bc = G.warp(bc) if GF else bc; bx = np.abs(bc[:, 0]); lo_, hi_ = np.percentile(bx, [1, 99]); bins = np.linspace(lo_, hi_, 9); mid_ = [float(np.median(bc[np.argsort(np.abs(bx - q))[:10]][:, 2])) for q in bins]; mid_ = np.polyval(np.polyfit(bins, mid_, 3), bins); PX = 12000; B0 = (0.0, eye - 0.02); cw, ch = int(0.085 * PX), int(0.075 * PX)
json.dump(dict(lo=lo_, hi=hi_, bins=list(bins), mid=[float(q) for q in mid_], z0=B0[1], shape=P.get("browshape", {})), open(OUT + "/brow.json", "w"), default=float); subprocess.run([LAB + "/venv/Scripts/python.exe", "-I", LAB + "/brows.py", OUT + "/brow.json", OUT + "/brow.npy"], check=True, env={k: v for k, v in os.environ.items() if k != "PYTHONPATH"}); BR = np.load(OUT + "/brow.npy"); BR = {1: BR[0], -1: BR[1]}; ix = np.clip(ax * PX, 0, cw - 1).astype(int); iy = np.clip(ch - (Zp - B0[1]) * PX, 0, ch - 1).astype(int); ok_ = hit & (Y < -0.05) & (Zp > B0[1]) & (Zp < B0[1] + 0.074) & (ax < 0.084); bm_ = np.where(X > 0, BR[1][iy, ix], BR[-1][iy, ix]) * ok_ * P.get("browdark", 0.8); bm_ = bm_ * (0 if GF else 1); tex = tex * (1 - bm_[..., None]) + SRGB(np.array(P["brow"])) * bm_[..., None]
# Lips, the pink under the eyes, and moles where the photo has them
lipm = np.clip(((tex[..., 0] - tex[..., 1]) - 0.30) / 0.10, 0, 1) * (ax < 0.034) * (Zp < nz[2] - 0.010) * (Zp > nz[2] - 0.065) * front; tex = tex * (1 - lipm[..., None]) + tex * np.array(P.get("lips", (1, 1, 1))) * lipm[..., None]; print("lip pixels", int((lipm > 0.5).sum()))
under = bump(ax, eyes[0][0] * 1.0, 0.014) * bump(Zp, eye - 0.017, 0.0055) * front * hit * P.get("tired", 0.0); tex = tex * (1 - under[..., None] * np.array([0.18, 0.34, 0.26]))
if "mole_i" in z:
    for q in (base[z["mole_i"]] * z["mole_w"][..., None]).sum(1): dd = ((pos - q) ** 2).sum(-1); m_ = np.exp(-(dd / 0.0008 ** 2) ** 1.5) * hit * 0.45; tex = tex * (1 - m_[..., None] * np.array([0.55, 0.72, 0.75]))
if GF:
    in_ = G.inside(base[:NB]); ia_, _ = cloth.raster(o, size, np.repeat(np.r_[in_, np.zeros(len(base) - NB)][lv][:, None], 3, 1), sel); tex = gameface.paint(G, GF, tex, hit, X, Y, Zp, lipm, np.clip(ia_[..., 0] * 2 - 1, 0, 1), edge, SRGB, ear); tex = tex * (1 - 0.94 * scalp[..., None]) + SRGB(np.array(H["colour"][0]) * 0.80) * 0.94 * scalp[..., None]
if AN:      # painted instead: one clean tone, a little warmth, a thin line for the mouth
    flat_ = SRGB(np.array(AN["skin"])); keep_ = np.clip((ax - 0.45) / 0.05, 0, 1)[..., None]; hm = tex[hit & (ax > 0.5)].mean(0); tex = flat_ * (1 - keep_) + np.clip(flat_ * (1 + (tex / hm - 1) * 0.45), 0, 1) * keep_; U_ = np.arctan2(X, -(Y - F.cy)) * anime.R0; au = np.abs(U_)
    warm = (0.30 * bump(au, 0.046, 0.020) * bump(Zp, F.nz2 + 0.004, 0.013) + 0.16 * bump(au, 0, 0.008) * bump(Zp, F.nz2, 0.007) + 0.30 * ear) * (np.abs(U_) < 0.14) * hit; sock = 0.30 * bump(au, F.eu, 0.021) * np.clip(anime.ss(F.ez + 0.021, F.ez + 0.010, Zp), 0, 1) * anime.ss(F.ez - 0.004, F.ez + 0.006, Zp) * hit * (Y < F.cy); und = 0.34 * bump(au, 0, 0.0075) * bump(Zp, F.nz2 - 0.0075, 0.0034) * hit * (Y < F.cy); lipw = AN.get("lip_low", 0.22) * bump(au, 0, 0.012) * bump(Zp, F.mz2 - 0.0036, 0.0026) * hit * (Y < F.cy)
    tex = tex * (1 - (warm + sock * 0.8 + und + lipw + AN.get("lip_up", 0.0) * bump(au, 0, 0.012) * bump(Zp, F.mz2 + 0.0028, 0.0022) * hit * (Y < F.cy) + 0.34 * np.clip((h - edge + 0.026) / 0.030, 0, 1) * hit * (np.abs(U_) < 0.10) * (Y < F.cy))[..., None] * np.array([0.10, 0.42, 0.44])); mw = AN.get("mouth_w", 0.040) / 2; t_ = np.clip(au / mw, 0, 1); mz_ = F.mouthline(t_)[..., 1]; th_ = AN.get("line", 0.00085) * (1 - t_ ** 3) * (1 + 0.35 * bump(t_, 0.82, 0.16)) + 1e-5; line_ = np.clip((th_ - np.abs(Zp - mz_)) / 0.00035 + 0.5, 0, 1) * (au < mw) * hit * (Y < F.cy); tex = tex * (1 - line_[..., None]) + SRGB(np.array([0.13, 0.028, 0.022])) * line_[..., None]
    inn_ = ((~F.out[:len(base)]) & (base[:, 2] < F.nz2 - 0.004) & (base[:, 2] > F.c2 + 0.006) & (F.cyl(base)[:, 2] < F.shell(F.cyl(base)[:, 0], base[:, 2]) - AN.get("inner", 0.003)) & (np.abs(base[:, 0]) < AN.get("inner_x", 0.05)) & (base[:, 1] < F.cy - 0.02)).astype(float); im_, _ = cloth.raster(o, size, np.repeat(inn_[lv][:, None], 3, 1), sel); im_ = np.clip(im_[..., :1] * 2 - 1, 0, 1); tex = tex * (1 - im_) + np.array([0.30, 0.085, 0.085]) * im_
    tex = tex * (1 - 0.94 * scalp[..., None]) + SRGB(np.array(H["colour"][0]) * 0.80) * 0.94 * scalp[..., None]
got = hit.copy()
for _ in range(10):
    for axx, st in ((0, 1), (0, -1), (1, 1), (1, -1)): r = np.roll(got, st, axx) & ~got; tex[r] = np.roll(tex, st, axx)[r]; got |= r
# Pores: the skin texture's own fine detail turned into bumps
lum = tex.mean(-1); blur = lum.copy()
for _ in range(6): blur = (blur + np.roll(blur, 1, 0) + np.roll(blur, -1, 0) + np.roll(blur, 1, 1) + np.roll(blur, -1, 1)) / 5
hgt = np.clip(lum - blur, -0.05, 0.05) * hit * (1 - scalp) + (rngs.random((size, size)) - 0.5) * 0.010 * hit; hgt = hgt * (1 - 0.7 * P.get('clean', 0)); hgt = hgt * (0 if AN or GF else 1); gx = (np.roll(hgt, -1, 1) - np.roll(hgt, 1, 1)) * 5; gy = (np.roll(hgt, -1, 0) - np.roll(hgt, 1, 0)) * 5; nn = np.stack([-gx, -gy, np.ones_like(gx)], -1); nn /= np.linalg.norm(nn, axis=-1, keepdims=True)
S = take(o, show, "skin", base, moves); dress(S, material("skin", image=cloth.save_img(OUT + f"/{who}_skin.png", np.clip(tex, 0, 1)), normal=cloth.save_img(OUT + f"/{who}_skin_n.png", nn * 0.5 + 0.5, data=True), orm=cloth.save_img(OUT + f"/{who}_skin_orm.png", np.stack([np.ones_like(h), (0.60 if AN or GF else 0.50) + (0.40 if AN or GF else 0.50) * scalp, np.zeros_like(h)], -1), data=True)))
# ---------------------------------------------------------------- eyes, brows, lashes, teeth
def piece(kind, mat):
    x, fold = parts[kind]; I, W = follow(fold); n = len(x.data.vertices); assert len(I) == n, (kind, len(I), n); sh = {k: (d[I] * W[..., None]).sum(1) for k, d in moves.items()}; co = coords(x) + sum(((target(q) * m)[I] * W[..., None]).sum(1) for q, m in rest.items()) if rest else coords(x)
    if GF: co = G.warp(co)
    if AN: a_ = F.outline(co) * [0.82, 1, 1] + [0, 0.006, F.mz2 - F.mz]; sh = {k: (d[I] * W[..., None]).sum(1) for k, d in moves.items()}; co = a_
    y = take(x, np.ones(len(x.data.polygons), bool), kind, co, sh if kind != "eyes" else None); i = np.arange(len(y.data.vertices)); [y.vertex_groups.remove(g) for g in list(y.vertex_groups)]; y.vertex_groups.new(name="head").add([int(a) for a in i], 1, "REPLACE"); dress(y, mat); return y
def png(kind): f = parts[kind][1]; return load(os.path.join(f, [q for q in sorted(os.listdir(f)) if q.endswith(".png") and "normal" not in q][0]))
def iris():
    im = cloth.linear_img(os.path.join(MH, "eyes", "materials", P["eyes"] + "_eye.png"), 0).copy(); n = im.shape[0]; yy, xx = np.mgrid[0:n, 0:n] / n; w_ = sum(np.clip((0.118 - np.hypot(xx - cx, yy - cy_)) / 0.008, 0, 1) for cx, cy_ in ((0.705, 1 - 0.297), (0.294, 1 - 0.702)))[..., None]; r_ = np.minimum(np.hypot(xx - 0.705, yy - 0.703), np.hypot(xx - 0.294, yy - 0.298))[..., None]
    c = im[..., :3]; inner = np.clip(1 - r_ / 0.075, 0, 1); new = c * (np.array(P.get("iris", (1, 1, 1))) * (1 - inner) + np.array(P.get("iris_in", P.get("iris", (1, 1, 1)))) * inner); im[..., :3] = np.where(w_ > 0, c * (1 - w_) + new * w_, c * np.array([0.86, 0.82, 0.80])); return cloth.save_img(OUT + f"/{who}_eye.png", im)
def lashes():
    p_ = png("eyelashes"); w, h_ = p_.size; a = np.empty(w * h_ * 4, np.float32); p_.pixels.foreach_get(a); a = a.reshape(h_, w, 4); a[..., :3] = [0.17, 0.11, 0.08]; a[:int(h_ * 0.47), :, 3] *= 0.30; a[int(h_ * 0.47):, :, 3] *= 0.85; return cloth.save_img(OUT + f"/{who}_lash.png", a)
if AN or GF:
    def drawn(name, pieces, mat, uvs=None, cols=None):
        co, fs, sh = [], [], {}
        for basis, q, keys in pieces:
            n0 = len(co); co += list(basis); fs += [tuple(i + n0 for i in f) for f in q]
            for k_ in moves: sh.setdefault(k_, []).append((keys or {}).get(k_, basis) - basis)

        x = plain(name, co, fs, uvs, {"head": (np.arange(len(co)), np.ones(len(co)))}, {k_: np.concatenate(v) for k_, v in sh.items()} if name != "eyes" else None); dress(x, mat); return x
if GF:
    LA = [G.lash(sd, l_) for sd in (1, -1) for l_ in (False, True)]; BRW = [G.brow(sd, bins, mid_) for sd in (1, -1)]; kk_ = lambda p_, q_, h_, edge=False: (p_, q_, {k_: p_ + (np.tile(G.follow(h_[:len(h_) // 3], d), (3, 1)) if edge else G.follow(h_, d)) for k_, d in moves.items()}); LK_ = [kk_(*q) for q in LA]; [LK_[i_][2].update({n_: G.lash(sd, closed=True)[0] for n_ in ("blink", "hurt")}) for i_, sd in ((0, 1), (2, -1))]; drawn("eyelashes", LK_, material("lashes", colour=GF["lash_c"], rough=0.8)); drawn("eyebrows", [kk_(*q) for q in BRW], material("brows", colour=GF["brow_c"], rough=0.8))
    if "tache" in GF: lt_ = float(np.percentile(Zp[(lipm > 0.5) & (ax < 0.010)], 97)); print("lip top below nose mm", (G.nz - lt_) * 1000); drawn("moustache", [kk_(*gameface.tache(G, GF, sd, lt_)) for sd in (1, -1)], material("moustache", colour=GF["tache"], rough=0.85))
    E0 = parts["eyes"][0]; e0c = G.warp(coords(E0)); el_ = np.empty(len(E0.data.loops), int); E0.data.loops.foreach_get("vertex_index", el_); ei0 = cloth.linear_img(os.path.join(MH, "eyes", "materials", P["eyes"] + "_eye.png"), 1024).copy(); epos, ehit = cloth.raster(E0, ei0.shape[0], e0c[el_]); ei0 = gameface.ball(G, GF, ei0, ehit, epos); piece("eyes", material("eyes", image=cloth.save_img(OUT + f"/{who}_eye.png", ei0), alpha=0.3, rough=0.2))
if AN:
    LA, BRW = [], []; shut = SHUT; fur = dict(shout=(1, 0), strain=(0.9, 0), hurt=(0, 1), worn=(0, 0.9))
    for sd in (1, -1):
        p_, q_ = anime.lash(F, sd); LA.append((p_, q_, {k_: anime.lash(F, sd, c)[0] for k_, c in shut.items()})); p_, q_ = anime.lash(F, sd, low=True); LA.append((p_, q_, None)); p_, q_ = anime.brow(F, sd); BRW.append((p_, q_, {k_: anime.brow(F, sd, *c)[0] for k_, c in fur.items()}))
    drawn("eyelashes", LA, material("lashes", colour=AN["lash_c"], rough=0.8)); drawn("eyebrows", BRW, material("brows", colour=AN["brow_c"], rough=0.8)); ep = [anime.eyepatch(F, sd) for sd in (1, -1)]; uvl_ = np.concatenate([e[1][[i for f in e[2] for i in f]] for e in ep]); drawn("eyes", [(e[0], e[2], None) for e in ep], material("eyes", image=cloth.save_img(OUT + f"/{who}_eye.png", np.dstack([anime.eyepicture(AN), np.ones((1024, 1024))])), rough=0.25), uvl_)
if AN and "tache" in AN: q_ = [anime.moustache(F, sd) for sd in (1, -1)]; drawn("moustache", [(a_, b_, None) for a_, b_ in q_], material("moustache", colour=AN["tache"], rough=0.85))
if not AN and not GF: E_ = piece("eyes", material("eyes", image=iris(), alpha=0.3, rough=0.12)); bi = png("eyebrows"); w, h_ = bi.size; a = np.empty(w * h_ * 4, np.float32); bi.pixels.foreach_get(a); a = a.reshape(h_, w, 4); l_ = a[..., :3].mean(-1, keepdims=True); a[..., :3] = np.clip(SRGB(P["brow"]) * (0.75 + l_ * 0.9), 0, 1); a[..., 3] = np.clip(a[..., 3] * 1.25, 0, 1); bn = cloth.save_img(OUT + f"/{who}_brow.png", a)
if not AN and not GF: piece("eyelashes", material("lashes", image=lashes(), alpha=0.4, rough=0.8))
ti = png("teeth"); w, h_ = ti.size; a = np.empty(w * h_ * 4, np.float32); ti.pixels.foreach_get(a); a = a.reshape(h_, w, 4); tooth = (a[..., 0] - a[..., 1] < 0.10)[..., None]; l_ = a[..., :3].mean(-1, keepdims=True); a[..., :3] = np.where(tooth, np.array([0.90, 0.86, 0.79]) * (0.80 + 0.2 * np.clip(l_ * 1.3, 0, 1)), a[..., :3] * 0.9); a[..., 3] = 1
if GF: a[..., :3] = np.where(tooth, np.array([0.93, 0.90, 0.85]), np.array([0.62, 0.30, 0.30]))
if not AN: th = piece("teeth", material("teeth", image=cloth.save_img(OUT + f"/{who}_teeth.png", a), rough=0.3))
for kb in (th.data.shape_keys.key_blocks if not AN and th.data.shape_keys else []):      # a slightly narrower jaw, so the gums never come through a shouting cheek
    c = np.empty(len(kb.data) * 3); kb.data.foreach_get("co", c); c = c.reshape(-1, 3); c[:, 0] *= 0.86; c[:, 1] += 0.002; kb.data.foreach_set("co", c.ravel())
if GF and th.data.shape_keys and "shout" in th.data.shape_keys.key_blocks:      # the upper row comes down into view in a shout, as the flat lip would hide it
    par = list(range(len(th.data.vertices)))
    def root_(i):
        while par[i] != i: par[i] = par[par[i]]; i = par[i]
        return i
    for e_ in th.data.edges: par[root_(e_.vertices[0])] = root_(e_.vertices[1])
    rt = np.array([root_(i) for i in par]); c0 = np.empty(len(rt) * 3); th.data.shape_keys.key_blocks[0].data.foreach_get("co", c0); c0 = c0.reshape(-1, 3); mean_ = {r: c0[rt == r, 2].mean() for r in set(rt.tolist())}; v_ = np.sort(list(mean_.values())); g_ = int(np.argmax(np.diff(v_))); mid_ = (v_[g_] + v_[g_ + 1]) / 2; print("teeth parts at mm", np.round(v_ * 1000)); up_ = np.array([mean_[r] > mid_ for r in rt.tolist()])
    kb = th.data.shape_keys.key_blocks["shout"]; c = np.empty(len(rt) * 3); kb.data.foreach_get("co", c); c = c.reshape(-1, 3); print("upper teeth", int(up_.sum()), "of", len(rt), "moved in shout by", np.round((c - c0)[up_].mean(0) * 1000, 1)); c[up_, 2] -= 0.005; kb.data.foreach_set("co", c.ravel())
piece("tongue", material("tongue", image=png("tongue"), rough=0.4))
# ---------------------------------------------------------------- hair
noears = [f for f in bodyf if not all(i in earset for i in f)]
if "layer" in H: hh = hair.sheets("hair", base[:NB], noears, eye, H); dress(hh, material("hair_sheets", image=load(LAB + "/lock_atlas.png"), alpha=0.35, vertex=True, rough=0.55))
elif "lock" in H:
    w_, h_ = 256, 64; rs = np.random.default_rng(4); st = np.zeros(w_); [st.__iadd__(rs.uniform(0.3, 1) * np.cos(2 * np.pi * (np.arange(w_) / w_ * f + rs.random()))) for f in (5, 9, 14, 23, 31)]; st = st / np.abs(st).max(); im = np.repeat((0.90 + 0.10 * st)[None, :, None], h_, 0).repeat(3, 2); gx = (np.roll(st, -1) - np.roll(st, 1)) * 1.6; nm = np.stack([-gx, gx * 0, np.ones(w_)], -1); nm /= np.linalg.norm(nm, axis=-1, keepdims=True); nm = np.repeat((nm * 0.5 + 0.5)[None], h_, 0)
    hh = hair.locks("hair", base[:NB], noears, eye, H); dress(hh, material("hair_locks", image=cloth.save_img(OUT + f"/{who}_hair.png", im), normal=cloth.save_img(OUT + f"/{who}_hair_n.png", nm, data=True), vertex=True, rough=0.5))
else: hh = hair.grow("hair", base[:NB], noears, eye, H, None); dress(hh, material("hair", image=load(LAB + "/hair_atlas.png"), alpha=0.35, vertex=True, rough=0.55))
hh.vertex_groups.new(name="head").add(list(range(len(hh.data.vertices))), 1, "REPLACE")
# ---------------------------------------------------------------- tidy up
final = [x for x in bpy.data.objects if x.type == "MESH" and x.name.split(".")[0] in (*made, "skin", "eyes", "eyebrows", "eyelashes", "moustache", "tongue", "hair") + (() if AN else ("teeth",))]
for x in list(bpy.data.objects):
    if x not in final and x is not arm: bpy.data.objects.remove(x, do_unlink=True)
for x in final:
    if x.modifiers:
        e = bpy.data.meshes.new_from_object(x.evaluated_get(bpy.context.evaluated_depsgraph_get())); x.modifiers.clear(); x.data = e
    x.parent = arm; x.matrix_parent_inverse = Matrix(); q = x.modifiers.new("Armature", "ARMATURE"); q.object = arm; bpy.context.view_layer.objects.active = x; x.data.calc_loop_triangles(); print("%-10s %6d triangles" % (x.name, len(x.data.loop_triangles)))
arm.name = who; bpy.ops.file.pack_all(); bpy.ops.wm.save_as_mainfile(filepath=OUT + f"/{who}.blend")
