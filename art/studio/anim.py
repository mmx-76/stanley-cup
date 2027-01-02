# Puts recorded and free animations on a finished fighter, then writes the game's file. anim.py <person> [fps]
from mh import *; import anims_list; from mathutils import Matrix, Quaternion, Vector as V
who = args[0]; OUT = f"{LAB}/out/{who}"; bpy.ops.wm.open_mainfile(filepath=f"{OUT}/{who}.blend"); arm = bpy.data.objects[who]; S = bpy.context.scene; S.render.fps = 30
HUM = {"pelvis": ("DEF-hips", "pelvis"), "spine_01": ("DEF-spine.001", "spine_01"), "spine_02": ("DEF-spine.002", "spine_02"), "spine_03": ("DEF-spine.003", "spine_03"), "neck_01": ("DEF-neck", "neck_01"), "head": ("DEF-head", "Head")}
for s, S_ in (("l", "L"), ("r", "R")):
    for a, b, c in (("clavicle", "shoulder", "clavicle"), ("upperarm", "upper_arm", "upperarm"), ("lowerarm", "forearm", "lowerarm"), ("hand", "hand", "hand"), ("thigh", "thigh", "thigh"), ("calf", "shin", "calf"), ("foot", "foot", "foot"), ("ball", "toe", "ball")): HUM[f"{a}_{s}"] = (f"DEF-{b}.{S_}", f"{c}_{s}")
    for f in ("index", "middle", "ring", "pinky", "thumb"):
        for i in (1, 2, 3): HUM[f"{f}_0{i}_{s}"] = (f"DEF-{'thumb' if f == 'thumb' else 'f_' + f}.0{i}.{S_}", f"{f}_0{i}_{s}")
LIB = {"ual1": (f"{LAB}/packs/ual1/Animation Library[Standard]/Godot/AnimationLibrary_Godot_Standard.glb", 0), "ual2": (f"{LAB}/packs/ual2/Universal Animation Library 2 [Standard]/Unreal-Godot/UAL2_Standard.glb", 1)}
order = [b.name for b in arm.data.bones]; kids = {b.name: [c.name for c in b.children] for b in arm.data.bones}; rest = {b.name: b.matrix_local.copy() for b in arm.data.bones}
def dirs(A, names):
    """Which way each limb points at rest, taken from joint to joint, because bone axes differ between skeletons."""
    h = {n: A.matrix_world @ A.data.bones[m].head_local for n, m in names.items() if m in A.data.bones}; nxt = {}
    for s in "lr": nxt.update({f"clavicle_{s}": f"upperarm_{s}", f"upperarm_{s}": f"lowerarm_{s}", f"lowerarm_{s}": f"hand_{s}", f"hand_{s}": f"middle_01_{s}", f"thigh_{s}": f"calf_{s}", f"calf_{s}": f"foot_{s}", f"foot_{s}": f"ball_{s}", **{f"{f}_0{i}_{s}": f"{f}_0{i + 1}_{s}" for f in ("index", "middle", "ring", "pinky", "thumb") for i in (1, 2)}})
    nxt.update({"pelvis": "spine_02", "spine_01": "spine_02", "spine_02": "spine_03", "spine_03": "neck_01", "neck_01": "head"}); return h, {n: (h[t] - h[n]).normalized() for n, t in nxt.items() if n in h and t in h}
def frame(d, hint): x = d.normalized(); z = x.cross(hint).normalized(); y = z.cross(x); return Matrix((x, y, z)).transposed()
def palm(h, s): return (h[f"index_01_{s}"] - h[f"pinky_01_{s}"]).normalized()
def frames(h, d):
    f = {}; fwd = V((0, -1, 0))
    for n, v in d.items():
        s = n[-1]
        if n[:4] in ("hand",) or n.split("_")[0] in ("index", "middle", "ring", "pinky", "thumb"): f[n] = frame(v, palm(h, s))
        elif n.startswith("foot"): f[n] = frame(v, V((0, 0, 1)))
        else: f[n] = frame(v, fwd if abs(v.dot(fwd)) < 0.9 else V((0, 0, 1)))
    return f
