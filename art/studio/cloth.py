# Turns MakeHuman's plain shirt and jeans into a red checked lumberjack shirt and brown work trousers, keeping their folds.
import numpy as np, os
from mh import *
def linear_img(path, size):
    im = bpy.data.images.load(path, check_existing=True); w, h = im.size; a = np.empty(w * h * 4, np.float32); im.pixels.foreach_get(a); return a.reshape(h, w, 4)
def save_img(path, a, name=None, data=False):
    h, w = a.shape[:2]; im = bpy.data.images.new(name or os.path.basename(path), w, h, alpha=True); b = np.ones((h, w, 4), np.float32); b[..., :a.shape[2]] = a; im.pixels.foreach_set(b.ravel()); im.filepath_raw = path; im.file_format = "PNG"; im.save()
    im.colorspace_settings.name = "Non-Color" if data else "sRGB"; return im
def raster(o, size, values, sel=None):
    """Writes one set of numbers per corner into the texture, so that every pixel knows where on the cloth it is."""
    me = o.data; uv = np.empty(len(me.loops) * 2); me.uv_layers.active.data.foreach_get("uv", uv); uv = uv.reshape(-1, 2) * size - 0.5; me.calc_loop_triangles(); out = np.zeros((size, size, values.shape[1]), np.float32); hit = np.zeros((size, size), bool)
    for t in me.loop_triangles:
        if sel is not None and not sel[t.polygon_index]: continue
        p = uv[list(t.loops)]; lo = np.maximum(np.floor(p.min(0)).astype(int) - 1, 0); hi = np.minimum(np.ceil(p.max(0)).astype(int) + 2, size)
        if (hi <= lo).any(): continue
        x, y = np.meshgrid(np.arange(lo[0], hi[0]), np.arange(lo[1], hi[1])); d = (p[1, 1] - p[2, 1]) * (p[0, 0] - p[2, 0]) + (p[2, 0] - p[1, 0]) * (p[0, 1] - p[2, 1])
        if abs(d) < 1e-9: continue
        a = ((p[1, 1] - p[2, 1]) * (x - p[2, 0]) + (p[2, 0] - p[1, 0]) * (y - p[2, 1])) / d; b = ((p[2, 1] - p[0, 1]) * (x - p[2, 0]) + (p[0, 0] - p[2, 0]) * (y - p[2, 1])) / d; c = 1 - a - b; e = 0.9 / max(np.sqrt(abs(d)), 1); m = (a > -e) & (b > -e) & (c > -e)
        v = values[list(t.loops)]; out[y[m], x[m]] = a[m][:, None] * v[0] + b[m][:, None] * v[1] + c[m][:, None] * v[2]; hit[y[m], x[m]] = True
    return out, hit
def islands(o):
    """Which polygons belong together on the texture."""
    me = o.data; uv = np.empty(len(me.loops) * 2); me.uv_layers.active.data.foreach_get("uv", uv); uv = np.round(uv.reshape(-1, 2), 5); par = {}
    def find(a):
        while par.setdefault(a, a) != a: par[a] = par[par[a]]; a = par[a]
        return a
    key = []
    for p in me.polygons:
        ks = [(*uv[l],) for l in p.loop_indices]; key.append(ks[0]); r = find(ks[0]); [par.__setitem__(find(k), r) for k in ks[1:]]
    roots = {}; return np.array([roots.setdefault(find(k), len(roots)) for k in key])
