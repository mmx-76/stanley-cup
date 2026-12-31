using Godot;
using StanleyCup.Core;

namespace StanleyCup;

public sealed class PopDef { public string[] Words { get; set; } = [""]; public string Fill { get; set; } = "ffffff"; public string Burst { get; set; } = "ef3b2c"; public float Size { get; set; } = 1; public int Frames { get; set; } = 22; public float From { get; set; } }

/// Comic-book words on a burst of colour, there and gone. The words and colours are in data/pops.json.
public sealed class Pops
{
    const int Most = 3;
    sealed class Pop { public PopDef Def = null!; public string Word = ""; public System.Numerics.Vector2 At; public int Age, By; public float Turn; public int Seed; }
    readonly Dictionary<string, PopDef> defs; readonly List<Pop> live = []; readonly Dictionary<string, int> last = []; readonly Random rng = new();
    public Pops(string dataDir) => defs = GameData.Read<Dictionary<string, PopDef>>(Path.Combine(dataDir, "pops.json"));
    public int Count => live.Count;
    public string Newest => live.Count > 0 ? live[^1].Word : "";
    public void Clear() => live.Clear();

    void Add(string kind, System.Numerics.Vector2 at, int by)
    {
        if (!defs.TryGetValue(kind, out var d) || d.Words.Length == 0) return;
        // One for each fighter and three in all, so four players can still see the fight. A plain burst never pushes a word out
        bool plain = d.Words[0] == ""; if (plain && live.Any(p => p.By == by)) return;
        live.RemoveAll(p => p.By == by); while (live.Count >= Most) { if (plain) return; live.RemoveAt(0); }
        int n = rng.Next(d.Words.Length); if (d.Words.Length > 1 && last.TryGetValue(kind, out int was) && was == n) n = (n + 1) % d.Words.Length; last[kind] = n;
        foreach (var p in live) if (MathF.Abs(p.At.X - at.X) < 2.6f && MathF.Abs(p.At.Y - at.Y) < 1.2f) at.Y = p.At.Y + 1.25f;
        live.Add(new() { Def = d, Word = d.Words[n], At = at, By = by, Turn = ((float)rng.NextDouble() - 0.5f) * 0.34f, Seed = rng.Next(1000) });
    }

    public void Tick(World w)
    {
        foreach (var p in live) p.Age++;
        live.RemoveAll(p => p.Age >= p.Def.Frames);
        foreach (var e in w.Events)
        {
            if (e.Fighter < 0 || e.Fighter >= w.Fighters.Count) continue;
            var f = w.Fighters[e.Fighter]; var over = f.Pos + new System.Numerics.Vector2(0, f.Def.Height + 0.5f);
            switch (e.Type)
            {
                case Ev.Shield: Add("shield", over, f.Id); break;
                case Ev.Block: Add("block", over, f.Id); break;
                case Ev.ShieldBreak: Add("break", over, f.Id); break;
                case Ev.Grab: Add("grab", over, f.Id); break;
                case Ev.Stun: Add("stun", over, f.Id); break;
                case Ev.Trip: Add("trip", over, f.Id); break;
                case Ev.Reflect: Add("reflect", over, f.Id); break;
                case Ev.Swing when f.Move is { } m && m.Hits.Any(h => h.Effect == "stun"): Add("dazzle", f.Pos + new System.Numerics.Vector2(0.5f * f.Facing, f.Def.Height + 1.5f), f.Id); break;
                case Ev.Hit when e.Other >= 0 && e.Other < w.Fighters.Count && w.Fighters[e.Other] is { Zone.Best: true } hero && hero.Move?.Id == e.Text: Add("homer", e.Pos + new System.Numerics.Vector2(0, 1.5f), f.Id); break;
                case Ev.Hit when defs.TryGetValue("hit", out var d) && e.Value >= d.From && e.Text != "pummel": Add("hit", e.Pos + new System.Numerics.Vector2(0, 1.3f), f.Id); break;
            }
        }
    }

    static Vector2[] Star(int points, float rx, float ry, float inner, int seed)
    {
        var v = new Vector2[points * 2];
        for (int i = 0; i < v.Length; i++) { float a = i * MathF.PI / points, long_ = 0.86f + 0.14f * MathF.Sin(seed + i * 2.7f), d = i % 2 == 0 ? long_ : inner; v[i] = new(MathF.Cos(a) * rx * d, MathF.Sin(a) * ry * d); }
        return v;
    }

    public void Draw(CanvasItem c, Func<System.Numerics.Vector2, Vector2> place, Vector2 size)
    {
        float u = size.Y / 900; var font = Lettering.Display;
        foreach (var p in live)
        {
            // Jumps out past full size in four frames, holds, then shrinks to nothing
            float t = p.Age / (float)p.Def.Frames, grow = p.Age < 4 ? 0.45f + 0.75f * (p.Age + 1) / 4 : p.Age < 7 ? 1.2f - 0.2f * (p.Age - 3) / 3 : t > 0.72f ? MathF.Max(0.02f, 1 - (t - 0.72f) / 0.28f) : 1;
            int px = (int)(46 * p.Def.Size * u); float wide = p.Word == "" ? px * 1.2f : font.GetStringSize(p.Word, HorizontalAlignment.Left, -1, px).X; float rx = wide * 0.5f + px * 0.95f, ry = p.Word == "" ? rx : px * 1.25f;
            var at = place(p.At); at.X = Math.Clamp(at.X, rx + 8, size.X - rx - 8); at.Y = Math.Clamp(at.Y, ry + 70 * u, size.Y - 190 * u);
            c.DrawSetTransform(at, p.Turn, Vector2.One * grow);
            var burst = new Color(p.Def.Burst); var ink = new Color(0.08f, 0.05f, 0.1f);
            c.DrawColoredPolygon(Star(13, rx + 7 * u, ry + 7 * u, 0.70f, p.Seed), ink); c.DrawColoredPolygon(Star(13, rx, ry, 0.70f, p.Seed), burst); c.DrawColoredPolygon(Star(13, rx * 0.80f, ry * 0.80f, 0.72f, p.Seed), burst.Lightened(0.32f));
            if (p.Word == "") continue;
            var b = new Vector2(-wide / 2, px * 0.36f); c.DrawStringOutline(font, b + new Vector2(3, 4) * u, p.Word, HorizontalAlignment.Left, -1, px, (int)(15 * u), ink); c.DrawStringOutline(font, b, p.Word, HorizontalAlignment.Left, -1, px, (int)(15 * u), ink); c.DrawString(font, b, p.Word, HorizontalAlignment.Left, -1, px, new(p.Def.Fill));
        }
        c.DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }
}
