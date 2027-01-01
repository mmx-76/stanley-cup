# Matches the head to one or more photos, on this computer. fit.py <person>   reads photos/<person>.json {views:[{img, box, f}], ...}
import sys, json, os, subprocess, numpy as np, trimesh, cv2
from scipy.optimize import least_squares, lsq_linear
from scipy.spatial.transform import Rotation as Ro
import mediapipe as mp; from mediapipe.tasks.python import vision, BaseOptions
L = os.path.dirname(os.path.abspath(__file__)); who = sys.argv[1]; C = json.load(open(f"{L}/photos/{who}.cfg.json"))
det = vision.FaceLandmarker.create_from_options(vision.FaceLandmarkerOptions(base_options=BaseOptions(model_asset_path=L + "/dl/face_landmarker.task"), num_faces=1))
def find(img, box):
    x0, y0, x1, y1 = box; c = img[y0:y1, x0:x1]; r = det.detect(mp.Image(image_format=mp.ImageFormat.SRGB, data=cv2.cvtColor(c, cv2.COLOR_BGR2RGB).copy()))
    if not r.face_landmarks: return None
    return np.array([[p.x * c.shape[1] + x0, p.y * c.shape[0] + y0] for p in r.face_landmarks[0]])
def blender(npz, png): subprocess.run([L + "/../../blender/blender.exe", "-b", "--python-use-system-env", "-P", L + "/look.py", "--", npz, png], env=dict(os.environ, PYTHONPATH=L, BLENDER_USER_RESOURCES=L + "/blender_user"), stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL, check=True)
P = np.load(L + "/plain.npz"); T = np.load(L + "/targets.npz", allow_pickle=True); v0, tri = P["v"], P["tri"]; n = len(v0)
# One number per shape; left and right move together, and an expression may be in the photo without being part of the face
group = {}
for name, i, d in zip(T["names"], T["ids"], T["ds"]):
    name = str(name)
    if name.startswith("expression/"):
        if "units/caucasian" not in name or not C.get("expression", True): continue
        key = "X " + name.split("/")[-1].replace("left", "*").replace("right", "*")
    else:
        b = name.split("/")[-1]; key = name.split("/")[0] + "/" + ("*-" + b[2:] if b[:2] in ("l-", "r-") else b)
        if C.get("marks") and "ear-" in b: pass
        elif any(q in b for q in ("neck-trans", "head-trans", "neck-scale", "neck-back", "ear-")) or b.startswith("head-scale"): 
            if "scale-horiz" not in b and "scale-vert" not in b or "neck" in b or ("ear" in b and not C.get("marks")): continue
    if any(q in key for q in C.get("ban", [])): continue
    m = group.setdefault(key, np.zeros((n, 3))); m[i.astype(int)] += d
keys = list(group); D = np.stack([group[k] for k in keys]); ex = np.array([k[0] == "X" for k in keys]); w = np.zeros(len(keys)); print(len(keys), "shapes", ex.sum(), "expressions")
views = []
for q in C["views"]:
    img = cv2.imread(f"{L}/photos/{q['img']}"); h, wd = img.shape[:2]; box = q.get("box", [0, 0, wd, h]); lm = find(img, box); f = q.get("f", 1.5) * max(h, wd); views.append(dict(lm=lm, size=(wd, h), f=f, box=box, e=np.zeros(len(keys)), face=np.ptp(lm[:, 0])))
def shape(w, x=None): return v0 + np.tensordot(w, D, 1)
def proj(p, X, V): c = Ro.from_rotvec(p[:3]).apply(X) + p[3:]; return c[:, :2] / c[:, 2:] * V["f"] + np.array(V["size"]) / 2
def hits(v, p, V, lm):
    """Where the face finder's points lie on the head, by looking along each one."""
    R = Ro.from_rotvec(p[:3]); eye = R.inv().apply(-p[3:]); d = np.c_[(lm - np.array(V["size"]) / 2) / V["f"], np.ones(len(lm))]; d = R.inv().apply(d); m = trimesh.Trimesh(v, tri, process=False); loc, ray, t = m.ray.intersects_location(np.tile(eye, (len(lm), 1)), d, multiple_hits=False); I = np.zeros((len(lm), 3), int); W = np.zeros((len(lm), 3)); ok = np.zeros(len(lm), bool)
    b = trimesh.triangles.points_to_barycentric(v[tri[t]], loc); I[ray], W[ray], ok[ray] = tri[t], b, True; return I, W, ok