me_h, me_d = dirs(arm, {n: n for n in order if n in HUM}); me_f = frames(me_h, me_d); made = {}; CURL = dict(index=(62, 80, 45), middle=(68, 82, 48), ring=(72, 82, 48), pinky=(76, 82, 48), thumb=(18, 30, 35))
# ---- arms stay outside the body: the trunk as a stack of ovals measured from the clothes, the thighs as thick rods
TR = ["pelvis", "spine_01", "spine_02", "spine_03"]; cl = bpy.data.objects["clothes"]; gname = {g.index: g.name for g in cl.vertex_groups}; cv = coords(cl); dom = [gname[max(v.groups, key=lambda g: g.weight).group] if v.groups else "" for v in cl.data.vertices]
gl_ = coords(bpy.data.objects["gilet"]) if "gilet" in bpy.data.objects else cv[:0]; tv = cv[[d in TR or d.startswith("thigh") for d in dom]]; gd = bpy.data.objects.get("gilet"); gn = {g.index: g.name for g in gd.vertex_groups} if gd else {}; gl_ = gl_[[not (v.groups and gn[max(v.groups, key=lambda g: g.weight).group].startswith(("upperarm", "lowerarm", "hand"))) for v in gd.data.vertices]] if gd and who != "tom" else gl_; tv = np.concatenate([tv, gl_]); zs = np.arange(rest["pelvis"].translation.z - 0.10, rest["neck_01"].translation.z - 0.10, 0.02); OV = []
for z_ in zs: s_ = tv[np.abs(tv[:, 2] - z_) < 0.02]; s_ = s_ if len(s_) > 8 else tv; OV.append((np.percentile(np.abs(s_[:, 0]), 97), (np.percentile(s_[:, 1], 97) - np.percentile(s_[:, 1], 3)) / 2, (np.percentile(s_[:, 1], 97) + np.percentile(s_[:, 1], 3)) / 2))
OV = np.array(OV); print("trunk half widths", np.round(OV[::4, 0], 3), "depths", np.round(OV[::4, 1], 3)); th_r = 0.082; ra = 1.0
if who != "tom":      # thighs and arms as thick as this person really has them
    pa_ = lambda P_, a, b: (lambda d: np.linalg.norm(np.cross(P_ - a, d), axis=1))((b - a) / np.linalg.norm(b - a)); hj = lambda n: np.array(rest[n].translation); q = cv[[d == "thigh_l" for d in dom]]; q = q[q[:, 2] < hj("thigh_l")[2] - 0.12]; th_r = float(np.median(pa_(q, hj("thigh_l"), hj("calf_l")))); al = [coords(bpy.data.objects[n_])[[bool(v.groups) and bpy.data.objects[n_].vertex_groups[max(v.groups, key=lambda g: g.weight).group].name == "lowerarm_l" for v in bpy.data.objects[n_].data.vertices]] for n_ in ("gilet", "skin")]; al = np.concatenate(al); ra = float(np.clip(np.percentile(pa_(al, hj("lowerarm_l"), hj("hand_l")), 80) / 0.046, 1.0, 1.8)); print("thigh radius %.3f, arm thickness %.2f of Tom's" % (th_r, ra))
def push(p, done, r, legs=True):
    best = V((0, 0, 0)); use = None
    for b in TR:
        q = rest[b] @ (done[b].inverted() @ p); z0 = rest[b].translation.z; z1 = rest[TR[TR.index(b) + 1]].translation.z if b != "spine_03" else zs[-1] + 0.01; off = max(z0 - q.z, q.z - z1, 0) if b != "pelvis" else max(zs[0] - q.z, q.z - z1, 0)
        if use is None or off < use[0]: use = (off, b, q)
    off, b, q = use
    if off < 0.02:
        A_, B_, c_ = [float(np.interp(q.z, zs, OV[:, k])) for k in range(3)]; x, y = q.x, q.y - c_; e = math.hypot(x / (A_ + r), y / (B_ + r))
        if e < 1: e = max(e, 0.05); v = V((x, y, 0)) * (1 / e - 1); best = (done[b].to_3x3() @ rest[b].to_3x3().inverted()) @ v
    if legs:
        for s in "lr":
            h_, k_ = done["thigh_" + s].translation, done["calf_" + s].translation; d = k_ - h_; t = min(1, max(0.12, (p - h_).dot(d) / d.length_squared)); w = p - (h_ + d * t); l = w.length
            if 1e-5 < l < th_r + r and (th_r + r - l) > best.length: best = w / l * (th_r + r - l)
    return best
