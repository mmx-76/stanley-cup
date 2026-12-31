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
    public bool HasMusic => false;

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
        bank["grunt1"] = Grunt(0.17f, 150, 118, 650, 1100); bank["grunt2"] = Grunt(0.2f, 170, 105, 480, 900); bank["grunt3"] = Grunt(0.15f, 135, 128, 720, 1250);
        bank["ow1"] = Grunt(0.3f, 230, 120, 780, 1150); bank["ow2"] = Grunt(0.26f, 200, 135, 560, 950);
        bank["yell"] = Grunt(0.7f, 300, 130, 820, 1300);
    }

    static AudioStreamWav Make(float len, Func<Func<float, float>> build)
    {
        var f = build();
        int n = (int)(len * Rate);
        var data = new byte[n * 2];
        for (int i = 0; i < n; i++)
        {
            float edge = MathF.Min(1, (n - i) / 200f);
            short v = (short)(Math.Clamp(f(i / (float)Rate) * edge, -1, 1) * 32000);
            data[i * 2] = (byte)v; data[i * 2 + 1] = (byte)(v >> 8);
        }
        return new AudioStreamWav { Format = AudioStreamWav.FormatEnum.Format16Bits, MixRate = Rate, Data = data };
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

    static AudioStreamWav Grunt(float len, float f0, float f1, float a, float b) => Make(len, () =>
    {
        // A buzzy throat tone through two vowel resonances
        float ph = 0; float x1 = 0, x2 = 0, y1 = 0, y2 = 0; var n = new Random(9);
        float Res(float x, float f, ref float p, ref float q) { float r = 0.965f; float o = x * 0.07f + 2 * r * MathF.Cos(MathF.Tau * f / Rate) * p - r * r * q; q = p; p = o; return o; }
        return t =>
        {
            float u = t / len; ph += Mathf.Lerp(f0, f1, u) / Rate; ph -= MathF.Floor(ph);
            float src = (1 - 2 * ph) * 0.8f + ((float)n.NextDouble() * 2 - 1) * 0.16f;
            float s = Res(src, a, ref x1, ref x2) + 0.7f * Res(src, b, ref y1, ref y2);
            return MathF.Tanh(s * 0.9f) * 0.62f * MathF.Min(1, t * 70) * MathF.Pow(1 - u, 0.8f);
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
                    if (e.Value >= 7 && rng.Next(3) > 0) Play(rng.Next(2) == 0 ? "ow1" : "ow2", -7);
                    break;
                case Ev.Swing:
                    if (e.Text == "special_neutral") Play("dazzle", -3, 0);
                    else if (e.Text == "special_side") Play("horn", -4, 0.02f);
                    else if (e.Text == "special_up") Play("rope", -3);
                    else if (e.Text == "special_down") Play("snare", -5);
                    else
                    {
                        bool big = e.Text.StartsWith("smash");
                        Play(big ? "swing_big" : "swing", big ? 0 : -5);
                        if (big || (!e.Text.StartsWith("jab") && rng.Next(2) == 0)) Play("grunt" + (1 + rng.Next(3)), big ? -5 : -10);
                    }
                    break;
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
                case Ev.Ko: Play("ko", 4, 0.02f); Play("yell", -6); break;
                case Ev.Respawn: Play("back", -8, 0); break;
            }
    }
}