# Start: the plain head from the front
face = v0[:13380]; face = face[(face[:, 2] > face[:, 2].max() - 0.24)]; mid = np.array([0, face[:, 1].mean(), face[:, 2].mean()])
V0 = dict(size=(1024, 1024), f=1800.0); R0 = np.array([[1, 0, 0], [0, 0, -1], [0, 1, 0]], float); p0 = np.r_[Ro.from_matrix(R0).as_rotvec(), -R0 @ (mid - [0, 0.9, 0])]
def draw(v, p, V, tag):
    R = Ro.from_rotvec(p[:3]).as_matrix(); np.savez(f"{L}/tmp_{tag}.npz", v=v, rot=R.T @ np.diag([1, -1, -1]), pos=-R.T @ p[3:], f=V["f"], size=V["size"]); blender(f"{L}/tmp_{tag}.npz", f"{L}/tmp_{tag}.png"); return cv2.imread(f"{L}/tmp_{tag}.png")
lm = find(draw(v0, p0, V0, who + "_front"), [0, 0, 1024, 1024]); I, W, ok = hits(v0, p0, V0, lm); print("front points", ok.sum())
for V in views:
    V["I"], V["W"], V["ok"] = I, W, ok; best = None
    for yaw in (-0.6, 0, 0.6):
        s = Ro.from_matrix(R0) * Ro.from_euler("z", yaw); z = V["f"] * 0.14 / V["face"]; X = (v0[I] * W[..., None]).sum(1)[ok]; c = V["lm"][ok].mean(0); t = np.r_[(c - np.array(V["size"]) / 2) / V["f"] * z, z] - s.apply(X.mean(0))
        r = least_squares(lambda p: ((proj(p, X, V) - V["lm"][ok]) / V["face"]).ravel(), np.r_[s.as_rotvec(), t], x_scale=[0.1] * 3 + [0.1] * 3, loss="soft_l1", f_scale=0.03)
        if best is None or r.cost < best.cost: best = r
    V["p"] = best.x
top = v0[:13380, 2].max(); near = np.unique(I[ok]); skull = np.where((v0[:13380, 2] > top - 0.20) & ((v0[:13380, 1] > -0.0) | (v0[:13380, 2] > top - 0.045)))[0][::4]
# Points picked by eye: on the model as an earlier fit drew it, and where they really are in the photo
def add_marks(V):
    if "marks" in V: a, b, t = V["marks"]; n_ = len(t); V["I"], V["W"], V["ok"], V["lm"] = np.r_[V["I"][:478], a], np.r_[V["W"][:478], b], np.r_[V["ok"][:478], np.ones(n_, bool)], np.r_[V["lm"][:478], t]
if C.get("marks"):
    old = np.load(f"{L}/fit_{C['from']}.npz"); V = views[0]; mk = np.array(C["marks"]); vo = old["view0"]; A_, B_, o_ = hits(vo, old["p0"], V, mk[:, :2]); scr = proj(old["p0"], vo[:13380], V)
    for i in np.where(~o_)[0]: A_[i] = np.linalg.norm(scr - mk[i, :2], axis=1).argmin(); B_[i] = [1, 0, 0]
    print("marks", len(mk), "missed the head", int((~o_).sum())); V["marks"] = (A_, B_, mk[:, 2:]); add_marks(V)
