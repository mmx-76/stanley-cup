using Godot;
using StanleyCup.Core;

namespace StanleyCup;

/// Items, hazards and the effects that go with them.
public sealed partial class Fx
{
    readonly Dictionary<Item, Node3D> drops = [];
    Node3D? hazard;
    OmniLight3D? lamp;
    string hazardKind = "";
    readonly List<Node3D> snow = [];
    public Main Game = null!;

    void ItemEvent(GameEvent e, World w)
    {
        var p = new Vector3(e.Pos.X, e.Pos.Y, 0.5f);
        switch (e.Text)
        {
            case "eat": for (int i = 0; i < 14; i++) Add(p + new Vector3(R(-0.5f, 0.5f), R(-0.8f, 0.8f), 0), new(0, R(1.5f, 3.5f), 0), Vector3.One * R(0.06f, 0.13f), R(20, 34), new(0.45f, 1, 0.55f)); break;
            case "take": case "place": case "float": case "fade": Dust(e.Pos, 6); break;
            case "drop": for (int i = 0; i < 8; i++) { float a = i * MathF.Tau / 8; Add(p, new(MathF.Cos(a) * 3, MathF.Sin(a) * 3, 0), Vector3.One * 0.08f, 14, new(1, 0.95f, 0.6f)); } break;
            case "bounce": for (int i = 0; i < 12; i++) Add(p, new(R(-2, 2), R(4, 14), 0), new(0.06f, 0.3f, 0.06f), R(14, 24), new(0.6f, 0.95f, 1)); break;
            case "pop": for (int i = 0; i < 18; i++) { float a = i * MathF.Tau / 18; Add(p, new(MathF.Cos(a) * R(4, 9), MathF.Sin(a) * R(4, 9), 0), new(0.16f, 0.07f, 0.03f), R(14, 24), i % 2 == 0 ? Own(e.Fighter) : Colors.White, 0, 0.88f, new(0, 0, i * 20)); } break;
            case "burst":
                Add(p, default, Vector3.One * 0.8f, 10, new(1, 0.97f, 0.85f, 0.9f), 1.4f);
                for (int i = 0; i < 36; i++) { float a = R(0, MathF.Tau); Add(p, new(MathF.Cos(a) * R(4, 14), MathF.Sin(a) * R(4, 14) + 2, 0), Vector3.One * R(0.08f, 0.24f), R(20, 38), (i % 3) switch { 0 => new("5a3222"), 1 => new("fff3dc"), _ => new("e2402f") }, 0, 0.9f); }
                break;
        }
    }

    void DrawExtras(World w, float k, float time)
    {
        foreach (var i in w.Drops) if (!drops.ContainsKey(i)) { var n = Props.Build(i.Def.Model, Own(i.Owner)) ?? new Node3D(); AddChild(n); drops[i] = n; }
        foreach (var gone in drops.Keys.Where(i => i.Gone || !w.Drops.Contains(i)).ToList()) { drops[gone].QueueFree(); drops.Remove(gone); }
        foreach (var (i, old) in drops.ToList())
        {
            var n = old;
            if (i.Def.Rise > 0 && i.State == ItemState.Used && n.GetNodeOrNull("decoy") == null)
            {
                // Once let go, it blows up into a copy of whoever let it go
                n.QueueFree(); n = new Node3D(); AddChild(n); drops[i] = n;
                var s = i.Owner < Game.Playing.Length ? Game.Playing[i.Owner] : Game.Slots[0];
                int skin = i.Owner < Game.Playing.Length ? Main.SkinOf(Game.Playing, i.Owner) : 0;
                var rig = Models.Build(s.Fighter, skin); rig.Turn.Name = "decoy"; n.AddChild(rig.Turn);
                var pose = Game.Book(s.Fighter)["guard"].Copy(); rig.Show(pose, true); rig.Turn.RotationDegrees = new(0, w.Fighters[i.Owner].Facing > 0 ? -28 : -152, 0); rig.Turn.Scale = Vector3.One * rig.Size;
                Mats.Cone(n, Mats.Make(new("ffffff"), 0), new(0, -0.5f, 0), 0.012f, 0.012f, 1);
            }
            bool held = i.State == ItemState.Held;
            var at = held ? w.Fighters[i.Owner].Pos + new System.Numerics.Vector2(0, w.Fighters[i.Owner].Def.Height + 0.12f) : i.Pos + i.Vel / 60 * (k - 1);
            n.Position = new(at.X, at.Y, held ? 0.2f : 0.35f);
            float t = i.Age + k;
            n.Visible = !(held && w.Fighters[i.Owner].State is State.Dead or State.Out) && !(i.State == ItemState.Lying && i.Age > w.Rules.ItemLife - 180 && i.Age % 12 < 5);
            bool wait = i.State is ItemState.Falling or ItemState.Lying;
            float size = wait ? 1.25f + 0.08f * MathF.Sin(time * 5) : 1;
            if (i.Def.Burst > 0 && i.State == ItemState.Used) { size = 1 + 0.18f * MathF.Sin(t * t * 0.004f); n.RotationDegrees = new(0, 0, i.Vel.Length() > 1 ? -t * 13 * MathF.Sign(i.Vel.X) : 0); }
            else if (i.Def.Rise > 0 && i.State == ItemState.Used) { size = MathF.Min(1, 0.2f + i.Age / 20f); n.RotationDegrees = new(0, 0, 7 * MathF.Sin(time * 2)); }
            else n.RotationDegrees = new(0, wait ? time * 60 : 0, 0);
            n.Scale = Vector3.One * size;
        }
        DrawHazard(w, k, time);
    }

