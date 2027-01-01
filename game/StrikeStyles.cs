using Godot;
using StanleyCup.Core;

namespace StanleyCup;

/// What each fighter's light attacks are made of. Everything is laid along the real hit area: P and Q are its ends, R its radius.
public sealed partial class FighterView
{
    readonly record struct Mark(string Id, int N, Vector3 P, Vector3 Q, Vector3 D, Vector3 Up, float R, float T, float Grow, float Gone, float Seed, bool Low, bool Spin)
    {
        public float Age => MathF.Max(0, T); public Vector3 Mid => (P + Q) / 2; public float Long => (Q - P).Length(); public float Left => 1 - Gone;
        public bool Jab => Id.StartsWith("jab"); public bool Is(params string[] ids) => ids.Contains(Id);
        public Vector3 At(float along, float across) => P.Lerp(Q, along) + Up * R * across;
    }
    // How the paint of a stroke behaves; the numbers match slash.gdshader
    const int Bristle = 0, Liquid = 1, Fire = 2, Strands = 3, Code = 4, Cloth = 5, Powder = 6;
    static readonly Dictionary<string, (string core, string[] body, string ink, string spark, float power)> Paints = new()
    {
        ["Perfect Tom"] = ("ffffff", ["9fc7f2", "9fc7f2", "9fc7f2"], "0d142b", "ff9e33", 2.2f), ["Ajay"] = ("ffcf8a", ["4a2817", "ffe3ee", "ff8fb8"], "120806", "ffb060", 1.5f),
        ["Arun"] = ("d8ffe9", ["12c97c", "0b5d46", "35e0ff"], "03140f", "8dffcf", 2.0f), ["Bonk"] = ("ffe2ae", ["b0692c", "6d3a16", "5f8f3a"], "221005", "ffd27a", 1.5f),
        ["Cal (Bulk)"] = ("fffaf0", ["f0a21c", "ffe9b8", "2f9a5b"], "4a2205", "fff3c4", 1.4f), ["Foxy"] = ("fff4e0", ["ef8a35", "8ecbf0", "9a6a3c"], "351505", "ffe0a8", 1.9f),
        ["Freddy"] = ("ffffff", ["3f8cff", "ffd23c", "dfeaff"], "0a1c4a", "ffe27a", 2.0f), ["Glug"] = ("ffffff", ["ff3f9f", "22c4e8", "ffcf22"], "4a0830", "ffffff", 1.2f),
        ["Gog"] = ("ffffff", ["bfe6ff", "ffffff", "ff5a8a"], "2b5f8f", "ffffff", 1.6f), ["James"] = ("ffd834", ["4b2a86", "1c1238", "28d8e8"], "0c0618", "ffd834", 1.6f),
        ["Luc"] = ("fff6d8", ["ff8a1e", "d83412", "59b8ff"], "2a1512", "ffd060", 2.6f), ["Mr. Pog"] = ("fff6b8", ["2a2833", "f7d53a", "0e0d14"], "000000", "ffe86a", 1.3f),
        ["Zogggy"] = ("ffffff", ["ffd76a", "f6f3ea", "8fb4ff"], "3a3a63", "fff6cf", 1.6f),
        ["Marcus"] = ("fff4cc", ["f0b23a", "4a8ff0", "f7f4ee"], "1a1016", "ffe08a", 1.8f), ["Ethan"] = ("ffffff", ["d81e28", "f4f1ea", "7fb6e8"], "22060a", "ffc45a", 1.8f),
        ["Hannah"] = ("ffffff", ["ffe14a", "ff3d8f", "5fe0ff"], "1c0a22", "fff07a", 1.5f), ["Dan"] = ("fff3cf", ["6d7a40", "8a6a42", "ffb03a"], "14160e", "ffc060", 1.7f), ["Amelia"] = ("ffffff", ["f7f3e6", "7fe0a0", "ffd23f"], "14301f", "ffffff", 1.6f), ["Alex"] = ("f2fff9", ["5cf2c4", "ff8a3c", "7a4fd0"], "0d1a1c", "b8ffe6", 1.9f), ["Kieran"] = ("efe6ff", ["2a1245", "a57bff", "efe6ff"], "120a1e", "c9a8ff", 1.6f)
    };
    Color Hue(int i) => new(Paints[F.Def.Name].body[i]);

    void PaintMark(Mark m)
    {
        spinning = m.Spin; spinWidth = m.R * 0.36f;
        switch (F.Def.Name)
        {
            case "Perfect Tom": Steel(m); break; case "Ajay": Curls(m); break; case "Arun": Terminal(m); break; case "Bonk": Timber(m); break; case "Cal (Bulk)": Lager(m); break; case "Foxy": Claws(m); break;
            case "Freddy": Volley(m); break; case "Glug": Gloss(m); break; case "Gog": Snow(m); break; case "James": Cape(m); break; case "Luc": Thrust(m); break; case "Mr. Pog": Fur(m); break; case "Zogggy": Fizz(m); break; case "Marcus": Brass(m); break; case "Ethan": Racing(m); break; case "Alex": Session(m); break; case "Hannah": Racket(m); break; case "Dan": Tracks(m); break; case "Amelia": Working(m); break; case "Kieran": Brushwork(m); break;
        }
    }

    // ---------------------------------------------------------------- shared shapes

    static float Rnd(float i, float n, int s) => Terrain.Noise(i * 3.71f + 0.37f, n * 5.13f + 0.61f, s);
    /// Round a move that spins, the stroke chases itself round the hit area. Otherwise it follows a bowed line from end to end.
    Func<float, Vector3> Line(Mark m, float across, float bow, float lead = 0)
    {
        if (!m.Spin) return t => m.At(t, across) + m.Up * m.R * bow * (4 * t * (1 - t));
        float rx = m.Long * 0.5f * (1 - 0.18f * MathF.Abs(across)), ry = m.R * (0.92f - 0.45f * MathF.Abs(across)), turn = m.T * 0.62f + lead; return t => m.Mid + new Vector3(MathF.Cos(-turn - 4.0f * (1 - t)) * rx * F.Facing, MathF.Sin(-turn - 4.0f * (1 - t)) * ry, 0.12f * MathF.Sin(-turn - 4.0f * (1 - t)));
    }
    static float Crescent(float t) => MathF.Pow(MathF.Sin(MathF.PI * MathF.Pow(Math.Clamp(t, 0.001f, 0.999f), 1.25f)), 0.75f);
    static float Taper(float t) => MathF.Pow(MathF.Max(0, 1 - t), 0.6f) * MathF.Min(1, t * 9 + 0.25f);

