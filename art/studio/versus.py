# The finished fighter's head from the photo's own camera, in soft light. versus.py <person> <out.png>
from mh import *; from people import PEOPLE
who, out = args[:2]; P = PEOPLE[who]; clear(); o = person(dict(P["body"])); base = coords(o); z = np.load(f"{LAB}/fit_{P['fit']}.npz"); p0 = np.load(LAB + "/plain.npz")["v"]
head = np.where(p0[:13380, 2] > p0[:13380, 2].max() - 0.24)[0]; A, B = p0[head], base[head]; ca, cb = A.mean(0), B.mean(0); U, S, Vt = np.linalg.svd((A - ca).T @ (B - cb)); R = (U @ np.diag([1, 1, np.sign(np.linalg.det(U @ Vt))]) @ Vt).T; s = S.sum() / ((A - ca) ** 2).sum()
d = np.linalg.norm((A - ca) @ R.T * s + cb - B, axis=1); print("head differs from the fitted one by mm", d.mean() * 1000, d.max() * 1000, "scale", s)
from mathutils import Matrix
p = z["p0"]; an = np.linalg.norm(p[:3]); Rc = np.array(Matrix.Rotation(an, 3, list(p[:3] / an))); cam = (-Rc.T @ p[3:] - ca) @ R.T * s + cb; rot = R @ Rc.T @ np.diag([1, -1, -1])
bpy.ops.wm.open_mainfile(filepath=f"{LAB}/out/{who}/{who}.blend"); camera(cam, rot, float(z["f0"]), 1656, 2208); S_ = bpy.context.scene; S_.view_settings.view_transform = 'Standard'; S_.render.use_border = True; S_.render.use_crop_to_border = True; S_.render.border_min_x = 420 / 1656; S_.render.border_max_x = 1220 / 1656; S_.render.border_min_y = 1 - 1500 / 2208; S_.render.border_max_y = 1 - 700 / 2208
S_.render.resolution_percentage = 150; sky((0.70, 0.72, 0.66), 0.42); sun(rot @ np.array([0.25, -0.75, -0.6]), 2.1, (1, 0.94, 0.86), 50)
for x in bpy.data.objects:
    if x.type == "MESH" and x.data.shape_keys:
        for k in x.data.shape_keys.key_blocks[1:]: k.value = float(k.name == 'photo')
for m in bpy.data.materials:
    if m.name.startswith("hair") and m.use_nodes: m.node_tree.nodes["Principled BSDF"].inputs["Specular IOR Level"].default_value = 0.08
shoot(out, 32)
