using System.Numerics;
using StanleyCup.Core;

// Plays the real fight rules without graphics. Run with: scripts\test.ps1
int passed = 0;
var failures = new List<string>();
void Check(bool ok, string what) { if (ok) passed++; else { failures.Add(what); Console.WriteLine("  FAIL  " + what); } }
void Head(string s) => Console.WriteLine("\n" + s);

var data = GameData.Load(args.Length > 0 ? args[0] : "data");
var tom = data.Fighters["perfect_tom"];
var stage = data.Stages["practice_yard"];
var rules = data.Rules;

World New(FeelDef? feel = null, FighterDef? dummy = null) => new(rules, feel ?? data.Feels["balanced"], stage, tom, dummy ?? tom);
FighterDef Heavier(float weight) => new() { Name = "Dummy", Weight = weight, Height = tom.Height, Width = tom.Width, Moves = tom.Moves, Projectiles = tom.Projectiles };
void Step(World w, InputFrame a = default, InputFrame b = default) => w.Step([a, b]);
void Wait(World w, int n, InputFrame a = default) { for (int i = 0; i < n; i++) Step(w, a); }

// ------------------------------------------------------------------ jumping
Head("Jumps (design doc targets)");
var jumpTargets = new Dictionary<string, (float full, float time, float small)> { ["floaty"] = (3.8f, 70, 1.7f), ["balanced"] = (3.4f, 54, 1.5f), ["fast"] = (3.2f, 43, 1.4f) };
foreach (var (id, t) in jumpTargets)
{
    (float h, int frames) Hop(int hold)
    {
        var w = New(data.Feels[id]); var f = w.Fighters[0];
        float top = 0; int air = 0;
        for (int i = 0; i < 120; i++) { Step(w, new() { Jump = i < hold }); if (!f.Grounded) air++; top = MathF.Max(top, f.Pos.Y); }
        return (top, air);
    }
    var full = Hop(60); var tap = Hop(3); var quick = Hop(1);
    Console.WriteLine($"  {id,-9} full {full.h:0.00} m, {full.frames} frames   short {tap.h:0.00} m");
    Check(MathF.Abs(full.h - t.full) < 0.06f, $"{id}: full hop {full.h:0.00} should be {t.full}");
    Check(MathF.Abs(full.frames - t.time) <= 2, $"{id}: airtime {full.frames} should be {t.time}");
    Check(MathF.Abs(tap.h - t.small) < 0.06f && MathF.Abs(quick.h - t.small) < 0.06f, $"{id}: short hop {tap.h:0.00}/{quick.h:0.00} should be {t.small}");
}

// ------------------------------------------------------------------ response
Head("Frames from button press to a visible change (limit 3)");
var right = new InputFrame { X = 1 };
var actions = new (string name, InputFrame input, bool air)[]
{
    ("dash", right, false), ("walk", new() { X = 0.5f }, false), ("crouch", new() { Y = -1 }, false), ("jump leaves floor", new() { Jump = true }, false),
    ("jab", new() { Attack = true }, false), ("tilt", new() { X = 0.5f, Attack = true }, false), ("smash", new() { X = 1, Attack = true }, false), ("up smash", new() { Y = 1, Attack = true }, false),
    ("neutral special", new() { Special = true }, false), ("side special", new() { X = 1, Special = true }, false), ("up special", new() { Y = 1, Special = true }, false), ("down special", new() { Y = -1, Special = true }, false),
    ("double jump", new() { Jump = true }, true), ("aerial", new() { Attack = true }, true), ("air drift", right, true),
};
foreach (var (name, input, air) in actions)
{
    var w = New(); var f = w.Fighters[0];
    if (air) { Wait(w, 8, new() { Jump = true }); Wait(w, 12); }
    var s0 = f.State; float vx0 = f.Vel.X; float vy0 = f.Vel.Y;
    int n = 0;
    for (; n < 10;) { n++; Step(w, input); if (name.StartsWith("jump") ? !f.Grounded : f.State != s0 || MathF.Abs(f.Vel.X - vx0) > 0.5f || f.Vel.Y > vy0 + 1) break; }
    Console.WriteLine($"  {name,-18} {n}");
    Check(n <= 3, $"{name} took {n} frames to respond");
}