    void Disc(Vector3 at, float r, Color c, float rx = 1, float dark = 0.018f)
    {
        if (r < 0.006f || c.A < 0.02f) return; var ink = new Color(Paints[F.Def.Name].ink) with { A = c.A };
        for (int pass = dark > 0 ? 0 : 1; pass < 2; pass++) { float q = pass == 0 ? r + dark : r; var o = at + new Vector3(0, 0, pass * 0.004f); for (int i = 0; i < 14; i++) { float a = i * MathF.Tau / 14, b = (i + 1) * MathF.Tau / 14; Tri(o, o + new Vector3(MathF.Cos(a) * q * rx, MathF.Sin(a) * q, 0), o + new Vector3(MathF.Cos(b) * q * rx, MathF.Sin(b) * q, 0), pass == 0 ? ink : c); } }
    }
    void Bubble(Vector3 at, float r, Color c) { Ring(at, r, r * 0.16f, c); Disc(at, r * 0.86f, c with { A = c.A * 0.35f }, 1, 0); Disc(at + new Vector3(-r * 0.32f, r * 0.34f, 0.006f), r * 0.20f, Colors.White with { A = c.A }, 1, 0); }
    void Ring(Vector3 at, float r, float w, Color c, float rx = 1, float from = 0, float to = MathF.Tau)
    {
        if (c.A < 0.02f || r < 0.01f) return; const int N = 30;
        for (int i = 0; i < N; i++) { float a = Mathf.Lerp(from, to, i / (float)N), b = Mathf.Lerp(from, to, (i + 1) / (float)N); Vector3 A = new(MathF.Cos(a) * rx, MathF.Sin(a), 0), B = new(MathF.Cos(b) * rx, MathF.Sin(b), 0); Tri(at + A * r, at + A * (r - w), at + B * r, c); Tri(at + B * r, at + A * (r - w), at + B * (r - w), c); }
    }
    /// A pointed burst, each point a different length.
    void Burst(Vector3 at, float r, int points, Color c, float seed, float inner = 0.45f, float turn = 0)
    {
        if (r < 0.01f || c.A < 0.02f) return; var ink = new Color(Paints[F.Def.Name].ink) with { A = c.A };
        for (int pass = 0; pass < 2; pass++) for (int i = 0; i < points * 2; i++)
        {
            Vector3 P(int j) { j %= points * 2; float a = j * MathF.PI / points + turn, l = (j % 2 == 0 ? 0.75f + 0.45f * Rnd(j, seed, 3) : inner) * r + (pass == 0 ? 0.028f : 0); return at + new Vector3(MathF.Cos(a) * l, MathF.Sin(a) * l, pass * 0.004f); }
            Tri(at + new Vector3(0, 0, pass * 0.004f), P(i), P(i + 1), pass == 0 ? ink : c);
        }
    }
    void Thread(Func<float, Vector3> line, float width, Color c, int n = 24, float to = 1)
    {
        if (c.A < 0.02f) return; var last = line(0); for (int i = 1; i <= n; i++) { var at = line(i / (float)n * to); var d = at - last; if (d.LengthSquared() < 1e-8f) continue; var s = new Vector3(-d.Y, d.X, 0).Normalized() * width; Tri(last + s, last - s, at + s, c); Tri(at + s, last - s, at - s, c); last = at; }
    }
    /// Loose pieces thrown forwards from along the hit area: where each one is now.
    IEnumerable<(int i, float x, float y, float z, Vector3 at, Vector3 v)> Thrown(Mark m, int count, float speed, float gravity, int s = 9)
    {
        for (int i = 0; i < count; i++)
        {
            float x = Rnd(i, m.N, s), y = Rnd(i, m.N + 3, s + 22), z = Rnd(i, m.N + 7, s + 68); var v = m.D * speed * (0.35f + x) + m.Up * speed * 1.3f * (y - 0.4f); var at = m.At(0.3f + 0.7f * x, y * 1.5f - 0.75f) + v * m.Age * 1.1f - new Vector3(0, gravity * m.Age * m.Age, 0); at.Z += (z - 0.5f) * 0.4f;
            yield return (i, x, y, z, at, v - new Vector3(0, 2 * gravity * m.Age, 0));
        }
    }
    void Letter(string text, Font font, Vector3 at, float size, Color c, float tilt = 0)
    {
        if (letterCount >= 26 || c.A < 0.03f) return; if (letterCount == letters.Count) { var made = new Label3D { FontSize = 96, OutlineSize = 22, RenderPriority = 4, OutlineRenderPriority = 3, Shaded = false, DoubleSided = true, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }; AddChild(made); letters.Add(made); }
        var l = letters[letterCount++]; l.Visible = true; l.Text = text; l.Font = font; l.PixelSize = size / 96; l.Position = at; l.Rotation = new(0, 0, tilt); l.Modulate = c; l.OutlineModulate = new Color(Paints[F.Def.Name].ink) with { A = c.A };
    }

    // ---------------------------------------------------------------- the twenty

    /// Tom: the cut, a thinner one crossing under it from the other knife, a glint where the points land, sparks, and cut grass when it is low.
    void Steel(Mark m)
    {
        float r = m.R; Stroke(m.P, m.Q, m.Up * r * 0.34f, r * 0.80f, m.Grow, m.Gone, m.Seed); Stroke(m.P - m.Up * r * 0.35f, m.Q - m.Up * r * 0.12f - m.D * r * 0.3f, -m.Up * r * 0.30f, r * 0.34f, Math.Clamp(m.Grow * 1.1f - 0.15f, 0.05f, 1), Math.Clamp(m.Gone * 1.2f, 0, 1), m.Seed + 0.4f);
        Glint(m.Q - m.D * r * 0.25f, m.Age, 0.5f + r); Sparks(m, 13, new(1, 0.5f, 0.16f)); if (m.Low) Grass(m);
    }
    void Glint(Vector3 star, float age, float size)
    {
        float shine = MathF.Exp(-age * 0.42f); var white = new Color(3.2f, 3.0f, 2.6f, Math.Clamp(shine * 1.4f, 0, 1)); Bit(star, new(0.25f, 1, 0), 0.62f * shine * size, 0.030f, white); Bit(star, new(1, -0.25f, 0), 0.42f * shine * size, 0.024f, white); Bit(star, new(1, 1, 0), 0.20f * shine, 0.016f, white); Bit(star, new(1, -1, 0), 0.20f * shine, 0.016f, white);
    }
    void Sparks(Mark m, int count, Color c) { foreach (var (_, _, _, z, at, v) in Thrown(m, count, 0.13f, 0.0035f)) Bit(at, v, 0.09f * (1 - m.Age / 11) * (0.5f + z), 0.009f, c with { G = Math.Min(1, c.G + 0.35f * z), A = Math.Clamp(1.2f - m.Age / 9, 0, 1) }); }
    void Grass(Mark m)
    {
        for (int i = 0; i < 18; i++)
        {
            float x = Rnd(i, m.N, 5), y = Rnd(i, m.N, 13); var at = new Vector3(Mathf.Lerp(m.P.X, m.Q.X, x), 0.05f, 0.1f + y * 0.6f) + new Vector3(F.Facing * 0.03f * y, 0.09f + 0.07f * y, 0) * m.Age - new Vector3(0, 0.0075f * m.Age * m.Age, 0); float w = m.Age * (0.3f + y) + i;
            Bit(at, new(MathF.Cos(w), MathF.Sin(w), 0), 0.055f, 0.012f, new Color("6f9a3a").Lerp(new("c2b060"), x) with { A = Math.Clamp(2 - m.Age / 6, 0, 1) });
        }
    }

