"""The announcer: takes the plain spoken words from scripts/announcer.ps1 and makes them deep, rough and large. Writes sounds/announcer_<word>.wav"""
import os, sys
import numpy as np
from scipy.io import wavfile
from scipy.signal import butter, sosfilt, resample_poly, fftconvolve
ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__))); RATE = 44100

def band(x, lo=None, hi=None, n=2):
    if lo: x = sosfilt(butter(n, lo, "high", fs=RATE, output="sos"), x)
    if hi: x = sosfilt(butter(n, hi, "low", fs=RATE, output="sos"), x)
    return x
def slower(x, k):  # lower and longer together, like a slowed tape: a bigger throat as well as a lower note
    return np.interp(np.arange(int(len(x) * k)) / k, np.arange(len(x)), x)
def fit(x, n): return np.pad(x, (0, max(0, n - len(x))))[:n]

def shout(x, k):
    x = resample_poly(x, 441, 160); on = np.where(np.abs(x) > 0.02 * np.abs(x).max())[0]; x = x[max(0, on[0] - 200):on[-1] + 1500]
    main = slower(x, k); under = slower(x, k * 1.26)[:int(len(main) * 1.12)]; n = int(RATE * 1.5); t = np.arange(n) / RATE
    y = fit(main, n) + 0.55 * band(fit(under, n), hi=900) + 0.28 * fit(np.r_[np.zeros(500), slower(x, k * 0.98)], n)
    y /= np.abs(y).max(); y = np.tanh(y * 3.2) * 0.8 + 0.2 * np.tanh(band(y, 1500) * 9)        # pushed hard, so it growls
    y = band(y, 55, 9000); y += 0.7 * band(y, 70, 210); y += 0.35 * band(y, 2200, 5200)
    rng = np.random.default_rng(3); m = RATE
    hall = band(rng.standard_normal(m), 180, 4200) * np.exp(-np.arange(m) / RATE * 5.0); hall[:int(RATE * 0.018)] = 0; hall /= np.sqrt((hall ** 2).sum())
    y = y + 0.30 * fftconvolve(y, hall)[:n]
    boom = np.sin(2 * np.pi * (46 * t + 30 * (1 - np.exp(-t * 16)) / 16)) * np.exp(-t * 7) * 0.45
    y = y / np.abs(y).max() * 0.92 + boom; y *= np.clip((1.5 - t) / 0.25, 0, 1)
    return y / np.abs(y).max() * 0.93

if __name__ == "__main__":
    src = sys.argv[1] if len(sys.argv) > 1 else os.path.join(ROOT, "build", "voice"); os.makedirs(os.path.join(ROOT, "sounds"), exist_ok=True); every = []
    for w, k in (("3", 1.36), ("2", 1.58), ("1", 1.58), ("go", 1.42)):
        r, x = wavfile.read(os.path.join(src, w + ".wav")); y = shout(x / 32768.0, k); every.append(y[:RATE])
        wavfile.write(os.path.join(ROOT, "sounds", f"announcer_{w}.wav"), RATE, (y * 32767).astype(np.int16)); s = np.where(np.abs(y) > 0.1)[0]; print(w, round(s[-1] / RATE, 2), "s")
    wavfile.write(os.path.join(ROOT, "build", "voice", "countdown.wav"), RATE, (np.concatenate(every + [np.zeros(RATE // 2)]) * 32767).astype(np.int16))
