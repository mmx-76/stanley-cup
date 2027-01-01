# One-off: the plain head, which face point is where on it, and every face shape as numbers.
from mh import *; import gzip, glob
clear(); print(TS.get_default_macro_info_dict()); o = person(dict(gender=1.0, age=0.5, muscle=0.6, weight=0.5))
skin(o, "young_caucasian_male"); wear(o, "eyes", "high-poly"); wear(o, "eyebrows", "eyebrow001")
v = coords(o); f = [list(p.vertices) for p in o.data.polygons if max(p.vertices) < 13380]
names, ids, ds = [], [], []
T = LS.get_mpfb_data("targets")
for d in ("nose", "mouth", "eyes", "eyebrows", "chin", "cheek", "ears", "forehead", "head", "neck", "expression"):
    for p in sorted(glob.glob(T + "/" + d + "/**/*.target.gz", recursive=True)):
        i, q = [], []
        for l in gzip.open(p, "rt", encoding="utf8"):
            k = l.split()
            if len(k) == 4 and k[0][0] != "#": i.append(int(k[0])); q.append([float(x) for x in k[1:]])
        if i: names.append(os.path.relpath(p, T).replace("\\", "/")[:-10]); q = np.array(q); ids.append(np.array(i)); ds.append(np.stack([q[:, 0], -q[:, 2], q[:, 1]], 1) * 0.1)
np.savez(LAB + "/targets.npz", names=np.array(names), ids=np.array(ids, object), ds=np.array(ds, object)); np.savez(LAB + "/plain.npz", v=v, tri=np.array([t for q in f for t in ([q[0], q[1], q[2]], [q[0], q[2], q[-1]])]))
print(len(names), names[::12]); e = v[[i for i in range(13380, 19158)]]; print("height", v[:13380, 2].max(), v[:13380].min(0), v[:13380].max(0))
