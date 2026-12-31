using Godot;
using StanleyCup.Core;

namespace StanleyCup;

/// Every sound is generated here when the game starts. Nothing is sampled or downloaded.
public sealed partial class Sfx : Node
{
    const int Rate = 44100;
    readonly Dictionary<string, AudioStreamWav> bank = [];
    readonly List<AudioStreamPlayer> players = [];
    readonly Random rng = new(3);
    int next;
    public float Volume = 0.8f;
    public bool HasMusic => true;

    public override void _Ready()
    {
        for (int i = 0; i < 20; i++) { var p = new AudioStreamPlayer(); AddChild(p); players.Add(p); }
        var n = new Random(11);
        float Noise() => (float)n.NextDouble() * 2 - 1;

        bank["swing"] = Make(0.16f, () => { float lp = 0, bp = 0; return t => { float c = 0.08f + 0.28f * MathF.Sin(MathF.PI * MathF.Min(1, t / 0.13f)); lp += c * (Noise() - lp); bp += 0.05f * (lp - bp); return (lp - bp) * 1.3f * MathF.Sin(MathF.PI * MathF.Min(1, t / 0.16f)); }; });
        bank["swing_big"] = Make(0.3f, () => { float lp = 0, bp = 0; return t => { float c = 0.05f + 0.2f * MathF.Sin(MathF.PI * MathF.Min(1, t / 0.24f)); lp += c * (Noise() - lp); bp += 0.03f * (lp - bp); return (lp - bp) * 2.2f * MathF.Sin(MathF.PI * MathF.Min(1, t / 0.3f)); }; });
        bank["hit_light"] = Hit(0.13f, 260, 0.5f);
        bank["hit_mid"] = Hit(0.24f, 170, 0.8f);
        bank["hit_heavy"] = Hit(0.5f, 105, 1.15f);
        bank["ko"] = Make(1.7f, () =>
        {
            float lp = 0, ph = 0, ph2 = 0;
            return t =>
            {
                lp += (0.35f * MathF.Exp(-t * 3) + 0.02f) * (Noise() - lp);
                ph += (150 * MathF.Exp(-t * 5) + 34) / Rate; ph2 += (900 * MathF.Exp(-t * 2.2f) + 120) / Rate;
                return MathF.Tanh((lp * 2.4f * MathF.Exp(-t * 2.4f) + MathF.Sin(ph * MathF.Tau) * 1.3f * MathF.Exp(-t * 2) + MathF.Sin(ph2 * MathF.Tau) * 0.28f * MathF.Exp(-t * 3)) * 1.7f) * 0.95f;
            };
        });
        // A crack of lightning with a roll of thunder after it. The winning one is lower and longer
        foreach (var (id, low, roll) in new[] { ("thunder", 1f, 1.5f), ("thunder_win", 0.72f, 2.3f) })
            bank[id] = Make(roll, () =>
            {
                float lp = 0, rum = 0, ph = 0;
                return t =>
                {
                    float x = Noise(); lp += (0.12f + 0.6f * MathF.Exp(-t * 26)) * low * (x - lp); rum += 0.018f * low * (x - rum); ph += low * (58 + 90 * MathF.Exp(-t * 9)) / Rate;
                    float crack = lp * 1.5f * MathF.Exp(-t * 11), roar = rum * 7 * MathF.Min(1, t * 9) * MathF.Exp(-t * 2.1f / roll) * (0.75f + 0.25f * MathF.Sin(t * 23) * MathF.Sin(t * 9.1f));
                    return MathF.Tanh(crack + roar + MathF.Sin(ph * MathF.Tau) * 0.8f * MathF.Exp(-t * 5)) * 0.85f * MathF.Min(1, (roll - t) * 8);
                };
            });
        bank["jump"] = Tone(0.13f, t => 260 + 1500 * t, 0.28f, 14);
        bank["djump"] = Tone(0.16f, t => 420 + 2300 * t, 0.28f, 12);
        bank["land"] = Make(0.09f, () => { float lp = 0; return t => { lp += 0.09f * (Noise() - lp); return lp * 1.6f * MathF.Exp(-t * 40); }; });
        bank["dash"] = Make(0.12f, () => { float lp = 0; return t => { lp += 0.2f * (Noise() - lp); return lp * 0.5f * MathF.Exp(-t * 26); }; });
        bank["dazzle"] = Make(0.7f, () => t => { float s = 0; for (int i = 0; i < 6; i++) { float q = t - i * 0.05f; if (q > 0) s += MathF.Sin(MathF.Tau * (1568 * MathF.Pow(1.189f, i)) * q) * MathF.Exp(-q * 9) * 0.16f; } return s; });
        bank["horn"] = Make(0.55f, () => { float ph = 0; return t => { ph += (168 + 34 * MathF.Min(1, t * 9) + 5 * MathF.Sin(t * 36)) / Rate; float s = 0; for (int h = 1; h < 7; h++) s += MathF.Sin(ph * MathF.Tau * h) / h * (h % 2 == 1 ? 1 : 0.6f); return s * 0.36f * MathF.Min(1, t * 30) * MathF.Min(1, (0.55f - t) * 12); }; });
        bank["rope"] = Make(0.3f, () => { float lp = 0; return t => { lp += (0.1f + 0.2f * MathF.Abs(MathF.Sin(t * 32))) * (Noise() - lp); return lp * 0.75f * MathF.Exp(-t * 6); }; });
        bank["snare"] = Tone(0.12f, t => 900 - 4500 * t, 0.3f, 18);
        bank["boing"] = Tone(0.35f, t => 300 + 120 * MathF.Sin(t * 60), 0.34f, 7);
        bank["tech"] = Tone(0.18f, t => t < 0.06f ? 900 : 1350, 0.26f, 10);
        bank["ready"] = Tone(0.2f, t => 1100, 0.18f, 14);
        bank["back"] = Make(0.5f, () => t => { float s = 0; float[] f = [523, 659, 784]; for (int i = 0; i < 3; i++) { float q = t - i * 0.08f; if (q > 0) s += MathF.Sin(MathF.Tau * f[i] * q) * MathF.Exp(-q * 8) * 0.22f; } return s; });
        // Picking a fighter: a rush of air, a slam, and a bright chord hanging over it
        bank["pick"] = Make(1.3f, () => { float lp = 0, ph = 0; return t => { lp += (0.04f + 0.4f * MathF.Exp(-MathF.Pow((t - 0.20f) * 11, 2))) * (Noise() - lp); float q = t - 0.24f, s = lp * (t < 0.26f ? 1.1f * t / 0.26f : 1.1f * MathF.Exp(-q * 9)); if (q > 0) { ph += (46 + 150 * MathF.Exp(-q * 18)) / Rate; s += 1.1f * MathF.Sin(ph * MathF.Tau) * MathF.Exp(-q * 7); foreach (var f in new[] { 294f, 440, 587, 880 }) s += 0.10f * (MathF.Sin(MathF.Tau * f * q) + 0.4f * MathF.Sin(MathF.Tau * f * 2.003f * q)) * MathF.Exp(-q * 3.2f); } return MathF.Tanh(s * 1.4f) * 0.8f; }; });
        bank["eat"] = Make(0.5f, () => { float lp = 0; return t => { lp += 0.25f * (Noise() - lp); float b = t % 0.16f; return lp * 1.3f * MathF.Exp(-b * 38) + (t > 0.3f ? 0.2f * MathF.Sin(MathF.Tau * (700 + 900 * (t - 0.3f)) * t) * MathF.Exp(-(t - 0.3f) * 14) : 0); }; });
        bank["burst"] = Make(0.7f, () => { float lp = 0, ph = 0; return t => { lp += (0.5f * MathF.Exp(-t * 9) + 0.02f) * (Noise() - lp); ph += (40 + 130 * MathF.Exp(-t * 16)) / Rate; return MathF.Tanh((lp * 2 * MathF.Exp(-t * 6) + MathF.Sin(ph * MathF.Tau) * MathF.Exp(-t * 7)) * 1.5f) * 0.85f; }; });
        bank["spring"] = Tone(0.45f, t => 180 + 900 * t + 70 * MathF.Sin(t * 95), 0.36f, 6);
        bank["pop"] = Make(0.12f, () => { float lp = 0; return t => { lp += 0.7f * (Noise() - lp); return (lp + MathF.Sin(MathF.Tau * (900 - 4000 * t) * t)) * 0.6f * MathF.Exp(-t * 50); }; });
        bank["drop"] = Make(0.4f, () => t => 0.16f * (MathF.Sin(MathF.Tau * 988 * t) * MathF.Exp(-t * 9) + (t > 0.09f ? MathF.Sin(MathF.Tau * 1319 * t) * MathF.Exp(-(t - 0.09f) * 9) : 0)));
        bank["rumble"] = Make(2.2f, () => { float lp = 0, l2 = 0; return t => { lp += 0.012f * (Noise() - lp); l2 += 0.05f * (lp - l2); return MathF.Tanh(l2 * 24 * MathF.Min(1, t)) * 0.8f; }; });
        bank["roar"] = Make(2.0f, () => { float lp = 0; return t => { lp += 0.09f * (Noise() - lp); return lp * 1.7f * MathF.Sin(MathF.PI * MathF.Min(1, t / 2)); }; });
        bank["bell"] = Make(2.0f, () => t => { float s = 0; for (int k = 0; k < 4; k++) { float q = t - k * 0.45f; if (q > 0) foreach (var (r, a) in new[] { (1f, 0.3f), (2.76f, 0.16f), (5.4f, 0.07f) }) s += MathF.Sin(MathF.Tau * 622 * r * q) * a * MathF.Exp(-q * 5 * r); } return s; });
        bank["roll"] = Make(1.8f, () => { float lp = 0; return t => { lp += 0.03f * (Noise() - lp); return lp * 4 * (0.6f + 0.4f * MathF.Sin(t * 30)) * MathF.Sin(MathF.PI * MathF.Min(1, t / 1.8f)); }; });
        bank["alarm"] = Make(1.9f, () => t => (t % 0.4f < 0.2f ? 0.2f : 0) * MathF.Tanh(3 * MathF.Sin(MathF.Tau * 740 * t)) * 0.7f);
        bank["creak"] = Make(1.6f, () => { float ph = 0; return t => { ph += (90 + 40 * MathF.Sin(t * 5)) / Rate; float s = ph % 1; return (s < 0.08f ? 0.5f : 0) * MathF.Sin(MathF.Tau * 1900 * t) * MathF.Sin(MathF.PI * MathF.Min(1, t / 1.6f)); }; });
    }

