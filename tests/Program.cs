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
    expect *= tom.Damage / 100;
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
    Check(c is >= 85 and <= 118, $"{id}: full charge KOs an all-rounder from centre at {c}%, target about 100%");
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
        Check(!dead && (f.Grounded || f.State == State.Ledge) && swung, $"{id}: lasso should pull Tom back from 3.5 m out and 3 m down (side {side})");
    }
{
    // Letting go of everything after the throw must still end on the ledge
    var w = New(); var f = w.Fighters[0]; f.Place(new(-11.2f, -2.4f), 1); f.JumpsLeft = 0;
    for (int t = 0; t < 110; t++) { Step(w, new() { Y = t < 12 ? 1 : 0, Special = t < 12 }); if (args.Contains("trace")) Console.WriteLine($"{t} {f.State} {f.Pos} {f.Vel}"); }
    Check(f.State == State.Ledge, $"lasso without holding a direction ends at {f.Pos} {f.State}");
}
{
    // No ledge in reach: a plain upward swing, then no more actions until landing.
    var w = New(); var f = w.Fighters[0]; Step(w, new() { Y = 1, Special = true }); float top = 0;
    for (int t = 0; t < 40; t++) { Step(w); top = MathF.Max(top, f.Pos.Y); }
    Console.WriteLine($"  swing height {top:0.0} m, state {f.State}");
    Check(top > 4, "lasso should gain height"); Check(f.State == State.Helpless, "lasso should leave Tom unable to act until he lands");
    for (int t = 0; t < 20; t++) { Step(w, new() { Special = t % 4 == 0, Y = 1, Attack = t % 4 == 2 }); if (f.Grounded) break; Check(f.Move == null, "no moves while helpless"); }
}

