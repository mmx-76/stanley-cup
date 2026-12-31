using System.Numerics;
using StanleyCup.Core;

/// Plays every move of every fighter against a dummy and compares what happens with the data file.
static class Moves
{
    /// The 25 slots every fighter must fill.
    public static readonly string[] Slots = ["jab1", "dash_attack", "tilt_side", "tilt_up", "tilt_down", "smash_side", "smash_up", "smash_down", "air_neutral", "air_forward", "air_back", "air_up", "air_down",
        "special_neutral", "special_side", "special_up", "special_down", "grab", "pummel", "throw_forward", "throw_back", "throw_up", "throw_down", "ledge_attack", "getup_attack"];

    static readonly InputFrame R = new() { X = 1 };

    public static int Run(GameData data, Action<bool, string> check, bool verbose)
    {
        int good = 0;
        foreach (var (id, def) in data.Fighters)
        {
            int before = good;
            foreach (string slot in Slots)
            {
                var problems = new List<string>();
                if (!def.Moves.ContainsKey(slot)) problems.Add("missing");
                else
                {
                    Input(data, def, slot, problems);
                    Effect(data, def, slot, problems, verbose);
                }
                foreach (var p in problems) check(false, $"{def.Name}, {slot}: {p}");
                if (problems.Count == 0) { good++; check(true, ""); }
            }
            Console.WriteLine($"  {def.Name,-12} {good - before} of {Slots.Length} moves pass");
        }
        return good;
    }

    static World New(GameData d, FighterDef a)
    {
        var dummy = new FighterDef { Name = "Dummy", Weight = 100, Height = 2, Width = 0.42f, Moves = d.Fighters["perfect_tom"].Moves };
        return new World(d.Rules, d.Feels["balanced"], d.Stages["practice_yard"], a, dummy);
    }

    /// Does pressing the right buttons bring it out within 3 frames?
    static void Input(GameData d, FighterDef def, string slot, List<string> problems)
    {
        var w = New(d, def); var f = w.Fighters[0]; var foe = w.Fighters[1];
        void Go(int n, InputFrame i = default) { for (int k = 0; k < n; k++) w.Step([i]); }
        InputFrame press;
        if (slot.StartsWith("air_"))
        {
            f.Place(new(0, 6), 1);
            press = new() { Attack = true, X = slot == "air_forward" ? 1 : slot == "air_back" ? -1 : 0, Y = slot == "air_up" ? 1 : slot == "air_down" ? -1 : 0 };
        }
        else if (slot.StartsWith("special_")) press = new() { Special = true, X = slot.EndsWith("side") ? 1 : 0, Y = slot.EndsWith("up") ? 1 : slot.EndsWith("down") ? -1 : 0 };
        else if (slot.StartsWith("throw_") || slot == "pummel")
        {
            f.Place(new(-0.5f, 0), 1); foe.Place(new(0.5f, 0), -1); foe.Damage = 60; f.StartMove(def.Moves["grab"]); Go(def.Moves["grab"].Startup + 20);
            if (f.State != State.Holding) { problems.Add("grab did not hold a rival standing next to it"); return; }
            press = slot switch { "pummel" => new() { Attack = true }, "throw_forward" => R, "throw_back" => new() { X = -1 }, "throw_up" => new() { Y = 1 }, _ => new() { Y = -1 } };
        }
        else if (slot == "ledge_attack")
        {
            f.Place(new(8.6f, 0.2f), -1); for (int i = 0; i < 80 && f.State != State.Ledge; i++) Go(1);
            if (f.State != State.Ledge) { problems.Add("could not catch the ledge"); return; }
            Go(10); press = new() { Attack = true };
        }
        else if (slot == "getup_attack") { f.Set(State.Down); Go(d.Rules.DownMin + 2); press = new() { Attack = true }; }
        else
        {
            if (slot == "dash_attack") { f.Place(new(-6, 0), 1); Go(20, R); }
            if (slot is "tilt_up") Go(8, new() { Y = 1 });
            if (slot is "tilt_down") Go(8, new() { Y = -1 });
            press = slot switch
            {
                "jab1" => new() { Attack = true }, "dash_attack" => new() { Attack = true, X = 1 }, "grab" => new() { Grab = true },
                "tilt_side" => new() { Attack = true, X = 0.5f }, "tilt_up" or "smash_up" => new() { Attack = true, Y = 1 }, "tilt_down" or "smash_down" => new() { Attack = true, Y = -1 },
                _ => new() { Attack = true, X = 1 },
            };
        }
        string got = "nothing";
        for (int i = 0; i < 3 && got != slot; i++) { w.Step([press]); got = f.Move?.Id ?? got; }
        if (got != slot) problems.Add($"pressing its buttons gave {got}");
        // The whole jab combo
        if (slot == "jab1")
        {
            var seen = new HashSet<string>(); var w2 = New(d, def); int links = def.Moves.Keys.Count(k => k.StartsWith("jab"));
            for (int i = 0; i < 40 * links; i++) { w2.Step([new() { Attack = i % 6 < 3 }]); if (w2.Fighters[0].Move is { } m) seen.Add(m.Id); }
            if (seen.Count(s => s.StartsWith("jab")) != links) problems.Add($"combo stops after {seen.Count} of {links}");
        }
    }