    void DrawHazard(World w, float k, float time)
    {
        var h = w.Hazards ? w.Stage.Hazard : null;
        if (h == null) { hazard?.QueueFree(); hazard = null; hazardKind = ""; snow.Clear(); return; }
        if (hazardKind != h.Kind)
        {
            hazard?.QueueFree(); snow.Clear(); hazardKind = h.Kind; hazard = new Node3D(); AddChild(hazard);
            if (h.Kind == "cheese") { var c = Props.Build("cheese", Colors.White)!; c.Name = "wheel"; c.Scale = new(h.R / 1.6f, h.R / 1.6f, 1); hazard.AddChild(c); }
            else if (h.Kind == "column") StageView.RollingDrum(hazard, h.R);
            else if (h.Kind == "hook")
            {
                if (StageView.Studio) StageView.CraneHook(hazard); else { var c = Props.Build("hook", Colors.White)!; c.Name = "hook"; c.Scale = Vector3.One * 3; hazard.AddChild(c); Mats.Cone(hazard, Mats.Make(new("39434f"), 0.01f), new(0, World.HookRope / 2 + 0.6f, 0), 0.05f, 0.05f, World.HookRope); }
                lamp = new OmniLight3D { LightColor = new("ff4a2a"), OmniRange = 7, LightEnergy = 0, Position = new(0, 0.9f, 1) }; hazard.AddChild(lamp);
                Mats.Ball(hazard, Mats.Flat(new("ff5a2a")), new(0, 0.85f, 0), new(0.22f, 0.22f, 0.22f)).Name = "bulb";
            }
            else if (StageView.Studio) { var m = StageView.Snow(); for (int i = 0; i < 34; i++) { snow.Add(Terrain.Lump(hazard, m, default, Vector3.One * R(0.20f, 0.55f), i, 0.7f)); var b = Fx.Billow(hazard); b.SetInstanceShaderParameter(Fx.Tint, new Color(0.93f, 0.94f, 1, 0.85f)); b.SetInstanceShaderParameter(Fx.Stage, new Vector4(R(0.15f, 0.45f), R(0, 1), 0, 0)); b.Scale = Vector3.One * R(0.7f, 1.3f); snow.Add(b); } }
            else for (int i = 0; i < 34; i++) snow.Add(Mats.Ball(hazard, Mats.Make(i % 4 == 0 ? new("cfe4f7") : new("ffffff"), 0.02f), default, Vector3.One * R(0.25f, 0.75f)));
        }
        var pos = w.HazardPos;
        if (w.HazardOn && h.Kind != "hook") pos.X -= w.HazardDir * h.Speed / 60 * (1 - k);
        hazard!.Visible = w.HazardOn || h.Kind == "hook" && w.HazardWarning > 0;
        if (!hazard.Visible) return;
        if (h.Kind is "cheese" or "column") { hazard.Position = new(pos.X, pos.Y, 0); hazard.GetNode<Node3D>("wheel").RotationDegrees = new(0, 0, Mathf.RadToDeg(-pos.X / h.R)); }
        else if (h.Kind == "avalanche")
        {
            hazard.Position = new(pos.X, pos.Y, 0);
            for (int i = 0; i < snow.Count; i++)
            {
                float a = time * 9 + i * 2.4f, back = i / (float)snow.Count;
                snow[i].Position = new(-w.HazardDir * (back * 4.5f - 0.3f) + 0.3f * MathF.Cos(a), (0.55f - back * 0.5f) * MathF.Sin(a) * h.R * 1.5f - 0.15f * back, 0.7f * MathF.Sin(i * 1.7f));
            }
            if (rng.Next(2) == 0) Add(new(pos.X - w.HazardDir * R(0, 4), pos.Y + R(0, 0.7f), 0.4f), new(-w.HazardDir * 2, R(1, 4), 0), Vector3.One * R(0.1f, 0.3f), 24, new(1, 1, 1, 0.8f));
        }
        else
        {
            if (!w.HazardOn) { float s = -w.HazardDir * 1.15f; pos = new(MathF.Sin(s) * World.HookRope, w.Stage.Top + h.Y + World.HookRope - MathF.Cos(s) * World.HookRope); }
            hazard.Position = new(pos.X, pos.Y, 0);
            hazard.Rotation = new(0, 0, MathF.Asin(Math.Clamp(pos.X / World.HookRope, -1, 1)));
            bool lit = w.HazardOn || w.HazardWarning % 24 < 12;
            lamp!.LightEnergy = lit ? 5 : 0; hazard.GetNode<Node3D>("bulb").Visible = lit;
        }
    }

    void ClearExtras() { foreach (var n in drops.Values) n.QueueFree(); drops.Clear(); hazard?.QueueFree(); hazard = null; hazardKind = ""; snow.Clear(); }
}
