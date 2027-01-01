using Godot;
using StanleyCup.Core;

namespace StanleyCup;

/// Puffs, sparks, launch trails, KO blasts, and the models for projectiles and traps.
public sealed partial class Fx : Node3D
{
    sealed class Bit { public MeshInstance3D Node = null!; public StandardMaterial3D Mat = null!; public Vector3 Pos, Vel, Size; public float Life, Age, Grow, Drag; public Color C; public bool Soft; public float Seed, Heat; }
    readonly List<Bit> live = [];
    readonly Stack<Bit> spare = [], clouds = [];     // solid drops and sparks, and billows of smoke
    public static readonly StringName Tint = "tint", Stage = "state"; static readonly QuadMesh Sheet = new() { Size = new(2, 2) }; static readonly ShaderMaterial Smoke = new() { Shader = GD.Load<Shader>("res://shaders/smoke.gdshader") };
    readonly Dictionary<Entity, Node3D> models = [];
    readonly Random rng = new(1);

    /// One billow of smoke. Tint is its colour; Stage holds its age from 0 to 1, a random number, and how hot it is.
    public static MeshInstance3D Billow(Node3D on) { var n = new MeshInstance3D { Mesh = Sheet, MaterialOverride = Smoke, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, ExtraCullMargin = 1 }; on.AddChild(n); return n; }
    /// Sparks and streaks taper to a point at both ends.
    static readonly ArrayMesh Spark = Streak(); static ArrayMesh Streak() { var m = new ArrayMesh(); Sculptor.Pipe(m, [new(-1, 0, 0), new(-0.3f, 0, 0), new(0.3f, 0, 0), new(1, 0, 0)], t => 0.004f + MathF.Pow(MathF.Max(0, MathF.Sin(MathF.PI * MathF.Pow(t, 0.8f))), 1.6f), rings: 14, round: 8); return m; }
    static Mesh? round;

