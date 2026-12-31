"""Turns recorded movement (BVH files from the CMU motion capture library) into dances and emotes for the fighters.
    python art/mocap.py look 93_03 141_16 ...      a sheet of stick figures for each recording, to choose from
    python art/mocap.py make                       writes data/moves/*.json from the list in art/mocap.json
The recordings are not kept here: they are free from mocap.cs.cmu.edu, or as BVH from cgspeed.com; put them in build/mocap/bvh."""
import json, math, os, sys
import numpy as np
ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__))); BVH = os.path.join(ROOT, "build", "mocap", "bvh"); FPS = 30


def rot(axis, deg):
    r = np.radians(deg); c, s, o = np.cos(r), np.sin(r), np.zeros_like(r); i = np.ones_like(r)
    m = {"X": [[i, o, o], [o, c, -s], [o, s, c]], "Y": [[c, o, s], [o, i, o], [-s, o, c]], "Z": [[c, -s, o], [s, c, o], [o, o, i]]}[axis]
    return np.moveaxis(np.array([[np.broadcast_to(q, r.shape) for q in row] for row in m]), -1, 0)


def read(name):
    """Where every joint is and how it is turned, for each frame, in the game's directions: x forwards, y up, z to the right."""
    lines = open(os.path.join(BVH, name + ".bvh")).read().split("\n"); names, parent, off, chan, stack = [], [], [], [], []; k = 0; end = False
    while not lines[k].startswith("MOTION"):
        w = lines[k].split(); k += 1
        if not w: continue
        if w[0] in ("ROOT", "JOINT"): names.append(w[1]); parent.append(stack[-1] if stack else -1); off.append(None); chan.append([])
        elif w[0] == "End": end = True
        elif w[0] == "{": stack.append(stack[-1] if end else len(names) - 1)
        elif w[0] == "}": stack.pop(); end = False
        elif w[0] == "OFFSET" and not end: off[-1] = [float(q) for q in w[1:]]
        elif w[0] == "CHANNELS": chan[-1] = w[2:]
    dt = float(lines[k + 2].split()[2]); step = max(1, round(1 / dt / FPS)); data = np.array([[float(q) for q in l.split()] for l in lines[k + 3:] if l.strip()][1::step]); c = 0; P, R = [], []
    for j in range(len(names)):
        pos = np.tile(np.array(off[j], float), (len(data), 1)); r = np.tile(np.eye(3), (len(data), 1, 1))
        for ch in chan[j]:
            if ch.endswith("position"): pos[:, "XYZ".index(ch[0])] = data[:, c]
            else: r = r @ rot(ch[0], data[:, c])
            c += 1
        if parent[j] >= 0: q = parent[j]; pos = P[q] + (R[q] @ pos[..., None])[..., 0]; r = R[q] @ r
        P.append(pos); R.append(r)
    M = np.array([[0, 0, 1], [0, 1, 0], [-1, 0, 0]], float)
    return {n: P[i] @ M.T * 0.056444 for i, n in enumerate(names)}, {n: M @ R[i] @ M.T for i, n in enumerate(names)}      # metres


def unit(v): return v / (np.linalg.norm(v, axis=-1, keepdims=True) + 1e-9)
def smooth(x, n):
    if n < 2: return x
    k = np.hanning(n + 2)[1:-1]; k /= k.sum(); p = np.concatenate([np.repeat(x[:1], n, 0), x, np.repeat(x[-1:], n, 0)]); return np.apply_along_axis(lambda q: np.convolve(q, k, "same"), 0, p)[n:-n]
def frame(up, side):
    """Three directions at right angles: y along up, z as near to side as it can be."""
    y = unit(up); x = unit(np.cross(y, side)); return np.stack([x, y, np.cross(x, y)], -1)
def heading(P):
    s = unit((P["RightUpLeg"] - P["LeftUpLeg"]) * [1, 0, 1] + (P["RightArm"] - P["LeftArm"]) * [1, 0, 1]); return np.unwrap(np.arctan2(s[:, 0], s[:, 2]))     # 0 when facing +x


def angles(m):
    """The three numbers a pose uses: pitch, outwards, turn. The matrix is Rz(a) Rx(-b) Ry(c)."""
    b = -np.arcsin(np.clip(m[:, 2, 1], -1, 1)); a = np.arctan2(-m[:, 0, 1], m[:, 1, 1]); c = np.arctan2(-m[:, 2, 0], m[:, 2, 2]); out = np.degrees(np.stack([a, b, c], -1))
    for i in range(1, len(out)):          # of the two ways to say the same thing, the one nearest to the frame before
        best = None
        for o in (out[i], np.array([out[i][0] + 180, 180 - out[i][1], out[i][2] + 180])):
            o = o - 360 * np.round((o - out[i - 1]) / 360); d = np.abs(o - out[i - 1]).sum()
            if best is None or d < best[0]: best = (d, o)
        out[i] = best[1]
    return out