// ------------------------------------------------------------------ which move comes out
Head("Move selection");
string MoveFrom(Action<World> setup, InputFrame press)
{
    var w = New(); setup(w); Step(w, press);
    for (int i = 0; i < 4 && w.Fighters[0].Move == null; i++) Step(w, press with { Attack = false, Special = false });
    return w.Fighters[0].Move?.Id ?? "none";
}
Action<World> airborne = w => { Wait(w, 8, new() { Jump = true }); Wait(w, 8); };
Action<World> none = _ => { };
var picks = new (string want, Action<World> setup, InputFrame press)[]
{
    ("jab1", none, new() { Attack = true }),
    ("dash_attack", w => Wait(w, 20, right), right with { Attack = true }),
    ("tilt_side", none, new() { X = 0.5f, Attack = true }),
    ("tilt_up", w => Wait(w, 8, new() { Y = 1 }), new() { Y = 1, Attack = true }),
    ("tilt_down", w => Wait(w, 8, new() { Y = -1 }), new() { Y = -1, Attack = true }),
    ("smash_side", none, new() { X = 1, Attack = true }),
    ("smash_side", w => Wait(w, 3, right), right with { Attack = true }),
    ("tilt_side", w => Wait(w, 8, right), right with { Attack = true }),
    ("smash_up", none, new() { Y = 1, Attack = true }),
    ("smash_down", none, new() { Y = -1, Attack = true }),
    ("air_neutral", airborne, new() { Attack = true }),
    ("air_forward", airborne, new() { X = 1, Attack = true }),
    ("air_back", airborne, new() { X = -1, Attack = true }),
    ("air_up", airborne, new() { Y = 1, Attack = true }),
    ("air_down", airborne, new() { Y = -1, Attack = true }),
    ("special_neutral", none, new() { Special = true }),
    ("special_side", none, new() { X = -1, Special = true }),
    ("special_up", none, new() { Y = 1, Special = true }),
    ("special_down", none, new() { Y = -1, Special = true }),
};
foreach (var (want, setup, press) in picks) { var got = MoveFrom(setup, press); Check(got == want, $"expected {want}, got {got}"); }
{
    var w = New(); Step(w, new() { Attack = true }); Step(w, right with { Attack = true });
    Check(w.Fighters[0].Move?.Id == "smash_side", "direction one frame after attack should still smash, got " + w.Fighters[0].Move?.Id);
    w = New(); w.Fighters[0].StartMove(tom.Moves["jab1"]);
    var chain = new List<string>();
    for (int i = 0; i < 60; i++) { Step(w, new() { Attack = i % 6 < 3 }); var m = w.Fighters[0].Move?.Id; if (m != null && (chain.Count == 0 || chain[^1] != m)) chain.Add(m); }
    Check(string.Join(",", chain).StartsWith("jab1,jab2,jab3"), "jab combo order: " + string.Join(",", chain));
    Console.WriteLine($"  {picks.Length + 2} input cases checked");
}

// ------------------------------------------------------------------ every move
Head("Perfect Tom, every move against a standing or floating dummy");
Console.WriteLine($"  {"move",-16}{"start",6}{"first hit",10}{"damage",8}{"launch@0",9}{"@100",7}{"free after",11}  KO% from centre");
var needed = new[] { "jab1", "jab2", "jab3", "dash_attack", "tilt_side", "tilt_up", "tilt_down", "smash_side", "smash_up", "smash_down", "air_neutral", "air_forward", "air_back", "air_up", "air_down", "special_neutral", "special_side", "special_up", "special_down", "getup_attack" };
foreach (var id in needed) Check(tom.Moves.ContainsKey(id), "missing move " + id);