    float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);

    void Add(Vector3 pos, Vector3 vel, Vector3 size, float life, Color c, float grow = 0, float drag = 0.9f, Vector3 rot = default)
    {
        if (live.Count > 500) return;
        bool soft = size.X == size.Y && size.Y == size.Z && size.X > 0.085f;
        if (!(soft ? clouds : spare).TryPop(out var b) && soft)
        {
            b = new Bit { Soft = true, Node = Billow(this) };
        }
        else if (b == null)
        {
            b = new Bit { Mat = Mats.Flat(new(1, 1, 1, 0.99f)) };
            b.Node = Mats.Ball(this, b.Mat, default, Vector3.One);
            b.Node.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        }
        if (!soft) { round ??= b.Node.Mesh; b.Node.Mesh = size.X > size.Y * 1.8f ? Spark : round; }
        b!.Seed = R(0, 1); b.Heat = c.R > 0.95f && c.B < 0.55f ? 1 : 0; b.Pos = pos; b.Vel = vel; b.Size = size; b.Life = life; b.Age = 0; b.Grow = grow; b.Drag = drag; b.C = c;
        b.Node.RotationDegrees = rot; b.Node.Visible = true;
        live.Add(b);
        Place(b);
    }

    static void Place(Bit b)
    {
        float t = b.Age / b.Life;
        b.Node.Position = b.Pos;
        if (b.Soft)
        {
            b.Node.Scale = b.Size * 2.1f * (0.75f + (b.Grow > 0 ? b.Grow : 0.45f) * t); b.Node.SetInstanceShaderParameter(Tint, b.C with { A = MathF.Min(1, b.C.A) }); b.Node.SetInstanceShaderParameter(Stage, new Vector4(t, b.Seed, b.Heat, 0)); return;
        }
        b.Node.Scale = b.Size * MathF.Max(0.02f, b.Grow > 0 ? 1 + b.Grow * t : 1 - t * t);
        var c = b.C; c.A *= 1 - t * t; b.Mat.AlbedoColor = c;
    }

    public void Dust(System.Numerics.Vector2 p, int n, float dir = 0)
    {
        for (int i = 0; i < n; i++)
            Add(new(p.X + R(-0.2f, 0.2f), p.Y + 0.08f, R(-0.2f, 0.4f)), new(dir * R(1, 3) + R(-1.6f, 1.6f), R(0.3f, 1.4f), 0), Vector3.One * R(0.08f, 0.17f), R(12, 22), new(1, 0.98f, 0.9f, 0.85f));
    }

    public void OnEvents(World w)
    {
        foreach (var e in w.Events)
        {
            var p = new Vector3(e.Pos.X, e.Pos.Y, 0.5f);
            switch (e.Type)
            {
                case Ev.Hit:
                {
                    float s = 0.35f + e.Value * 0.055f;
                    Add(p, default, Vector3.One * s * 0.38f, 5, new(1, 1, 0.85f, 0.85f), 0.7f);
                    int n = 5 + (int)(e.Value * 0.6f);
                    for (int i = 0; i < n; i++)
                    {
                        float a = i * 360f / n + R(-12, 12); float ra = Mathf.DegToRad(a);
                        var d = new Vector3(MathF.Cos(ra), MathF.Sin(ra), 0);
                        Add(p + d * s * 0.5f, d * (6 + e.Value * 0.7f), new(s * R(0.4f, 0.75f), 0.045f + s * 0.04f, 0.03f), R(9, 15), i % 2 == 0 ? new(1, 0.85f, 0.25f) : new(1, 0.5f, 0.2f), 0, 0.86f, new(0, 0, a));
                    }
                    break;
                }
                case Ev.Launched when e.Value > 20:
                    for (int i = 0; i < 6; i++) Add(p, new(R(-3, 3), R(-1, 3), 0), Vector3.One * R(0.12f, 0.25f), 20, new(1, 1, 1, 0.8f));
                    break;
                case Ev.Jump: Dust(e.Pos, 5); break;
                case Ev.DoubleJump:
                    for (int i = 0; i < 10; i++) { float a = i * MathF.Tau / 10; Add(p + new Vector3(0, 0, -0.4f), new(MathF.Cos(a) * 4, MathF.Sin(a) * 1.1f, 0), Vector3.One * 0.09f, 14, new(1, 1, 1, 0.9f)); }
                    break;
                case Ev.Land: Dust(e.Pos, e.Value > 9 ? 8 : 4); break;
                case Ev.Dash: Dust(e.Pos, 5, -e.Value); break;
                case Ev.FastFall: Add(p + new Vector3(0, 1.6f, 0), default, Vector3.One * 0.22f, 9, new(1, 1, 0.7f, 0.95f), 0.6f); break;
                case Ev.Tech: for (int i = 0; i < 10; i++) { float a = i * MathF.Tau / 10; Add(p + new Vector3(0, 0.3f, 0), new(MathF.Cos(a) * 5, MathF.Sin(a) * 5, 0), new(0.1f, 0.1f, 0.1f), 14, new(0.5f, 0.95f, 1)); } break;
                case Ev.Bonk: Dust(e.Pos, 9); break;
                case Ev.ChargeFull: for (int i = 0; i < 12; i++) { float a = i * MathF.Tau / 12; Add(p + new Vector3(MathF.Cos(a), 1 + MathF.Sin(a), 0), new(-MathF.Cos(a) * 3, -MathF.Sin(a) * 3, 0), Vector3.One * 0.08f, 16, new(1, 0.85f, 0.3f)); } break;
                case Ev.Spawn: case Ev.Vanish: Dust(e.Pos, 7); break;
                case Ev.Swing when e.Text == "special_neutral" && w.Fighters[e.Fighter].Def.Name == "Perfect Tom":
                {
                    int f = w.Fighters[e.Fighter].Facing;
                    for (int i = 0; i < 26; i++) { float a = R(1.05f, 1.75f); Add(new(e.Pos.X + 0.4f * f, e.Pos.Y + 1.9f, 0.4f), new(MathF.Cos(a) * R(4, 12) * f, MathF.Sin(a) * R(3, 9), 0), Vector3.One * 0.05f * R(1, 2), R(14, 24), new(1, 0.98f, R(0.5f, 1))); }
                    break;
                }
                case Ev.Block: for (int i = 0; i < 6; i++) { float a = R(0, 6.28f); Add(p, new(MathF.Cos(a) * 5, MathF.Sin(a) * 5, 0), Vector3.One * 0.07f, 10, new(0.8f, 0.95f, 1)); } break;
                case Ev.ShieldBreak: for (int i = 0; i < 26; i++) { float a = i * MathF.Tau / 26; Add(p + new Vector3(0, 0.6f, 0), new(MathF.Cos(a) * R(5, 11), MathF.Sin(a) * R(5, 11), 0), new(0.16f, 0.09f, 0.03f), R(18, 32), new(0.6f, 0.9f, 1), 0, 0.92f, new(0, 0, Mathf.RadToDeg(a))); } break;
                case Ev.Reflect: for (int i = 0; i < 10; i++) { float a = i * MathF.Tau / 10; Add(p, new(MathF.Cos(a) * 7, MathF.Sin(a) * 7, 0), Vector3.One * 0.08f, 12, new(1, 0.95f, 0.5f)); } break;
                case Ev.Grab: case Ev.Ledge: Add(p, default, Vector3.One * 0.16f, 8, new(1, 1, 0.8f, 0.9f), 0.8f); break;
                case Ev.Ko: KoBlast(e.Pos, w.Stage); break;
                case Ev.Item: ItemEvent(e, w); break;
            }
        }
        foreach (var f in w.Fighters)
        {
            float sp = f.Launch.Length();
            if (f.Damage >= 100 && f.State is not (State.Dead or State.Out or State.Respawn) && rng.Next(f.Damage >= 150 ? 12 : 24) == 0)
                Add(new(f.Pos.X + R(-0.25f, 0.25f), f.Pos.Y + f.Def.Height * 0.95f, 0.3f), new(R(-1.5f, 1.5f), R(1.5f, 3), 0), Vector3.One * R(0.07f, 0.12f), 22, new(1, 1, 1, 0.75f), 0.8f);
            if (f.State == State.Hitstun && f.Hitstop == 0 && sp > 14 && !Game.Finisher.Trailing(f))
            {
                float s = Math.Clamp(sp / 90, 0.16f, 0.5f);
                Add(new(f.Pos.X, f.Pos.Y + 1, -0.35f), new(R(-0.6f, 0.6f), R(-0.6f, 0.6f), 0), Vector3.One * s, 26, Overlay.SideOf(f) with { A = 0.8f });
            }
        }
        for (int i = live.Count - 1; i >= 0; i--)
        {
            var b = live[i];
            b.Age++;
            if (b.Age >= b.Life) { b.Node.Visible = false; (b.Soft ? clouds : spare).Push(b); live.RemoveAt(i); continue; }
            b.Pos += b.Vel / 60; b.Vel *= b.Drag;
            Place(b);
        }
    }

    void KoBlast(System.Numerics.Vector2 p, StageDef s)
    {
        // A cone of light pointing back in from whichever edge they crossed
        var dir = p.Y <= s.BlastBottom ? Vector3.Up : p.Y >= s.BlastTop ? Vector3.Down : p.X < 0 ? Vector3.Right : Vector3.Left;
        var from = new Vector3(Math.Clamp(p.X, s.BlastLeft + 1, s.BlastRight - 1), Math.Clamp(p.Y, s.BlastBottom + 1, s.BlastTop - 1), 0);
        var side = new Vector3(-dir.Y, dir.X, 0);
        for (int i = 0; i < 70; i++)
        {
            float t = R(0, 1);
            var c = rng.Next(3) switch { 0 => new Color(1, 0.95f, 0.6f), 1 => new Color(1, 0.55f, 0.25f), _ => new Color(1, 1, 1) };
            Add(from + side * R(-0.6f, 0.6f), dir * R(8, 62) + side * R(-7, 7) * (1 - t * 0.5f), Vector3.One * R(0.2f, 0.75f), R(24, 48), c, 0, 0.92f);
        }
        for (int i = 0; i < 3; i++) Add(from + dir * i * 2, dir * 12, Vector3.One * (2.2f - i * 0.4f), 16 + i * 4, new(1, 1, 0.9f, 0.7f), 0.9f);
    }

    /// The steam, paint, snow and so on that a move throws off while it is out.
    public void Puffs(World w, IReadOnlyList<FighterView> views)
    {
        for (int i = 0; i < views.Count; i++)
        {
            var f = w.Fighters[i];
            if (f.Hitstop > 0 || views[i].LookNow is not { Puff: not "" } look || f.Move is not { } m) continue;
            int t = f.MoveFrame - m.Startup;
            if (t < 0 || t > m.Active + 2) continue;
            var h = m.Hits.FirstOrDefault(x => t >= x.From && t <= x.To) ?? m.Hits.FirstOrDefault();
            float hx = h == null ? 0.7f : R(h.X, h.X2 ?? h.X), hy = h == null ? f.Def.Height * 0.6f : R(h.Y, h.Y2 ?? h.Y), r = h?.R ?? 0.4f;
            int n = m.Active > 12 ? 1 : 3;
            for (int k = 0; k < n; k++) Puff(look.Puff, new(f.Pos.X + hx * f.Facing + R(-r, r), f.Pos.Y + hy + R(-r, r), R(0.1f, 0.6f)), f.Facing, views[i].R.Swoosh, r);
        }
    }

    void Puff(string kind, Vector3 p, int dir, Color own, float r)
    {
        float s = 0.6f + r;
        switch (kind)
        {
            case "steam": Add(p, new(dir * R(0, 3), R(1, 4), 0), Vector3.One * R(0.12f, 0.26f) * s, R(16, 30), new(1, 1, 1, 0.8f), 1.1f); break;
            case "mist": Add(p, new(R(-1, 1), R(0, 2), 0), Vector3.One * R(0.16f, 0.3f) * s, R(18, 34), new(0.62f, 0.5f, 0.85f, 0.75f), 0.9f); break;
            case "foam": Add(p, new(dir * R(0, 5), R(2, 7), 0), Vector3.One * R(0.05f, 0.13f) * s, R(14, 26), rng.Next(3) == 0 ? new(1, 0.75f, 0.25f) : new(1, 0.98f, 0.88f), 0, 0.9f); break;
            case "beer": Add(p, new(dir * R(1, 7), R(-1, 5), 0), Vector3.One * R(0.05f, 0.13f) * s, R(12, 26), rng.Next(3) == 0 ? new(1, 0.98f, 0.9f) : new(1, 0.76f, 0.22f), 0, 0.92f); break;
            case "tea": Add(p, new(dir * R(0, 5), R(0, 5), 0), Vector3.One * R(0.05f, 0.12f) * s, R(12, 24), new(0.76f, 0.45f, 0.18f)); break;
            case "water": Add(p, new(R(-8, 8), R(-1, 8), 0), Vector3.One * R(0.04f, 0.09f), R(12, 22), new(0.55f, 0.85f, 1)); break;
            case "paint": Add(p, new(dir * R(0, 7), R(-1, 7), 0), Vector3.One * R(0.06f, 0.16f) * s, R(14, 28), rng.Next(4) == 0 ? new(1, 1, 1) : own); break;
            case "snow": Add(p, new(-dir * R(-2, 6), R(1, 7), 0), Vector3.One * R(0.06f, 0.17f) * s, R(14, 30), rng.Next(3) == 0 ? new(0.75f, 0.92f, 1) : new(1, 1, 1)); break;
            case "dust": Add(new(p.X, p.Y, p.Z), new(R(-4, 4), R(0.5f, 3), 0), Vector3.One * R(0.09f, 0.2f) * s, R(12, 24), new(0.95f, 0.9f, 0.78f, 0.85f)); break;
            case "fire": Add(p, new(R(-2, 2), R(0, 4), 0), Vector3.One * R(0.09f, 0.22f) * s, R(10, 20), rng.Next(3) switch { 0 => new(1, 0.95f, 0.5f), 1 => new(1, 0.62f, 0.18f), _ => new(1, 0.36f, 0.14f) }); break;
            case "spark": { float a = R(0, 6.28f); Add(p, new(MathF.Cos(a) * 9, MathF.Sin(a) * 9, 0), new(R(0.1f, 0.24f), 0.025f, 0.02f), R(6, 13), new(1, 0.92f, 0.45f), 0, 0.88f, new(0, 0, Mathf.RadToDeg(a))); break; }
            case "slice":
                Add(p + new Vector3(R(-0.35f, 0.35f), R(0.2f, 1.4f), 0), new(0, R(5, 11), 0), new(0.022f, R(0.25f, 0.6f), 0.02f), R(8, 16), new(0.85f, 0.95f, 1, 0.9f), 0, 0.94f);
                if (rng.Next(3) == 0) Add(p, new(R(-3, 3), R(3, 8), 0), Vector3.One * R(0.05f, 0.10f), R(10, 18), new(1, 1, 0.8f));
                break;
            case "data": Add(p, new(dir * R(0, 5), R(1, 5), 0), new(R(0.05f, 0.1f), R(0.05f, 0.1f), 0.05f), R(12, 24), rng.Next(3) == 0 ? new(1, 1, 1) : new(0.18f, 0.95f, 0.74f)); break;
            case "star": Add(p, new(R(-4, 4), R(1, 6), 0), Vector3.One * R(0.05f, 0.11f), R(12, 24), new(1, 0.9f, 0.35f)); break;
            case "fur": Add(p, new(R(-4, 4), R(0, 4), 0), new(R(0.08f, 0.16f), 0.03f, 0.03f), R(14, 28), new(0.35f, 0.3f, 0.45f), 0, 0.88f, new(0, 0, R(0, 180))); break;
            case "leaf": Add(p, new(dir * R(-1, 6), R(0, 5), 0), new(R(0.10f, 0.18f), R(0.06f, 0.09f), 0.02f), R(22, 44), rng.Next(3) switch { 0 => new(0.92f, 0.36f, 0.12f), 1 => new(1, 0.66f, 0.16f), _ => new(0.75f, 0.22f, 0.12f) }, 0, 0.92f, new(0, 0, R(0, 180))); break;
            case "crumb": Add(p, new(dir * R(-1, 5), R(2, 7), 0), Vector3.One * R(0.04f, 0.10f) * s, R(18, 34), new(rng.Next(4) switch { 0 => "4a2817", 1 => "f3d08a", _ => "c98a45" }), 0, 0.96f); break;
            case "bubble": Add(p, new(dir * R(-1, 4), R(1, 5), 0), Vector3.One * R(0.06f, 0.16f) * s, R(18, 36), rng.Next(3) switch { 0 => new(1, 1, 1, 0.85f), 1 => new(1, 0.72f, 0.86f, 0.8f), _ => new(0.70f, 0.88f, 1, 0.8f) }, 0.4f, 0.95f); break;
            case "strand": Add(p, new(R(-5, 5), R(0, 6), 0), new(R(0.10f, 0.22f), 0.016f, 0.016f), R(16, 32), new(0.10f, 0.07f, 0.06f), 0, 0.92f, new(0, 0, R(0, 180))); break;
            case "feather": Add(p, new(R(-4, 4), R(0, 4), 0), new(R(0.08f, 0.15f), 0.04f, 0.02f), R(24, 44), new(1, 1, 1), 0, 0.92f, new(0, 0, R(0, 180))); break;
            case "soul": Add(p, new(dir * R(0, 3), R(1, 5), 0), Vector3.One * R(0.05f, 0.15f) * s, R(14, 28), new(rng.Next(3) switch { 0 => "dffff3", 1 => "5cf2c4", _ => "1b7f78" }), 0.5f, 0.92f); break;
            case "ink": Add(p, new(dir * R(0, 5), R(-1, 4), 0), Vector3.One * R(0.06f, 0.18f) * s, R(12, 26), new(rng.Next(3) == 0 ? "a57bff" : "2a1245"), 0.3f, 0.9f); break;
            case "sand": Add(p, new(dir * R(1, 7), R(2, 7), 0), Vector3.One * R(0.03f, 0.10f) * s, R(14, 28), new(rng.Next(3) switch { 0 => "f3dca0", 1 => "dcb871", _ => "c79f58" }), -0.6f, 0.93f); break;
            case "grass": Add(p - new Vector3(0, 0.25f, 0), new(dir * R(1, 6), R(2, 6), 0), new Vector3(0.12f, 0.03f, 0.03f) * s, R(14, 26), new(rng.Next(2) == 0 ? "5fa83a" : "8ccf52"), 0, 0.93f, new(0, 0, R(0, 180))); break;
            case "straw": Add(p, new(dir * R(-1, 4), R(2, 6), 0), new Vector3(0.14f, 0.03f, 0.03f) * s, R(18, 34), new(rng.Next(2) == 0 ? "e0b650" : "b5862e"), 0, 0.95f); break;
            case "chalk": Add(p, new(dir * R(0, 5), R(0, 3), 0), Vector3.One * R(0.05f, 0.13f) * s, R(14, 26), new(1, 1, 1, 0.7f), 0.9f, 0.9f); break;
            case "smoke": { float g = R(0.55f, 0.85f); Add(p, new(-dir * R(-1, 4), R(0.5f, 3), 0), Vector3.One * R(0.10f, 0.26f) * s, R(18, 34), new(g, g, g * 1.03f, 0.7f), 1.1f, 0.94f); break; }
            case "notes": if (rng.Next(3) > 0) { var c = rng.Next(3) switch { 0 => new Color(1, 0.95f, 0.75f), 1 => new Color(1, 0.76f, 0.24f), _ => new Color(0.36f, 0.66f, 1) }; var v = new Vector3(dir * R(1, 5), R(1, 5), 0); float q = R(0.8f, 1.4f); Add(p, v, new(0.085f * q, 0.060f * q, 0.04f), 30, c, 0, 0.95f, new(0, 0, 22)); Add(p + new Vector3(0.07f, 0.16f, 0) * q, v, new(0.014f, 0.17f * q, 0.014f), 30, c, 0, 0.95f); Add(p + new Vector3(0.12f, 0.29f, 0) * q, v, new(0.06f * q, 0.022f, 0.014f), 30, c, 0, 0.95f, new(0, 0, -34)); } break;
            case "sleep": if (rng.Next(4) == 0) Add(p + new Vector3(0, 0.4f, 0), new(R(0, 1), 2, 0), Vector3.One * R(0.08f, 0.13f), 34, new(0.8f, 0.8f, 1, 0.8f), 0.8f, 0.97f); break;
        }
    }

    // ---------------------------------------------------------------- projectiles and traps

    /// Lettering turned to face the camera again after the thing it is on has been turned round.
    public static void ReadRight(Node3D n) { foreach (var c in n.FindChildren("read*", "Node3D", true, false)) ((Node3D)c).GlobalRotation = new(0, 0, ((Node3D)c).GlobalRotation.Z); }

    /// Points a balloon or a slip left or right. It is turned in the plane of the screen so that its front always faces the camera, and its words stay upright.
    public static void Speak(Node3D n, bool left) { n.RotationDegrees = new(0, 0, left ? 180 : 0); foreach (var c in n.FindChildren("read*", "Node3D", true, false)) ((Node3D)c).RotationDegrees = new(0, 0, left ? 180 : 0); }

    public void DrawEntities(World w, float k, float time)
    {
        DrawExtras(w, k, time);
        foreach (var e in w.Entities) if (!models.ContainsKey(e)) { var n = Props.Build(e.Def.Model, Own(e.Owner)) ?? Props.Build("tennis_ball", Colors.White)!; AddChild(n); models[e] = n; }
        foreach (var gone in models.Keys.Where(e => e.Dead || !w.Entities.Contains(e)).ToList()) { models[gone].QueueFree(); models.Remove(gone); }
        foreach (var (e, n) in models)
        {
            var back = e.Hitstop > 0 ? default : e.Vel / 60 * (k - 1);
            string id = e.Def.Model;
            n.Position = new(e.Pos.X + back.X, e.Pos.Y - (id == "snare" ? 0.1f : id == "puddle" ? e.Def.Y - 0.02f : id == "stag" ? 0 : 0) + back.Y, 0);
            float t = e.Age + k;
            float pop = id == "bank_ball" ? 1 : MathF.Min(1, e.Age / 5f);
            n.Scale = Vector3.One * (e.Def.ArmDelay > 0 && !e.Armed ? 0.3f + 0.7f * e.Age / e.Def.ArmDelay : MathF.Max(0.05f, pop));
            if (e.Def.Life - e.Age < 30 && e.Def.Speed == 0) n.Visible = e.Age % 6 < 4;
            switch (id)
            {
                case "stag":
                    n.RotationDegrees = new(0, e.Facing > 0 ? -18 : 198, 0);
                    for (int i = 0; i < 4; i++) n.GetNode<Node3D>("leg" + i).RotationDegrees = new(0, 0, MathF.Sin(t * 0.42f + (i < 2 ? 0 : 2.2f) + i % 2 * 0.5f) * 48);
                    n.Position += new Vector3(0, MathF.Abs(MathF.Sin(t * 0.42f)) * 0.16f, 0); break;
                case "volleyball": case "spike_ball": case "tennis_ball": case "hairball": case "spare_wheel": case "cookie": n.RotationDegrees = new(0, 0, -t * 14 * e.Facing); break;
                case "top_hat": n.RotationDegrees = new(12, t * 26, 0); break;
                case "curl_cream": { float b = MathF.Sin(t * 0.55f) * 0.12f; n.Scale *= new Vector3(1 + b, 1 - b, 1); n.RotationDegrees = new(0, t * 9, -t * 6 * e.Facing); break; }
                case "shampoo": n.RotationDegrees = new(0, -25, e.Grounded ? 4 * MathF.Sin(t * 0.25f) : -t * 12 * e.Facing); break;
                case "rocket_sled": case "luc_sled": RideSled(n, e, t); break;
                case "bat":
                    n.RotationDegrees = new(0, e.Facing > 0 ? -20 : 200, 0); float w1 = MathF.Sin(t * 0.7f) * 46;
                    n.GetNode<Node3D>("wingL").RotationDegrees = new(w1, 0, 0); n.GetNode<Node3D>("wingR").RotationDegrees = new(-w1, 0, 0); break;
                case "fly_by": n.RotationDegrees = new(14 * MathF.Sin(t * 0.12f), e.Vel.X >= 0 ? -14 : 194, Mathf.RadToDeg(MathF.Atan2(e.Vel.Y, MathF.Abs(e.Vel.X) + 0.01f))); if (n.FindChild("spinner", true, false) is Node3D blades) blades.RotationDegrees = new(t * 47, 0, 0); if (e.Hitstop == 0) Puff("steam", n.Position + new Vector3(-0.6f * e.Facing, 0, 0), 0, Colors.White, -0.2f); break;
                case "insult": n.Scale *= 1 + 0.07f * MathF.Sin(t * 1.3f); Speak(n, e.Vel.X < 0); break;
                case "shell": n.RotationDegrees = new(0, e.Vel.X >= 0 ? 0 : 180, Mathf.RadToDeg(MathF.Atan2(e.Vel.Y, MathF.Abs(e.Vel.X) + 0.01f))); if (e.Hitstop == 0) Puff("smoke", n.Position, 0, Colors.White, -0.2f); break;
                case "sine": n.RotationDegrees = new(0, e.Vel.X >= 0 ? 0 : 180, 0); if (e.Hitstop == 0 && e.Age % 2 == 0) Puff("chalk", n.Position + new Vector3(-0.3f * e.Facing, 0, 0), 0, Colors.White, -0.45f); break;
                case "bank_ball": n.RotationDegrees = new(0, 0, -t * 13 * e.Facing); break;
                case "hex_mark": { float up = e.Armed ? 0.82f + 0.10f * MathF.Sin(t * 0.14f) : 0.05f; if (n.GetNodeOrNull<Node3D>("hand") is { } hand) { hand.Scale = new(1, up, 1); hand.RotationDegrees = new(0, 0, 6 * MathF.Sin(t * 0.09f)); } if (n.GetNodeOrNull<Node3D>("ring") is { } ring) ring.RotationDegrees = new(0, t * 2, 0); if (e.Age % 9 == 0) Puff("soul", n.Position, 0, Colors.White, -0.4f); break; }
                case "question": n.RotationDegrees = new(0, 0, 9 * MathF.Sin(t * 0.35f)); if (e.Hitstop == 0 && e.Age % 2 == 0) Puff("ink", n.Position, 0, Colors.White, -0.3f); break;
                case "straw_man": { n.RotationDegrees = new(0, e.Vel.X >= 0 ? 0 : 180, -8 + 5 * MathF.Sin(t * 0.9f)); n.Position += new Vector3(0, 0.10f * MathF.Abs(MathF.Sin(t * 0.45f)), 0); foreach (int s in new[] { -1, 1 }) if (n.GetNodeOrNull<Node3D>(s > 0 ? "leg_a" : "leg_b") is { } leg) leg.RotationDegrees = new(0, 0, s * 42 * MathF.Sin(t * 0.45f)); break; }
                case "pi_pie": n.RotationDegrees = new(0, 0, e.Armed ? 5 * MathF.Sin(t * 0.5f) : 0); break;
                case "drone": n.RotationDegrees = new(0, e.Facing > 0 ? -20 : 200, -10); break;
                case "puddle": case "snare": break;
                case "beer_can": n.RotationDegrees = new(0, -20, e.Armed ? 7 * MathF.Sin(t * 1.3f) : 26 * MathF.Sin(t * 1.9f)); break;
                case "rifle_shot": case "paintball": case "bottle_rocket": n.RotationDegrees = new(0, e.Vel.X >= 0 ? 0 : 180, Mathf.RadToDeg(MathF.Atan2(e.Vel.Y, MathF.Abs(e.Vel.X) + 0.01f))); break;
                default: n.RotationDegrees = new(0, e.Facing > 0 ? -12 : 12, MathF.Sin(t * 0.2f) * 6); break;
            }
            if (id == "bottle_rocket" && e.Hitstop == 0) Puff("fire", n.Position + new Vector3(-0.4f * e.Facing, 0, 0), e.Facing, Colors.White, 0);
        }
    }

    /// Amelia on Luc's sled: she leans into the ride, her hair streams out behind, and a hit gets a double thumbs-up.
    void RideSled(Node3D n, Entity e, float t)
    {
        n.RotationDegrees = new(0, e.Facing > 0 ? -22 : 202, MathF.Sin(t * 0.9f) * 2.5f); n.Position += new Vector3(0, 0.05f * MathF.Abs(MathF.Sin(t * 0.7f)), 0);
        bool cheer = e.Hit.Count > 0; foreach (int s in new[] { 0, 1 }) { n.GetNode<Node3D>("rider/hold" + s).Visible = !cheer; n.GetNode<Node3D>("rider/thumb" + s).Visible = cheer; }
        n.GetNode<Node3D>("rider").RotationDegrees = new(0, 0, cheer ? 10 + 4 * MathF.Sin(t * 1.2f) : -14); n.GetNode<Node3D>("flame").Scale = Vector3.One * (0.8f + 0.35f * MathF.Abs(MathF.Sin(t * 2.3f)));
        if (e.Hitstop == 0) for (int i = 0; i < 2; i++) Puff("fire", n.Position + new Vector3(-1.05f * e.Facing, 0.32f, 0), -e.Facing, Colors.White, 0.35f);
    }

    public List<Color> Colours = [];     // each fighter's own effect colour
    Color Own(int i) => i >= 0 && i < Colours.Count ? Colours[i] : Colors.White;

    public void Clear() { ClearExtras(); foreach (var n in models.Values) n.QueueFree(); models.Clear(); foreach (var b in live) { b.Node.Visible = false; (b.Soft ? clouds : spare).Push(b); } live.Clear(); }
}