def smooth(x, a, b): t = np.clip((np.asarray(x) - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)
def check(u, v):
    """Buffalo check woven from red and near-black yarn, with a thin pale line. u and v in metres."""
    s = 0.052; f = lambda q: (smooth(np.abs(((q / s) % 2) - 1), 0.47, 0.53)); a, b = f(u), f(v); tw = ((u + v) / 0.0075) % 1 > 0.5; yarn = np.where(tw, a, b); dark = 0.5 * (a + b) + (tw - 0.5) * 0.05 * (np.abs(a - b) > 0.5)
    red = np.array([0.56, 0.055, 0.045]); black = np.array([0.045, 0.035, 0.04]); c = red * (1 - dark[..., None]) + black * dark[..., None]; line = np.maximum(np.exp(-((((u / s) % 2) - 1.0) / 0.035) ** 2), np.exp(-((((v / s) % 2) - 1.0) / 0.035) ** 2)) * 0.28; return c * (1 - line[..., None]) + np.array([0.80, 0.68, 0.50]) * line[..., None]
def recolour(o, arm, out, size=2048):
    me = o.data; n = len(me.vertices); co = coords(o); loop = np.empty(len(me.loops), int); me.loops.foreach_get("vertex_index", loop); isl = islands(o); cen = np.array([co[list(p.vertices)].mean(0) for p in me.polygons]); hip = arm.data.bones["pelvis"].head_local.z
    bones = {b.name: (np.array(b.head_local), np.array(b.tail_local)) for b in arm.data.bones}; uvw = np.zeros((len(loop), 3)); kind = np.zeros(len(me.polygons), int)
    d = os.path.join(MH, "clothes", "male_casualsuit01", "male_casualsuit01_"); dif = linear_img(d + "diffuse.png", size); ao = linear_img(d + "ao.png", size); top = np.percentile(co[:, 2], 99.5); yc = np.median(co[co[:, 2] > hip][:, 1])
    for i in range(isl.max() + 1):
        f = np.where(isl == i)[0]; c = cen[f].mean(0); ls = np.concatenate([list(me.polygons[q].loop_indices) for q in f]); q = co[loop[ls]]; side = "l" if c[0] > 0 else "r"; wide = np.ptp(cen[f][:, 0])
        if c[2] < hip - 0.02: kind[f] = 1 if c[2] > 0.2 else 2; continue
        if wide < 0.5 and abs(c[0]) > 0.25:      # a sleeve: round the arm and along it
            a, b = bones["upperarm_" + side][0], bones["lowerarm_" + side][1]; x = (b - a) / np.linalg.norm(b - a); y = np.cross(x, [0, 1, 0]); y /= np.linalg.norm(y); z = np.cross(x, y); e = q - a; ang = np.arctan2(e @ y, -(e @ z)); uvw[ls] = np.stack([ang * 0.0662, e @ x, np.ones(len(ls))], 1)
        else: uvw[ls] = np.stack([q[:, 0] + np.sign(q[:, 0]) * smooth(np.abs(q[:, 0]), 0.10, 0.17) * np.clip(0.10 - np.abs(q[:, 1] - yc), 0, 0.1) * smooth(q[:, 2], hip + 0.36, hip + 0.28), q[:, 2] - np.abs(q[:, 1] - yc) * smooth(q[:, 2], top - 0.16, top - 0.06), np.ones(len(ls))], 1)
    # Angles that wrap round would smear across a seam: keep each polygon on one side
    for p in me.polygons:
        ls = list(p.loop_indices); u = uvw[ls, 0]; R = 0.0662
        if np.ptp(u) > np.pi * R: u[u < 0] += 2 * np.pi * R; uvw[ls, 0] = u
    pos, hit = raster(o, size, uvw); K, _ = raster(o, size, np.repeat(kind, [p.loop_total for p in me.polygons])[:, None].astype(float)); K = np.round(K[..., 0]); shirt = hit & (K == 0); legs = hit & (K == 1)
    lum = dif[..., :3] @ np.array([0.3, 0.6, 0.1]); s = lum / np.median(lum[shirt]); tone = np.clip(s, 0.4, 1.7)[..., None] ** 1.1; rng = np.random.default_rng(1); fuzz = (rng.random((size, size, 1)) - 0.5) * 0.10 + 1
    res = dif[..., :3].copy(); col = check(pos[..., 0], pos[..., 1]); srgb = lambda c: np.where(c < 0.0031308, c * 12.92, 1.055 * np.clip(c, 1e-6, None) ** (1 / 2.4) - 0.055)
    white = (dif[..., :3].min(-1) > 0.42)      # buttons stay pale
    res[shirt] = (srgb(col) * tone * fuzz)[shirt]; res[shirt & white] = [0.85, 0.80, 0.70]
    belt = legs & (dif[..., 2] - dif[..., 0] < 0.035) & (lum < 0.30) & (raster(o, size, np.c_[co[loop][:, 2:3], co[loop][:, :2]])[0][..., 0] > hip + 0.015)
    t = np.clip(lum / np.median(lum[legs]), 0.35, 1.8)[..., None]; res[legs] = (np.array([0.36, 0.265, 0.185]) * t ** 0.85 * (1 + (fuzz - 1) * 0.6))[legs]; res[belt] = (np.array([0.30, 0.17, 0.09]) * np.clip(lum / max(np.median(lum[belt]), 1e-3), 0.5, 2.2)[..., None])[belt]
    # Carry colours past the edges, so no seam shows
    from_hit = hit.copy()
    for _ in range(12):
        for ax, st in ((0, 1), (0, -1), (1, 1), (1, -1)): r = np.roll(from_hit, st, ax) & ~from_hit; res[r] = np.roll(res, st, ax)[r]; from_hit |= r
    a = ao[..., :3].mean(-1); orm = np.stack([0.35 + 0.65 * a, np.where(belt, 0.45, np.where(legs, 0.82, 0.90)), np.zeros_like(a)], -1)
    return save_img(out + "_cloth.png", np.clip(res, 0, 1)), save_img(out + "_cloth_orm.png", orm, data=True), d + "normal.png", kind