(int first, float dmg, int free, float speed, State after)? Try(MoveDef m, Vector2 offset, float damage)
{
    var w = New(null, Heavier(100)); var a = w.Fighters[0]; var d = w.Fighters[1];
    bool aerial = m.Id.StartsWith("air_");
    a.Place(new(-3, aerial ? 5 : 0), 1);
    d.Place(a.Pos + offset, -1);
    d.Damage = damage;
    bool float_ = !d.Grounded;
    a.StartMove(m);
    int first = 0; float speed = 0; int free = 0; State after = State.Idle; int frozen = 0;
    for (int t = 1; t < 200; t++)
    {
        if (aerial && first == 0) { a.Pos.Y = 5; a.Vel.Y = 0; }
        if (float_ && first == 0) { d.Pos = a.Pos + offset; d.Vel = default; }
        if (a.Hitstop > 0) frozen++;
        Step(w);
        foreach (var e in w.Events) if (e.Type == Ev.Hit && e.Fighter == 1) { if (first == 0) { first = t + 1; after = d.State; } speed = d.LastLaunchSpeed; }
        if (free == 0 && a.Move == null) free = t + 1 - frozen;
        if (free > 0 && first > 0 && t > 120) break;
    }
    return first == 0 ? null : (first, d.Damage - damage, free, speed, after);
}
foreach (var id in needed)
{
    var m = tom.Moves[id];
    var hit = m.Spawn != null ? tom.Projectiles[m.Spawn].Hit : m.Hits[0];
    (int first, float dmg, int free, float speed, State after)? best = null; Vector2 at = default;
    foreach (float y in id.StartsWith("air_") || id == "special_up" ? new[] { 0f, -1.4f, 1.2f, 2f } : [0f])
        foreach (float x in new[] { 0.9f, 0.3f, 1.3f, -0.9f, 1.8f, 0.7f })
        {
            var r = Try(m, new(x, y), 0);
            if (r is { } v && (best == null || v.first < best.Value.first || v.first == best.Value.first && v.dmg > best.Value.dmg)) { best = v; at = new(x, y); }
        }
    if (best is not { } b) { Check(false, id + " never hits"); continue; }
    float at100 = Try(m, at, 100)?.speed ?? 0;
    float expect = m.Spawn != null ? hit.Damage : m.Hits.GroupBy(h => h.Group).Sum(g => g.Max(h => h.Damage));
    string ko = "-";
    if (hit.Base > 0)
        for (int pc = 0; pc <= 400; pc += 5)
        {
            var w = New(null, Heavier(100)); var d = w.Fighters[1]; w.Fighters[0].Place(new(-7, 0), 1); d.Place(new(0, 0), -1); d.Damage = pc;
            var last = m.Spawn != null ? hit : m.Hits[^1];
            d.TakeHit(last, last.Damage, 1, 1, 0, 5);
            bool dead = false;
            for (int t = 0; t < 150 && !dead; t++) { Step(w); dead = Launched(w); }
            if (dead) { ko = pc + "%"; break; }
        }
    Console.WriteLine($"  {id,-16}{m.Startup,6}{b.first,10}{b.dmg,8:0.#}{(hit.Effect != "" ? hit.Effect : b.speed.ToString("0.0")),9}{(hit.Effect != "" ? "" : at100.ToString("0.0")),7}{b.free,11}  {ko}");
    if (m.Spawn == null)
    {
        Check(b.first == m.Startup + 1 + (m.Hits.Min(h => h.From)), $"{id}: first hit on frame {b.first}, data says {m.Startup + 1}");
        Check(id.StartsWith("air_") || id == "special_up" || Math.Abs(b.free - m.Total - 1) <= 1, $"{id}: free after {b.free}, data says {m.Total + 1}");
    }
    Check(MathF.Abs(b.dmg - expect) < 0.01f, $"{id}: did {b.dmg} damage, data says {expect}");
    if (hit.Effect == "") Check(b.speed > 3 && at100 > b.speed, $"{id}: launch must grow with damage ({b.speed} to {at100})");
    else Check(b.after == (hit.Effect == "trip" ? State.Tripped : State.Stunned), $"{id}: should {hit.Effect}, left dummy in {b.after}");
}