Head("Old saves, Dazzle's reach and the glide");
{
    string dir = Path.Combine(Path.GetTempPath(), "stanley_save_test_" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(dir); string file = Path.Combine(dir, "one.json");
    File.WriteAllText(file, "{\"fighters\":{\"gantry\":4},\"moves\":{\"gantry/jab1\":{\"kos\":2}}}"); var old = SafeFile.Load<PlayerStats>(file, out _); File.Delete(file); Directory.Delete(dir);
    Check(old.MostPlayed == "bonk" && old.BestMove == "bonk/jab1", "a save that names Gantry now means Bonk");
    var w = New(); var a = w.Fighters[0]; var d = w.Fighters[1]; a.Place(new(0, 0), 1); d.Place(new(1.9f, 0), -1); a.StartMove(tom.Moves["special_neutral"]); Wait(w, a.Move!.Startup + 8); Check(d.State != State.Stunned, "Dazzle no longer reaches out in front");
    w = New(); a = w.Fighters[0]; d = w.Fighters[1]; a.Place(new(0, 0), 1); a.StartMove(tom.Moves["special_neutral"]); Wait(w, a.Move!.Startup - 12); d.Place(new(0.4f, 3.4f), -1); Wait(w, 16); Check(d.State == State.Stunned, "Dazzle catches somebody above");
}

Head("Letting go of Foxy's flag");
{
    // Presses the button on one frame after the climb starts, and says what happened
    (World w, Fighter f) Fly() { var w = New(); w = new World(rules, data.Feels["balanced"], stage, data.Fighters["foxy"], tom); var f = w.Fighters[0]; w.Fighters[1].Place(new(8, 0), -1); f.Place(new(-4, 3), 1); Step(w, new() { Y = 1, Special = true }); return (w, f); }
    float Peak(bool mash) { var (w, f) = Fly(); float top = 0; for (int t = 0; t < 200 && !f.Grounded; t++) { bool falling = f.State == State.Helpless && f.Vel.Y <= 0; if (falling) break; Step(w, new() { Attack = mash && t % 2 == 0 }); if (f.Vel.Y > 0 && f.MoveFrame > 1) Check(f.Move?.Id == "special_up" || f.State == State.Helpless, "the climb can't be cancelled"); top = MathF.Max(top, f.Pos.Y); } return top; }
    float plain = Peak(false), mashed = Peak(true); Console.WriteLine($"  climbs to {plain:0.00} m, or {mashed:0.00} m while mashing attack"); Check(MathF.Abs(plain - mashed) < 0.01f, "mashing attack must not change the climb");
    foreach (var (name, input, want) in new (string, InputFrame, string?)[] { ("attack", new() { Attack = true }, "air_neutral"), ("down attack", new() { Y = -1, Attack = true }, "air_down"), ("special", new() { Special = true }, "special_neutral"), ("up special", new() { Y = 1, Special = true }, null), ("nothing", default, null) })
    {
        var (w, f) = Fly(); int wait = 0; while (!(f.State == State.Helpless && f.Vel.Y < -1) && wait++ < 200) Step(w);
        Check(f.State == State.Helpless && !f.Grounded, "she should be gliding"); Step(w, input);
        Check(f.Move?.Id == want && (want != null || f.State == State.Helpless), $"{name} while gliding gave {f.Move?.Id ?? "no move"}, {f.State}");
        if (want == null) continue;
        Wait(w, 1); for (int t = 0; t < 90 && f.Move != null; t++) Step(w); if (!f.Grounded) { Step(w, new() { Y = 1, Special = true }); Check(f.Move?.Id != "special_up", "letting go doesn't give the climb back"); }
    }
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
    Wait(w, 150); a.StartMove(tom.Moves["special_neutral"]); Wait(w, a.Move!.Startup + 8); Check(d.State == State.Stunned, "Dazzle stuns once the immunity ends");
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

// ------------------------------------------------------------------ every fighter, every move
Head("Every fighter, all 25 moves");
{
    int good = Moves.Run(data, Check, args.Contains("moves"));
    Bodies.Run(data, Check); Links.Run(data, Check); Combos.OldSettings(Check); Combos.Run(data, args.Length > 0 ? args[0] : "data", Check);
    Console.WriteLine($"  {good} of {data.Fighters.Count * Moves.Slots.Length} moves pass");
    if (args.Contains("moves")) return 0;
}

// ------------------------------------------------------------------ M2: defence
Head("Shields");
{
    var w = New(); var a = w.Fighters[0]; var d = w.Fighters[1];
    int n = 0; while (a.State != State.Stunned && n < 600) { Step(w, new() { Shield = true }); n++; }
    Console.WriteLine($"  a held shield lasts {n / 60f:0.0} s");
    Check(n is >= 326 and <= 336, $"held shield lasts {n} frames, should be 330");
    int stun = 0; while (a.State == State.Stunned && stun < 400) { Step(w); stun++; }
    Check(stun is >= 205 and <= 215, $"shield break stuns for {stun}, should be 210");
    w = New(); a = w.Fighters[0]; Wait(w, 332, new() { Shield = true }); stun = 0;
    while (a.State == State.Stunned && stun < 400) { Step(w, new() { Attack = stun % 6 < 3 }); stun++; }
    Check(stun < 150, $"mashing should shorten the stun, took {stun}");

    (float dmg, float shield, State st) Into(MoveDef m)
    {
        var w2 = New(); var x = w2.Fighters[0]; var y = w2.Fighters[1]; x.Place(new(-0.5f, 0), 1); y.Place(new(0.5f, 0), -1);
        Wait2(w2, 4); x.StartMove(m); State seen = State.Idle;
        for (int i = 0; i < 40; i++) { Step(w2, default, new() { Shield = true }); if (y.State != State.Shield) { seen = y.State; if (seen == State.Held) break; } }
        return (y.Damage, y.Shield, seen);
    }
    void Wait2(World w2, int k) { for (int i = 0; i < k; i++) Step(w2, default, new() { Shield = true }); }
    var sm = Into(tom.Moves["smash_side"]);
    Check(sm.dmg == 0 && sm.shield < 40 && sm.st == State.ShieldStun, $"a shield should stop a smash ({sm})");
    Check(Into(tom.Moves["grab"]).st == State.Held, "a grab should beat a shield");
    // Attacks beat grabs: both active on the same frame
    w = New(); a = w.Fighters[0]; d = w.Fighters[1]; a.Place(new(-0.5f, 0), 1); d.Place(new(0.5f, 0), -1);
    var quick = new MoveDef { Id = "q", Startup = tom.Moves["grab"].Startup, Active = 2, Recovery = 10, Hits = tom.Moves["jab1"].Hits };
    a.StartMove(tom.Moves["grab"]); d.StartMove(quick); Wait(w, 14);
    Check(a.Damage > 0 && d.State != State.Held, "an attack landing with a grab should win");
}
Head("Dodges");
{
    int SafeFrames(Func<int, InputFrame> press, bool air, int repeats = 0, FighterDef? who = null)
    {
        var w = who == null ? New() : new World(rules, data.Feels["balanced"], stage, who, tom); var f = w.Fighters[0]; f.Place(new(0, air ? 6 : 0), 1); f.DodgeStale = repeats;
        int safe = 0; for (int i = 0; i < 60; i++) { Step(w, press(i)); if (f.Untouchable) safe++; }
        return safe;
    }
    InputFrame Spot(int i) => new() { Shield = i < 4, Y = i is 1 or 2 ? -1 : 0 };
    InputFrame Rolls(int i) => new() { Shield = i < 4, X = i is 1 or 2 ? 1 : 0 };
    InputFrame Airs(int i) => new() { Shield = i < 4 };
    Check(SafeFrames(Spot, false) == 14 && SafeFrames(Rolls, false) == 12 && SafeFrames(Airs, true) == 20, $"Tom's dodges are safe for {SafeFrames(Spot, false)}/{SafeFrames(Rolls, false)}/{SafeFrames(Airs, true)}, should be 14/12/20");
    int fresh = SafeFrames(Rolls, false), tired = SafeFrames(Rolls, false, 3);
    Check(tired < fresh - 3, $"repeated rolls should protect less ({fresh} to {tired})");
    var w2 = New(); var g = w2.Fighters[0]; g.Place(new(0, 0), 1); for (int i = 0; i < 40; i++) Step(w2, Rolls(i));
    Console.WriteLine($"  a roll covers {g.Pos.X:0.0} m, safe {fresh} frames fresh and {tired} after three in a row"); Check(g.Pos.X > 2.5f, "roll distance");
}
Head("Grabs and throws");
{
    int HeldFor(float dmg, bool mash)
    {
        var w = New(); var a = w.Fighters[0]; var d = w.Fighters[1]; a.Place(new(-0.5f, 0), 1); d.Place(new(0.5f, 0), -1); d.Damage = dmg; a.StartMove(tom.Moves["grab"]);
        int n = 0; for (int i = 0; i < 260; i++) { Step(w, default, new() { Attack = mash && i > 12 && i % 6 < 3 }); if (d.State == State.Held) n++; else if (n > 0) break; }
        return n;
    }
    int h0 = HeldFor(0, false), h100 = HeldFor(100, false), m0 = HeldFor(0, true);
    Console.WriteLine($"  held {h0} frames at 0%, {h100} at 100%, {m0} at 0% when mashing");
    Check(h0 > 40 && h100 > h0 + 50 && m0 < h0 - 10, "hold time should grow with damage and shrink with mashing");
    foreach (var (x, y, want) in new[] { (1f, 0f, "throw_forward"), (-1f, 0f, "throw_back"), (0f, 1f, "throw_up"), (0f, -1f, "throw_down") })
    {
        var w = New(); var a = w.Fighters[0]; var d = w.Fighters[1]; a.Place(new(-0.5f, 0), 1); d.Place(new(0.5f, 0), -1);
        string did = ""; float pum = 0; Vector2 v = default;
        for (int i = 0; i < 90; i++)
        {
            Step(w, new() { Grab = i == 0, Attack = i == 20, X = i >= 45 ? x : 0, Y = i >= 45 ? y : 0 });
            foreach (var e in w.Events) if (e.Type == Ev.Hit) { if (e.Text == "pummel") pum += e.Value; else did = e.Text; }
            if (did != "" && v == default && d.Hitstop == 0) v = d.Launch;
        }
        Check(did == want && pum > 0.5f, $"grab then direction: expected {want}, got '{did}', pummel {pum}");
        Check(x > 0 ? v.X > 5 : x < 0 ? v.X < -5 : v.Y > 5, $"{want} launched {v}");
        Check(d.GrabbedBy == null && a.Grabbed == null, want + " should let go");
    }
}
Head("Ledges");
{
    World Hang(float dmg, out Fighter f, int side = 1)
    {
        var w = New(); f = w.Fighters[0]; w.Fighters[1].Place(new(-side * 6, 0), 1); f.Place(new(side * 8.6f, 0.2f), -side); f.Damage = dmg;
        for (int i = 0; i < 60 && f.State != State.Ledge; i++) Step(w);
        return w;
    }
    foreach (var (dmg, want) in new[] { (0f, 70), (50f, 50), (100f, 30), (180f, 30) })
    {
        var w = Hang(dmg, out var f); Check(f.State == State.Ledge && f.Invincible == want, $"ledge at {dmg}%: {f.State}, safe {f.Invincible}, should be {want}");
    }
    foreach (var (name, input, test) in new (string, InputFrame, Func<Fighter, bool>)[] { ("climb", new() { Y = 1 }, f => f.Grounded), ("roll", new() { Shield = true }, f => f.Grounded && f.Pos.X < 5.5f), ("jump", new() { Jump = true }, f => f.Pos.Y > 0.5f || f.Pos.X < 8), ("attack", new() { Attack = true }, f => f.Grounded), ("drop", new() { Y = -1 }, f => f.Pos.Y < -2) })
        foreach (int side in new[] { -1, 1 })
        {
            var w = Hang(0, out var f, side); Wait(w, 12); bool attacked = false;
            Step(w, input); for (int i = 0; i < 45; i++) { Step(w, name == "jump" ? new() { X = -side } : default); attacked |= f.Move?.Id == "ledge_attack"; }
            if (side < 0) f.Pos.X *= -1;
            Check(test(f) && (name != "attack" || attacked), $"ledge {name} (side {side}) ended at {f.Pos} {f.State}");
        }
    // Dropping and grabbing again gives no protection
    var w3 = Hang(0, out var g); Wait(w3, 10); Step(w3, new() { Y = -1 }); g.Invincible = 0;
    for (int i = 0; i < 100 && !(g.State == State.Ledge && i > 5); i++) Step(w3, new() { Jump = i is > 16 and < 24, X = i > 34 ? -1 : 0 });
    Check(g.State == State.Ledge && g.Invincible == 0, $"grabbing again without landing: {g.State}, safe {g.Invincible}");
}
Head("Moving platforms, teams, matches");
{
    var moving = new StageDef { Name = "t", Left = -8, Right = 8, Top = 0, Bottom = -2.6f, BlastLeft = -18, BlastRight = 18, BlastTop = 14, BlastBottom = -9, Spawns = [-3, 3], Platforms = [new() { Left = -4, Right = -1, Y = 2.5f, SwingX = 3, SwingY = 0.8f, Period = 240 }] };
    var w = new World(rules, data.Feels["balanced"], moving, tom, tom); var f = w.Fighters[0]; f.Place(new(-2.5f, 3.4f), 1);
    for (int i = 0; i < 40; i++) Step(w);
    float off = f.Pos.X - w.Platforms[0].Left; bool ok = f.OnPlatform != null;
    for (int i = 0; i < 480; i++) { Step(w); ok &= f.OnPlatform != null && MathF.Abs(f.Pos.X - w.Platforms[0].Left - off) < 0.01f && f.Pos.Y == w.Platforms[0].Y; }
    Check(ok, "a fighter should ride a moving platform");

    var four = new World(rules, data.Feels["balanced"], stage, [0, 1, 0, 1], [tom, tom, tom, tom]);
    four.Fighters[0].Place(new(-0.5f, 0), 1); four.Fighters[2].Place(new(0.5f, 0), -1); four.Fighters[1].Place(new(5, 0), 1); four.Fighters[3].Place(new(6, 0), 1);
    four.Fighters[0].StartMove(tom.Moves["tilt_side"]); for (int i = 0; i < 20; i++) four.Step(default);
    Check(four.Fighters[2].Damage == 0, "team damage off should protect team mates");
    four.TeamDamage = true; four.Fighters[0].Place(new(-0.5f, 0), 1); four.Fighters[0].StartMove(tom.Moves["tilt_side"]); for (int i = 0; i < 20; i++) four.Step(default);
    Check(four.Fighters[2].Damage > 0, "team damage on should not");

    Match Go(MatchRules r, int players, int cpu, int seed, int[]? teams = null)
    {
        var m = new Match(data, r, "practice_yard", "balanced", Enumerable.Range(0, players).Select(i => new Entrant { Name = "P" + (i + 1), Cpu = cpu, Team = teams?[i] ?? i }).ToArray(), seed);
        int guard = 0; while (!m.Done && guard++ < 60000) m.Step(default);
        Check(m.Done && m.Winner != "" && m.Tallies.Count(t => t.Place == 1) == (r.Teams ? teams!.Count(t => t == m.Entrants[Array.FindIndex(m.Tallies, x => x.Place == 1)].Team) : 1), $"{players} players, timed {r.Timed}, teams {r.Teams}: match did not finish properly after {guard} frames ({m.Phase})");
        Console.WriteLine($"  {(r.Timed ? "timed" : "stock")} {players} players{(r.Teams ? " in teams" : "")}, level {cpu}: {guard / 3600f:0.0} min, winner {m.Winner}, KOs {string.Join("/", m.Tallies.Select(t => t.Kos))}, falls {string.Join("/", m.Tallies.Select(t => t.Falls))} (own {string.Join("/", m.Tallies.Select(t => t.SelfKos))}), damage {string.Join("/", m.Tallies.Select(t => (int)t.Dealt))}");
        return m;
    }
    Go(new(), 2, 9, 1); Go(new(), 2, 3, 2); Go(new(), 4, 6, 3); Go(new() { Timed = true, Minutes = 3 }, 3, 7, 4); Go(new() { Teams = true }, 4, 9, 5, [0, 1, 0, 1]); Go(new() { Teams = true, Timed = true, Minutes = 3 }, 3, 5, 6, [0, 1, 1]);
    // Nobody moves: an exact tie goes to a decider, which still ends
    var still = new Match(data, new() { Minutes = 3 }, "practice_yard", "balanced", [new() { Name = "A" }, new() { Name = "B" }], 1); int n = 0; bool decider = false;
    while (!still.Done && n++ < 30000) { decider |= still.Phase == Phase.Decider; still.Step([default, new() { X = decider ? 1 : 0 }]); }
    Check(decider && still.Winner == "A", $"tie should go to a one-life decider (winner '{still.Winner}')");
    // At the time limit the most lives win, then the least damage
    var lim = new Match(data, new() { Minutes = 3 }, "practice_yard", "balanced", [new() { Name = "A" }, new() { Name = "B" }], 1); for (int i = 0; i < 300; i++) lim.Step(default);
    lim.World.Fighters[0].Damage = 20; while (!lim.Done) lim.Step(default); Check(lim.Winner == "B", "least damage should win at the time limit");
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
                        hold[k] = new() { X = rng.Next(3) == 0 ? 0 : rng.Next(4) == 0 ? -toward : toward * (rng.Next(4) == 0 ? 0.5f : 1), Y = rng.Next(6) switch { 0 => -1, 1 => 1, _ => 0 }, Jump = rng.Next(5) == 0, Attack = rng.Next(3) == 0, Special = rng.Next(7) == 0, Shield = rng.Next(8) == 0, Grab = rng.Next(12) == 0 };
                    }
                w.Step(hold);
                foreach (var e in w.Events) { if (e.Type == Ev.Ko) kos++; if (e.Type == Ev.Hit) hits++; if (e.Type == Ev.MoveStart) used.Add(e.Text); }
                foreach (var f in w.Fighters)
                {
                    if (!float.IsFinite(f.Pos.X + f.Pos.Y + f.Vel.X + f.Vel.Y)) { Check(false, $"{id}: broken position at {t}"); return 0; }
                    bool inside = f.State is not (State.Dead or State.Ledge or State.LedgeClimb or State.LedgeRoll or State.Held) && f.Pos.X > stage.Left + 0.5f && f.Pos.X < stage.Right - 0.5f && f.Pos.Y < -0.05f && f.Pos.Y + f.Def.Height > stage.Bottom + 0.05f;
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

Extras.Run(data, Check);
Nights.Run(data, Check);
Feedback.Run(data, Check, Head);
Training.Run(data, Check);
Doom.Run(data, Check);

Console.WriteLine($"\n{passed} checks passed, {failures.Count} failed.");
foreach (var f in failures) Console.WriteLine("  FAIL  " + f);
return failures.Count == 0 ? 0 : 1;
