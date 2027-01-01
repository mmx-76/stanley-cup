using System.Numerics;
using StanleyCup.Core;

/// What the first playtest asked for.
static class Feedback
{
    public static void Run(GameData data, Action<bool, string> check, Action<string> head)
    {
        head("Changes from the first playtest");
        World Make(string who, string stage = "practice_yard") => new(data.Rules, data.Feels["balanced"], data.Stages[stage], data.Fighters[who], data.Fighters["cal"]);
        static void Go(World w, int n, InputFrame i = default) { for (int k = 0; k < n; k++) w.Step([i, default]); }

        // Dropping off the edge and pressing nothing
        foreach (var (id, _) in data.Fighters)
        {
            var w = Make(id); var f = w.Fighters[0]; f.Place(new(w.Stage.Right + 2, -0.01f), 1); int t = 0;
            while (f.Falls == 0 && t < 600) { Go(w, 1); t++; }
            check(t is >= 100 and <= 165, $"{id}: {t / 60f:0.00} s from stage level to the bottom (it was about 1)");
            w = Make(id); f = w.Fighters[0]; f.Place(new(w.Stage.Right + 2, 6), 1); f.Vel.Y = -f.TopFall; Go(w, 10);
            check(MathF.Abs(f.Vel.Y + f.TopFall) < 0.01f, $"{id}: falls at the usual speed above the stage");
        }
        {
            var w = Make("cal"); var f = w.Fighters[0]; f.Place(new(w.Stage.Right + 2, -0.5f), 1); Go(w, 30); Go(w, 2, new() { Y = -1 });
            check(f.FastFalling && f.Vel.Y < -f.TopFall, "you can still fast-fall below the stage");
        }

        // Down airs go through floating platforms, and still strike when the ground comes up first
        foreach (var (id, _) in data.Fighters)
        {
            var w = Make(id); w.PlatformsOn = true; var f = w.Fighters[0]; w.Fighters[1].Place(new(-7.5f, 0), 1); f.Place(new(4, 3.6f), 1); f.Vel.Y = -6;
            Go(w, 1, new() { Attack = true, Y = -1 }); check(f.Move?.Id == "air_down", id + ": starts a down air above a platform"); bool stopped = false; int left = f.Move!.Startup + f.Move.Active - 1;
            for (int i = 0; i < left; i++) { Go(w, 1); stopped |= f.OnPlatform != null; } check(!stopped, id + ": a down air goes through the platform");
            w = Make(id); f = w.Fighters[0]; w.Fighters[1].Place(new(0.45f, 0), -1); int start = f.Def.Moves["air_down"].Startup; f.Place(new(0, start * 0.09f), 1); f.Vel.Y = -6;
            Go(w, 1, new() { Attack = true, Y = -1 }); bool landed = false, hit = false; for (int i = 0; i < 80; i++) { Go(w, 1); landed |= f.Grounded && f.State == State.Attack; hit |= w.Events.Any(e => e.Type == Ev.Hit && e.Other == f.Id); }
            check(hit, id + ": a down air that reaches the ground still hits"); check(f.Actionable && f.Grounded, id + ": and then it is over");
        }

        // Bonk's Home Run: hold special, and let go in the green
        {
            var home = data.Fighters["bonk"].Moves["special_neutral"]; var c = home.Charge!; float best = 0; var got = new List<(string name, float dmg, float speed)>(); int from = 0;
            foreach (var z in c.Zones)
            {
                foreach (int hold in new[] { from, (from + z.Until) / 2, z.Until - 1 })
                {
                    var w = Make("bonk"); var f = w.Fighters[0]; var foe = w.Fighters[1]; f.Place(new(0, 0), 1); foe.Place(new(1, 0), -1); foe.Damage = 40; bool cue = false; ZoneDef? swung = null;
                    for (int i = 1; i < 160; i++) { Go(w, 1, new() { Special = i < c.HoldFrame + hold + 1 }); foe.Pos.X = foe.Hitstop == 0 && foe.State == State.Idle ? 1 : foe.Pos.X; cue |= w.Events.Any(e => e.Type == Ev.ChargeFull); if (swung == null && w.Events.Any(e => e.Type == Ev.Hit)) { swung = f.Zone; got.Add((z.Name, foe.Damage - 40, foe.LastLaunchSpeed)); } }
                    check(swung == z, $"Home Run held {hold} frames is let go in '{z.Name}' ({swung?.Name})"); check(cue == (hold >= c.Zones[1].Until), "the sound comes with the green");
                }
                from = z.Until;
            }
            best = got.Where(g => g.name == "Perfect").Min(g => g.dmg); check(got.Where(g => g.name != "Perfect").All(g => g.dmg < best * 0.7f), $"the green does the most damage, {best:0.0}%");
            Console.WriteLine("  Home Run: " + string.Join(", ", got.DistinctBy(g => g.name).Select(g => $"{g.name} {g.dmg:0.0}% at speed {g.speed:0}")));
            float Far(int hold) { float far = 0; var w = Make("bonk"); var f = w.Fighters[0]; w.Fighters[1].Place(new(-7, 0), 1); f.Place(new(0, 0), 1); for (int i = 1; i < 140; i++) { Go(w, 1, new() { Special = i < c.HoldFrame + hold + 1 }); foreach (var (_, q) in f.ActiveHits()) far = MathF.Max(far, MathF.Max(q.A.X, q.B.X) + q.R - f.Pos.X); } return far; }
            float green = Far(42), soon = Far(5), late = Far(60); check(green > soon * 1.3f && green > late * 1.3f && green < 2.7f, $"and reaches furthest: {green:0.0} m, against {soon:0.0} and {late:0.0}");
        }

        // The tutorial can be finished with every fighter, by pressing what it asks for
        foreach (var (id, def) in data.Fighters)
        {
            var l = new Lesson(def); var w = new World(data.Rules, data.Feels["balanced"], data.Stages["practice_yard"], def, new FighterDef { Name = "Bot", Weight = 95, Height = data.Fighters["bonk"].Height, Width = data.Fighters["bonk"].Width, Moves = data.Fighters["bonk"].Moves });
            check(l.Steps.Count == 29, $"{id}: 3 basics, 25 moves and the bot ({l.Steps.Count})"); int at = -1, t = 0, longest = 0; string slow = "";
            for (int n = 0; n < 60 * 240 && !l.Done; n++)
            {
                if (l.At != at) { if (t > longest) { longest = t; slow = at < 0 ? "" : l.Steps[at].Id; } at = l.At; t = 0; }
                t++; var me = w.Fighters[0]; var bot = w.Fighters[1]; int c = t % 90; float face = me.Facing, to = MathF.Sign(bot.Pos.X - me.Pos.X); InputFrame i = default; string s = l.Now.Id;
                if (l.Praise == 0 && t > 12) i = s switch
                {
                    "run" => new() { X = 1 }, "jump" => new() { Jump = c % 30 < 4 }, "shield" => new() { Shield = true },
                    "jab1" => new() { Attack = t % 6 < 3 }, "dash_attack" => new() { X = c < 22 ? to : 0, Attack = c is > 16 and < 20 }, "tilt_side" => new() { X = c < 20 ? face * 0.5f : 0, Attack = c is > 10 and < 14 },
                    "tilt_up" or "tilt_down" => new() { Y = c < 20 ? s == "tilt_up" ? 1 : -1 : 0, Attack = c is > 10 and < 14 }, "smash_side" => new() { X = c < 4 ? face : 0, Attack = c < 4 },
                    "smash_up" or "smash_down" => new() { Y = c < 4 ? s == "smash_up" ? 1 : -1 : 0, Attack = c < 4 },
                    _ when s.StartsWith("air_") => new() { Jump = c < 12, Attack = c is > 16 and < 20, X = c is > 16 and < 20 ? s == "air_forward" ? face : s == "air_back" ? -face : 0 : 0, Y = c is > 16 and < 20 ? s == "air_up" ? 1 : s == "air_down" ? -1 : 0 : 0 },
                    "special_neutral" => new() { Special = c < 55 }, "special_side" => new() { Special = c < 4, X = c < 4 ? face : 0 }, "special_up" or "special_down" => new() { Special = c < 4, Y = c < 4 ? s == "special_up" ? 1 : -1 : 0 },
                    _ when s is "grab" or "pummel" || s.StartsWith("throw_") => me.State == State.Holding ? new() { Attack = s == "pummel" && c % 20 < 3, X = s == "throw_forward" ? face : s == "throw_back" ? -face : 0, Y = s == "throw_up" ? 1 : s == "throw_down" ? -1 : 0 }
                        : new() { Grab = c is > 20 and < 24, X = c < 12 && MathF.Abs(bot.Pos.X - me.Pos.X) > 1.0f ? to * 0.5f : 0 },
                    "ledge_attack" => new() { Attack = me.State == State.Ledge && me.Frame % 30 > 20 }, "getup_attack" => new() { Attack = me.State == State.Down && me.Frame % 30 > 20 },
                    _ => MathF.Abs(bot.Pos.X - me.Pos.X) > 1.1f ? new() { X = to * 0.5f } : new() { X = c % 60 < 4 ? to : 0, Attack = c % 60 < 4 },
                };
                float still = bot.Pos.X; w.Step([i, l.Bot(bot)]); l.Step(w);
            }
            check(l.Done, $"{id}: the tutorial ends (stopped at {l.Now.Id})"); check(longest < 60 * 15, $"{id}: no prompt takes long ({slow}, {longest} frames)");
        }
        {
            var def = data.Fighters["cal"]; var l = new Lesson(def); var w = new World(data.Rules, data.Feels["balanced"], data.Stages["practice_yard"], def, def);
            for (int n = 0; n < 900; n++) { w.Step([new() { Attack = n % 40 < 3 }, l.Bot(w.Fighters[1])]); l.Step(w); } check(l.At == 0, "the wrong move never moves it on");
        }

        // Fast falls: whenever down is pressed in the air, it works
        foreach (var fid in new[] { "cal", "bonk", "foxy", "luc" })
        {
            int none = 0; float worst = 0;
            foreach (bool diagonal in new[] { false, true }) foreach (int hold in new[] { 2, 6, 60 }) for (int at = 5; at < 40; at++)
            {
                var w = Make(fid); var f = w.Fighters[0]; w.Fighters[1].Place(new(-7, 0), 1); f.Place(new(0, 0), 1); int fell = 0, land = 0;
                for (int i = 0; i < 90 && land == 0; i++) { Go(w, 1, new() { Jump = i < 12, Y = i >= at && i < at + hold ? diagonal ? -0.7f : -1 : 0, X = i >= at && i < at + hold && diagonal ? 0.7f : 0 }); if (fell == 0 && f.FastFalling) fell = i; if (i > 8 && f.Grounded) land = i; if (fell == 0 && i > at + 2 && f.Grounded) fell = -1; }
                if (fell <= 0) none++; else worst = MathF.Max(worst, fell - at);
            }
            check(none == 0, $"{fid}: down in the air always falls fast ({none} of 210 missed)"); check(worst <= 16, $"{fid}: and soon ({worst} frames at most)");
        }
        {
            // Down air on the way up is still a down air, and keeps its rise
            var w = Make("cal"); var f = w.Fighters[0]; f.Place(new(0, 0), 1); for (int i = 0; i < 14; i++) Go(w, 1, new() { Jump = i < 12, Y = i >= 10 ? -1 : 0, Attack = i >= 12 }); check(f.Move?.Id == "air_down" && !f.FastFalling, "down then attack on the way up is a down air, not a fast fall");
            // The right stick set to tilts, standing and running, in every direction
            foreach (bool run in new[] { false, true }) foreach (var (x, y, want) in new[] { (0.7f, 0f, "tilt_side"), (-0.7f, 0f, "tilt_side"), (0f, 0.7f, "tilt_up"), (0f, -0.7f, "tilt_down") })
            {
                w = Make("cal"); f = w.Fighters[0]; f.Place(new(-6, 0), 1); w.Fighters[1].Place(new(7, 0), -1); Go(w, run ? 25 : 2, new() { X = run ? 1 : 0 }); string got = ""; for (int i = 0; i < 4; i++) { Go(w, 1, new() { Attack = true, Tilt = true, X = x, Y = y }); got = f.Move?.Id ?? got; }
                check(got == want, $"right stick tilt {(run ? "running" : "standing")}: {want} ({got})");
            }
        }

        // The stag
        {
            var w = Make("perfect_tom"); var f = w.Fighters[0]; w.Fighters[1].Place(new(-7.5f, 0), 1); f.Place(new(-5, 0), 1);
            Go(w, 1, new() { Special = true, X = 1 }); float far = -99; for (int i = 0; i < 200; i++) { Go(w, 1); foreach (var e in w.Entities) far = MathF.Max(far, e.Pos.X); }
            check(far + 5 is > 6 and < 8.5f, $"the stag stops {far + 5:0.0} m ahead of Tom"); check(w.Entities.Count == 0, "and then it's gone");
            check(far < w.Stage.Right - 2, "it no longer crosses the whole stage");
        }

        // The rocket sled
        foreach (bool air in new[] { false, true })
        {
            var w = Make("luc"); var f = w.Fighters[0]; w.Fighters[1].Place(new(-7.5f, 0), 1); f.Place(new(-5, air ? 7 : 0), 1); float from = f.Pos.X;
            Go(w, 1, new() { Special = true, X = 1 }); float far = -99, low = 99; for (int i = 0; i < 90; i++) { Go(w, 1); foreach (var e in w.Entities) { far = MathF.Max(far, e.Pos.X); low = MathF.Min(low, e.Pos.Y); } }
            check(far - from is > 2 and < 4.2f, $"Amelia rides the sled {far - from:0.0} m {(air ? "in the air" : "on the ground")}"); check(w.Entities.Count == 0, "and then she's gone"); if (!air) check(low >= -0.01f, "the sled stays above the ground");
        }

        // Freddy's serve bends towards whoever is in front of it
        foreach (var (id, _) in data.Fighters)
        {
            var w = new World(data.Rules, data.Feels["balanced"], data.Stages["practice_yard"], data.Fighters["freddy"], data.Fighters[id]); w.Fighters[0].Place(new(-3, 0), 1); w.Fighters[1].Place(new(1.5f, 0), -1);
            Go(w, 1, new() { Special = true }); Go(w, 110); check(w.Fighters[1].Damage > 0, $"Freddy's serve hits {id} standing 4.5 m away");
        }

        // Four computer players still find the items, on the normal stages and on the larger ones
        foreach (var st in new[] { "snowy_mountain", "village_fete", "night_dockyard", "sky_ruins", "sky_ruins_big", "snowy_mountain_big", "village_fete_big", "night_dockyard_big" })
        {
            int taken = 0, dropped = 0;
            for (int seed = 1; seed <= 6; seed++)
            {
                var m = new Match(data, new() { Items = true }, st, "balanced", new[] { "cal", "luc", "arun", "freddy" }.Select((f, i) => new Entrant { Fighter = f, Name = $"{i}", Team = i, Cpu = 9 }).ToArray(), seed);
                for (int k = 0; k < 3600 && !m.Done; k++) { int had = m.World.Drops.Count; m.Step([]); if (m.World.Drops.Count > had) dropped++; taken += m.World.Events.Count(e => e.Type == Ev.Item && e.Text is "take" or "eat"); }
            }
            Console.WriteLine($"  {st}: {taken} taken of {dropped}"); check(taken >= 3, $"{st}: {taken} of about {dropped} items picked up in six matches of up to a minute");
        }
    }
}
