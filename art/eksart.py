"""Cuts the wooden bat man by Eks.Art into the pieces the game's rig needs.
   "Tung Tung Tung Sahur" (https://skfb.ly/pvzUO) by Eks.Art, licensed under Creative Commons Attribution 4.0.
   Changed here: cut into limbs, straightened, widened, the right hand and the bat's handle left out, and its picture baked into the surface.
   blender -b --factory-startup --disable-autoexec -P art/eksart.py     reads art/blend/eksart, writes models/eksart.glb"""
import bpy, bmesh, math, os, numpy as np
from mathutils import Vector as V
ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__))); K = 0.150; WIDE = 1.34; UPPER, FORE, THIGH, SHIN = 0.44, 0.42, 0.40, 0.40
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=f"{ROOT}/art/blend/eksart/model.fbx", use_custom_props=False, use_anim=False)
src = [o for o in bpy.data.objects if o.type == "MESH"][0]; mat = src.matrix_world.copy()
img = bpy.data.images.load(f"{ROOT}/art/blend/eksart/shaded.png"); W, H = img.size; px = np.empty(W * H * 4, dtype=np.float32); img.pixels.foreach_get(px); px = px.reshape(H, W, 4)
base = bmesh.new(); base.from_mesh(src.data); base.transform(mat); uv = base.loops.layers.uv.active
base.faces.ensure_lookup_table(); base.verts.ensure_lookup_table()
# Finer where the face is, so the eyes and mouth stay sharp
edges = lambda f: list({e for q in base.faces if f(q.calc_center_median()) for e in q.edges})
bmesh.ops.subdivide_edges(base, edges=edges(lambda c: c.z > 9.6 and c.y < 0.9), cuts=1, use_grid_fill=True, smooth=0)
bmesh.ops.subdivide_edges(base, edges=edges(lambda c: c.z > 9.8 and c.y < 0.2), cuts=1, use_grid_fill=True, smooth=0)
bmesh.ops.triangulate(base, faces=base.faces)
S, E, Wr = V((1.80, 1.05, 9.45)), V((2.08, 1.15, 7.9)), V((2.30, 0.30, 6.0))
def seg(p, a, b): d = b - a; t = max(0, min(1, (p - a).dot(d) / d.length_squared)); return (p - a - d * t).length, t
BA, BB = V((-3.62, -3.45, 1.35)), V((-1.95, 1.75, 5.35))
def part(p):
    if p.z < 5.12 and abs(p.x) < 1.75 and p.y > (-1.4 if p.z < 1 else 0): return "leg_l" if p.x > 0 else "leg_r"
    if p.x < -1.9 and p.z < 4.55: return "bat"
    if p.x > 1.40 and p.z < 9.95:
        d = min(seg(p, S, E)[0], seg(p, E, Wr)[0], seg(p, Wr, V((2.3, -0.1, 4.6)))[0]); out = math.hypot(p.x, p.y - 0.7)
        if p.z < 5.12 or p.x > 1.70 or (d < 0.46 and out > 1.60 and p.x > 1.52): return "arm"
    if p.x < -1.40 and p.z < 9.95 and (p.z < 5.12 or p.x < -1.70 or min(seg(p, S, E)[0], 9) < 0) : return "drop"
    if p.x < -1.40 and p.z < 9.95:
        q = V((-p.x, p.y, p.z)); d = min(seg(q, S, E)[0], seg(q, E, Wr)[0]); out = math.hypot(p.x, p.y - 0.7)
        if d < 0.50 and out > 1.56: return "drop"
    if p.z < 7.2 and p.y > 2.2: return "drop"       # the end of the bat behind him
    return "trunk" if p.z > 5.0 else "drop"
tag = {f.index: part(f.calc_center_median()) for f in base.faces if True}; base.faces.index_update(); tag = [part(f.calc_center_median()) for f in base.faces]
smooth = lambda t: max(0, min(1, t)) ** 2 * (3 - 2 * max(0, min(1, t)))
q1, q2 = (E - S).rotation_difference(V((0, 0, -1))), (Wr - E).rotation_difference(V((0, 0, -1)))
def arm(p):
    a = q1 @ (p - S); a = V((a.x * K * WIDE, a.y * K * WIDE, a.z * UPPER / (E - S).length))
    b = q2 @ (p - E); far = b.z < -(Wr - E).length; z = b.z * FORE / (Wr - E).length if not far else -FORE + (b.z + (Wr - E).length) * K * 1.15; b = V((b.x * K * WIDE, b.y * K * WIDE, z - UPPER))
    d = (Wr - E).normalized() + (E - S).normalized(); t = smooth(((p - E).dot(d.normalized()) + 0.35) / 0.7); return a.lerp(b, t)