    /// Ajay: curling locks that whip out and coil at the ends. Foam and conditioner for the slippery ones.
    void Curls(Mark m)
    {
        if (m.Is("air_up", "air_down", "smash_down", "special_side"))
        {
            // The muffin moves throw crumbs, not hair
            if (m.Id != "special_side") Paint(Line(m, 0, 0.2f), t => m.R * 0.60f * Crescent(t), m.Grow, m.Gone, m.Seed, Liquid, 1);
            foreach (var (i, x, _, z, at, _) in Thrown(m, 14, 0.05f, 0.0014f)) { float w = m.Age * (0.2f + z) + i; Bit(at, new(MathF.Cos(w), MathF.Sin(w), 0), 0.03f + 0.05f * z, 0.02f + 0.03f * z, new Color("8a5424").Lerp(new("f0c880"), x) with { A = m.Left }); }
            return;
        }
        bool foam = m.Is("dash_attack", "tilt_down", "getup_attack");
        if (foam) { Paint(Line(m, 0, 0.2f), t => m.R * 0.72f * Crescent(t), m.Grow, m.Gone, m.Seed, Liquid, 1); foreach (var (i, x, _, z, at, _) in Thrown(m, 15, 0.05f, 0.0012f)) Bubble(at, (0.04f + 0.10f * z) * MathF.Min(1, m.T * 0.4f + 0.7f), Hue(1).Lerp(Hue(2), x) with { A = m.Left }); return; }
        for (int i = 0; i < 6; i++)
        {
            float a = (i - 2.5f) / 2.9f, delay = 0.05f * (i % 3), grow = Math.Clamp(m.Grow * 1.15f - delay, 0.05f, 1), spring = 0.10f + 0.05f * (i % 2); var line = Line(m, a * 0.8f, 0.35f * (1 - MathF.Abs(a)), i * 0.35f); float coils = 11 + 3 * Rnd(i, m.N, 4);
            Paint(t => { float u = t * coils + i; return line(t) + (m.Up * MathF.Sin(u) + m.D * MathF.Cos(u) * 0.8f) * spring * MathF.Min(1, t * 2.5f) * (1 + m.Gone * 0.5f); }, t => 0.062f * Taper(t * 0.85f), grow, m.Gone, m.Seed + i * 0.1f, Strands, 0, 60);
        }
        Glint(m.At(0.7f, 0.5f), m.Age, 0.35f);
    }

    /// Arun: what he types comes out of the screen. Letters, brackets, a pop-up window, a bolt of data, or the charger cable.
    void Terminal(Mark m)
    {
        var green = new Color(0.30f, 1.0f, 0.62f, m.Left); var cyan = Hue(2) with { A = m.Left };
        if (m.Is("tilt_down", "ledge_attack"))
        {
            Vector3 wire(float t) => m.At(t * m.Grow, 0) + m.Up * MathF.Sin(t * 9 - m.T * 1.3f) * m.R * 0.55f * (1 - t * 0.6f); Thread(wire, 0.040f, new Color(Paints["Arun"].ink) with { A = m.Left }, 34); Thread(t => wire(t) + new Vector3(0, 0, 0.004f), 0.022f, new Color(0.92f, 0.96f, 0.97f, m.Left), 34);
            var end = wire(1); Block(end + m.D * 0.08f, m.D, 0.11f, 0.07f, new Color("e9f2f2") with { A = m.Left }); Bit(end + m.D * 0.26f + m.Up * 0.03f, m.D, 0.07f, 0.014f, new Color("c9a640") with { A = m.Left }); Bit(end + m.D * 0.26f - m.Up * 0.03f, m.D, 0.07f, 0.014f, new Color("c9a640") with { A = m.Left });
            for (int i = 0; i < 4; i++) Zap(end, end + new Vector3(MathF.Cos(i * 1.7f + m.T), MathF.Sin(i * 1.7f + m.T), 0) * m.R * 0.75f, i + (int)(m.T / 1.5f), 0.014f, cyan); return;
        }
        if (m.Is("tilt_side"))      // the sausage itself is the picture, so only sparks from its plug
        {
            var tip = m.At(0.92f * m.Grow, 0) + m.Up * 0.16f + new Vector3(0, 0, 0.05f); for (int i = 0; i < 7; i++) Zap(tip, tip + new Vector3(MathF.Cos(i * 0.9f + m.T * 0.5f), MathF.Sin(i * 0.9f + m.T * 0.5f), 0) * m.R * (0.8f + 0.5f * Rnd(i, m.N, 23)), i + (int)(m.T / 1.5f), 0.022f, i % 2 == 0 ? green : cyan);
            foreach (var (i, x, y, z, at, v) in Thrown(m, 12, 0.10f, 0.004f)) Bit(at, v, 0.05f + 0.05f * z, 0.022f, new Color("3dff9a").Lerp(new("b8502a"), i % 2) with { A = m.Left }); return;
        }
        if (m.Id == "air_forward") for (int i = 0; i < 3; i++) Zap(m.At(0, (i - 1) * 0.3f), m.At(m.Grow, (i - 1) * 0.35f), i * 5 + (int)(m.T / 1.4f), 0.034f - 0.008f * i, i == 0 ? new(1.6f, 2.2f, 1.9f, m.Left) : i == 1 ? green : cyan);
        else Paint(Line(m, 0, 0.12f), t => m.R * 0.82f * Crescent(t), m.Grow, m.Gone, m.Seed, Code, 1);
        const string signs = "01;()<>=+#&!?$/*fxif0110"; int count = m.Jab ? 7 : 11;
        for (int i = 0; i < count; i++) { float x = Rnd(i, m.N, 41), y = Rnd(i, m.N, 57), at = 0.12f + 0.9f * x * m.Grow + 0.018f * m.Age * y; Letter(signs[(i * 7 + m.Id.Length + (int)(m.T / 2)) % signs.Length].ToString(), Lettering.Text, m.At(at, (y - 0.5f) * 1.5f) + new Vector3(0, 0, 0.05f), 0.17f + 0.17f * y, i % 3 == 0 ? new(0.92f, 1, 0.96f, m.Left) : i % 3 == 1 ? green : cyan); }
    }
    void Zap(Vector3 a, Vector3 b, int s, float w, Color c) { var d = b - a; var side = new Vector3(-d.Y, d.X, 0).Normalized() * d.Length() * 0.16f; Thread(t => a + d * t + side * (t is < 0.02f or > 0.98f ? 0 : Rnd(MathF.Round(t * 9), s, 17) * 2 - 1), w, c, 9); }
    void Block(Vector3 c, Vector3 d, float w, float h, Color k) { d = d.Normalized() * w; var u = new Vector3(-d.Y, d.X, 0).Normalized() * h; Tri(c - d - u, c + d - u, c + d + u, k); Tri(c - d - u, c + d + u, c - d + u, k); }

    /// Bonk: a heavy wooden sweep, tree rings where he knocks, splinters, and leaves when he clears the floor.
    void Timber(Mark m)
    {
        var end = m.Q - m.D * m.R * 0.6f; if (!m.Jab) Paint(Line(m, 0, 0.30f), t => m.R * 0.85f * Crescent(t), m.Grow, m.Gone, m.Seed, Bristle, m.Is("dash_attack", "air_down") ? 1 : 0);
        if (m.Jab || m.Is("dash_attack", "air_back", "air_down")) for (int i = 0; i < 4; i++) { float s = Math.Clamp(m.Age * 0.20f + 0.35f - i * 0.10f, 0, 1); Ring(end, m.R * (0.25f + 0.25f * i) * (0.55f + s * 0.6f), 0.045f - 0.006f * i, (i % 2 == 0 ? new Color("ffdf9e") : Hue(0)) with { A = m.Left }, 0.82f); }
        Burst(end, m.R * 0.62f * MathF.Exp(-m.Age * 0.22f), 8, new Color(1.6f, 1.3f, 0.75f, m.Left), m.N, 0.42f, m.N);
        bool leaves = m.Is("getup_attack", "air_up", "tilt_up"); foreach (var (i, x, y, z, at, v) in Thrown(m, leaves ? 20 : 14, 0.12f, leaves ? 0.0015f : 0.005f)) { float w = m.Age * (0.2f + z) + i; if (leaves && i % 3 > 0) Bit(at, new(MathF.Cos(w), MathF.Sin(w), 0), 0.10f, 0.045f, new Color("5f9a35").Lerp(new("e0912a"), z) with { A = m.Left }); else Bit(at, new(MathF.Cos(w), MathF.Sin(w), 0), 0.05f + 0.10f * z, 0.018f, new Color("e2b06a").Lerp(new("8a4c1e"), y) with { A = m.Left }); }
    }

