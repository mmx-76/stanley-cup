namespace StanleyCup;

/// The big instruments for dramatic tunes: string and brass sections, a choir, drums and a hall for them to play in. All made by code.
public static class Orchestra
{
    const int Rate = Music.Rate;
    const float T = MathF.Tau;

    /// Seconds a note rings on after it ends, or null if this is not one of these instruments.
    public static float? Tail(string inst) => inst switch { "strings" => 0.25f, "choir" => 0.4f, "horns" => 0.18f, "low" => 0.2f, "stab" => 0.12f, _ => null };

    /// A saw wave with its sharp corner rounded off, which keeps high notes clean.
    static float Saw(ref float p, float step)
    {
        p += step; if (p >= 1) p -= 1;
        float v = 2 * p - 1;
        if (p < step) { float t = p / step; v -= t + t - t * t - 1; } else if (p > 1 - step) { float t = (p - 1) / step; v -= t * t + t + t + 1; }
        return v;
    }

    /// Several players on one note, each slightly out of tune and time with the others.
    public static Func<float, float> Voice(string inst, float f, float len, int seed, float soft = 0)
    {
        var rng = new Random(seed); int n = inst switch { "stab" => 3, "horns" => 3, "low" => 2, _ => 4 };
        var ph = new float[n]; var off = new float[n]; var vib = new float[n]; var rate = new float[n];
        float cents = inst switch { "horns" => 5, "low" => 5, "choir" => 13, _ => 9 };
        for (int i = 0; i < n; i++) { ph[i] = (float)rng.NextDouble(); off[i] = MathF.Pow(2, cents * ((float)rng.NextDouble() * 2 - 1) / 1200); vib[i] = (float)rng.NextDouble() * 6; rate[i] = 4.8f + (float)rng.NextDouble(); }
        float shake = inst switch { "strings" => 0.0045f, "choir" => 0.007f, "horns" => 0.002f, _ => 0 };
        float Players(float t) { float v = 0; for (int i = 0; i < n; i++) v += Saw(ref ph[i], f * off[i] * (1 + shake * MathF.Min(1, t * 2.5f) * MathF.Sin(t * rate[i] * T + vib[i])) / Rate); return v / MathF.Sqrt(n); }
        float l1 = 0, l2 = 0;
        float Low(float x, float c) { c *= 1 - 0.55f * soft; float k = 1 - MathF.Exp(-T * MathF.Min(c, 14000) / Rate); l1 += k * (x - l1); return l2 += k * (l1 - l2); }
        float Env(float t, float attack, float release) => MathF.Min(1, t / attack) * (t < len ? 1 : MathF.Max(0, 1 - (t - len) / release));
        switch (inst)
        {
            // Short, digging bow strokes
            case "stab": { float hiss = 0; return t => { hiss += 0.3f * ((float)rng.NextDouble() * 2 - 1 - hiss); return (Low(Players(t), 900 + 3400 * MathF.Exp(-t * 16)) * 1.15f + hiss * 0.5f * (1 - soft) * MathF.Exp(-t * 90)) * MathF.Min(1, t * (260 - 200 * soft)) * MathF.Exp(-t * (9.5f - 3 * soft)); }; }
            case "horns": return t => { float blow = MathF.Min(1, t * 9); float x = Low(Players(t), MathF.Min(6500, f * (2.0f + 7.5f * blow * (0.62f + 0.38f * MathF.Exp(-t * 2.2f))))); return MathF.Tanh(x * (1.5f - 0.7f * soft)) * (0.72f + 0.3f * soft) * Env(t, 0.045f + 0.03f * soft, 0.17f); };
            case "low": { float sub = 0; return t => { sub += f / Rate; return MathF.Tanh(Low(Players(t), 240 + 900 * MathF.Min(1, t * 7) * (0.5f + 0.5f * MathF.Exp(-t * 1.6f))) * 1.3f + 0.55f * MathF.Sin(T * sub)) * 0.75f * Env(t, 0.03f, 0.18f); }; }
            case "choir":
            {
                // Three peaks that make an open "ah"
                float[] at = [660, 1120, 2700], wide = [7, 9, 11], loud = [1, 0.62f, 0.26f]; var lo = new float[3]; var band = new float[3]; float air = 0;
                return t =>
                {
                    air += 0.4f * ((float)rng.NextDouble() * 2 - 1 - air);
                    float x = Players(t) + air * 0.18f, v = x * 0.05f;
                    for (int i = 0; i < 3; i++) { float k = 2 * MathF.Sin(MathF.PI * at[i] / Rate); lo[i] += k * band[i]; band[i] += k * (x - lo[i] - band[i] * (1.6f / MathF.Sqrt(wide[i]))); v += band[i] * loud[i]; }
                    return v * 0.62f * Env(t, 0.16f, 0.38f);
                };
            }
            default: return t => Low(Players(t), MathF.Min(6500, 1300 + f * 3.2f)) * 0.8f * Env(t, 0.09f, 0.24f);
        }
    }