// ------------------------------------------------------------------ KOs
Head("Fully charged side smash: lowest damage that KOs, no steering");
// Only counts being knocked out through the side or top, not falling because the dummy never recovers.
bool Launched(World w) { foreach (var e in w.Events) if (e.Type == Ev.Ko && e.Fighter == 1 && e.Pos.Y > stage.BlastBottom + 0.5f) return true; return false; }
int KoAt(float weight, float x, FeelDef feel, string move = "smash_side", InputFrame steer = default)
{
    for (int pc = 0; pc <= 300; pc++)
    {
        var w = New(feel, Heavier(weight)); var a = w.Fighters[0]; var d = w.Fighters[1];
        a.Place(new(x - 1.1f, 0), 1); d.Place(new(x, 0), -1); d.Damage = pc;
        bool dead = false;
        for (int t = 0; t < 260 && !dead; t++)
        {
            var i = new InputFrame { Attack = true, X = t < 5 && move == "smash_side" ? 1 : 0, Y = t < 5 && move == "smash_up" ? 1 : t < 5 && move == "smash_down" ? -1 : 0 };
            Step(w, i, d.Hitstop > 0 || d.Tumbling ? steer : default); dead = Launched(w);
            if (t == 0) Check2(a.Move?.Id == move);
        }
        if (dead) return pc;
    }
    return 999;
}
void Check2(bool ok) { if (!ok) throw new Exception("KO test did not start the right move"); }
foreach (var (cls, wt) in new[] { ("Heavy", 130f), ("All-rounder", 100f), ("Ranged", 92f), ("Nimble", 78f) })
    Console.WriteLine($"  {cls,-12} centre {KoAt(wt, 0, data.Feels["balanced"])}%   near ledge {KoAt(wt, 7, data.Feels["balanced"])}%");
foreach (var (id, feel) in data.Feels)
{
    int c = KoAt(100, 0, feel);
    Console.WriteLine($"  {id,-9} side {c}%  up {KoAt(100, 0, feel, "smash_up")}%  down {KoAt(100, 0, feel, "smash_down")}%  side, near ledge {KoAt(100, 7, feel)}%  side, steering up-back {KoAt(100, 0, feel, "smash_side", new() { X = -1, Y = 1 })}%");
    Check(c is >= 93 and <= 107, $"{id}: full charge KOs an all-rounder from centre at {c}%, target about 100%");
}
Check(KoAt(100, 7, data.Feels["balanced"]) >= 45, "near-ledge KO is too early");

// ------------------------------------------------------------------ launches
Head("Launches, steering and hitstun");
{
    var w = New(); var d = w.Fighters[1]; d.Place(new(0, 0), -1); d.Damage = 60;
    d.TakeHit(tom.Moves["smash_side"].Hits[0], 16, 1, 1, 0, 6);
    for (int i = 0; i < 6; i++) Step(w);
    float v0 = d.Launch.Length(); int stun = d.Hitstun; Wait(w, 20);
    Console.WriteLine($"  launch {v0:0.0} m/s falls to {d.Launch.Length():0.0} m/s after 20 frames, hitstun {stun}");
    Check(d.Launch.Length() < v0 * 0.35f, "launch should slow sharply");
    float Angle(InputFrame hold)
    {
        var w2 = New(); var d2 = w2.Fighters[1]; d2.Place(new(0, 0), -1); d2.Damage = 60;
        d2.TakeHit(tom.Moves["smash_side"].Hits[0], 16, 1, 1, 0, 6);
        for (int i = 0; i < 6; i++) Step(w2, default, hold);
        return MathF.Atan2(d2.Launch.Y, d2.Launch.X) * 180 / MathF.PI;
    }
    float straight = Angle(default), up = Angle(new() { X = -1, Y = 1 }), down = Angle(new() { X = 1, Y = -1 });
    Console.WriteLine($"  launch angle {straight:0.0}, steered up {up:0.0}, steered down {down:0.0}");
    Check(up > straight + 10 && up <= straight + rules.SteerDegrees + 0.1f && down < straight - 10, "steering range");
    int prevStun = 0;
    foreach (int pc in new[] { 0, 50, 100, 150 })
    {
        var w3 = New(); var d3 = w3.Fighters[1]; d3.Damage = pc; d3.TakeHit(tom.Moves["tilt_side"].Hits[0], 9, 1, 1, 0, 5);
        Check(d3.Hitstun > prevStun, "hitstun must grow with damage"); prevStun = d3.Hitstun;
    }
    Check(d.HitstopFor(3) is >= 3 and <= 5 && d.HitstopFor(22) is >= 10 and <= 15, $"hit-stop jab {d.HitstopFor(3)}, full charge {d.HitstopFor(22)}");
    var snappy = Heavier(100); snappy.Timing["hitstopMax"] = 9;
    Check(New(null, snappy).Fighters[1].HitstopFor(22) == 9 && New(null, Heavier(100)).Fighters[1].HitstopFor(22) == 15 && New().Fighters[0].HitstopFor(22) == 13, "a fighter's own hit-stop timing should apply to them only");
    Console.WriteLine($"  hit-stop: jab {d.HitstopFor(3)}, strong {d.HitstopFor(9)}, full charge {d.HitstopFor(22)}");
}