def limb(top, mid, low, sense, twist):
    """How the upper and lower halves are turned. sense is 1 for elbows, which bend forwards, and -1 for knees."""
    up = unit(top - mid); f = unit(low - mid); x = f - (f * up).sum(-1, keepdims=True) * up; bent = np.linalg.norm(x, axis=-1, keepdims=True); k = np.clip((bent - 0.12) / 0.35, 0, 1); ref = twist[..., 0]; ref = unit(ref - (ref * up).sum(-1, keepdims=True) * up)
    x = unit(unit(x) * sense * k + ref * (1 - k) + 1e-6); x = unit(smooth(x, 5)); x = unit(x - (x * up).sum(-1, keepdims=True) * up); upper = np.stack([x, up, np.cross(x, up)], -1)
    g = -(np.swapaxes(upper, 1, 2) @ f[..., None])[..., 0]; z = np.tile([0, 0, 1.0], (len(g), 1)); return upper, frame(g, z)


def fit(P, R, face):
    """One pose for every frame, as the 12 joints and the hips."""
    turn = rot("Y", -np.degrees(face)); P = {n: (turn @ (p - P["Hips"] * [1, 0, 1])[..., None])[..., 0] for n, p in P.items()}; R = {n: turn @ r for n, r in R.items()}; T = lambda m: np.swapaxes(m, 1, 2)
    hips = frame(P["Spine"] - (P["LeftUpLeg"] + P["RightUpLeg"]) / 2, P["RightUpLeg"] - P["LeftUpLeg"]); chest = frame(P["Neck"] - P["Spine"], P["RightArm"] - P["LeftArm"]); head = R["Head"]
    out = np.zeros((len(chest), 13, 3)); out[:, 8] = angles(chest); out[:, 9] = angles(T(chest) @ head) * [0.8, 0.8, 0.9]; out[:, 12] = angles(hips)
    for i, s in ((0, "Right"), (2, "Left")):
        a, b = limb(P[s + "Arm"], P[s + "ForeArm"], P[s + "Hand"], 1, chest); out[:, i] = angles(T(chest) @ a); out[:, i + 1] = angles(b)
        a, b = limb(P[s + "UpLeg"], P[s + "Leg"], P[s + "Foot"], -1, hips); out[:, i + 4] = angles(a); out[:, i + 5] = angles(b)
    leg = np.linalg.norm(P["LeftUpLeg"] - P["LeftLeg"], axis=1).mean() + np.linalg.norm(P["LeftLeg"] - P["LeftFoot"], axis=1).mean(); floor = np.percentile(np.minimum(P["LeftFoot"][:, 1], P["RightFoot"][:, 1]), 8)
    return out, ((P["LeftUpLeg"] + P["RightUpLeg"])[:, 1] / 2 - floor) / leg


def points(P):
    names = ["Head", "Neck", "RightArm", "RightForeArm", "RightHand", "LeftArm", "LeftForeArm", "LeftHand", "Hips", "RightUpLeg", "RightLeg", "RightFoot", "LeftUpLeg", "LeftLeg", "LeftFoot"]; return np.stack([P[n] for n in names], 1)
BONES = [(0, 1), (1, 2), (2, 3), (3, 4), (1, 5), (5, 6), (6, 7), (1, 8), (8, 9), (9, 10), (10, 11), (8, 12), (12, 13), (13, 14)]


def look(names, n=14, cell=130, times=None):
    from PIL import Image, ImageDraw
    im = Image.new("RGB", (cell * n + 90, 170 * len(names)), "white"); d = ImageDraw.Draw(im)
    for r, name in enumerate(names):
        clip, _, span = name.partition(":"); P, R = read(clip); q = points(P); a, b = [float(x) * FPS for x in span.split("-")] if span else (0, len(q) - 1); h = heading(P); h0 = np.median(h[int(a):int(b) + 1]); d.text((4, 170 * r + 60), f"{clip}\n{len(q) / FPS:.1f}s", "black")
        for k in range(n):
            i = min(len(q) - 1, int(a + (b - a) * k / (n - 1))); p = q[i] - q[i, 8] * [1, 0, 1]; c, s = math.cos(-h0), math.sin(-h0); x = -p[:, 0] * s + p[:, 2] * c; X = 90 + cell * k + cell / 2 - x * 72; Y = 170 * r + 158 - p[:, 1] * 76
            for i0, (u, v) in enumerate(BONES): d.line([X[u], Y[u], X[v], Y[v]], fill="#d02020" if i0 in (1, 2, 3, 8, 9, 10) else "#2040c0", width=3)
            d.ellipse([X[0] - 7, Y[0] - 14, X[0] + 7, Y[0]], fill="black"); d.text((90 + cell * k + 4, 170 * r + 2), f"{i / FPS:.1f}", "grey")
    im.save(os.path.join(ROOT, "build", "mocap", "look.png"))


