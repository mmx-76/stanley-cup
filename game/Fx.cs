using Godot;
using StanleyCup.Core;

namespace StanleyCup;

/// Puffs, sparks, launch trails, KO blasts, and the models for projectiles and traps.
public sealed partial class Fx : Node3D
{
    sealed class Bit { public MeshInstance3D Node = null!; public StandardMaterial3D Mat = null!; public Vector3 Pos, Vel, Size; public float Life, Age, Grow, Drag; public Color C; }
    readonly List<Bit> live = [];
    readonly Stack<Bit> spare = [];
    readonly Dictionary<Entity, Node3D> models = [];
    readonly Random rng = new(1);

    float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);

    void Add(Vector3 pos, Vector3 vel, Vector3 size, float life, Color c, float grow = 0, float drag = 0.9f, Vector3 rot = default)
    {
        if (live.Count > 500) return;
        if (!spare.TryPop(out var b))
        {
            b = new Bit { Mat = Mats.Flat(new(1, 1, 1, 0.99f)) };
            b.Node = Mats.Ball(this, b.Mat, default, Vector3.One);
            b.Node.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        }
        b.Pos = pos; b.Vel = vel; b.Size = size; b.Life = life; b.Age = 0; b.Grow = grow; b.Drag = drag; b.C = c;
        b.Node.RotationDegrees = rot; b.Node.Visible = true;
        live.Add(b);
        Place(b);
    }

    static void Place(Bit b)
    {
        float t = b.Age / b.Life;
        b.Node.Position = b.Pos;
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
                case Ev.Swing when e.Text == "special_neutral":
                {
                    int f = w.Fighters[e.Fighter].Facing;
                    for (int i = 0; i < 16; i++) { float a = R(-0.5f, 0.35f); Add(new(e.Pos.X + 0.4f * f, e.Pos.Y + 1.6f, 0.4f), new(MathF.Cos(a) * R(4, 12) * f, MathF.Sin(a) * R(3, 9), 0), Vector3.One * 0.05f * R(1, 2), R(14, 24), new(1, 0.98f, R(0.5f, 1))); }
                    break;
                }
                case Ev.Ko: KoBlast(e.Pos, w.Stage); break;
            }
        }
        foreach (var f in w.Fighters)
        {
            float sp = f.Launch.Length();
            if (f.State == State.Hitstun && f.Hitstop == 0 && sp > 14)
            {
                float s = Math.Clamp(sp / 90, 0.16f, 0.5f);
                Add(new(f.Pos.X, f.Pos.Y + 1, -0.35f), new(R(-0.6f, 0.6f), R(-0.6f, 0.6f), 0), Vector3.One * s, 26, f.Id == 0 ? new(1, 0.62f, 0.45f, 0.8f) : new(0.55f, 0.78f, 1, 0.8f));
            }
        }
        for (int i = live.Count - 1; i >= 0; i--)
        {
            var b = live[i];
            b.Age++;
            if (b.Age >= b.Life) { b.Node.Visible = false; spare.Push(b); live.RemoveAt(i); continue; }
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

    // ---------------------------------------------------------------- stag and snare

    public void DrawEntities(World w, float k)
    {
        foreach (var e in w.Entities) if (!models.ContainsKey(e)) models[e] = e.Def.Model == "stag" ? Stag() : Snare();
        foreach (var gone in models.Keys.Where(e => e.Dead || !w.Entities.Contains(e)).ToList()) { models[gone].QueueFree(); models.Remove(gone); }
        foreach (var (e, n) in models)
        {
            var back = e.Hitstop > 0 ? default : e.Vel / 60 * (k - 1);
            n.Position = new(e.Pos.X + back.X, e.Pos.Y - (e.Def.Model == "snare" ? 0.1f : 0) + back.Y, 0);
            n.RotationDegrees = new(0, e.Facing > 0 ? -18 : 198, 0);
            if (e.Def.Model == "stag")
            {
                float t = (e.Age + k) * 0.42f;
                for (int i = 0; i < 4; i++) n.GetNode<Node3D>("leg" + i).RotationDegrees = new(0, 0, MathF.Sin(t + (i < 2 ? 0 : 2.2f) + i % 2 * 0.5f) * 48);
                n.Position += new Vector3(0, MathF.Abs(MathF.Sin(t)) * 0.16f, 0);
                float pop = MathF.Min(1, e.Age / 5f); n.Scale = Vector3.One * MathF.Max(0.05f, pop);
            }
            else n.Scale = Vector3.One * (e.Armed ? 1 : 0.3f + 0.7f * e.Age / e.Def.ArmDelay);
        }
    }

    Node3D Stag()
    {
        var n = new Node3D(); AddChild(n);
        var coat = Mats.Make(new("a8622f")); var pale = Mats.Make(new("f0d2a4")); var horn = Mats.Make(new("f3e3bd"), 0.016f); var hoof = Mats.Make(new("3a2618")); var black = Mats.Make(new("1c1418"), 0); var white = Mats.Make(new("ffffff"), 0); var red = Mats.Make(new("e2402f"));
        Mats.Capsule(n, coat, new(-0.15f, 0.98f, 0), 0.31f, 1.25f, new(0, 0, 90));
        Mats.Ball(n, pale, new(0.36f, 0.95f, 0), new(0.26f, 0.30f, 0.26f));
        Mats.Ball(n, pale, new(-0.80f, 1.12f, 0), new(0.13f, 0.17f, 0.10f), new(0, 0, 30));
        Mats.Capsule(n, coat, new(0.55f, 1.32f, 0), 0.16f, 0.72f, new(0, 0, -38));
        Mats.Ring(n, red, new(0.55f, 1.28f, 0), 0.19f, 0.05f, new(0, 0, -38));
        Mats.Ball(n, coat, new(0.82f, 1.62f, 0), new(0.25f, 0.19f, 0.18f), new(0, 0, -14));
        Mats.Ball(n, pale, new(1.04f, 1.54f, 0), new(0.15f, 0.12f, 0.13f));
        Mats.Ball(n, black, new(1.17f, 1.58f, 0), new(0.05f, 0.045f, 0.06f));
        foreach (int s in new[] { -1, 1 })
        {
            Mats.Ball(n, white, new(0.94f, 1.71f, 0.12f * s), new(0.05f, 0.07f, 0.05f));
            Mats.Ball(n, black, new(0.98f, 1.71f, 0.14f * s), new(0.022f, 0.035f, 0.025f));
            Mats.Ball(n, coat, new(0.68f, 1.76f, 0.22f * s), new(0.06f, 0.05f, 0.14f), new(-20 * s, 0, 0));
            Mats.Capsule(n, horn, new(0.66f, 2.02f, 0.22f * s), 0.035f, 0.62f, new(28 * s, 0, 16));
            Mats.Capsule(n, horn, new(0.80f, 2.06f, 0.27f * s), 0.03f, 0.34f, new(20 * s, 0, -46));
            Mats.Capsule(n, horn, new(0.74f, 2.28f, 0.36f * s), 0.03f, 0.34f, new(40 * s, 0, -40));
            Mats.Capsule(n, horn, new(0.52f, 2.28f, 0.36f * s), 0.03f, 0.30f, new(30 * s, 0, 40));
        }
        for (int i = 0; i < 4; i++)
        {
            var leg = new Node3D { Name = "leg" + i, Position = new(i < 2 ? 0.30f : -0.60f, 0.86f, i % 2 == 0 ? 0.16f : -0.16f) }; n.AddChild(leg);
            Mats.Capsule(leg, coat, new(0, -0.33f, 0), 0.075f, 0.76f);
            Mats.Ball(leg, hoof, new(0.02f, -0.76f, 0), new(0.10f, 0.08f, 0.09f));
        }
        return n;
    }

    Node3D Snare()
    {
        var n = new Node3D(); AddChild(n);
        var rope = Mats.Make(new("e0b65e"), 0.016f); var peg = Mats.Make(new("7a4a25"), 0.016f);
        Mats.Ring(n, rope, new(0, 0.06f, 0), 0.46f, 0.04f);
        Mats.Ball(n, rope, new(0.46f, 0.08f, 0), Vector3.One * 0.08f);
        Mats.Cone(n, peg, new(-0.56f, 0.12f, 0), 0.03f, 0.06f, 0.32f, new(0, 0, 14));
        return n;
    }

    public void Clear() { foreach (var n in models.Values) n.QueueFree(); models.Clear(); }
}
