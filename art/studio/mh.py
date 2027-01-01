# Shared helpers: a MakeHuman person in Blender, made with the MPFB add-on.
import bpy, importlib, json, math, os, sys
import numpy as np
LAB = os.path.dirname(os.path.abspath(__file__)); MH = os.path.join(LAB, "mhdata"); PK = "bl_ext.user_default.mpfb.services."
HS = importlib.import_module(PK + "humanservice").HumanService; TS = importlib.import_module(PK + "targetservice").TargetService; LS = importlib.import_module(PK + "locationservice").LocationService
args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
def clear():
    for o in list(bpy.data.objects): bpy.data.objects.remove(o, do_unlink=True)
def macro(**k):
    d = TS.get_default_macro_info_dict(); race = k.pop("race", dict(caucasian=1.0)); d.update(k); d["race"] = {r: race.get(r, 0.0) for r in ("asian", "caucasian", "african")}; return d
def person(m): return HS.create_human(mask_helpers=True, macro_detail_dict=macro(**m))
def coords(o):
    """The shape with every shape key applied, before modifiers."""
    n = len(o.data.vertices)
    if not o.data.shape_keys: v = np.empty(n * 3); o.data.vertices.foreach_get("co", v); return v.reshape(-1, 3)
    b = np.empty(n * 3); o.data.shape_keys.key_blocks[0].data.foreach_get("co", b); r = b.copy()
    for k in o.data.shape_keys.key_blocks[1:]:
        if abs(k.value) > 1e-6: c = np.empty(n * 3); k.data.foreach_get("co", c); r += (c - b) * k.value
    return r.reshape(-1, 3)
def skin(o, name, kind="MAKESKIN"): HS.set_character_skin(os.path.join(MH, "skins", name, [f for f in os.listdir(os.path.join(MH, "skins", name)) if f.endswith(".mhmat")][0]), o, skin_type=kind)
def wear(o, kind, name, **k):
    d = os.path.join(MH, kind, name); f = [f for f in os.listdir(d) if f.endswith(".mhclo")][0]; return HS.add_mhclo_asset(os.path.join(d, f), o, asset_type={"clothes": "Clothes", "hair": "Hair", "eyes": "Eyes", "eyebrows": "Eyebrows", "eyelashes": "Eyelashes", "teeth": "Teeth", "tongue": "Tongue"}[kind], subdiv_levels=0, **k)
def camera(pos, rot, f, w, h):
    """f in pixels. rot is a 3x3 camera-to-world matrix."""
    from mathutils import Matrix
    c = bpy.data.cameras.new("c"); o = bpy.data.objects.new("c", c); bpy.context.collection.objects.link(o); c.sensor_fit = "HORIZONTAL"; c.sensor_width = 36; c.lens = f / w * 36; c.clip_start = 0.01
    m = Matrix([list(r) for r in rot]).to_4x4(); m.translation = pos; o.matrix_world = m; s = bpy.context.scene; s.camera = o; s.render.resolution_x = w; s.render.resolution_y = h; return o
def sun(d, e, colour=(1, 1, 1), ang=10):
    from mathutils import Vector
    l = bpy.data.lights.new("s", "SUN"); l.energy = e; l.angle = math.radians(ang); l.color = colour; o = bpy.data.objects.new("s", l); bpy.context.collection.objects.link(o); o.rotation_euler = Vector(d).to_track_quat("-Z", "Y").to_euler()
def sky(c=(0.5, 0.5, 0.5), e=1.0):
    w = bpy.data.worlds.new("w"); bpy.context.scene.world = w; w.use_nodes = True; n = w.node_tree.nodes["Background"]; n.inputs[0].default_value = (*c, 1); n.inputs[1].default_value = e
def shoot(path, samples=32):
    s = bpy.context.scene; s.render.engine = [e.identifier for e in s.render.bl_rna.properties["engine"].enum_items if "EEVEE" in e.identifier][0]; s.eevee.taa_render_samples = samples; s.render.filepath = path; s.render.image_settings.file_format = "PNG"; bpy.ops.render.render(write_still=True)