    record struct Result(int First, float Damage, int Free, float Speed, State After, Vector2 Launch, int Hits);

    static Result? Try(GameData d, FighterDef def, string slot, Vector2 offset, float damage)
    {
        var w = New(d, def); var a = w.Fighters[0]; var foe = w.Fighters[1]; var m = def.Moves[slot];
        bool aerial = slot.StartsWith("air_");
        a.Place(new(-3, aerial ? 5 : 0), 1); foe.Place(a.Pos + offset, -1); foe.Damage = damage;
        bool floating = !foe.Grounded;
        a.StartMove(m);
        var r = new Result(); int frozen = 0; float last = damage;
        for (int t = 1; t < 420; t++)
        {
            if (aerial && r.First == 0) { a.Pos.Y = 5; a.Vel.Y = 0; }
            if (r.First == 0) { if (floating) { foe.Pos = new Vector2(-3, aerial ? 5 : 0) + offset; foe.Vel = default; } else foe.Pos.X = MathF.Max(foe.Pos.X, -7.9f); }
            if (a.Hitstop > 0) frozen++;
            w.Step(default);
            foreach (var e in w.Events)
                if (e.Type is Ev.Hit or Ev.Trip or Ev.Grab && e.Fighter == 1 && !(e.Type == Ev.Trip && r.First > 0))
                {
                    if (r.First == 0) { r.First = t + 1; r.After = foe.State; }
                    r.Hits++; r.Speed = foe.LastLaunchSpeed;
                }
            if (foe.Launch != default && foe.Launch.Length() > r.Launch.Length()) r.Launch = foe.Launch;
            last = MathF.Max(last, foe.Damage);
            if (r.Free == 0 && (a.Move == null || a.Move != m && a.State != State.Holding)) r.Free = t + 1 - frozen;
            if (r.Free > 0 && t > 60 + m.Total && (r.First > 0 || w.Entities.Count == 0)) break;
        }
        r.Damage = last - damage;
        return r.First == 0 ? null : r;
    }

