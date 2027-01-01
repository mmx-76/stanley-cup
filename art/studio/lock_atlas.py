# lock_atlas.py <out.png>: our own drawing of four broad locks of hair, side by side: each a sheaf of tapering strands that
# parts into a few points. Grey, to be tinted; the alpha is the outline. Nothing in it comes from anywhere else.
import sys, math, numpy as np; from PIL import Image, ImageDraw, ImageFilter
W, H, SS = 512, 1024, 2; rng = np.random.default_rng(11); out = Image.new("RGBA", (W * 4, H))
def smooth(t): return t * t * (3 - 2 * t)
for tile in range(4):
    w, h = W * SS, H * SS; lum = Image.new("L", (w, h), 90); al = Image.new("L", (w, h), 0); n = [6, 5, 8, 3][tile]; order = list(range(n)); rng.shuffle(order); spread = [0.43, 0.40, 0.44, 0.24][tile]; sway = [0.05, -0.07, 0.03, 0.09][tile]
    T = np.linspace(0, 1, 90)
    for rank, k in enumerate(order):
        x0 = (k + 0.5) / n * 2 - 1; L = (0.985 if k == n // 2 else rng.uniform(0.70, 0.97)) - 0.10 * abs(x0); pull = rng.uniform(0.35, 0.75); bend = rng.uniform(-0.05, 0.05); half = spread / n * rng.uniform(1.55, 2.0)
        mid = lambda t: 0.5 + x0 * spread * (1 - pull * smooth(t) * 0.75) + sway * t * t + bend * math.sin(t * 2.6); wide = lambda t: half * (1 - max(0, (t - 0.18) / 0.82) ** 1.35) * (0.94 + 0.06 * math.cos(t * 5)); tone = 0.58 + 0.28 * rank / max(1, n - 1) + rng.uniform(-0.05, 0.05)
        m = Image.new("L", (w, h), 0); dm = ImageDraw.Draw(m); left = [((mid(t) - wide(t)) * w, t * L * h) for t in T]; right = [((mid(t) + wide(t)) * w, t * L * h) for t in T]; dm.polygon(left + right[::-1], fill=255)
        shade = Image.fromarray((np.asarray(m.filter(ImageFilter.GaussianBlur(16)), float) * 0.55).astype(np.uint8)); lum.paste(Image.new("L", (w, h), 42), (5, 8), Image.fromarray((np.asarray(shade, float) * (1 if rank else 0)).astype(np.uint8)))      # the shadow it lays on the one below
        s = Image.new("L", (w, h), int(255 * tone)); d = ImageDraw.Draw(s)
        for _ in range(int(150 * half / 0.12)):
            a = rng.normal(0, 0.48); a = max(-1, min(1, a)); br = np.clip(tone * (1 - 0.30 * a * a) + rng.normal(0, 0.15), 0.12, 1); t0 = rng.uniform(-0.1, 0.55); t1 = min(1, t0 + rng.uniform(0.35, 0.9)); conv = rng.uniform(0.85, 1.0); ts = np.linspace(max(0, t0), t1, 40); d.line([((mid(t) + a * conv * wide(t)) * w, t * L * h) for t in ts], fill=int(255 * br), width=int(rng.integers(1, 5)))
        edge = np.asarray(m.filter(ImageFilter.GaussianBlur(7)), float) / 255; e = np.clip((edge - 0.5) * 2, 0, 1) ** 0.6; a_ = np.asarray(s.filter(ImageFilter.GaussianBlur(0.8)), float) * (0.62 + 0.38 * e); lum.paste(Image.fromarray(a_.astype(np.uint8)), (0, 0), m); al.paste(255, (0, 0), m)
        for _ in range(0):      # a few single hairs leave the edge
            a = rng.choice([-1, 1]) * rng.uniform(0.8, 1.25); t0 = rng.uniform(0.35, 0.7); ts = np.linspace(t0, min(0.99, t0 + 0.32), 30); pts = [((mid(t) + a * wide(t) + (t - t0) ** 2 * 0.25 * a) * w, t * L * h) for t in ts]; ImageDraw.Draw(al).line(pts, fill=255, width=3); ImageDraw.Draw(lum).line(pts, fill=int(255 * tone), width=3)
    g = np.asarray(lum, float); y = np.linspace(0, 1, h)[:, None]; g = g * (0.55 + 0.45 * np.clip(y / 0.30, 0, 1)) * (1 + 0.14 * np.exp(-((y - 0.42) / 0.16) ** 2)); im = Image.merge("RGB", [Image.fromarray(np.clip(g, 0, 255).astype(np.uint8))] * 3); aa = np.asarray(al).copy(); aa[:, :24] = 0; aa[:, -24:] = 0; aa[-16:] = 0; al = Image.fromarray(aa); im.putalpha(al); out.paste(im.resize((W, H), Image.LANCZOS), (W * tile, 0))
a = np.asarray(out).copy(); rgb = a[..., :3].astype(float); k = a[..., 3] > 30      # colour runs on past the edge, so no dark fringe
for _ in range(24):
    for ax, st in ((0, 1), (1, 1), (1, -1)): r = np.roll(k, st, ax) & ~k; rgb[r] = np.roll(rgb, st, ax)[r]; k |= r
a[..., :3] = rgb; Image.fromarray(a).save(sys.argv[1])
b = Image.new("RGB", out.size, (70, 80, 110)); b.paste(out, (0, 0), out); b.save("cmp.png")