    /// Cal: a wave of lager with a head on it, and his belly wobbling the air.
    void Lager(Mark m)
    {
        bool belly = m.Jab || m.Is("dash_attack", "air_neutral", "air_back", "air_up", "air_down", "ledge_attack", "getup_attack");
        if (belly)
        {
            for (int i = 0; i < 3; i++) { float s = m.Age * 0.09f + i * 0.24f + 0.25f, wob = 1 + 0.16f * MathF.Sin(m.T * 1.9f + i * 1.3f); var at = m.Spin ? m.Mid : m.At(0.45f + 0.3f * i / 3f, 0); float r = m.R * MathF.Min(1, s) * 0.98f; Ring(at, r / wob + 0.02f, 0.10f - 0.02f * i, new Color(Paints["Cal (Bulk)"].ink) with { A = m.Left * 0.8f }, wob * (m.Spin ? m.Long * 0.5f / m.R : 1)); Ring(at + new Vector3(0, 0, 0.004f), r / wob, 0.065f - 0.015f * i, (i == 1 ? Hue(1) : Hue(2).Lerp(Colors.White, 0.25f * i)) with { A = m.Left }, wob * (m.Spin ? m.Long * 0.5f / m.R : 1)); }
            return;
        }
        Paint(Line(m, -0.08f, 0.34f), t => m.R * 0.82f * Crescent(t), m.Grow, m.Gone, m.Seed, Liquid, 0);
        Foam(m, 0.70f, 0.34f);
        foreach (var (i, _, _, z, at, v) in Thrown(m, 15, 0.13f, 0.006f)) if (i % 3 == 0) Bubble(at, 0.03f + 0.04f * z, new(1, 0.93f, 0.66f, m.Left)); else Drop(at, v, 0.03f + 0.05f * z, Hue(0) with { A = m.Left });
    }
    void Drop(Vector3 at, Vector3 v, float r, Color c)
    {
        if (c.A < 0.02f) return; float back = MathF.Atan2(-v.Y, -v.X); var ink = new Color(Paints[F.Def.Name].ink) with { A = c.A };
        for (int pass = 0; pass < 2; pass++) { var o = at + new Vector3(0, 0, pass * 0.004f); Vector3 P(int i) { float a = back + i * MathF.Tau / 16, l = r * (1 + 2.2f * MathF.Pow(MathF.Max(0, MathF.Cos(a - back)), 7)) + (pass == 0 ? 0.010f : 0); return o + new Vector3(MathF.Cos(a), MathF.Sin(a), 0) * l; } for (int i = 0; i < 16; i++) Tri(o, P(i), P(i + 1), pass == 0 ? ink : c); }
        Disc(at + new Vector3(-r * 0.3f, r * 0.3f, 0.01f), r * 0.28f, Colors.White with { A = c.A }, 1, 0);
    }
    /// The head on a drink: one lumpy ribbon along the outside of the wave.
    void Foam(Mark m, float across, float bow)
    {
        Paint(t => Line(m, across * Crescent(t), bow)(t) + new Vector3(0, 0, 0.02f), t => m.R * (0.11f + 0.15f * Rnd(t * 5.5f, m.N, 6)) * MathF.Min(1, Crescent(t) * 1.6f), m.Grow, m.Gone, m.Seed + 0.2f, Liquid, 0.5f, 40);
    }
    /// Many lumps drawn as one: a single outline round all of them and a lit side, so foam, dust and smoke read as one mass.
    void Mass(IEnumerable<(Vector3 at, float r)> lumps, Color c, Color lit, float outline = 0.020f)
    {
        if (c.A < 0.02f) return; var all = lumps.Where(l => l.r > 0.01f).ToArray(); var ink = c.Darkened(0.55f) with { A = 1 };
        for (int pass = 0; pass < 3; pass++) for (int n = 0; n < all.Length; n++)
        {
            var (at, r) = all[n]; float q = (pass == 0 ? r + outline : pass == 1 ? r : r * 0.72f) * MathF.Min(1, c.A * 1.5f); var o = new Vector3(at.X, at.Y, 0.46f + pass * 0.006f) + (pass == 2 ? new Vector3(-0.14f, 0.20f, 0) * r : Vector3.Zero); var k = pass == 0 ? ink : pass == 1 ? c with { A = 1 } : lit with { A = 1 };
            Vector3 P(int i) { float a = i * MathF.Tau / 16; return o + new Vector3(MathF.Cos(a), MathF.Sin(a), 0) * q * (0.86f + 0.26f * Rnd(i % 16 * 0.31f, n, 15)); } for (int i = 0; i < 16; i++) Tri(o, P(i), P(i + 1), k);
        }
    }

    /// Foxy: three claws side by side, a snap of teeth, a cloud of dust, a shake of water.
    void Claws(Mark m)
    {
        if (m.Is("tilt_side", "ledge_attack"))
        {
            float shut = Math.Clamp(1 - (m.T + 1) / 2.4f, 0, 1), bounce = shut * 0.75f; var mid = m.At(0.62f, 0); float w = m.Long * 0.34f;
            foreach (int s in new[] { 1, -1 }) { var gum = mid + m.Up * s * m.R * (0.62f + bounce); Paint(t => gum + m.D * w * (2 * t - 1) * 1.1f + m.Up * s * 0.10f * (4 * t * (1 - t)), t => 0.09f * Crescent(t) + 0.01f, 1, m.Gone, m.Seed, Bristle, 0); for (int i = 0; i < 6; i++) { float u = (i + 0.5f) / 6 * 2 - 1, l = m.R * (i is 1 or 4 ? 0.85f : 0.52f); var root = gum + m.D * w * u; Fang(root, -m.Up * s, l, w / 6.4f, new(1, 0.97f, 0.88f, m.Left)); } }
            Glint(mid, m.Age, 0.5f); return;
        }
        if (m.Id == "air_neutral") { Paint(Line(m, 0, 0), t => m.R * 0.42f * Crescent(t), m.Grow, m.Gone, m.Seed, Liquid, 0.5f); Paint(Line(m, 0.4f, 0, 3.1f), t => m.R * 0.28f * Crescent(t), m.Grow, m.Gone, m.Seed, Liquid, 0.5f); for (int i = 0; i < 18; i++) { float a = i * 2.4f + m.N, s = 0.55f + 0.5f * Rnd(i, m.N, 8) * MathF.Min(1, m.Age * 0.3f + 0.3f); var o = new Vector3(MathF.Cos(a), MathF.Sin(a), 0); Drop(m.Mid + o * new Vector3(m.Long * 0.5f, m.R, 0) * s, o, 0.025f + 0.03f * Rnd(i, 2, 5), new Color("a8dcff") with { A = m.Left }); } return; }
        if (m.Is("dash_attack", "tilt_down", "air_back", "getup_attack")) { foreach (var (i, _, y, z, at, v) in Thrown(m, 16, 0.10f, 0.005f)) { float w = m.Age * (0.2f + z) + i; Bit(at, new(MathF.Cos(w), MathF.Sin(w), 0), 0.03f + 0.05f * z, 0.022f, new Color("6e4a28").Lerp(new("b98d58"), y) with { A = m.Left }); } if (m.Low) Grass(m); if (m.Id != "air_back") { Paint(Line(m, 0, 0.1f), t => m.R * 0.3f * Crescent(t), m.Grow, m.Gone, m.Seed, Bristle, 0); return; } }
        for (int i = 0; i < 3; i++) { float a = (i - 1) * 0.58f; Paint(Line(m, a, 0.40f, i * 0.4f), t => m.R * (i == 1 ? 0.22f : 0.17f) * Crescent(t), Math.Clamp(m.Grow * 1.2f - 0.09f * i, 0.05f, 1), m.Gone, m.Seed + i * 0.2f, Bristle, 0); }
        Sparks(m, 6, new(1, 0.6f, 0.25f));
    }
    void Fang(Vector3 root, Vector3 d, float l, float w, Color c) { var s = new Vector3(-d.Y, d.X, 0) * w; var ink = new Color(Paints[F.Def.Name].ink) with { A = c.A }; Tri(root - s * 1.35f, root + s * 1.35f, root + d * (l + 0.05f), ink); var z = new Vector3(0, 0, 0.005f); Tri(root - s + z, root + s + z, root + d * l + z, c); }

