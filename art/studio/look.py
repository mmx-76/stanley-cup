# Draws the head as it is now, from the photo's own camera (or from the front), so that the same face finder can measure it.
from mh import *
z = np.load(args[0]); out = args[1]; clear(); o = person(dict(gender=1.0, age=0.5, muscle=0.6, weight=0.5)); base = coords(o)
k = o.shape_key_add(name="fit", from_mix=False); b = np.empty(len(base) * 3); o.data.shape_keys.key_blocks[0].data.foreach_get("co", b); k.data.foreach_set("co", (b.reshape(-1, 3) + z["v"] - base).ravel()); k.value = 1
skin(o, args[2] if len(args) > 2 else "young_caucasian_male"); wear(o, "eyes", "high-poly"); wear(o, "eyebrows", "eyebrow001"); wear(o, "eyelashes", "eyelashes01")
w, h = [int(a) for a in z["size"]]; camera(z["pos"], z["rot"], float(z["f"]), w, h); sky((0.6, 0.6, 0.6), 0.7); d = z["rot"] @ np.array([0.3, -0.5, -1.0]); sun(d, 2.2, ang=40); shoot(out, 16)
