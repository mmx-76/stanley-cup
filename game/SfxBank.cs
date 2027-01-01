using Godot;
using StanleyCup.Core;

namespace StanleyCup;

public sealed class VoiceDef
{
    public string Kind { get; set; } = "human";
    public float Pitch { get; set; } = 130;
    public float[] Vowel { get; set; } = [600, 1100];
    public Dictionary<string, string> Moves { get; set; } = [];
}

/// The sounds of single moves, and each fighter's own voice.
public sealed partial class Sfx
{
    Dictionary<string, VoiceDef> voices = [];
    public Dictionary<string, AudioStreamWav> Bank => bank;

    static Func<float> Hiss(int seed) { var n = new Random(seed); return () => (float)n.NextDouble() * 2 - 1; }
    static float Sin(float p) => MathF.Sin(MathF.Tau * p);
    /// Noise with a moving brightness. Good for air, spray, snow and steam.
    static Func<Func<float, float>> Air(int seed, Func<float, float> bright, Func<float, float> loud, float thin = 0) => () => { var n = Hiss(seed); float lp = 0, l2 = 0; return t => { lp += bright(t) * (n() - lp); l2 += 0.03f * (lp - l2); return (lp - l2 * thin) * loud(t); }; };
    static Func<Func<float, float>> Glide(Func<float, float> freq, Func<float, float> loud, float buzz = 0) => () => { float p = 0; return t => { p += freq(t) / Rate; float s = Sin(p); return (s + buzz * MathF.Tanh(s * 4)) * loud(t); }; };
    /// An angry voice with no words: a raspy reed through an open mouth.
    static Func<Func<float, float>> Shouted(Func<float, float> freq, float length, Func<float, float>? flap = null) => Both(Reed(t => freq(t), t => 0.50f * Bump(t, length) * (flap?.Invoke(t) ?? 1)), Reed(t => freq(t) * 2.01f, t => 0.26f * Bump(t, length) * (0.7f + 0.3f * MathF.Sin(t * 410)) * (flap?.Invoke(t) ?? 1)));
    /// A buzzing reed with a little wobble: saxophones, horns and engines.
    static Func<Func<float, float>> Reed(Func<float, float> freq, Func<float, float> loud) => () => { float p = 0, lp = 0, l2 = 0; return t => { float f = freq(t); p += f * (1 + 0.006f * MathF.Sin(t * 34)) / Rate; float saw = 1 - 2 * (p - MathF.Floor(p)), k = Math.Clamp(f * 0.00036f + 0.03f, 0.03f, 0.4f); lp += k * (saw + 0.4f * MathF.Tanh(3 * Sin(p)) - lp); l2 += 0.5f * (lp - l2); return l2 * loud(t); }; };
    static float Bump(float t, float len) => MathF.Sin(MathF.PI * Math.Clamp(t / len, 0, 1));
    static Func<Func<float, float>> Both(Func<Func<float, float>> a, Func<Func<float, float>> b) => () => { var x = a(); var y = b(); return t => x(t) + y(t); };
    static Func<Func<float, float>> Clang(float f, float decay, float v = 0.3f) => () => t => (Sin(f * t) + 0.7f * Sin(f * 2.31f * t) * MathF.Exp(-t * 4) + 0.5f * Sin(f * 4.17f * t) * MathF.Exp(-t * 9)) * v * MathF.Exp(-t * decay);