    /// Freddy: clean court lines, a ring where he meets the ball.
    void Volley(Mark m)
    {
        var end = m.Q - m.D * m.R * 0.75f; float pop = 1 - MathF.Exp(-(m.Age + 0.6f) * 0.5f);
        for (int i = 0; i < 5; i++) { float a = (i - 2) * 0.40f; Paint(Line(m, a, 0.10f * (i % 2), i * 0.22f), t => m.R * (i == 2 ? 0.15f : 0.075f) * Taper(1 - t), Math.Clamp(m.Grow * 1.2f - 0.06f * MathF.Abs(i - 2), 0.05f, 1), m.Gone, m.Seed + i * 0.1f, Bristle, i % 2 == 0 ? 0 : 1); }
        if (m.Low) { Block(new(m.Mid.X, 0.035f, 0.3f), Vector3.Right, m.Long * 0.5f * m.Grow, 0.022f, new(1, 1, 1, m.Left)); }
        Ring(end, m.R * 0.72f * pop + 0.03f, 0.10f * m.Left + 0.02f, new Color(Paints["Freddy"].ink) with { A = m.Left }); Ring(end + new Vector3(0, 0, 0.004f), m.R * 0.70f * pop, 0.06f * m.Left + 0.01f, new(1.5f, 1.5f, 1.5f, m.Left));
        for (int i = 0; i < 10; i++) { float a = i * MathF.Tau / 10 + m.N; var o = new Vector3(MathF.Cos(a), MathF.Sin(a), 0); Bit(end + o * m.R * (0.65f + 0.35f * pop), o, 0.09f * m.Left, 0.014f, (i % 2 == 0 ? Hue(1) : Colors.White) with { A = m.Left }); }
    }

    /// Marcus: a stave of golden sound with notes riding on it. Anything done with his hands or ropes is a cloud of chalk.
    void Brass(Mark m)
    {
        if (m.Jab || m.Is("dash_attack", "tilt_side", "tilt_up", "air_neutral", "air_down", "ledge_attack", "getup_attack"))
        {
            float full = m.Is("tilt_side", "tilt_up") ? 0.20f : 0.80f;      // thinner where there is something in his hand to see
            Paint(Line(m, 0, 0.26f), t => m.R * full * Crescent(t), m.Grow, m.Gone, m.Seed, Powder, 1); Paint(t => Line(m, 0, 0.26f)(t) + new Vector3(0, 0, 0.02f), t => m.R * full * 0.25f * Crescent(t), m.Grow, m.Gone, m.Seed + 0.3f, Bristle, 0);
            if (m.Is("tilt_up", "air_down", "ledge_attack")) Glint(m.Q - m.D * m.R * 0.2f, m.Age, 0.45f); return;
        }
        for (int i = 0; i < 5; i++) { float a = (i - 2) * 0.36f; int k = i; var line = Line(m, a, 0.22f, i * 0.1f); Paint(t => line(t) + m.Up * m.R * 0.13f * MathF.Sin(t * 9 - m.T * 0.7f + k * 0.2f), t => m.R * 0.085f * MathF.Sqrt(Crescent(t)), Math.Clamp(m.Grow * 1.15f - 0.04f * i, 0.05f, 1), m.Gone, m.Seed + i * 0.1f, Liquid, 0); }
        for (int i = 0; i < 4; i++) { float t = 0.25f + 0.24f * i; if (t > m.Grow + 0.1f) continue; var at = m.At(t, (i % 2 == 0 ? 0.45f : -0.30f) + 0.1f * MathF.Sin(m.T * 0.6f + i)) + new Vector3(0, 0.015f * m.Age, 0.07f); Note(at, 0.13f + 0.05f * (i % 2), (i % 3 == 1 ? Hue(1) : i % 3 == 2 ? Hue(2) : Hue(0)) with { A = m.Left }, 0.2f * MathF.Sin(m.T * 0.3f + i * 2)); }
    }
    void Note(Vector3 at, float r, Color c, float lean)
    {
        if (c.A < 0.03f) return; var up = new Vector3(-MathF.Sin(lean), MathF.Cos(lean), 0); var right = new Vector3(up.Y, -up.X, 0); var ink = new Color(Paints["Marcus"].ink) with { A = c.A };
        for (int pass = 0; pass < 2; pass++) { float g = pass == 0 ? 0.020f : 0; var k = pass == 0 ? ink : c; var o = at + new Vector3(0, 0, pass * 0.004f); Disc(o, r * 0.62f + g, k, 1.32f, 0); Block(o + right * r * 0.72f + up * r * 1.05f, up, r * 1.05f + g, r * 0.11f + g, k); Block(o + right * r * 1.12f + up * r * 1.85f, (right - up * 0.75f).Normalized(), r * 0.52f + g, r * 0.16f + g, k); }
    }

    /// Hannah: rings of noise that spread as they go, jagged at the edge, with stray punctuation knocked loose.
    void Racket(Mark m)
    {
        if (m.Spin) { foreach (float a in new[] { -0.5f, 0.5f }) Paint(Line(m, a, 0.2f, a), t => m.R * 0.16f * MathF.Sqrt(Crescent(t)), m.Grow, m.Gone, m.Seed + a, Liquid, a > 0 ? 1 : 0); }
        else for (int i = 0; i < 4; i++) { float t = 0.12f + 0.28f * i; if (t > m.Grow + 0.15f) continue; var at = m.P.Lerp(m.Q, t); float r = m.R * (0.45f + 0.20f * i) * (1 + 0.03f * m.Age), turn = MathF.Atan2(m.D.Y, m.D.X); Thread(u => { float a = turn + (u * 2 - 1) * 1.05f, q = r * (1 + 0.10f * ((int)(u * 14) % 2 == 0 ? 1 : -1)); return at + new Vector3(MathF.Cos(a) * q, MathF.Sin(a) * q, -0.05f); }, 0.034f * m.Left + 0.006f, Hue(i % 3) with { A = m.Left }, 28); }
        int n = 0; foreach (var (i, x, _, z, at, _) in Thrown(m, m.Jab ? 3 : 5, 0.06f, 0.0008f)) Letter("!?!"[(i + m.N) % 3].ToString(), Lettering.Of("hannah"), at, 0.15f + 0.12f * z, Hue(n++ % 3) with { A = m.Left }, (x - 0.5f) * 1.2f);
    }

    /// Dan: a slab of olive with a mud edge, clods and turf when it is low, and a hot flash where steel lands.
    void Tracks(Mark m)
    {
        Paint(Line(m, 0, 0.20f), t => m.R * (m.Is("tilt_side", "tilt_up", "tilt_down") ? 0.50f : 0.82f) * Crescent(t), m.Grow, m.Gone, m.Seed, Bristle, 0); Paint(t => Line(m, -0.22f, 0.20f)(t) + new Vector3(0, 0, 0.02f), t => m.R * 0.24f * Crescent(t), m.Grow, m.Gone, m.Seed + 0.3f, Bristle, 1);
        foreach (var (i, x, _, z, at, _) in Thrown(m, m.Low ? 18 : 9, 0.07f, 0.0030f)) { float w = m.Age * (0.2f + z) + i; Bit(at, new(MathF.Cos(w), MathF.Sin(w), 0), 0.035f + 0.06f * z, 0.025f + 0.04f * z, new Color("4a3620").Lerp(new("8a6a42"), x) with { A = m.Left }); } if (m.Low) Grass(m);
        if (m.Jab || m.Is("tilt_side", "tilt_up")) Burst(m.Q, m.R * 0.55f * MathF.Min(1, m.T * 0.4f + 0.5f) * m.Left, 8, Hue(2) with { A = m.Left }, m.Seed); if (m.Is("tilt_side", "tilt_up", "air_back")) Sparks(m, 11, new(1, 0.55f, 0.2f));
    }