    /// B huge drum, T war drum, o small war drum, S marching snare, X crash cymbal, W a cymbal swelling through the whole bar.
    public static (Func<float, float> f, float sec)? Drum(char c, int seed, float bar)
    {
        var n = new Random(seed * 13 + c); float N() => (float)n.NextDouble() * 2 - 1; float ph = 0, a = 0, b = 0; float loose = 1 + 0.02f * N(), hard = 0.94f + 0.06f * N();
        Func<float, float> Skin(float low, float drop, float fast, float ring, float slap) => t =>
        {
            ph += loose * (low + drop * MathF.Exp(-t * fast)) / Rate; a += 0.22f * (N() - a);
            return MathF.Tanh((MathF.Sin(T * ph) * MathF.Exp(-t * ring) + 0.35f * MathF.Sin(T * ph * 1.59f) * MathF.Exp(-t * ring * 2.4f) + a * slap * MathF.Exp(-t * 55)) * 1.5f) * hard * MathF.Min(1, t * 1500);
        };
        // Cymbals: noise with the bottom taken out and a few clashing metal tones
        float Metal(float t) { float x = N(); a += 0.55f * (x - a); b += 0.25f * (x - b); float tone = 0; foreach (float h in Clash) tone += MathF.Sign(MathF.Sin(T * h * t)); return (x - b) * 0.7f + (a - b) * 0.3f + tone * 0.035f; }
        return c switch
        {
            'B' => (Skin(38, 62, 16, 2.6f, 1.1f), 1.5f),
            'T' => (Skin(68, 70, 24, 6, 1.6f), 0.7f),
            'o' => (t => Skin2(t), 0.4f),
            'S' => (t => { a += 0.6f * (N() - a); return (a * 1.1f * MathF.Exp(-t * 17) + 0.45f * MathF.Sin(T * 205 * t) * MathF.Exp(-t * 28)) * 0.8f * hard; }, 0.32f),
            'X' => (t => Metal(t) * 0.55f * (0.35f * MathF.Exp(-t * 9) + 0.65f * MathF.Exp(-t * 1.7f)) * MathF.Min(1, t * 700), 2.6f),
            'W' => (t => { float k = MathF.Min(1, t / bar); return Metal(t) * 0.5f * k * k * k; }, bar),
            _ => null,
        };
        float Skin2(float t) { ph += loose * (118 + 80 * MathF.Exp(-t * 30)) / Rate; a += 0.4f * (N() - a); return MathF.Tanh((MathF.Sin(T * ph) * MathF.Exp(-t * 12) + a * 1.2f * MathF.Exp(-t * 70)) * 1.3f) * 0.8f * hard; }
    }
    static readonly float[] Clash = [3187, 4211, 5393, 6829];

    /// A concert hall. The tune is run through it twice, so the end of the loop still rings when it starts again.
    public static void Hall(float[] l, float[] r, float amount)
    {
        int size = l.Length; float[] outL = new float[size], outR = new float[size];
        void Side(float[] into, int spread)
        {
            int[] comb = [1237, 1361, 1483, 1583, 1693, 1787, 1879, 1951], all = [403, 320, 247, 163];
            var c = comb.Select(n => new float[n + spread]).ToArray(); var ci = new int[8]; var damp = new float[8]; var p = all.Select(n => new float[n + spread]).ToArray(); var pi = new int[4];
            const int wait = Rate / 40; float cut = 0;
            for (int pass = 0; pass < 2; pass++) for (int i = 0; i < size; i++)
            {
                int k = i - wait; if (k < 0) k += size;
                float x = (l[k] + r[k]) * 0.5f; cut += 0.025f * (x - cut); x -= cut;      // keep the deep drums out, or the hall turns to mud
                float v = 0;
                for (int j = 0; j < 8; j++) { var buf = c[j]; float o = buf[ci[j]]; damp[j] += 0.62f * (o - damp[j]); buf[ci[j]] = x + damp[j] * 0.875f; if (++ci[j] == buf.Length) ci[j] = 0; v += o; }
                for (int j = 0; j < 4; j++) { var buf = p[j]; float o = buf[pi[j]]; buf[pi[j]] = v + o * 0.5f; if (++pi[j] == buf.Length) pi[j] = 0; v = o - v; }
                into[i] = v;
            }
        }
        Side(outL, 0); Side(outR, 17);
        for (int i = 0; i < size; i++) { l[i] += outL[i] * amount * 0.05f; r[i] += outR[i] * amount * 0.05f; }
    }
}