// ------------------------------------------------------------------ leniency and movement
Head("Leniency and movement");
{
    // Buffer: attack pressed 6 frames before landing lag ends still comes out.
    int BufferedAt(int early)
    {
        var w = New(); var f = w.Fighters[0]; f.StartMove(tom.Moves["tilt_down"]);
        int total = tom.Moves["tilt_down"].Total;
        for (int t = 2; t < total + 8; t++) { Step(w, new() { Special = t == total + 1 - early }); if (f.Move?.Id == "special_neutral") return t; }
        return -1;
    }
    Check(BufferedAt(6) > 0, "a press 6 frames early should be remembered");
    Check(BufferedAt(9) < 0, "a press 9 frames early should be forgotten");

    bool CoyoteJump(int late)
    {
        var w = New(); var f = w.Fighters[0]; f.Place(new(7.0f, 0), 1);
        int off = 0;
        for (int t = 0; t < 60; t++) { bool press = off == late; Step(w, right with { Jump = press }); if (!f.Grounded) off++; if (press) return f.JumpsLeft == 1 && f.Vel.Y > 5; }
        return false;
    }
    Check(CoyoteJump(5), "jump 5 frames after leaving the ledge should be a ground jump");
    Check(!CoyoteJump(7), "jump 7 frames after leaving the ledge should use the double jump");

    var w1 = New(); var r = w1.Fighters[0]; r.Place(new(-7, 0), 1); Wait(w1, 25, right);
    float run = r.Vel.X; Step(w1, right with { Jump = true }); Wait(w1, 4, right with { Jump = true });
    Console.WriteLine($"  run {run:0.0} m/s, jump keeps {r.Vel.X:0.0} m/s");
    Check(r.Vel.X > run * 0.88f, "running jump should keep its momentum");
    Wait(w1, 25, new() { Y = 0 }); while (r.Vel.Y > 0) Step(w1); Step(w1, new() { Y = -1 });
    Check(r.FastFalling && r.Vel.Y < -data.Feels["balanced"].FallSpeed, "down at the top of a jump should fast-fall");

    // Platforms: land on, then drop through
    var w4 = New(); w4.PlatformsOn = true; var p = w4.Fighters[0]; p.Place(new(-4, 0), 1);
    for (int i = 0; i < 70; i++) Step(w4, new() { Jump = i < 20 });
    Check(p.Grounded && p.OnPlatform != null, "should land on a platform from below");
    for (int i = 0; i < 40; i++) Step(w4, new() { Y = -1 });
    Check(p.OnPlatform == null && p.Pos.Y < 0.01f, "holding down should drop through a platform");
}

// ------------------------------------------------------------------ recovery
Head("Coming back to the stage with the lasso");
foreach (var (id, feel) in data.Feels)
    foreach (int side in new[] { -1, 1 })
    {
        var w = New(feel); var f = w.Fighters[0]; w.Fighters[1].Place(new(0, 0), 1);
        f.Place(new(side * 11.5f, -3.0f), -side); f.JumpsLeft = 0;
        bool dead = false; bool swung = false;
        for (int t = 0; t < 150; t++) { Step(w, new() { X = t is > 0 and < 60 ? -side : 0, Y = t == 0 ? 1 : 0, Special = t == 0 }); dead |= f.State == State.Dead; swung |= f.TetherTo != null; }
        Check(!dead && f.Grounded && swung, $"{id}: lasso should pull Tom back from 3.5 m out and 3 m down (side {side})");
    }
{
    // Letting go of everything after the throw must still end on the stage
    var w = New(); var f = w.Fighters[0]; f.Place(new(-11.2f, -2.4f), 1); f.JumpsLeft = 0;
    for (int t = 0; t < 110; t++) { Step(w, new() { Y = t < 12 ? 1 : 0, Special = t < 12 }); if (args.Contains("trace")) Console.WriteLine($"{t} {f.State} {f.Pos} {f.Vel}"); }
    Check(f.Grounded && f.Pos.Y == 0, $"lasso without holding a direction ends at {f.Pos} {f.State}");
}
{
    // No ledge in reach: a plain upward swing, then no more actions until landing.
    var w = New(); var f = w.Fighters[0]; Step(w, new() { Y = 1, Special = true }); float top = 0;
    for (int t = 0; t < 40; t++) { Step(w); top = MathF.Max(top, f.Pos.Y); }
    Console.WriteLine($"  swing height {top:0.0} m, state {f.State}");
    Check(top > 4, "lasso should gain height"); Check(f.State == State.Helpless, "lasso should leave Tom unable to act until he lands");
    for (int t = 0; t < 20; t++) { Step(w, new() { Special = t % 4 == 0, Y = 1, Attack = t % 4 == 2 }); if (f.Grounded) break; Check(f.Move == null, "no moves while helpless"); }
}