def leg(s):
    def f(p):
        z = p.z; y = -(5.1 - z) * THIGH / 1.55 if z > 3.55 else -THIGH - (3.55 - z) * SHIN / 3.55; return V(((p.x - s * 0.98) * K * 1.25, (p.y - (0.93 + 0.13 * smooth((3.6 - z) / 2.4))) * K * 1.25, y))
    return f
def trunk(p): return V((p.x * K * WIDE, (p.y - 0.7) * K * WIDE, (p.z - 5.15) * K - 0.02))
qb = (BA - BB).rotation_difference(V((0, 0, -1)))
def bat(p): b = qb @ (p - BB); return V((b.x * K * 1.35, b.y * K * 1.35, b.z * 1.12 / (BA - BB).length + 0.10))
lin = lambda c: np.where(c <= 0.04045, c / 12.92, ((c + 0.055) / 1.055) ** 2.4)
def make(name, tags, place, mirror=False):
    b = base.copy(); b.faces.ensure_lookup_table(); bmesh.ops.delete(b, geom=[f for f, t in zip(b.faces, tag) if t != tags], context="FACES")
    # Crumbs left by the cut
    left = set(b.verts); lumps = []
    while left:
        st = [left.pop()]; c = []
        while st:
            v = st.pop(); c.append(v)
            for e in v.link_edges:
                w = e.other_vert(v)
                if w in left: left.discard(w); st.append(w)
        lumps.append(c)
    big = max(len(c) for c in lumps); bmesh.ops.delete(b, geom=[v for c in lumps if len(c) < big for v in c], context="VERTS")
    paint = b.verts.layers.float_color.new("Col"); lay = b.loops.layers.uv.active; b.verts.ensure_lookup_table(); col = {}
    for v in b.verts:
        u = v.link_loops[0][lay].uv; x, y = min(W - 1, int(u.x % 1 * W)), min(H - 1, int(u.y % 1 * H)); c = px[max(0, y - 1):y + 2, max(0, x - 1):x + 2, :3].mean((0, 1)); col[v] = lin(np.clip(c * 1.22 + 0.02, 0, 1))
    rim = [e for e in b.edges if e.is_boundary]; new = bmesh.ops.holes_fill(b, edges=rim, sides=0)["faces"]; bmesh.ops.triangulate(b, faces=new)
    for v in b.verts: v[paint] = (*col[v], 1); v.co = place(v.co)
    if name == "bat":
        # Its middle line runs straight through the fist
        top = max(v.co.z for v in b.verts); low = min(v.co.z for v in b.verts); mid = lambda z, w: sum(((v.co.copy()) for v in b.verts if abs(v.co.z - z) < w), V()) / max(1, sum(1 for v in b.verts if abs(v.co.z - z) < w))
        m0, m1 = mid(top - 0.08, 0.05), mid(low + 0.15, 0.08)
        for v in b.verts: t = (v.co.z - m0.z) / (m1.z - m0.z); v.co.x -= m0.x + (m1.x - m0.x) * t; v.co.y -= m0.y + (m1.y - m0.y) * t
    if mirror:
        for v in b.verts: v.co.x = -v.co.x
        bmesh.ops.reverse_faces(b, faces=b.faces)
    # He faces -Y here and +X in the game
    for v in b.verts: v.co = V((-v.co.y, v.co.x, v.co.z))
    m = bpy.data.meshes.new(name); b.to_mesh(m); b.free(); o = bpy.data.objects.new(name, m); bpy.context.collection.objects.link(o); m.color_attributes.active_color = m.color_attributes["Col"]; m.color_attributes.render_color_index = m.color_attributes.active_color_index
    while m.uv_layers: m.uv_layers.remove(m.uv_layers[0])
    m.materials.clear(); m.polygons.foreach_set("use_smooth", [True] * len(m.polygons)); print("PIECE", name, len(m.polygons), [round(x, 2) for x in (*o.bound_box[0], *o.bound_box[6])])
make("trunk", "trunk", trunk); make("arm_l", "arm", arm); make("arm_r", "arm", arm, True); make("leg_l", "leg_l", leg(1)); make("leg_r", "leg_r", leg(-1)); make("bat", "bat", bat)
bpy.data.objects.remove(src)
bpy.ops.export_scene.gltf(filepath=f"{ROOT}/models/eksart.glb", export_format="GLB", export_yup=True, export_materials="NONE", export_vertex_color="ACTIVE", export_all_vertex_colors=False, export_animations=False, export_normals=True)
