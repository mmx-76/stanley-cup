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
def load(lib):
    had, acts = set(bpy.data.objects), set(bpy.data.actions); bpy.ops.import_scene.gltf(filepath=LIB[lib][0]); new = [o for o in bpy.data.objects if o not in had]; A = [o for o in new if o.type == "ARMATURE"][0]; A.animation_data_create(); [t for t in list(A.animation_data.nla_tracks) if A.animation_data.nla_tracks.remove(t)]; return A, {a.name.split(".0")[0]: a for a in bpy.data.actions if a not in acts}, new
def bake(A, act, which, a0, a1, name, tweak=None, speed=None, root=True, grip=True, chin=0):
    """speed: a list of (time in the new clip, frame in the old one), so a strike can wait, snap and settle."""
    names = {n: q[which] for n, q in HUM.items() if q[which] in A.data.bones}; h, d = dirs(A, names); f = frames(h, d); A.animation_data.action = act
    if hasattr(act, "slots") and len(act.slots): A.animation_data.action_slot = act.slots[0]
    fix = {n: f[n] @ me_f[n].transposed() for n in f if n in me_f and n.split('_')[0] in ('upperarm', 'lowerarm', 'hand', 'thigh', 'calf', 'index', 'middle', 'ring', 'pinky', 'thumb')}; scale = me_h["pelvis"].z / h["pelvis"].z; keys = speed or [(0, a0), (a1 - a0, a1)]; n = int(round(keys[-1][0])); new = bpy.data.actions.new(name); arm.animation_data_create(); arm.animation_data.action = new; prev = {}
    for b in arm.pose.bones: b.rotation_mode = "QUATERNION"; b.matrix_basis = Matrix()
    for i in range(n + 1):
        src = float(np.interp(i, [k[0] for k in keys], [k[1] for k in keys])); S.frame_set(int(math.floor(src)), subframe=src - math.floor(src)); world = {}
        for m, q in names.items():
            pb = A.pose.bones[q]; now = (A.matrix_world @ pb.matrix).to_3x3(); was = (A.matrix_world @ pb.bone.matrix_local).to_3x3(); world[m] = (now @ was.inverted()).normalized()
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
            done[b] = m; lo = base.inverted() @ m; q = lo.to_quaternion(); q = -q if b in prev and prev[b].dot(q) < 0 else q; prev[b] = q; pb = arm.pose.bones[b]; pb.rotation_quaternion = q; pb.keyframe_insert("rotation_quaternion", frame=i, group=b)
            if b == "pelvis": pb.location = lo.translation; pb.keyframe_insert("location", frame=i, group=b)
    new.use_fake_user = True; made[name] = n; return new
cache = {}
for c in anims_list.CLIPS:
    lib, src = c["from"].split(":")
    if lib not in cache: cache[lib] = load(lib)
    A, acts, _ = cache[lib]; act = acts[src]; a, b = act.frame_range; bake(A, act, LIB[lib][1], a, b, c["name"], speed=[(t, a + (b - a) * f) for t, f in c["time"]] if "time" in c else None, root=c.get("root", True), grip=c.get("grip", True), chin=c.get("chin", 0))
keep = set(made)
for _, _, new in cache.values(): [bpy.data.objects.remove(o, do_unlink=True) for o in new]
for a in list(bpy.data.actions):
    if a.name not in keep: bpy.data.actions.remove(a)
print("clips", made); S.frame_set(0); bpy.ops.wm.save_as_mainfile(filepath=f"{OUT}/{who}_anim.blend")
bpy.ops.export_scene.gltf(filepath=f"{OUT}/{who}_human.glb", export_format="GLB", export_animation_mode="ACTIONS", export_image_format="JPEG" if False else "AUTO", export_morph_normal=True, export_yup=True, export_def_bones=False, export_force_sampling=True); print("size MB", round(os.path.getsize(f"{OUT}/{who}_human.glb") / 1e6, 1))