// ------------------------------------------------------------------ traps, stun, stale, floor
Head("Traps, stuns, stale moves and floor recovery");
{
    var w = New(); var a = w.Fighters[0]; var d = w.Fighters[1];
    a.Place(new(-6, 0), 1); d.Place(new(6, 0), -1);
    a.StartMove(tom.Moves["special_down"]); Wait(w, 40); a.Place(new(-3, 0), 1); a.StartMove(tom.Moves["special_down"]); Wait(w, 40);
    Check(w.Entities.Count == 1, "only one snare may be out");
    d.Place(new(w.Entities[0].Pos.X, 0), -1); Step(w);
    Check(d.State == State.Tripped && w.Entities.Count == 0, "snare should trip and vanish");
    int trip = 0; while (d.State == State.Tripped && trip < 200) { Step(w); trip++; }
    Check(trip is > 35 and < 60, $"trip lasted {trip} frames");
    // Dazzle can't be chained into itself
    a.Place(new(d.Pos.X - 1.2f, 0), 1); a.StartMove(tom.Moves["special_neutral"]); Wait(w, 25);
    Check(d.State != State.Stunned, "a fighter who just recovered from a trip can't be stunned at once");
    Wait(w, 150); a.StartMove(tom.Moves["special_neutral"]); Wait(w, 20); Check(d.State == State.Stunned, "Dazzle stuns once the immunity ends");
    int free = 0, stunLeft = 0; for (int t = 0; t < 100; t++) { Step(w); if (a.Move != null) free++; if (d.State == State.Stunned) stunLeft++; }
    Console.WriteLine($"  after Dazzle lands, Tom acts {stunLeft - free} frames before the rival does");
    Check(stunLeft - free is > 8 and < 35, "Dazzle advantage");

    var s = New().Fighters[0];
    for (int i = 0; i < 12; i++) { s.StartMove(tom.Moves["tilt_side"]); s.CountStale("tilt_side"); if (i == 0) Check(MathF.Abs(s.StaleFactor("tilt_side") - (1 - rules.StaleSteps[0])) < 1e-4f, "first repeat"); }
    Console.WriteLine($"  the same move nine times in a row falls to {s.StaleFactor("tilt_side") * 100:0}% damage; other moves stay at {s.StaleFactor("jab1") * 100:0}%");
    Check(MathF.Abs(s.StaleFactor("tilt_side") - (1 - rules.StaleSteps.Sum())) < 1e-3f && s.StaleFactor("jab1") == 1, "stale floor");

    State Slam(int techAt, float x)
    {
        var w2 = New(); var d2 = w2.Fighters[1]; d2.Place(new(0, 4), -1); d2.Damage = 80;
        d2.TakeHit(new HitDef { Angle = 270, Base = 40 }, 5, 1, 1, 0, 4);
        for (int t = 0; t < 60; t++) { Step(w2, default, new() { Shield = t == techAt, X = x }); if (d2.Grounded) return d2.State; }
        return State.Dead;
    }
    int landing = 0; { var w2 = New(); var d2 = w2.Fighters[1]; d2.Place(new(0, 4), -1); d2.TakeHit(new HitDef { Angle = 270, Base = 40 }, 5, 1, 1, 0, 4); while (!d2.Grounded) { Step(w2); landing++; } }
    Check(Slam(-1, 0) == State.Down, "no tech should mean lying down");
    Check(Slam(landing - 5, 0) == State.Tech, "shield just before landing should tech");
    Check(Slam(landing - 5, 1) == State.TechRoll, "tech with a direction should roll");
    Check(Slam(0, 0) == State.Down || landing <= rules.TechWindow, "pressing far too early should not tech");
    var w5 = New(); var g = w5.Fighters[0]; g.Set(State.Down); for (int i = 0; i < 30; i++) Step(w5, new() { Attack = i % 4 < 2 });
    Check(g.Move?.Id == "getup_attack", "attack while lying down should do the floor attack");
}