    /// Amelia: four clean lines behind the fork, or chalk with the working shown next to it.
    void Working(Mark m)
    {
        bool fork = m.Jab || m.Is("dash_attack", "tilt_side", "tilt_up", "tilt_down", "air_down", "ledge_attack");
        if (fork) { for (int i = 0; i < 4; i++) { float a = (i - 1.5f) * 0.30f; Paint(Line(m, a, 0.16f, i * 0.06f), t => m.R * 0.11f * MathF.Sqrt(Crescent(t)), Math.Clamp(m.Grow * 1.1f - 0.03f * i, 0.05f, 1), m.Gone, m.Seed + i * 0.1f, Liquid, i == 1 ? 2 : 0); } Glint(m.Q - m.D * m.R * 0.2f, m.Age, 0.45f); return; }
        Paint(Line(m, 0, 0.2f), t => m.R * 0.55f * Crescent(t), m.Grow, m.Gone, m.Seed, Powder, 0);
        int k = 0; foreach (var (i, x, _, z, at, _) in Thrown(m, 7, 0.04f, 0.0006f)) Letter("3X7N214"[(i + m.N) % 7].ToString(), Lettering.Of("amelia"), at, 0.15f + 0.10f * z, Hue(k++ % 3) with { A = m.Left }, (x - 0.5f) * 0.9f);
    }

    /// Kieran: one loaded brush stroke, a second, paler one that arrives a moment late, and flicked ink.
    void Brushwork(Mark m)
    {
        Paint(Line(m, 0, 0.24f), t => m.R * (m.Jab ? 0.55f : 0.74f) * Crescent(t), m.Grow, m.Gone, m.Seed, Bristle, 0); float late = Math.Clamp((m.Age - 3) / 4f, 0, 1); if (late > 0) Paint(t => Line(m, 0.16f, 0.24f)(t) + new Vector3(0, 0, 0.03f), t => m.R * 0.30f * Crescent(t), late, m.Gone, m.Seed + 0.4f, Bristle, 1);
        foreach (var (i, x, _, z, at, _) in Thrown(m, m.Jab ? 5 : 10, 0.05f, 0.0016f)) Disc(at, 0.020f + 0.045f * z, Hue(i % 3 == 0 ? 1 : 0) with { A = m.Left }); if (!m.Jab && m.Age is >= 3 and < 8) Burst(m.Q, m.R * 0.6f * m.Left, 9, Hue(2) with { A = m.Left }, m.Seed);
    }

    /// Ethan: on the ground a stripe of red paint with white lines and rubber smoke, in the air vapour trails.
    void Racing(Mark m)
    {
        if (m.Is("tilt_side", "tilt_down")) { Fairway(m); return; }
        bool air = m.Id.StartsWith("air_") && m.Id != "air_back" || m.Is("dash_attack", "ledge_attack");
        if (air)
        {
            foreach (float a in new[] { -0.55f, 0.55f }) Paint(Line(m, a, 0.20f, a * 0.3f), t => m.R * 0.20f * MathF.Sqrt(Crescent(t)), m.Grow, m.Gone, m.Seed + a, Powder, 1); Paint(Line(m, 0, 0.22f), t => m.R * 0.42f * Crescent(t), m.Grow, m.Gone, m.Seed, Bristle, 0); Paint(t => Line(m, 0, 0.22f)(t) + new Vector3(0, 0, 0.02f), t => m.R * 0.12f * Crescent(t), m.Grow, m.Gone, m.Seed + 0.2f, Bristle, 1); return;
        }
        if (m.Jab) { var end = m.Q - m.D * m.R * 0.6f; float pop = 1 - MathF.Exp(-(m.Age + 0.6f) * 0.5f); for (int i = 0; i < 3; i++) Ring(end - m.D * (0.22f - 0.16f * i), m.R * (0.45f + 0.22f * i) * pop, 0.05f * m.Left + 0.012f, (i == 1 ? Hue(1) : Hue(0)) with { A = m.Left }, 0.55f, -1.2f, 1.2f); }
        Paint(Line(m, 0, 0.24f), t => m.R * (m.Is("tilt_side", "tilt_up", "tilt_down") ? 0.24f : 0.72f) * Crescent(t), m.Grow, m.Gone, m.Seed, m.Id == "air_back" ? Fire : Liquid, 0); if (!m.Is("tilt_side", "tilt_up", "tilt_down")) foreach (float a in new[] { -0.16f, 0.16f }) { float q = a; Paint(t => Line(m, q, 0.24f)(t) + new Vector3(0, 0, 0.02f), t => m.R * 0.075f * Crescent(t), m.Grow, m.Gone, m.Seed + 0.3f, Bristle, 1); }
        if (!m.Jab) Sparks(m, 10, new(1, 0.6f, 0.2f));
    }

    /// Alex: with the ball, a fat orange stroke with the ball's own seams running through it. With the board, two chalky wheel tracks and cold sparks.
    void Session(Mark m)
    {
        if (m.Is("jab1", "jab2", "jab3", "tilt_up", "air_forward", "air_back"))
        {
            Paint(Line(m, 0, 0.35f), t => m.R * 0.62f * Crescent(t), m.Grow, m.Gone, m.Seed, Liquid, 0.5f); foreach (float o in new[] { -0.22f, 0.12f }) { var l = Line(m, o, 0.35f); Thread(t => l(t * m.Grow) + new Vector3(0, 0, 0.03f), 0.022f * m.Left, new Color("2a130a") with { A = m.Left }, 20); }
            foreach (var (i, _, _, z, at, _) in Thrown(m, m.Jab ? 5 : 9, 0.07f, 0.0028f)) Disc(at, 0.018f + 0.035f * z, Hue(i % 3 == 0 ? 0 : 1) with { A = m.Left }); if (!m.Jab && m.Age is >= 2 and < 7) Ring(m.Q, m.R * (0.35f + 0.10f * m.Age), 0.030f, Hue(0) with { A = m.Left });
            return;
        }
        foreach (float o in new[] { -0.34f, 0.34f }) Paint(Line(m, o, 0.22f), t => m.R * 0.17f * Crescent(t), m.Grow, m.Gone, m.Seed + o, Powder, 0); Paint(Line(m, 0, 0.22f), t => m.R * 0.20f * Crescent(t), m.Grow, m.Gone, m.Seed + 0.6f, Fire, 1);
        Sparks(m, m.Jab ? 6 : 14, Hue(0)); foreach (var (i, x, _, z, at, _) in Thrown(m, 7, 0.05f, -0.0014f)) Disc(at, (0.02f + 0.05f * z) * m.Left, new Color("dffff3").Lerp(Hue(0), x) with { A = m.Left }, 0.7f, 0);
    }