def spots(done, s): E, W_ = done["lowerarm_" + s].translation, done["hand_" + s].translation; K = done["middle_01_" + s].translation; return E, W_, [(E, 0.048 * ra, 1, 0), (E.lerp(W_, 0.5), 0.046 * ra, 0.5, 0.5), (W_, 0.040 * ra, 0, 1), (K, 0.046, 0, 1)]
def clash(poses, name): return max(push(p, d, r).length for d in poses for s in "lr" for p, r, _, _ in spots(d, s)[2])
def turn(a, b): return a.normalized().rotation_difference(b.normalized()).to_matrix()
def part(poses):
    n = len(poses)
    for s in "lr":
        dE, dW = np.zeros((n, 3)), np.zeros((n, 3))
        for i, d in enumerate(poses):
            for p, r, e, w in spots(d, s)[2]:
                v = np.array(push(p, d, r + 0.004)); 
                if e and np.linalg.norm(v) * e > np.linalg.norm(dE[i]): dE[i] = v * (1 if e == 1 else 0.7)
                if w and np.linalg.norm(v) * w > np.linalg.norm(dW[i]): dW[i] = v
        ker = np.exp(-np.linspace(-1.6, 1.6, 7) ** 2); ker /= ker.sum()
        for D in (dE, dW): L_ = np.linalg.norm(D, axis=1); big = np.array([max(range(max(0, i - 2), min(n, i + 3)), key=lambda j: L_[j] * (1 - 0.15 * abs(i - j))) for i in range(n)]); D[:] = np.stack([np.convolve(np.pad(D[big][:, c], 3, mode="edge"), ker, "valid") for c in range(3)], 1)
        down = [b for b in order if b.endswith("_" + s) and b.split("_")[0] in CURL]
        for i, d in enumerate(poses):
            if np.linalg.norm(dE[i]) + np.linalg.norm(dW[i]) < 1e-5: continue
            S0, E, W_ = d["upperarm_" + s].translation.copy(), d["lowerarm_" + s].translation.copy(), d["hand_" + s].translation.copy(); E2 = S0 + (E + V(dE[i]) - S0).normalized() * (E - S0).length; W2 = E2 + (W_ + V(dW[i]) - E2).normalized() * (W_ - E).length
            m = (turn(E - S0, E2 - S0) @ d["upperarm_" + s].to_3x3()).to_4x4(); m.translation = S0; l = (turn(W_ - E, W2 - E2) @ d["lowerarm_" + s].to_3x3()).to_4x4(); l.translation = E2; old = d["hand_" + s].copy(); hd = old.copy(); hd.translation = W2; d["upperarm_" + s], d["lowerarm_" + s], d["hand_" + s] = m, l, hd
            for b in down: d[b] = hd @ old.inverted() @ d[b]
TIP = {}
for s in "lr":
    if bpy.data.objects.get("held_" + s): hv = coords(bpy.data.objects["held_" + s]); at = np.array(rest["hand_" + s].translation); TIP[s] = rest["hand_" + s].inverted() @ V(hv[np.linalg.norm(hv - at, axis=1).argmax()])
def blade_in(d, s):
    """How deep the blade cuts into his own body, and where along it."""
    h, t = d["hand_" + s].translation, d["hand_" + s] @ TIP[s]; best = (0, None, V())
    for f in np.linspace(0.25, 1, 9):
        p = h.lerp(t, f); v = push(p, d, 0.012)
        for c in "lr":      # the shins too
            a0, b0 = d["calf_" + c].translation, d["foot_" + c].translation; q = b0 - a0; k = min(1, max(0, (p - a0).dot(q) / q.length_squared)); w = p - (a0 + q * k); l = w.length
            if 1e-5 < l < 0.075 and 0.075 - l > v.length: v = w / l * (0.075 - l)
        if v.length > best[0]: best = (v.length, f, v)
    return best
def blades(poses):
    n = len(poses)
    for s in TIP:
        R = np.zeros((n, 3))
        for i, d in enumerate(poses):
            l, f, v = blade_in(d, s)
            if f: arm_ = (d["hand_" + s] @ TIP[s] - d["hand_" + s].translation) * f; w = arm_.cross(v) / arm_.length_squared; R[i] = np.array(w) * min(1.15, 0.9 / max(w.length, 1e-6))
        L_ = np.linalg.norm(R, axis=1); big = np.array([max(range(max(0, i - 2), min(n, i + 3)), key=lambda j: L_[j] * (1 - 0.15 * abs(i - j))) for i in range(n)]); ker = np.exp(-np.linspace(-1.6, 1.6, 7) ** 2); ker /= ker.sum(); R = np.stack([np.convolve(np.pad(R[big][:, c], 3, mode="edge"), ker, "valid") for c in range(3)], 1)
        down = [b for b in order if b.endswith("_" + s) and b.split("_")[0] in CURL]
        for i, d in enumerate(poses):
            w = V(R[i])
            if w.length < 1e-4: continue
            old = d["hand_" + s].copy(); hd = (Matrix.Rotation(w.length, 3, w.normalized()) @ old.to_3x3()).to_4x4(); hd.translation = old.translation; d["hand_" + s] = hd
            for b in down: d[b] = hd @ old.inverted() @ d[b]