lam = C.get("lam", 0.012); contour = [10,338,297,332,284,251,389,356,454,323,361,288,397,365,379,378,400,377,152,148,176,149,150,136,172,58,132,93,234,127,162,21,54,103,67,109]
for rnd in range(C.get("rounds", 4)):
    for it in range(8):
        A, B = [], []
        for vi, V in enumerate(views):
            full = np.r_[w]; full = np.where(ex, V["e"], w); v = shape(full); ok = V["ok"]; X = (v[V["I"]] * V["W"][..., None]).sum(1)
            r = least_squares(lambda p: ((proj(p, X[ok], V) - V["lm"][ok]) / V["face"]).ravel(), V["p"], x_scale=[0.1] * 6, loss="soft_l1", f_scale=0.02); V["p"] = r.x; R = Ro.from_rotvec(r.x[:3]); c = R.apply(X) + r.x[3:]
            d = (D[:, V["I"]] * V["W"][None, ..., None]).sum(2); dc = d @ R.as_matrix().T; J = (dc[..., :2] * c[None, :, 2:] - c[None, :, :2] * dc[..., 2:]) / c[None, :, 2:] ** 2 * V["f"] / V["face"]; res = (V["lm"] - proj(r.x, X, V)) / V["face"]; ww = ok * 1.0; ww[contour] *= 0.7; ww[478:] = C.get("trust", 4.0)
            J = J * ww[None, :, None]; res = res * ww[:, None]; j = J.reshape(len(keys), -1).T; col = np.zeros((j.shape[0], len(keys) * (1 + len(views)))); ide = np.where(~ex)[0]; exi = np.where(ex)[0]; col[:, ide] = j[:, ide]; col[:, len(keys) * (1 + vi) + exi] = j[:, exi]; A.append(col); B.append(res.ravel() + j @ full)
        
        # One photo says little about depth and nothing about the skull under the hair, so those stay near an ordinary head unless the photo insists
        q = np.zeros((len(near) + len(skull) * 3, len(keys) * (1 + len(views)))); q[:len(near), :len(keys)] = C.get("deep", 1.2) * D[:, near, 1].T / 0.14 * 0.12; q[len(near):, :len(keys)] = 1.0 * D[:, skull].reshape(len(keys), -1).T / 0.14 * 0.12; A.append(q); B.append(np.zeros(len(q)))
        m = len(keys) * (1 + len(views)); size = np.r_[lam * np.ones(len(keys)), np.tile(lam * 1.3 * np.ones(len(keys)), len(views))]; A.append(np.diag(size)); B.append(np.zeros(m)); s = lsq_linear(np.concatenate(A), np.concatenate(B), bounds=(0, 1.0), max_iter=60).x; w = np.where(ex, 0, s[:len(keys)])
        for vi, V in enumerate(views): V["e"] = np.where(ex, s[len(keys) * (1 + vi):len(keys) * (2 + vi)], 0)
    for vi, V in enumerate(views):
        v = shape(w + V["e"]); img = draw(v, V["p"], V, f"{who}_{vi}"); got = find(img, V["box"]); e = np.linalg.norm(got - V["lm"][:478], axis=1) / V["face"]; print("round", rnd, "view", vi, "gap %.2f%% of face width, worst %.2f%%" % (100 * e.mean(), 100 * np.sort(e)[-20:].mean())); I, W, ok = hits(v, V["p"], V, got); V["I"], V["W"], V["ok"] = I, W, ok; add_marks(V)
        if "marks" in V: a, b, t = V["marks"]; print("   marks off by mm", np.round(np.linalg.norm(proj(V["p"], (v[a] * b[..., None]).sum(1), V) - t, axis=1) / V["face"] * 140, 1))
top = sorted(((round(float(a), 2), k) for a, k in zip(w, keys) if a > 0.05), reverse=True); print(top[:45]); print([(round(float(a), 2), k) for V in views for a, k in zip(V["e"], keys) if a > 0.05])
more = {}; F = np.zeros_like(v0)
# What no ready-made shape can reach: push the skin gently the last few millimetres towards the marks, the same on both sides
if C.get("marks"):
    from scipy.spatial import cKDTree
    V = views[0]; a, b, t = V["marks"]; use = np.array([i for i in range(len(t)) if i not in C.get("loose", [])]); a, b, t = a[use], b[use], t[use]; mir = cKDTree(v0 * [-1, 1, 1]).query(v0)[1]; R = Ro.from_rotvec(V["p"][:3]).as_matrix()
    for it in range(6):
        v = shape(w + V["e"]) + F; X = (v[a] * b[..., None]).sum(1); z = (X @ R.T + V["p"][3:])[:, 2]; miss = np.c_[(t - proj(V["p"], X, V)) / V["f"] * z[:, None], np.zeros(len(t))] @ R; sg = C.get("reach", 0.013); q = lambda A, B: np.exp(-((A[:, None] - B[None]) ** 2).sum(-1) / (2 * sg ** 2)); k = np.linalg.solve(q(X, X) + 0.25 * np.eye(len(X)), miss)
        G = np.zeros_like(F); near_ = np.where(np.linalg.norm(v - X.mean(0), axis=1) < 0.25)[0]; G[near_] = q(v[near_], X) @ k; F += (G + G[mir] * [-1, 1, 1]) * 0.5 * 1.3
    v = shape(w + V["e"]) + F; print("after the push, marks off by mm", np.round(np.linalg.norm(proj(V["p"], (v[a] * b[..., None]).sum(1), V) - t, axis=1) / V["face"] * 140, 1), "largest push mm", np.linalg.norm(F, axis=1).max() * 1000)
if C.get("moles"): V = views[0]; a, b, k_ = hits(shape(w + V["e"]) + F, V["p"], V, np.array(C["moles"])); more = dict(mole_i=a[k_], mole_w=b[k_])
np.savez(f"{L}/fit_{who}.npz", **more, delta=np.tensordot(w, D, 1) + F, **{f"view{i}": shape(w + V["e"]) + F for i, V in enumerate(views)}, **{f"p{i}": V["p"] for i, V in enumerate(views)}, **{f"f{i}": V["f"] for i, V in enumerate(views)})