    /// The path of the club head, scooped up from behind his feet, with the ball going off the end of it.
    void Fairway(Mark m)
    {
        bool sand = m.Id == "tilt_down"; Vector3 path(float t) => m.At(-0.28f + 1.28f * t, 0) - m.Up * m.R * ((sand ? 0.30f : 0.62f) * (2 * t - 1) * (2 * t - 1) - (sand ? 0.20f : 0.45f));
        Paint(path, t => m.R * 0.34f * Crescent(t), m.Grow, m.Gone, m.Seed, Liquid, 1); Paint(t => path(t) + new Vector3(0, 0, 0.02f), t => m.R * 0.10f * Crescent(t), m.Grow, m.Gone, m.Seed + 0.3f, Bristle, 0);
        var ball = m.At(MathF.Min(1, 0.35f + 0.16f * m.T), 0) - m.Up * m.R * 0.20f; Thread(t => m.At(0.35f, 0).Lerp(ball, t), 0.030f * m.Left, Colors.White with { A = 0.7f * m.Left }, 6); Disc(ball, 0.075f, Colors.White with { A = m.Left }); foreach (var (dx, dy) in new[] { (-0.025f, 0.02f), (0.02f, 0.025f), (0f, -0.025f) }) Disc(ball + new Vector3(dx, dy, 0.01f), 0.011f, new Color(0.72f, 0.76f, 0.80f, m.Left), 1, 0);
        if (!sand) { Grass(m); Glint(ball, m.Age, 0.4f); return; } foreach (var (i, x, _, z, at, _) in Thrown(m, 26, 0.08f, 0.0030f)) Disc(at, 0.018f + 0.040f * z, new Color(i % 3 == 0 ? "f3dca0" : i % 3 == 1 ? "dcb871" : "c79f58") with { A = m.Left }, 1, 0.008f);
    }

    /// Glug: thick gloss in a new colour every time, a splat where it lands, and drips running off it.
    void Gloss(Mark m)
    {
        int shade = (m.Id.Length + m.N + (m.Id[^1] is >= '1' and <= '9' ? m.Id[^1] : 0)) % 3; var c = Hue(shade) with { A = m.Left }; var end = m.Q - m.D * m.R * 0.8f; var line = Line(m, 0, 0.32f); Paint(line, t => m.R * 0.80f * Crescent(t) * (0.86f + 0.14f * MathF.Sin(t * 23 + m.Seed * 9)), m.Grow, m.Gone, m.Seed, Liquid, shade * 0.5f);
        float s = 1 - MathF.Exp(-(m.Age + 0.5f) * 0.7f); if (!m.Spin) { Mass(Enumerable.Range(0, 28).Select(i => { if (i == 0) return (end, m.R * 0.46f * s); int arm = (i - 1) / 3, k = (i - 1) % 3; float a = arm * MathF.Tau / 9 + m.N, l = (0.62f + 0.33f * Rnd(arm, m.N, 12)) * m.R * s; return (end + new Vector3(MathF.Cos(a), MathF.Sin(a), 0) * l * (0.55f + 0.24f * k), k == 2 ? 0.045f + 0.03f * Rnd(arm, 4, 7) : 0.055f - 0.012f * k); }), Hue(shade).Darkened(0.12f) with { A = m.Left }, Hue(shade)); Disc(end + new Vector3(-0.3f * m.R * 0.6f, 0.35f * m.R * 0.6f, 0.07f), m.R * 0.09f * s, Colors.White with { A = m.Left }, 1.6f, 0); }
        for (int i = 0; i < 6; i++) { float t = (i + 0.8f) / 7 * m.Grow, l = MathF.Min(0.5f, 0.02f * m.Age * (1 + 2 * Rnd(i, m.N, 3))); var from = line(t) - new Vector3(0, m.R * 0.45f * Crescent(t), 0); Block(from - new Vector3(0, l / 2, 0), Vector3.Up, l / 2, 0.022f, c); Disc(from - new Vector3(0, l, 0), 0.032f, c, 1, 0.012f); }
        foreach (var (_, _, _, z, at, v) in Thrown(m, 10, 0.12f, 0.006f)) Drop(at, v, 0.03f + 0.05f * z, c);
    }

    /// Gog: a turn's worth of powder thrown off two parallel edges, with ice crystals in it.
    void Snow(Mark m)
    {
        Paint(Line(m, 0.12f, 0.36f), t => m.R * 0.86f * Crescent(t), m.Grow, m.Gone, m.Seed, Powder, 0);
        foreach (int s in new[] { 1, -1 }) { var line = Line(m, s * 0.24f - 0.35f, 0.36f, s * 0.12f); Paint(line, t => 0.035f * Crescent(t) + 0.006f, m.Grow, m.Gone, m.Seed, Bristle, 1); }
        foreach (var (i, x, y, z, at, v) in Thrown(m, 26, 0.12f, 0.004f)) if (i % 5 == 0) Flake(at, 0.07f + 0.06f * z, m.Age * 0.12f + i, new(1.3f, 1.4f, 1.5f, m.Left)); else Disc(at, (0.015f + 0.045f * y) * m.Left, new(0.95f, 0.98f, 1, m.Left), 1, 0);
    }
    void Flake(Vector3 at, float r, float turn, Color c) { for (int i = 0; i < 3; i++) { float a = turn + i * MathF.PI / 3; var d = new Vector3(MathF.Cos(a), MathF.Sin(a), 0); Bit(at, d, r, r * 0.13f, c); foreach (int s in new[] { 1, -1 }) Bit(at + d * r * 0.6f * s, d.Rotated(Vector3.Back, 1.0f), r * 0.28f, r * 0.09f, c); } }

    /// James: the cape swings, bats leave it, and he snores on the sleepy ones.
    void Cape(Mark m)
    {
        var gold = new Color("ffd834") with { A = m.Left };
        bool sleepy = m.Jab || m.Is("dash_attack", "tilt_up", "air_down", "ledge_attack");
        Paint(Line(m, 0, 0.42f), t => m.R * (sleepy ? 0.50f : 0.88f) * Crescent(t), m.Grow, m.Gone, m.Seed, Cloth, 0);
        if (sleepy) for (int i = 0; i < 3; i++) { float t = 0.35f + 0.3f * i; Letter("Z", Lettering.Of("james"), m.At(t, 0.15f + 0.35f * i) + new Vector3(0.04f * MathF.Sin(m.T * 0.5f + i), 0.022f * m.Age, 0.06f), (0.20f + 0.12f * i) * MathF.Min(1, m.Grow + 0.2f), i % 2 == 0 ? gold : Hue(2) with { A = m.Left }, 0.25f * MathF.Sin(m.T * 0.4f + i)); }
        else foreach (var (i, _, _, z, at, _) in Thrown(m, 5, 0.09f, -0.0022f)) Bat(at, 0.13f + 0.08f * z, MathF.Sin(m.T * 1.5f + i * 2), (i % 2 == 0 ? Hue(1) : Hue(0)) with { A = m.Left });
        foreach (var (i, _, _, z, at, _) in Thrown(m, 5, 0.07f, 0.001f, 23)) Burst(at, 0.05f + 0.05f * z, 5, gold, i, 0.4f, m.Age * 0.1f);
    }
    void Bat(Vector3 at, float r, float flap, Color c)
    {
        var rim = Hue(2) with { A = c.A }; for (int pass = 0; pass < 2; pass++) { float g = pass == 0 ? 1.22f : 1; var k = pass == 0 ? rim : c; var o = at + new Vector3(0, 0, pass * 0.004f); foreach (int s in new[] { -1, 1 }) { Vector3 V(float x, float y) => o + new Vector3(s * x, y, 0) * r * g; float up = 0.55f * flap; Tri(V(0, 0.28f), V(1.25f, 0.45f + up), V(0.45f, -0.10f), k); Tri(V(0.45f, -0.10f), V(1.25f, 0.45f + up), V(0.95f, -0.22f + up * 0.6f), k); Tri(V(0, 0.28f), V(0.45f, -0.10f), V(0, -0.38f), k); Tri(V(0.02f, 0.2f), V(0.22f, 0.55f), V(0.26f, 0.1f), k); } }
    }