def load(lib):
    had, acts = set(bpy.data.objects), set(bpy.data.actions); bpy.ops.import_scene.gltf(filepath=LIB[lib][0]); new = [o for o in bpy.data.objects if o not in had]; A = [o for o in new if o.type == "ARMATURE"][0]; A.animation_data_create(); [t for t in list(A.animation_data.nla_tracks) if A.animation_data.nla_tracks.remove(t)]; return A, {a.name.split(".0")[0]: a for a in bpy.data.actions if a not in acts}, new
def bake(A, act, which, a0, a1, name, tweak=None, speed=None, root=True, grip=True, chin=0, ease=None):
    """speed: a list of (time in the new clip, frame in the old one), so a strike can wait, snap and settle."""
    names = {n: q[which] for n, q in HUM.items() if q[which] in A.data.bones}; h, d = dirs(A, names); f = frames(h, d); A.animation_data.action = act
    if hasattr(act, "slots") and len(act.slots): A.animation_data.action_slot = act.slots[0]
    fix = {n: f[n] @ me_f[n].transposed() for n in f if n in me_f and n.split('_')[0] in ('upperarm', 'lowerarm', 'hand', 'thigh', 'calf', 'index', 'middle', 'ring', 'pinky', 'thumb')}; scale = me_h["pelvis"].z / h["pelvis"].z; keys = speed or [(0, a0), (a1 - a0, a1)]; n = int(round(keys[-1][0])); new = bpy.data.actions.new(name); arm.animation_data_create(); arm.animation_data.action = new; prev = {}
    for b in arm.pose.bones: b.rotation_mode = "QUATERNION"; b.matrix_basis = Matrix()
    poses = []
    for i in range(n + 1):
        src = float(np.interp(i, [k[0] for k in keys], [k[1] for k in keys])); S.frame_set(int(math.floor(src)), subframe=src - math.floor(src)); world = {}
        for m, q in names.items():
            pb = A.pose.bones[q]; now = (A.matrix_world @ pb.matrix).to_3x3(); was = (A.matrix_world @ pb.bone.matrix_local).to_3x3(); world[m] = (now @ was.inverted()).normalized()
            if ease: k_ = ease[0] if m.split("_")[0] in ("pelvis", "spine", "neck", "head") else ease[1] if m.split("_")[0] in ("thigh", "calf", "foot", "ball") else 0; world[m] = Quaternion().slerp(world[m].to_quaternion(), 1 - k_).to_matrix() if k_ else world[m]
        pel = (A.matrix_world @ A.pose.bones[names["pelvis"]].matrix).translation - h["pelvis"]; done = {}
        for b in order:
            pa = arm.data.bones[b].parent; pm = done.get(pa.name) if pa else Matrix(); loc = (rest[pa.name].inverted() @ rest[b]) if pa else rest[b]; base = pm @ loc
            if b in world:
                r = world[b] @ fix.get(b, Matrix.Identity(3)) @ rest[b].to_3x3(); m = r.to_4x4(); m.translation = base.translation
                if b == "pelvis": p = pel * scale; m.translation = rest[b].translation + V((p.x if root else 0, p.y if root else 0, p.z))
            else: m = base
            if grip and b.split('_')[0] in CURL:      # fingers close towards the palm, whichever hand it is
                s = b[-1]; f0 = (me_h[f"middle_01_{s}"] - me_h[f"hand_{s}"]).normalized(); across = (me_h[f"index_01_{s}"] - me_h[f"pinky_01_{s}"]).normalized(); pal = across.cross(f0); mt = arm.data.bones[f"middle_03_{s}"].tail_local - me_h[f"middle_01_{s}"]; pal = pal if pal.dot(mt) > 0 else -pal; own = (rest[b].to_3x3() @ V((0, 1, 0))).normalized(); ax = own.cross(pal) if not b.startswith("thumb") else own.cross((pal + f0 * 0.5 - across * 0.9).normalized()); m = base @ Matrix.Rotation(math.radians(CURL[b.split('_')[0]][int(b[-3]) - 1]), 4, rest[b].to_3x3().inverted() @ ax.normalized())
            if b in ("neck_01", "head") and chin: m = m.copy(); t0 = m.translation.copy(); m = Matrix.Rotation(math.radians(-chin / 2), 4, (done["spine_03"].to_3x3() @ rest["spine_03"].to_3x3().inverted() @ V((1, 0, 0))).normalized()) @ m; m.translation = t0
            if tweak: m = tweak(b, i / n, m, base) or m
            done[b] = m
        if ease and ease[1]:      # straighter legs reach lower: lift him so that the feet stay where they were
            low = lambda F_: min(min((F_(f"foot_{s}")).z - FT[0], (F_(f"ball_{s}")).z - FT[1]) for s in "lr"); FT = (me_h["foot_l"].z, me_h["ball_l"].z); HS_ = (h["foot_l"].z, h["ball_l"].z); src_ = min(min((A.matrix_world @ A.pose.bones[names[f"foot_{s}"]].matrix).translation.z - HS_[0], (A.matrix_world @ A.pose.bones[names[f"ball_{s}"]].matrix).translation.z - HS_[1]) for s in "lr") * scale; up_ = Matrix.Translation(V((0, 0, max(0.0, src_) - low(lambda q: done[q].translation)))); done = {b: up_ @ q if arm.data.bones[b].parent or b == "pelvis" else q for b, q in done.items()}
        poses.append(done)
    worst = clash(poses, name); new_ = 0
    cut0 = [blade_in(d, s)[0] for d in poses for s in TIP]
    for _ in range(5): part(poses)
    for _ in range(4): blades(poses)
    cut1 = [blade_in(d, s)[0] for d in poses for s in TIP]; cut0 and print("%-11s blades through the body: %3d of %3d frames, worst %4.0f mm; after %3d, worst %4.0f mm" % (name, sum(q > 0.01 for q in cut0), len(cut0), max(cut0) * 1000, sum(q > 0.01 for q in cut1), max(cut1) * 1000))
    print("%-11s arms inside the body by mm: before %5.1f after %5.1f" % (name, worst * 1000, clash(poses, name) * 1000))
    for i, done in enumerate(poses):
        for b in order:
            pa = arm.data.bones[b].parent; base = done[pa.name] @ (rest[pa.name].inverted() @ rest[b]) if pa else rest[b]; lo = base.inverted() @ done[b]; q = lo.to_quaternion(); q = -q if b in prev and prev[b].dot(q) < 0 else q; prev[b] = q; pb = arm.pose.bones[b]; pb.rotation_quaternion = q; pb.keyframe_insert("rotation_quaternion", frame=i, group=b)
            if b == "pelvis": pb.location = lo.translation; pb.keyframe_insert("location", frame=i, group=b)
    new.use_fake_user = True; made[name] = n; return new
