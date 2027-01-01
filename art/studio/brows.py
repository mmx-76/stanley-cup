# Draws two eyebrows hair by hair. brows.py <in.json> <out.npy>   Measures are metres on the face; the picture has 12000 dots to the metre.
import sys, json, math, numpy as np; from PIL import Image, ImageDraw, ImageFilter
J = json.load(open(sys.argv[1])); PX = 12000; cw, ch = int(0.085 * PX), int(0.075 * PX); lo, hi, bins, mid, z0, S = J["lo"], J["hi"], J["bins"], J["mid"], J["z0"], J["shape"]; rb = np.random.default_rng(8); thick = S.get("thick", 0.0060)
def brow():
    im = Image.new("L", (cw, ch), 0); d = ImageDraw.Draw(im)
    for _ in range(S.get("hairs", 620)):
        t = rb.random() ** 0.9; cx = lo + (hi - lo) * t; fat = thick * np.interp(t, [0, 0.12, 0.45, 0.8, 1], [0.55, 1.0, 0.95, 0.6, 0.18]); off = float(np.clip(rb.normal(0, 0.27), -0.5, 0.5)) * fat; zc = np.interp(cx, bins, mid) + off + S.get("up", 0.0); lean = np.interp(t, [0, 0.25, 0.7, 1], [0.85, 0.50, 0.15, -0.25]) - off / thick * 0.9 + rb.normal(0, 0.12); ln = rb.uniform(0.0045, 0.0080) * (1 - 0.35 * t); pts = []
        for s in np.linspace(0, 1, 7): a = lean * (1 - 0.6 * s); pts.append(((cx + ln * s * math.cos(a) - ln / 2) * PX, ch - (zc + ln * s * math.sin(a) - ln * 0.3 * math.sin(lean) - z0) * PX))
        d.line(pts, fill=int(rb.uniform(110, 255)), width=int(rb.integers(1, 4)))
    im = im.filter(ImageFilter.GaussianBlur(1.6)); soft = im.filter(ImageFilter.GaussianBlur(16)); return np.clip(np.asarray(im, float) / 255 * 0.75 + np.asarray(soft, float) / 255 * 0.55, 0, 1)
np.save(sys.argv[2], np.stack([brow(), brow()]).astype(np.float32))