    static AudioStreamWav Make(float len, Func<Func<float, float>> build) => new() { Format = AudioStreamWav.FormatEnum.Format16Bits, MixRate = Rate, Data = Bytes(len, build) };

    static byte[] Bytes(float len, Func<Func<float, float>> build)
    {
        var f = build();
        int n = (int)(len * Rate);
        var data = new byte[n * 2]; float was = 0, y = 0;
        for (int i = 0; i < n; i++)
        {
            // Keeps the wave centred, which avoids clicks
            float x = f(i / (float)Rate); y = x - was + 0.996f * y; was = x;
            float edge = MathF.Min(1, (n - i) / 200f);
            short v = (short)(Math.Clamp(y * edge, -1, 1) * 32000);
            data[i * 2] = (byte)v; data[i * 2 + 1] = (byte)(v >> 8);
        }
        return data;
    }

    static AudioStreamWav Tone(float len, Func<float, float> freq, float vol, float decay) => Make(len, () => { float ph = 0; return t => { ph += freq(t) / Rate; float s = MathF.Sin(ph * MathF.Tau); return (s + 0.25f * MathF.Sin(ph * MathF.Tau * 2)) * vol * MathF.Exp(-t * decay); }; });

    AudioStreamWav Hit(float len, float f0, float power) => Make(len, () =>
    {
        float lp = 0, ph = 0; var n = new Random(5);
        return t =>
        {
            lp += (0.55f * MathF.Exp(-t * 26) + 0.05f) * ((float)n.NextDouble() * 2 - 1 - lp);
            ph += f0 * (0.45f + 1.4f * MathF.Exp(-t * 32)) / Rate;
            return MathF.Tanh((lp * 1.7f * MathF.Exp(-t * 20 / power) + MathF.Sin(ph * MathF.Tau) * MathF.Exp(-t * 11 / power)) * 1.6f * power) * 0.85f;
        };
    });