    public void LoadVoices(string file)
    {
        voices = GameData.Read<Dictionary<string, VoiceDef>>(file);
        var make = new Dictionary<string, (float len, Func<Func<float, float>> f)>
        {
            ["whoosh"] = (0.4f, Air(1, t => 0.05f + 0.3f * Bump(t, 0.35f), t => 2.0f * Bump(t, 0.38f), 0.8f)),
            ["boing_low"] = (0.5f, Glide(t => 110 + 70 * MathF.Sin(t * 42) * MathF.Exp(-t * 4) + 60 * t, t => 0.6f * MathF.Exp(-t * 6), 0.3f)),
            ["barrel"] = (0.8f, Air(2, t => 0.05f, t => 3.4f * (0.4f + 0.6f * MathF.Abs(MathF.Sin(t * 26))) * Bump(t, 0.8f))),
            ["fizz"] = (0.8f, Air(3, t => 0.8f, t => 0.42f * Bump(t, 0.8f) * (0.7f + 0.3f * MathF.Sin(t * 130)), 1)),
            ["slide_down"] = (0.4f, Glide(t => 900 - 1700 * t, t => 0.3f * Bump(t, 0.4f))),
            ["thunder"] = (1.5f, Both(Air(31, t => 0.85f * MathF.Exp(-t * 14) + 0.035f, t => 1.5f * MathF.Exp(-t * 16) + 1.7f * MathF.Exp(-t * 3.2f) * (0.7f + 0.3f * MathF.Sin(t * 47))), Glide(t => 38 + 60 * MathF.Exp(-t * 12), t => 0.55f * MathF.Exp(-t * 4)))),
            ["slam"] = (0.6f, Both(Glide(t => 40 + 110 * MathF.Exp(-t * 22), t => 0.95f * MathF.Exp(-t * 8)), Air(4, t => 0.3f * MathF.Exp(-t * 12) + 0.02f, t => 1.6f * MathF.Exp(-t * 9)))),
            ["spit"] = (0.3f, Air(5, t => t < 0.12f ? 0.1f : 0.6f, t => t < 0.12f ? 1.6f * MathF.Abs(MathF.Sin(t * 170)) : 0.9f * MathF.Exp(-(t - 0.12f) * 20))),
            ["cloth"] = (0.35f, Air(6, t => 0.18f, t => 1.3f * Bump(t, 0.3f) * (0.6f + 0.4f * MathF.Sin(t * 90)))),
            ["hiss"] = (0.5f, Air(7, t => 0.7f, t => 0.7f * MathF.Exp(-t * 5) * MathF.Min(1, t * 30), 1)),
            ["scratch"] = (0.45f, Air(8, t => 0.5f, t => 0.9f * MathF.Max(0, MathF.Sin(t * 60)) * Bump(t, 0.45f), 1)),
            ["spark"] = (0.5f, () => { var n = Hiss(9); float lv = 0; return t => { if (n() > 0.997f) lv = 1; lv *= 0.996f; return n() * lv * 0.7f * MathF.Exp(-t * 3) + 0.1f * MathF.Tanh(4 * Sin(100 * t)) * MathF.Exp(-t * 5); }; }),
            ["chain"] = (0.55f, () => { var n = Hiss(10); return t => { float b = t % 0.07f; return (Sin(1350 * t) + Sin(2210 * t) + n() * 0.4f) * 0.22f * MathF.Exp(-b * 70) * MathF.Exp(-t * 3); }; }),
            ["winch"] = (0.7f, Glide(t => 130 + 190 * t, t => 0.28f * Bump(t, 0.7f) * (t % 0.05f < 0.03f ? 1 : 0.5f), 1)),
            ["piston"] = (0.5f, Both(Clang(196, 9, 0.24f), Air(11, t => t < 0.1f ? 0.5f : 0.15f, t => 1.0f * MathF.Exp(-t * 12)))),
            ["hum"] = (0.7f, Glide(t => 62 + 40 * t, t => 0.4f * Bump(t, 0.7f) * (0.75f + 0.25f * MathF.Sin(t * 70)), 0.8f)),
            ["splat_shot"] = (0.22f, Both(Glide(t => 520 - 1500 * t, t => 0.5f * MathF.Exp(-t * 26)), Air(12, t => 0.25f, t => 1.1f * MathF.Exp(-t * 30)))),
            ["splat"] = (0.45f, Both(Air(13, t => 0.35f * MathF.Exp(-t * 8) + 0.03f, t => 2 * MathF.Exp(-t * 12)), Glide(t => 260 - 330 * t, t => 0.4f * MathF.Exp(-t * 12)))),
            ["spray"] = (0.7f, Air(14, t => 0.55f, t => 0.75f * Bump(t, 0.7f), 1)),
            ["roller"] = (0.6f, Air(15, t => 0.1f, t => 2 * Bump(t, 0.6f) * (0.6f + 0.4f * MathF.Sin(t * 55)))),
            // Zogggy: a pop-gun of a rifle, and everything you can do with a can
            ["rifle"] = (0.7f, Both(Air(71, t => 0.75f * MathF.Exp(-t * 9) + 0.06f, t => 1.5f * MathF.Exp(-t * 13) + 0.35f * MathF.Exp(-t * 5)), Glide(t => 190 * MathF.Exp(-t * 16) + 48, t => 0.75f * MathF.Exp(-t * 11)))),
            ["pop"] = (0.25f, Both(Glide(t => 260 + 1500 * t, t => 0.55f * MathF.Exp(-t * 26)), Air(72, t => 0.6f, t => 0.5f * MathF.Exp(-t * 60)))),
            ["can"] = (0.45f, Both(Air(73, t => 0.85f, t => 0.8f * MathF.Exp(-t * 34) + 0.24f * Bump(t - 0.05f, 0.35f)), Glide(t => 1450 - 900 * t, t => 0.22f * MathF.Exp(-t * 26)))),
            ["beer_spit"] = (0.95f, Both(Glide(t => t < 0.24f ? 190 + 150 * MathF.Abs(MathF.Sin(t * 26)) : 0, t => t < 0.24f ? 0.35f * MathF.Abs(MathF.Sin(t * 26)) : 0), Air(74, t => 0.7f, t => t < 0.25f ? 0 : 0.75f * MathF.Exp(-(t - 0.25f) * 3.2f) * (0.7f + 0.3f * MathF.Sin(t * 210))))),
            ["burp"] = (0.6f, () => { float p = 0, lp = 0; var n = Hiss(75); return t => { p += (88 + 34 * MathF.Sin(t * 9) + 16 * MathF.Sin(t * 61)) / Rate; float saw = 1 - 2 * (p - MathF.Floor(p)); lp += 0.13f * (saw + 0.3f * n() - lp); return lp * 1.1f * Bump(t, 0.6f); }; }),
            // Hannah: angry noises with no words in them. Dan: guns, engines and boots. Amelia: cutlery and chalk
            ["yell"] = (0.42f, Shouted(t => 330 + 190 * MathF.Sin(MathF.PI * MathF.Min(1, t / 0.36f)), 0.40f)), ["yell_short"] = (0.2f, Shouted(t => 420 - 420 * t, 0.18f)), ["yell_low"] = (0.44f, Shouted(t => 400 - 380 * t, 0.42f)), ["yell_up"] = (0.46f, Shouted(t => 300 + 900 * t * t / 0.46f, 0.44f)),
            ["blah"] = (0.6f, Shouted(t => 340 + 60 * MathF.Sin(t * 60), 0.58f, t => MathF.Max(0, MathF.Sin(t * 31)))), ["scream"] = (0.95f, Shouted(t => 520 + 420 * MathF.Min(1, t * 3) + 26 * MathF.Sin(t * 48), 0.92f)), ["megaphone"] = (0.5f, Both(Shouted(t => 360 + 130 * MathF.Sin(t * 8), 0.46f), Glide(t => 1900, t => t < 0.06f ? 0.16f : 0, 0.3f))),
            ["crunch"] = (0.3f, Both(Air(91, t => 0.35f, t => 1.5f * MathF.Exp(-t * 26)), Air(92, t => 0.6f, t => t > 0.07f ? 1.2f * MathF.Exp(-(t - 0.07f) * 24) : 0))),
            ["cannon"] = (0.95f, Both(Air(93, t => 0.5f * MathF.Exp(-t * 7) + 0.03f, t => 2.2f * MathF.Exp(-t * 6)), Glide(t => 120 * MathF.Exp(-t * 9) + 34, t => 1.1f * MathF.Exp(-t * 5)))), ["treads"] = (0.85f, Both(Reed(t => 52 + 20 * MathF.Min(1, t * 3), t => 0.75f * Bump(t, 0.85f)), Air(94, t => 0.3f, t => 1.0f * Bump(t, 0.85f) * (MathF.Sin(t * 120) > 0.4f ? 1 : 0.12f)))),
            ["punt"] = (0.3f, Both(Glide(t => 210 * MathF.Exp(-t * 16) + 70, t => 1.1f * MathF.Exp(-t * 14)), Air(95, t => 0.3f, t => 1.0f * MathF.Exp(-t * 40)))), ["ref"] = (0.55f, Glide(t => 2350 + 130 * MathF.Sin(t * 190), t => 0.26f * Bump(t, 0.5f), 0.2f)),
            ["fork"] = (0.45f, Both(Glide(t => 2640, t => 0.22f * MathF.Exp(-t * 13), 0.1f), Glide(t => 4130, t => 0.14f * MathF.Exp(-t * 18), 0.1f))), ["chomp"] = (0.26f, Both(Air(96, t => 0.5f, t => 1.4f * MathF.Exp(-t * 34)), Glide(t => 190 - 300 * t, t => 0.9f * MathF.Exp(-t * 24)))), ["slurp"] = (0.42f, Both(Glide(t => 300 + 1500 * t * t, t => 0.28f * Bump(t, 0.4f)), Air(97, t => 0.15f + 0.9f * t, t => 0.6f * Bump(t, 0.4f)))),
            ["chalking"] = (0.34f, Both(Air(98, t => 0.7f, t => 0.8f * Bump(t, 0.30f) * (0.5f + 0.5f * MathF.Sin(t * 95))), Glide(t => 1500, t => 0.25f * MathF.Exp(-t * 60)))), ["solved"] = (0.6f, Both(Glide(t => t < 0.09f ? 659 : t < 0.18f ? 831 : 988, t => 0.42f * Bump(t, 0.58f), 0.3f), Air(99, t => 0.7f, t => 0.5f * MathF.Exp(-t * 22)))), ["sums_up"] = (0.7f, Glide(t => 180 * MathF.Exp(t * 2.9f), t => 0.42f * Bump(t, 0.68f), 0.35f)),
            // Kieran: a wet brush, something low and unhappy, and a judge's hammer
            ["ink"] = (0.26f, Both(Air(101, t => 0.12f + 1.6f * t, t => 0.9f * Bump(t, 0.24f)), Glide(t => 240 + 500 * t, t => 0.20f * Bump(t, 0.24f)))), ["curse"] = (0.55f, Both(Reed(t => 74 + 30 * MathF.Sin(t * 21), t => 0.55f * Bump(t, 0.5f)), Glide(t => 620 * MathF.Exp(-t * 5), t => 0.45f * MathF.Exp(-t * 8), 0.5f))),
            ["curse_big"] = (0.9f, Both(Reed(t => 52 + 16 * MathF.Sin(t * 17), t => 0.85f * Bump(t, 0.85f)), Both(Glide(t => 900 * MathF.Exp(-t * 6) + 50, t => 0.8f * MathF.Exp(-t * 5)), Air(102, t => 0.25f, t => 1.1f * MathF.Exp(-t * 9))))), ["gavel"] = (0.35f, Both(Glide(t => 330 * MathF.Exp(-t * 8) + 90, t => 1.2f * MathF.Exp(-t * 22), 0.4f), Air(103, t => 0.5f, t => 1.3f * MathF.Exp(-t * 60)))),
            ["chamber"] = (1.2f, Both(Glide(t => 110 + 40 * t, t => 0.7f * Bump(t, 1.15f), 0.5f), Both(Glide(t => 1320, t => 0.20f * MathF.Exp(-t * 3)), Reed(t => 55, t => 0.5f * Bump(t, 1.1f))))),
            // Alex: a ball on a wooden floor, a deck and its wheels, a net, and something cold in the air
            ["dribble"] = (0.35f, Both(Glide(t => 92 + 120 * MathF.Exp(-t * 60), t => 1.2f * MathF.Exp(-t * 24)), Both(Glide(t => 860, t => 0.22f * MathF.Exp(-t * 30), 0.3f), Air(121, t => 0.35f, t => 0.7f * MathF.Exp(-t * 70))))), ["swish"] = (0.6f, Both(Air(122, t => 0.85f - 0.5f * t, t => 1.0f * Bump(t, 0.30f)), Glide(t => 620 - 400 * t, t => 0.18f * Bump(t, 0.5f)))),
            ["deck"] = (0.35f, Both(Glide(t => 410 * MathF.Exp(-t * 6), t => 0.9f * MathF.Exp(-t * 40), 0.4f), Air(123, t => 0.7f, t => 0.8f * MathF.Exp(-t * 46) + 0.5f * MathF.Exp(-MathF.Abs(t - 0.07f) * 90)))), ["deck_big"] = (0.55f, Both(Glide(t => 230 * MathF.Exp(-t * 7), t => 1.3f * MathF.Exp(-t * 20), 0.4f), Air(124, t => 0.55f, t => 1.1f * MathF.Exp(-t * 26)))),
            ["roll"] = (0.7f, Both(Air(125, t => 0.22f + 0.10f * MathF.Sin(t * 130), t => 0.95f * Bump(t, 0.7f)), Glide(t => 70 + 6 * MathF.Sin(t * 90), t => 0.35f * Bump(t, 0.7f)))), ["grind"] = (0.8f, Both(Air(126, t => 0.72f + 0.12f * MathF.Sin(t * 210), t => 0.75f * Bump(t, 0.8f)), Glide(t => 1240 + 60 * MathF.Sin(t * 70), t => 0.12f * Bump(t, 0.8f), 0.4f))),
            ["soul"] = (0.7f, Both(Glide(t => 330 + 170 * t + 9 * MathF.Sin(t * 36), t => 0.42f * Bump(t, 0.7f), 0.5f), Air(127, t => 0.35f + 0.25f * t, t => 0.38f * Bump(t, 0.7f)))), ["soul_big"] = (1.0f, Both(Both(Glide(t => 165 + 60 * t + 6 * MathF.Sin(t * 30), t => 0.55f * Bump(t, 1.0f), 0.5f), Glide(t => 248 + 90 * t, t => 0.35f * Bump(t, 1.0f), 0.3f)), Air(128, t => 0.3f + 0.4f * t, t => 0.7f * Bump(t, 0.6f)))),
            // Golf: a whippy swing and a crisp click, and a chop into sand
            ["tee_off"] = (0.6f, Both(Air(111, t => 0.25f + 2.2f * t, t => t < 0.16f ? 0.9f * Bump(t, 0.16f) : 0.35f * MathF.Exp(-(t - 0.16f) * 9)), Both(Glide(t => 1750, t => t < 0.10f ? 0 : 0.75f * MathF.Exp(-(t - 0.10f) * 46), 0.5f), Glide(t => 3900, t => t < 0.10f ? 0 : 0.30f * MathF.Exp(-(t - 0.10f) * 14))))),
            ["bunker"] = (0.5f, Both(Air(112, t => 0.5f * MathF.Exp(-t * 5) + 0.08f, t => 1.5f * Bump(t, 0.12f) + 0.8f * MathF.Exp(-t * 9)), Glide(t => 150 - 120 * t, t => 0.7f * MathF.Exp(-t * 22)))),
            // Marcus: a saxophone in every mood. Ethan: horns, engines and propellers
            ["sax"] = (0.55f, Reed(t => t < 0.14f ? 294 : t < 0.28f ? 349 : 440, t => 0.5f * Bump(t, 0.55f))), ["sax_low"] = (0.5f, Reed(t => 92 - 14 * t, t => 0.75f * MathF.Min(1, t * 40) * MathF.Exp(-t * 4))), ["sax_high"] = (0.5f, Reed(t => 620 + 260 * MathF.Min(1, t * 6), t => 0.42f * Bump(t, 0.5f))),
            ["sax_blast"] = (0.8f, Both(Reed(t => 196 * (t < 0.05f ? 0.8f + 4 * t : 1), t => 0.6f * MathF.Min(1, t * 50) * MathF.Exp(-t * 3)), Reed(t => 294, t => 0.35f * MathF.Exp(-t * 3)))), ["sax_toot"] = (0.18f, Reed(t => 520, t => 0.45f * Bump(t, 0.17f))),
            ["oompah"] = (0.62f, Both(Reed(t => t < 0.17f ? 98 : t < 0.33f ? 0 : 73, t => t < 0.15f || t is > 0.33f and < 0.48f ? 0.8f : 0), Both(Reed(t => 294, t => t is > 0.17f and < 0.28f or > 0.50f ? 0.28f : 0), Reed(t => 370, t => t is > 0.17f and < 0.28f or > 0.50f ? 0.28f : 0)))),
            ["cuckoo"] = (0.6f, Glide(t => t < 0.24f ? 784 : 622, t => 0.5f * (t < 0.24f ? Bump(t, 0.24f) : Bump(t - 0.26f, 0.32f)), 0.12f)),
            ["rally"] = (0.95f, Both(Both(Reed(t => 74 + 105 * MathF.Min(1, t * 2.6f) - (t is > 0.42f and < 0.50f ? 60 : 0), t => 0.7f * Bump(t, 0.95f) * (0.7f + 0.3f * MathF.Sin(t * 150))), Air(87, t => 0.16f, t => 0.8f * Bump(t, 0.9f))), Glide(t => 1020 + 70 * MathF.Sin(t * 41), t => t < 0.22f ? 0.16f * Bump(t, 0.22f) : 0, 0.7f))),
            ["honk"] = (0.26f, Both(Reed(t => 330, t => 0.5f * Bump(t, 0.24f)), Reed(t => 415, t => 0.4f * Bump(t, 0.24f)))), ["wheel"] = (0.5f, Both(Glide(t => 95 + 60 * MathF.Exp(-t * 20), t => 0.8f * MathF.Exp(-t * 9)), Air(81, t => 0.1f, t => 1.1f * Bump(t, 0.5f) * (0.5f + 0.5f * MathF.Sin(t * 70))))),
            ["engine"] = (0.9f, Both(Reed(t => 62 + 130 * MathF.Min(1, t * 1.8f), t => 0.75f * Bump(t, 0.9f) * (0.75f + 0.25f * MathF.Sin(t * 190))), Air(82, t => 0.14f, t => 0.8f * Bump(t, 0.8f)))), ["propeller"] = (0.8f, Both(Air(83, t => 0.12f + 0.1f * t, t => 1.8f * Bump(t, 0.8f) * MathF.Max(0, MathF.Sin(t * 175))), Reed(t => 88 + 40 * t, t => 0.35f * Bump(t, 0.8f)))),
            ["tyres"] = (0.6f, Both(Glide(t => 980 + 90 * MathF.Sin(t * 47) - 260 * t, t => 0.22f * Bump(t, 0.6f), 0.7f), Air(84, t => 0.55f, t => 0.4f * Bump(t, 0.6f), 1))), ["backfire"] = (0.5f, Both(Air(85, t => 0.55f * MathF.Exp(-t * 12) + 0.05f, t => 1.6f * MathF.Exp(-t * 15) + (t > 0.12f ? 1.0f * MathF.Exp(-(t - 0.12f) * 20) : 0)), Glide(t => 150 * MathF.Exp(-t * 14) + 45, t => 0.7f * MathF.Exp(-t * 12)))),
            ["dive"] = (0.6f, Both(Glide(t => 1150 - 1250 * t, t => 0.20f * Bump(t, 0.6f), 0.2f), Air(86, t => 0.1f + 0.4f * t, t => 1.1f * Bump(t, 0.6f)))),
            ["clang"] = (0.8f, Clang(311, 5)),
            ["ski"] = (0.5f, Air(16, t => 0.25f + 0.5f * t, t => 1.15f * Bump(t, 0.5f), 0.9f)),
            ["blade"] = (0.35f, Both(Air(17, t => 0.5f, t => 0.7f * Bump(t, 0.16f), 1), () => t => (Sin(3150 * t) + 0.6f * Sin(4730 * t)) * 0.09f * MathF.Exp(-t * 10))),
            ["type"] = (0.4f, () => { var n = Hiss(18); return t => { float b = t % 0.065f; return n() * 0.5f * MathF.Exp(-b * 260) + Sin(1900 * t) * 0.12f * MathF.Exp(-b * 90); }; }),
            ["buzz"] = (0.6f, Glide(t => 175 + 14 * MathF.Sin(t * 40), t => 0.2f * Bump(t, 0.6f), 1)),
            ["upload"] = (0.6f, () => t => { float s = 0; for (int i = 0; i < 6; i++) { float q = t - i * 0.07f; if (q > 0) s += Sin(440 * MathF.Pow(2, i * 2 / 12f) * q) * MathF.Exp(-q * 16) * 0.3f; } return s; }),
            ["click"] = (0.2f, () => { var n = Hiss(19); return t => (n() * 0.5f + Sin(760 * t)) * 0.7f * (MathF.Exp(-t * 130) + (t > 0.09f ? MathF.Exp(-(t - 0.09f) * 130) : 0)); }),
            ["firewall"] = (0.7f, Air(20, t => 0.09f + 0.05f * MathF.Sin(t * 60), t => 2.1f * Bump(t, 0.7f))),
            ["fire"] = (0.7f, Air(21, t => 0.13f + 0.06f * MathF.Sin(t * 47), t => 2.0f * MathF.Min(1, t * 14) * MathF.Exp(-t * 2.4f))),
            ["rocket"] = (0.6f, Both(Air(22, t => 0.4f - 0.4f * t, t => 1.2f * MathF.Min(1, t * 20) * MathF.Exp(-t * 4)), Glide(t => 500 + 1500 * t, t => 0.16f * Bump(t, 0.6f)))),
            ["blastoff"] = (1.0f, Both(Air(23, t => 0.12f, t => 2.6f * MathF.Min(1, t * 10) * MathF.Exp(-t * 2.6f)), Glide(t => 60 + 50 * t, t => 0.5f * Bump(t, 1)))),
            ["bark"] = (0.32f, Voice(new() { Kind = "bark", Pitch = 310, Vowel = [820, 1450] }, 0.26f, 1.5f, 1.2f)),
            ["howl"] = (0.8f, Glide(t => 330 + 260 * MathF.Min(1, t * 4) - 90 * t + 9 * MathF.Sin(t * 36), t => 0.34f * Bump(t, 0.8f), 0.35f)),
            ["ball"] = (0.2f, Both(Glide(t => 150 + 190 * MathF.Exp(-t * 40), t => 0.8f * MathF.Exp(-t * 24)), Air(24, t => 0.4f, t => 0.7f * MathF.Exp(-t * 90)))),
            ["ball_hard"] = (0.28f, Both(Glide(t => 110 + 330 * MathF.Exp(-t * 36), t => MathF.Exp(-t * 17)), Air(25, t => 0.6f, t => 1.1f * MathF.Exp(-t * 70)))),
            ["bats"] = (0.6f, () => { var n = Hiss(26); float lp = 0; return t => { lp += 0.3f * (n() - lp); return lp * MathF.Max(0, MathF.Sin(t * 95)) * Bump(t, 0.6f) + 0.07f * Sin((2700 + 500 * MathF.Sin(t * 60)) * t) * (t % 0.13f < 0.04f ? 1 : 0); }; }),
            ["mist"] = (0.7f, Both(Air(27, t => 0.12f, t => 1.3f * Bump(t, 0.7f)), Glide(t => 380 - 260 * t, t => 0.13f * Bump(t, 0.7f)))),
            ["snip"] = (0.42f, Both(Air(31, t => 0.95f, t => 0.55f * (MathF.Exp(-t * 60) + (t > 0.09f ? MathF.Exp(-(t - 0.09f) * 60) : 0) + (t > 0.18f ? 1.3f * MathF.Exp(-(t - 0.18f) * 45) : 0)), 1), Clang(2900, 22, 0.10f))),
            ["dryer"] = (0.8f, Both(Air(32, t => 0.55f, t => 0.55f * MathF.Min(1, t * 9) * Bump(t, 0.8f), 1), Glide(t => 190 + 170 * MathF.Min(1, t * 5), t => 0.13f * Bump(t, 0.8f)))),
            ["oven"] = (1.1f, Both(Both(Air(34, t => 0.30f, t => 0.7f * Bump(t, 0.8f) * (0.4f + 0.6f * MathF.Abs(MathF.Sin(t * 58)))), Glide(t => 96 + 14 * MathF.Sin(t * 73), t => 0.35f * Bump(t, 0.8f))), () => { var ding = Clang(2350, 7, 0.4f)(); return t => t > 0.62f ? ding(t - 0.62f) : 0; })),
            ["muffin"] = (0.3f, Both(Glide(t => 130 + 210 * MathF.Exp(-t * 34), t => 0.8f * MathF.Exp(-t * 17)), Air(35, t => 0.22f, t => 1.0f * MathF.Exp(-t * 26)))),
            ["rotor"] = (0.8f, Air(33, t => 0.30f, t => 1.5f * Bump(t, 0.8f) * (0.35f + 0.65f * MathF.Abs(MathF.Sin(t * 42))))),
            ["sob"] = (1.15f, Glide(t => (470 - 60 * t) * (1 - 0.55f * (t % 0.37f)) + 16 * MathF.Sin(t * 62), t => 0.20f * Bump(t % 0.37f, 0.33f) * (1 - 0.6f * t), 0.45f)),
            ["china"] = (0.45f, Clang(1180, 12, 0.2f)),
            ["steam"] = (0.7f, Air(28, t => 0.75f, t => 0.8f * MathF.Min(1, t * 16) * MathF.Exp(-t * 2.6f), 1)),
            ["whistle"] = (0.8f, Both(Glide(t => 1150 + 520 * MathF.Min(1, t * 3) + 16 * MathF.Sin(t * 60), t => 0.22f * Bump(t, 0.8f)), Air(29, t => 0.7f, t => 0.2f * Bump(t, 0.8f), 1))),
            ["cheer"] = (2.6f, () => { var n = Hiss(30); float a = 0, b2 = 0, c = 0; return t => { a += 0.12f * (n() - a); b2 += 0.03f * (a - b2); c += 0.002f * (n() - c); return (a - b2) * 1.5f * MathF.Min(1, t * 3) * MathF.Exp(-MathF.Max(0, t - 0.8f) * 1.4f) * (0.8f + MathF.Min(0.5f, MathF.Abs(c) * 8)); }; }),
            ["tick"] = (0.06f, Glide(t => 1250, t => 0.25f * MathF.Exp(-t * 70))),
            ["yes"] = (0.22f, () => t => 0.24f * (Sin(660 * t) * MathF.Exp(-t * 20) + (t > 0.06f ? Sin(990 * t) * MathF.Exp(-(t - 0.06f) * 16) : 0))),
            ["count"] = (0.3f, () => t => 0.35f * Sin(587 * t) * MathF.Exp(-t * 12)),
            ["go"] = (0.7f, () => t => 0.2f * (Sin(1175 * t) + Sin(880 * t) + Sin(1480 * t)) * MathF.Exp(-t * 5)),
        };
        foreach (var (id, v) in voices)
        {
            for (int i = 1; i <= 3; i++) make[$"{id}/grunt{i}"] = (0.17f + 0.03f * i, Voice(v, 0.15f + 0.03f * i, 1.2f - 0.08f * i, 0.8f, i));
            for (int i = 1; i <= 2; i++) make[$"{id}/ow{i}"] = (0.32f, Voice(v, 0.27f + 0.03f * i, 1.8f - 0.15f * i, 0.95f, i + 5));
            make[$"{id}/yell"] = (0.8f, Voice(v, 0.75f, 2.2f, 1.0f, 9));
            foreach (var s in v.Moves.Values) if (!make.ContainsKey(s) && !bank.ContainsKey(s)) throw new InvalidDataException($"sounds.json: {id} uses unknown sound '{s}'");
        }
        var done = make.AsParallel().Select(m => (m.Key, Data: Bytes(m.Value.len, m.Value.f))).ToList();
        foreach (var (id, d) in done) bank[id] = new AudioStreamWav { Format = AudioStreamWav.FormatEnum.Format16Bits, MixRate = Rate, Data = d };
    }

