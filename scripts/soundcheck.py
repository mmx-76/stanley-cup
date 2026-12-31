# Measures every sound the self-test saved: is anything silent, clipped or far too loud?
import sys, glob, os
import numpy as np
d = sys.argv[1]; bad = 0
for f in sorted(glob.glob(os.path.join(d, "*.raw"))):
    n = os.path.basename(f)[:-4]; a = np.fromfile(f, "<i2").astype(float) / 32768
    tune = n.startswith("tune_"); m = a.reshape(-1, 2).mean(1) if tune else a; rate = 32000 if tune else 44100
    if not len(m): print("EMPTY", n); bad += 1; continue
    w = max(1, rate // 20); k = len(m) // w; loud = np.sqrt((m[:k * w].reshape(k, w) ** 2).mean(1)).max() if k else np.sqrt((m ** 2).mean())
    clip = (abs(a) > 0.985).mean(); dc = m.mean(); sp = abs(np.fft.rfft(m[:rate * 4])); fr = np.fft.rfftfreq(min(len(m), rate * 4), 1 / rate); mid = (sp * fr).sum() / (sp.sum() + 1e-9)
    say = []
    if loud < 0.04: say.append("TOO QUIET")
    if clip > 0.01: say.append("CLIPPED")
    if abs(dc) > 0.03: say.append("OFFSET")
    bad += len(say)
    if say or tune or "-v" in sys.argv: print(f"{n:28} {len(m) / rate:5.1f} s  loudest {loud:.2f}  peak {abs(a).max():.2f}  clipped {clip:.2%}  centre {mid:5.0f} Hz  {' '.join(say)}")
print("problems:", bad)