    public void Play(string id, float db = 0, float vary = 0.06f)
    {
        if (Volume <= 0 || !bank.TryGetValue(id, out var s)) return;
        var p = players[next++ % players.Count];
        p.Stream = s; p.VolumeDb = db + Mathf.LinearToDb(Volume);
        p.PitchScale = 1 + ((float)rng.NextDouble() * 2 - 1) * vary;
        p.Play();
    }

    public void OnEvents(World w)
    {
        foreach (var e in w.Events)
            switch (e.Type)
            {
                case Ev.Hit:
                    Play(e.Value < 5 ? "hit_light" : e.Value < 13 ? "hit_mid" : "hit_heavy", e.Value < 5 ? -5 : e.Value < 13 ? -2 : 2);
                    if (e.Value >= 7 && rng.Next(3) > 0) Say(w, e.Fighter, rng.Next(2) == 0 ? "ow1" : "ow2", -7);
                    break;
                case Ev.Swing: Swing(w, e); break;
                case Ev.Jump: Play("jump", -11); break;
                case Ev.DoubleJump: Play("djump", -11); break;
                case Ev.Land: Play("land", e.Value > 9 ? -3 : -9); break;
                case Ev.Dash: Play("dash", -10); break;
                case Ev.Trip: Play("boing", -4); break;
                case Ev.Stun: Play("boing", -8); break;
                case Ev.Tech: Play("tech", -5); break;
                case Ev.Bonk: Play("hit_mid", -7); break;
                case Ev.Tether: Play("rope", -2); break;
                case Ev.ChargeFull: Play("ready", -5, 0); break;
                case Ev.Ko: Play("ko", 4, 0.02f); Say(w, e.Fighter, "yell", -5); Play("cheer", -9); break;
                case Ev.Respawn: Play("back", -8, 0); break;
                case Ev.Item: Play(e.Text switch { "eat" => "eat", "burst" => "burst", "bounce" => "spring", "pop" => "pop", "throw" => "swing", "drop" => "drop", _ => "tech" }, e.Text is "burst" ? 0 : -7); break;
                case Ev.Hazard: Play(e.Text switch { "avalanche" => e.Value == 0 ? "rumble" : "roar", "cheese" => e.Value == 0 ? "bell" : "roll", _ => e.Value == 0 ? "alarm" : "creak" }, -2, 0); break;
            }
    }
}