// ------------------------------------------------------------------ chaos
Head("Random play");
{
    var usedAll = new HashSet<string>();
    foreach (var (id, feel) in data.Feels)
    {
        uint Run()
        {
            var rng = new Random(7); var w = New(feel); w.PlatformsOn = true; uint hash = 17;
            var hold = new InputFrame[2]; var stuck = new int[2]; int kos = 0, hits = 0; var used = new HashSet<string>();
            for (int t = 0; t < 200_000; t++)
            {
                for (int k = 0; k < 2; k++)
                    if (rng.Next(6) == 0)
                    {
                        float toward = w.Fighters[k].Pos.X < w.Fighters[1 - k].Pos.X ? 1 : -1;
                        hold[k] = new() { X = rng.Next(3) == 0 ? 0 : rng.Next(4) == 0 ? -toward : toward * (rng.Next(4) == 0 ? 0.5f : 1), Y = rng.Next(6) switch { 0 => -1, 1 => 1, _ => 0 }, Jump = rng.Next(5) == 0, Attack = rng.Next(3) == 0, Special = rng.Next(7) == 0, Shield = rng.Next(8) == 0 };
                    }
                w.Step(hold);
                foreach (var e in w.Events) { if (e.Type == Ev.Ko) kos++; if (e.Type == Ev.Hit) hits++; if (e.Type == Ev.MoveStart) used.Add(e.Text); }
                foreach (var f in w.Fighters)
                {
                    if (!float.IsFinite(f.Pos.X + f.Pos.Y + f.Vel.X + f.Vel.Y)) { Check(false, $"{id}: broken position at {t}"); return 0; }
                    bool inside = f.State != State.Dead && f.Pos.X > stage.Left + 0.5f && f.Pos.X < stage.Right - 0.5f && f.Pos.Y < -0.05f && f.Pos.Y + f.Def.Height > stage.Bottom + 0.05f;
                    if (inside) { Check(false, $"{id}: fighter inside the stage at {t}, {f.Pos}, {f.State}"); return 0; }
                    stuck[f.Id] = f.Actionable || f.State == State.Dead ? 0 : stuck[f.Id] + 1;
                    if (stuck[f.Id] > 1200) { Check(false, $"{id}: stuck in {f.State} at {t}"); return 0; }
                    hash = hash * 31 + (uint)BitConverter.SingleToInt32Bits(f.Pos.X) + (uint)BitConverter.SingleToInt32Bits(f.Pos.Y);
                }
            }
            Console.WriteLine($"  {id,-9} 200,000 frames: {hits} hits, {kos} KOs, {used.Count} of {tom.Moves.Count} moves used");
            Check(kos > 5, $"{id}: too few KOs"); usedAll.UnionWith(used);
            return hash;
        }
        uint h1 = Run();
        if (id == "balanced") { var sw = System.Diagnostics.Stopwatch.StartNew(); Check(Run() == h1, "the same inputs must give the same fight"); Console.WriteLine($"  speed: {200_000 / sw.Elapsed.TotalSeconds:#,0} frames a second"); }
    }
    Check(usedAll.Count == tom.Moves.Count, "moves never used: " + string.Join(",", tom.Moves.Keys.Except(usedAll)));
}

Console.WriteLine($"\n{passed} checks passed, {failures.Count} failed.");
foreach (var f in failures) Console.WriteLine("  FAIL  " + f);
return failures.Count == 0 ? 0 : 1;