    /// A short grunt that slides from one pitch to another. Never words.
    static Func<Func<float, float>> Voice(VoiceDef v, float len, float from, float to, int seed = 1) => () =>
    {
        var n = Hiss(seed); float ph = 0, x1 = 0, x2 = 0, y1 = 0, y2 = 0, lp = 0; float a = v.Vowel[0] * (1 + 0.05f * (seed % 3 - 1)), b = v.Vowel[1];
        float Res(float x, float f, ref float p, ref float q) { const float r = 0.968f; float o = x * 0.07f + 2 * r * MathF.Cos(MathF.Tau * f / Rate) * p - r * r * q; q = p; p = o; return o; }
        return t =>
        {
            float u = Math.Clamp(t / len, 0, 1), f = v.Pitch * Mathf.Lerp(from, to, u), env = MathF.Min(1, t * 80) * MathF.Pow(1 - u, 0.8f);
            switch (v.Kind)
            {
                case "gurgle":     // bubbles rising through paint
                {
                    float w = 1 + 0.75f * MathF.Sin(t * 105 + 2 * MathF.Sin(t * 31 + seed)); ph += f * w / Rate; lp += 0.12f * (n() - lp);
                    return (Sin(ph) * (0.45f + 0.55f * MathF.Max(0, MathF.Sin(t * 105))) * 0.7f + lp * 0.3f) * env;
                }
                case "metal": ph += f / Rate; return MathF.Tanh((Sin(ph) + 0.6f * Sin(ph * 2.76f) + 0.4f * Sin(ph * 5.4f) + 0.3f * n() * MathF.Exp(-t * 30)) * 1.3f) * 0.5f * env * (0.75f + 0.25f * MathF.Sin(t * 150));
                case "steam": ph += f / Rate; lp += 0.6f * (n() - lp); return ((n() - lp) * 0.35f + Sin(ph) * 0.35f + Sin(ph * 1.5f) * 0.16f) * env;
            }
            ph += f * (v.Kind == "growl" ? 1 + 0.2f * MathF.Sin(t * 210) : 1) / Rate; ph -= MathF.Floor(ph);
            float src = (1 - 2 * ph) * 0.8f + n() * (v.Kind == "growl" ? 0.4f : v.Kind == "bark" ? 0.3f : 0.16f);
            float s = Res(src, a * (v.Kind == "bark" ? 1.3f - 0.5f * u : 1), ref x1, ref x2) + 0.7f * Res(src, b, ref y1, ref y2);
            return MathF.Tanh(s * 0.95f) * 0.64f * env;
        };
    };

    void Say(World w, int fighter, string what, float db)
    {
        if (fighter < 0 || fighter >= w.Fighters.Count) return;
        Play($"{Id(w, fighter)}/{what}", db, 0.05f);
    }

    readonly Dictionary<FighterDef, string> names = [];
    string Id(World w, int i) => names.GetValueOrDefault(w.Fighters[i].Def, "perfect_tom");
    public void Know(GameData d) { names.Clear(); foreach (var (id, f) in d.Fighters) names[f] = id; }

    void Swing(World w, GameEvent e)
    {
        bool big = e.Text.StartsWith("smash"), quiet = e.Text.StartsWith("jab") || e.Text == "pummel";
        string id = Id(w, e.Fighter);
        if (voices.TryGetValue(id, out var v) && v.Moves.TryGetValue(e.Text, out var s)) { Play(s, big ? -1 : -4, 0.03f); if (big) Play("swing_big", -5); }
        else Play(big ? "swing_big" : "swing", big ? 0 : -5);
        if (big || (!quiet && rng.Next(2) == 0)) Say(w, e.Fighter, "grunt" + (1 + rng.Next(3)), big ? -5 : -10);
    }
}