    /// Luc: a jet of flame. His jabs are spark plugs firing.
    void Thrust(Mark m)
    {
        var end = m.Q - m.D * m.R * 0.65f; var blue = new Color(0.9f, 1.5f, 2.4f, m.Left);
        if (m.Jab) { Burst(end, m.R * 0.70f * MathF.Exp(-m.Age * 0.16f), 9, new(1.0f, 1.5f, 2.0f, m.Left), m.N + (int)(m.T / 1.5f), 0.32f, m.T); for (int i = 0; i < 5; i++) { float a = i * MathF.Tau / 5 + m.Seed * 9; Zap(end, end + new Vector3(MathF.Cos(a), MathF.Sin(a), 0) * m.R * 0.98f, i + (int)(m.T / 1.3f) * 3, 0.020f, blue); } Paint(Line(m, 0, 0), t => m.R * 0.24f * Crescent(t), m.Grow, m.Gone, m.Seed, Fire, 0); Sparks(m, 10, new(1, 0.6f, 0.2f)); return; }
        Paint(Line(m, 0, 0.22f), t => m.R * 0.92f * Crescent(t), m.Grow, m.Gone, m.Seed, Fire, 0); Paint(t => Line(m, 0, 0.18f)(t) + new Vector3(0, 0, 0.02f), t => m.R * 0.26f * Crescent(t), m.Grow, m.Gone, m.Seed + 0.3f, Fire, 1); Sparks(m, 14, new(1, 0.55f, 0.15f));
    }

    /// Mr. Pog: four claws ripping yellow light, or a black brush of tail. Tufts of fur everywhere.
    void Fur(Mark m)
    {
        bool tail = m.Is("tilt_down", "air_back", "air_neutral", "dash_attack");
        if (tail) { for (int i = 0; i < 9; i++) { float a = (i - 4) / 4.6f; Paint(Line(m, a * 0.8f, 0.34f, i * 0.16f), t => m.R * 0.17f * Taper(1 - t) * (t > 0.97f ? 0.4f : 1), Math.Clamp(m.Grow * 1.15f - 0.10f * Rnd(i, m.N, 3), 0.05f, 1), m.Gone, m.Seed + i * 0.07f, Strands, 0); } }
        else for (int i = 0; i < 4; i++) { float a = (i - 1.5f) * 0.44f; Paint(Line(m, a, 0.34f, i * 0.3f), t => m.R * 0.21f * Crescent(t), Math.Clamp(m.Grow * 1.2f - 0.07f * i, 0.05f, 1), m.Gone, m.Seed, Bristle, 0); Paint(t => Line(m, a, 0.34f, i * 0.3f)(t) + new Vector3(0, 0, 0.01f), t => m.R * 0.085f * Crescent(t), Math.Clamp(m.Grow * 1.2f - 0.07f * i, 0.05f, 1), m.Gone, m.Seed, Bristle, 1); }
        foreach (var (i, _, y, z, at, _) in Thrown(m, 9, 0.08f, 0.0015f)) for (int j = 0; j < 4; j++) { float w = m.Age * 0.12f + i + j * 0.35f; Bit(at, new(MathF.Cos(w), MathF.Sin(w), 0), 0.06f + 0.04f * z, 0.010f, new Color("24212c").Lerp(new("6a6478"), j * 0.25f) with { A = m.Left }); }
    }

    /// Zogggy: a can shaken and opened. The rifle leaves cold steel and a pop of light; the burp has rings.
    void Fizz(Mark m)
    {
        if (m.Id == "dash_attack") { Vector3 rope(float t) => m.At(t * m.Grow, 0) + m.Up * MathF.Sin(t * 14 + m.T) * m.R * 0.30f; Thread(rope, 0.055f, new Color(Paints["Zogggy"].ink) with { A = m.Left }, 44); for (int i = 0; i < 26; i++) { var at = rope(i / 26f) + new Vector3(0, 0, 0.005f); Bit(at, m.D + m.Up * 0.8f, 0.055f, 0.022f, (i % 2 == 0 ? new Color("ff8a4c") : new Color("fff2dc")) with { A = m.Left }); } foreach (var (_, _, y, z, at, v) in Thrown(m, 12, 0.10f, 0.005f)) Drop(at, v, 0.03f + 0.04f * z, new Color("bfe2ff") with { A = m.Left }); return; }
        if (m.Id == "tilt_up") { for (int i = 0; i < 4; i++) { float s = Math.Clamp(m.Age * 0.13f + 0.25f * i, 0, 1); Ring(m.At(0.15f + 0.8f * s, 0), m.R * (0.25f + 0.62f * s), 0.055f, new Color("c8e86a").Lerp(new("fff3b0"), i / 3f) with { A = m.Left }, 1 + 0.10f * MathF.Sin(m.T * 2 + i)); } foreach (var (_, _, _, z, at, _) in Thrown(m, 10, 0.05f, -0.001f)) Bubble(at, 0.04f + 0.06f * z, new Color("e6f59a") with { A = m.Left }); return; }
        if (m.Is("ledge_attack", "air_down", "jab3"))
        {
            var end = m.Q - m.D * m.R * 0.8f; float s = MathF.Exp(-m.Age * 0.20f); Burst(end, m.R * 0.95f * s, 7, new(2.2f, 1.7f, 0.7f, m.Left), m.N, 0.38f, 0.3f); Burst(end + new Vector3(0, 0, 0.01f), m.R * 0.5f * s, 7, new(2.6f, 2.5f, 2.1f, m.Left), m.N + 4, 0.45f, 0.6f); Ring(end, m.R * (0.4f + 0.05f * m.Age), 0.07f * m.Left, new(0.85f, 0.87f, 0.92f, m.Left)); Paint(Line(m, 0, 0), t => m.R * 0.18f * Crescent(t), m.Grow, m.Gone, m.Seed, Bristle, 0.5f); return;
        }
        bool rifle = m.Is("jab1", "jab2", "tilt_side", "air_neutral", "air_back"); Paint(Line(m, 0, 0.28f), t => m.R * (rifle ? 0.52f : 0.84f) * Crescent(t), m.Grow, m.Gone, m.Seed, rifle ? Bristle : Liquid, rifle ? 0.5f : 0);
        if (rifle) Glint(m.Q - m.D * m.R * 0.3f, m.Age, 0.6f);
        else Foam(m, 0.62f, 0.28f);
        foreach (var (i, _, _, z, at, v) in Thrown(m, rifle ? 5 : 18, 0.11f, rifle ? 0.002f : -0.0004f)) if (i % 4 == 1) Drop(at, v, 0.03f + 0.03f * z, Hue(0) with { A = m.Left }); else Bubble(at, 0.025f + 0.05f * z, new(1, 0.95f, 0.75f, m.Left));
        if (m.Id == "getup_attack") foreach (var (i, _, _, z, at, _) in Thrown(m, 4, 0.13f, 0.004f, 51)) { float w = m.Age * 0.3f + i; var d = new Vector3(MathF.Cos(w), MathF.Sin(w), 0); Block(at, d, 0.115f, 0.075f, new Color(Paints["Zogggy"].ink) with { A = m.Left }); Block(at + new Vector3(0, 0, 0.004f), d, 0.10f, 0.06f, new Color("e4e9ef") with { A = m.Left }); Block(at + new Vector3(0, 0, 0.008f), d, 0.055f, 0.06f, Hue(0) with { A = m.Left }); }
    }
}