def loop(q, a, b, least, most):
    """The stretch between a and b seconds whose end runs most smoothly into its start."""
    a, b = int(a * FPS), int(min(b * FPS, len(q) - 2)); p = q - q[:, 8:9] * [1, 0, 1]; v = np.gradient(p, axis=0) * 6; f = np.concatenate([p, v], 1).reshape(len(q), -1); best = (1e9, a, b)
    for i in range(a, b - int(least * FPS), 2):
        for j in range(i + int(least * FPS), min(b, i + int(most * FPS)) + 1, 2):
            d = np.linalg.norm(f[i] - f[j]) / (1 + 0.05 * (j - i) / FPS)
            if d < best[0]: best = (d, i, j)
    return best


def make():
    want = json.load(open(os.path.join(ROOT, "art", "mocap.json"))); out = os.path.join(ROOT, "data", "moves"); os.makedirs(out, exist_ok=True)
    for name, w in want.items():
        P, R = read(w["from"]); q = points(P); a, b = w["at"]; ends = w.get("loop", False); score = 0
        if ends: score, i, j = loop(q, a, b, w.get("least", 3.5), w.get("most", 8))
        else: i, j = int(a * FPS), min(int(b * FPS), len(q) - 1)
        pad = 9 if ends else 0; lo, hi = max(0, i), min(len(q) - 1, j + pad); h = smooth(heading(P)[:, None], 9)[:, 0]; mean = np.median(h[i:j + 1]) + math.radians(w.get("turn", 0)); face = np.full(len(q), mean)
        A, up = fit({n: p[lo:hi + 1] for n, p in P.items()}, {n: r[lo:hi + 1] for n, r in R.items()}, face[lo:hi + 1]); hip = P["Hips"][lo:hi + 1]; c, s = math.cos(-mean), math.sin(-mean); gx, gz = hip[:, 0] * c + hip[:, 2] * s, -hip[:, 0] * s + hip[:, 2] * c
        n = j - i + 1; t = np.linspace(0, 1, len(gz)); side = gz - np.polyval(np.polyfit(t, gz, 1), t); fore = gx - np.polyval(np.polyfit(t, gx, 1), t); lim = w.get("roam", 0.28); side, fore = lim * np.tanh(side / lim), 0.15 * np.tanh(fore / 0.15)
        F = np.concatenate([A.reshape(len(A), -1), up[:, None] * 100, side[:, None] * 100, fore[:, None] * 100], 1); F = smooth(F, 3)
        # "bend" keeps a deep bow shallower: the back tips forward less and the legs stay where they were
        if (k := w.get("bend", 1)) != 1: cut = F[:, 36] * (1 - k); F[:, 36] -= cut; F[:, 12] += cut; F[:, 18] += cut; F[:, 24] *= k
        if ends:
            # The last third of a second melts into the frames that lead up to the start, so the join can't be seen
            turns = np.round((F[n - 1] - F[0]) / 360) * 360; turns[-3:] = 0; tail = min(pad, len(F) - n)
            for k in range(tail): m = (k + 1) / (tail + 1); m = m * m * (3 - 2 * m); F[k] = (F[n - 1 + k] - turns) * (1 - m) + F[k] * m
            F = F[:n - 1]
        length = len(F) / FPS / w.get("speed", 1); beats = max(1, round(length * 2)) / 2 if ends else round(length, 2)
        json.dump({"name": w.get("name", name), "from": "CMU " + w["from"], "seconds": beats, "loop": bool(ends), "face": w.get("face", ""), "frames": [[int(round(x * 10)) for x in f] for f in F]}, open(os.path.join(out, name + ".json"), "w"), separators=(",", ":"))
        print(f"{name:16} {w['from']} {i / FPS:.1f}-{j / FPS:.1f}s -> {beats}s, {len(F)} frames, join {score:.2f}, hips {up.min():.2f}-{up.max():.2f}")


if __name__ == "__main__": look(sys.argv[2:]) if sys.argv[1] == "look" else make()
