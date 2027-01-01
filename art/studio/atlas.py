# Draws locks of hair once, in grey, for every fighter: eight locks side by side, roots at the top. Their colour comes from the model.
import numpy as np, cv2, os
L = os.path.dirname(os.path.abspath(__file__)); rng = np.random.default_rng(3); S = 2048; n = 8; W = S // n; col = np.full((S, S, 3), 0.42, np.float32); al = np.zeros((S, S), np.float32)
for k in range(n):
    thick = [52, 46, 40, 34, 28, 20, 13, 8][k]; x0 = k * W; c = np.zeros((S, W, 3), np.float32); a = np.zeros((S, W), np.float32); tips = [rng.uniform(0.3, 0.7) * W for _ in range(3 if k < 4 else 1)]
    for s in range(thick * 3):
        u = rng.random(); root = W * (0.07 + 0.86 * u); tip = tips[min(int(u * len(tips)), len(tips) - 1)]; pull = rng.uniform(0.35, 0.95) * (0.8 if k < 4 else 0.6); end = S * (1 - 0.34 * rng.random() ** 1.6); t = np.linspace(0, 1, 40); wob = W * 0.035 * np.sin(t * rng.uniform(2, 7) + rng.uniform(0, 6)) * t; x = root + (tip - root) * pull * t ** 1.5 + wob + rng.normal(0, W * 0.02) * t; y = t * end - 4
        g = 0.34 + 0.56 * rng.random() + 0.08 * (s / (thick * 3)); wd = rng.uniform(1.3, 3.0); m = np.zeros((S, W), np.float32); pts = np.stack([x, y], 1)
        for i in range(39): cv2.line(m, tuple(int(q * 8) for q in pts[i]), tuple(int(q * 8) for q in pts[i + 1]), 1.0, max(1, int(round(wd * (1 - 0.75 * t[i] ** 2)))), cv2.LINE_AA, 3)
        y0, y1 = 0, S; sh = np.linspace(0.72, 1.12, S)[:, None]; c = c * (1 - m[..., None]) + (g * sh * m)[..., None]; a = np.maximum(a, m)
    fill = a > 0.02; cc = c / np.maximum(a, 0.02)[..., None]; cc[~fill] = 0.5
    col[:, x0:x0 + W] = np.where(fill[..., None], np.clip(c + (1 - a[..., None]) * 0.5, 0, 1), 0.5); al[:, x0:x0 + W] = a
# Keep a gap between locks
for k in range(n): al[:, k * W:k * W + 5] = 0; al[:, (k + 1) * W - 5:(k + 1) * W] = 0
cv2.imwrite(L + "/hair_atlas.png", cv2.resize((np.dstack([col, al]) * 255).clip(0, 255).astype(np.uint8), (1024, 1024), interpolation=cv2.INTER_AREA)); print("coverage", [round(float(al[:, k * W:(k + 1) * W].mean()), 2) for k in range(n)])