    static void Effect(GameData d, FighterDef def, string slot, List<string> problems, bool verbose)
    {
        var m = def.Moves[slot];
        if (slot == "pummel" || slot.StartsWith("throw_")) { Hold(d, def, slot, problems); return; }
        var shot = m.Spawn != null ? def.Projectiles[m.Spawn] : null;
        var hits = m.Hits.Where(h => h.Effect != "wind").ToList();
        if (m.Hidden && !Hides(d, def, m)) problems.Add("does not make the fighter safe while hidden");
        if (m.Guard != null && Guards(d, def, m) is string bad) problems.Add(bad);
        if (m.Aim is { Level: false } && Climb(d, def, m) is < 3.2f and var c) problems.Add($"only climbs {c:0.0} m");
        if (hits.Count == 0 && shot == null) { if (m.SafeTo == 0) problems.Add("does nothing"); return; }

        // Look for the spot where the most of it connects, soonest
        Result? best = null; Vector2 at = default;
        float[] ys = slot.StartsWith("air_") ? [0, -1.5f, 1.3f, 2.1f, 0.6f] : m.Aim != null ? [0, 1.5f, 3f, 4.2f] : [0f];
        foreach (float y in ys)
            foreach (float x in new[] { 0.7f, 1.1f, 0.2f, 1.6f, 2.2f, 3f, 4.5f, -0.9f })
                if (Try(d, def, slot, new(x, y), 0) is { } r && (best == null || r.First < best.Value.First || r.First == best.Value.First && r.Damage > best.Value.Damage + 0.01f)) { best = r; at = new(x, y); }
        if (best is not { } b) { problems.Add("never hits anything"); return; }
        if (verbose) Console.WriteLine($"    {def.Name,-12}{slot,-16} first {b.First,3}  dmg {b.Damage,5:0.0}  hits {b.Hits}  speed {b.Speed,5:0.0}  free {b.Free}");

        float scale = def.Damage / 100 * (m.Charge?.ZoneAt(0)?.Damage ?? 1);
        if (shot == null)
        {
            int want = m.Startup + 1 + hits.Min(h => h.From);
            if (b.First != want) problems.Add($"first hit on frame {b.First}, data says {want}");
            float full = hits.GroupBy(h => h.Group).Sum(g => g.Max(h => h.Damage)) * scale;
            int groups = hits.Select(h => h.Group).Distinct().Count();
            if (m.OnLand != null) full = MathF.Max(full, b.Damage);   // the landing has its own hit
            // Moves that hit several times must connect with most of them on a rival who starts close
            if (b.Damage > full * 1.12f || b.Damage < full * (groups > 1 ? 0.6f : 0.9f)) problems.Add($"did {b.Damage:0.0} damage, data says {full:0.0}");
            bool lands = slot.StartsWith("air_") || m.Aim != null || m.Motion.Any(x => x.Vy != null) || m.OnLand != null;
            if (!lands && slot != "grab" && Math.Abs(b.Free - m.Total - 1) > 1) problems.Add($"free after {b.Free}, data says {m.Total + 1}");
        }
        else if (!shot.Slip && MathF.Abs(b.Damage - shot.Hit.Damage * scale) > 0.1f && b.Damage < shot.Hit.Damage * scale) problems.Add($"did {b.Damage:0.0} damage, data says {shot.Hit.Damage * scale:0.0}");
        else if (shot.Slip && b.Damage < 1) problems.Add("puddle does nothing");
        var hit = shot?.Hit ?? hits[^1];
        if (hit.Effect == "grab") { if (b.After != State.Held) problems.Add($"left the rival in {b.After}"); }
        else if (hit.Effect == "trip" || hit.Effect == "stun") { if (b.After != (hit.Effect == "trip" ? State.Tripped : State.Stunned)) problems.Add($"should {hit.Effect}, left the rival in {b.After}"); }
        else if (shot?.Slip != true)
        {
            var later = Try(d, def, slot, at, 100);
            if (b.Speed < 5 || later is not { } l || l.Speed <= b.Speed) problems.Add($"launch must grow with damage ({b.Speed:0.0} to {later?.Speed:0.0})");
        }
        if (m.Charge is { Zones.Count: 0 })
        {
            var w = New(d, def); var a = w.Fighters[0]; a.Place(new(-3, 0), 1); w.Fighters[1].Place(new Vector2(-3, 0) + at, -1); a.StartMove(m); int n = 0;
            for (; n < 160 && w.Fighters[1].Damage == 0; n++) w.Step([new() { Attack = true }]);
            for (int i = 0; i < 20; i++) w.Step(default);
            float full = b.Damage * m.Charge.Damage;
            if (MathF.Abs(w.Fighters[1].Damage - full) > full * 0.12f) problems.Add($"full charge did {w.Fighters[1].Damage:0.0}, data says {full:0.0}");
        }
    }