cache = {}
for c in anims_list.FOR.get(who, anims_list.CLIPS):
    lib, src = c["from"].split(":")
    if lib not in cache: cache[lib] = load(lib)
    A, acts, _ = cache[lib]; act = acts[src]; a, b = act.frame_range; bake(A, act, LIB[lib][1], a, b, c["name"], speed=[(t, a + (b - a) * f) for t, f in c["time"]] if "time" in c else None, root=c.get("root", True), grip=c.get("grip", True), chin=c.get("chin", 0), ease=c.get("ease"))
keep = set(made)
for _, _, new in cache.values(): [bpy.data.objects.remove(o, do_unlink=True) for o in new]
for a in list(bpy.data.actions):
    if a.name not in keep: bpy.data.actions.remove(a)
for s in "lr":      # where each blade starts and ends, for trails in the game
    h_ = bpy.data.objects.get("held_" + s)
    if h_:
        hv = coords(h_); at = np.array(rest["hand_" + s].translation); far = hv[np.linalg.norm(hv - at, axis=1).argmax()]
        for tag, f_ in (("base", 0.30), ("tip", 1.0)): e_ = bpy.data.objects.new(f"blade_{s}_{tag}", None); bpy.context.collection.objects.link(e_); e_.parent = arm; e_.parent_type = "BONE"; e_.parent_bone = "hand_" + s; e_.matrix_parent_inverse = Matrix(); bl = arm.data.bones["hand_" + s].length; e_.location = (rest["hand_" + s].inverted() @ V(at + (far - at) * f_)) - V((0, bl, 0))
print("clips", made); S.frame_set(0); bpy.ops.wm.save_as_mainfile(filepath=f"{OUT}/{who}_anim.blend")
for x in bpy.data.objects:
    if x.type == "MESH" and x.data.shape_keys and "photo" in x.data.shape_keys.key_blocks: x.shape_key_remove(x.data.shape_keys.key_blocks["photo"])
bpy.ops.export_scene.gltf(filepath=f"{OUT}/{who}_human.glb", export_format="GLB", export_animation_mode="ACTIONS", export_image_format="JPEG" if False else "AUTO", export_morph_normal=True, export_yup=True, export_def_bones=False, export_force_sampling=True); print("size MB", round(os.path.getsize(f"{OUT}/{who}_human.glb") / 1e6, 1))