    static void Hold(GameData d, FighterDef def, string slot, List<string> problems)
    {
        var w = New(d, def); var a = w.Fighters[0]; var foe = w.Fighters[1];
        a.Place(new(-0.5f, 0), 1); foe.Place(new(0.5f, 0), -1); a.StartMove(def.Moves["grab"]);
        for (int i = 0; i < 80 && a.State != State.Holding; i++) w.Step(default);
        if (a.State != State.Holding) return;
        for (int i = 0; i < 8; i++) w.Step(default);
        var press = slot switch { "pummel" => new InputFrame { Attack = true }, "throw_forward" => R, "throw_back" => new() { X = -1 }, "throw_up" => new() { Y = 1 }, _ => new() { Y = -1 } };
        Vector2 v = default; float want = def.Moves[slot].Hits[0].Damage * def.Damage / 100;
        for (int i = 0; i < 40; i++) { w.Step([i < 3 ? press : default]); if (foe.Launch.Length() > v.Length()) v = foe.Launch; }
        if (MathF.Abs(foe.Damage - want) > 0.05f) problems.Add($"did {foe.Damage:0.0} damage, data says {want:0.0}");
        if (slot == "pummel") { if (foe.State != State.Held) problems.Add("pummel let go"); return; }
        bool ok = slot switch { "throw_forward" => v.X > 5, "throw_back" => v.X < -5, _ => v.Y > 5 };
        if (!ok) problems.Add($"launched towards {v}");
        if (foe.GrabbedBy != null || a.Grabbed != null) problems.Add("did not let go");
    }

    static bool Hides(GameData d, FighterDef def, MoveDef m)
    {
        var w = New(d, def); var f = w.Fighters[0]; f.StartMove(m); int safe = 0;
        for (int i = 0; i < m.Total; i++) { w.Step(default); if (f.Untouchable) safe++; }
        return Math.Abs(safe - (m.SafeTo - m.SafeFrom + 1)) <= 1;
    }

    static string? Guards(GameData d, FighterDef def, MoveDef m)
    {
        var tom = d.Fighters["perfect_tom"];
        var w = new World(d.Rules, d.Feels["balanced"], d.Stages["practice_yard"], def, tom);
        var f = w.Fighters[0]; var foe = w.Fighters[1]; f.Place(new(-3, 0), 1); foe.Place(new(5, 0), -1);
        foe.StartMove(tom.Moves["special_side"]);
        bool stopped = false;
        for (int i = 0; i < 120; i++)
        {
            var e = w.Entities.FirstOrDefault();
            if (e != null && f.Move == null && e.Owner == 1 && e.Pos.X - f.Pos.X < 13 * (m.Guard!.From + 5) / 60f + 1.2f) f.StartMove(m);
            w.Step(default);
            foreach (var ev in w.Events) if (ev.Type == Ev.Reflect) stopped = true;
        }
        if (!stopped || f.Damage > 0) return $"projectile was not stopped (took {f.Damage:0})";
        if (m.Guard!.Reflect && foe.Damage == 0) return "projectile was not sent back";
        return null;
    }

    static float Climb(GameData d, FighterDef def, MoveDef m)
    {
        var w = New(d, def); var f = w.Fighters[0]; f.StartMove(m); float top = 0;
        for (int i = 0; i < 90; i++) { w.Step([new() { Y = 1 }]); top = MathF.Max(top, f.Pos.Y); }
        return top;
    }
}
