using System.Numerics;
using StanleyCup.Core;

/// Items and hazards.
static class Extras
{
    public static void Run(GameData data, Action<bool, string> check)
    {
        World Make(string stage = "practice_yard", bool items = true, bool hazards = false)
        {
            var w = new World(data.Rules, data.Feels["balanced"], data.Stages[stage], data.Fighters["perfect_tom"], data.Fighters["foxy"]) { Items = items, Hazards = hazards, ItemDefs = data.Items };
            w.Fighters[0].Place(new(0, 0), 1); w.Fighters[1].Place(new(5, 0), -1); return w;
        }
        void Go(World w, int n, InputFrame a = default, InputFrame b = default) { for (int i = 0; i < n; i++) w.Step([a, b]); }
        Item Lay(World w, string id, float x) { var i = w.AddItem(id, new(x, 0.2f)); Go(w, 20); check(i.State == ItemState.Lying, id + " lands on the floor"); return i; }
        var grab = new InputFrame { Grab = true };

        var w = Make(); var me = w.Fighters[0]; var foe = w.Fighters[1];
        me.Damage = 60; Lay(w, "pie", 0.3f); Go(w, 1, grab); check(me.Damage == 35 && w.Drops.Count == 0, "the pie heals 25% and is gone");
        me.Damage = 10; Go(w, 5); Lay(w, "pie", 0.3f); Go(w, 1, grab); check(me.Damage == 0, "healing stops at 0%");

        w = Make(); me = w.Fighters[0]; foe = w.Fighters[1]; foe.Place(new(4, 0), -1); Lay(w, "pudding", 0.3f); Go(w, 1, grab); check(me.Item != null && me.State != State.Attack, "grab picks the pudding up instead of grabbing");
        Go(w, 3); w.Step([new() { Attack = true }, default]); check(me.Move?.Id == "jab1", "carrying an item leaves attacks alone"); Go(w, 40);
        Go(w, 1, grab); check(me.Item == null, "grab again throws it"); Go(w, 60); check(foe.Damage > 10 && w.Drops.Count == 0, $"the pudding bursts on contact ({foe.Damage})");
        w = Make(); me = w.Fighters[0]; me.Place(new(-5, 0), 1); w.Fighters[1].Place(new(-7.5f, 0), 1); Lay(w, "pudding", -4.7f); Go(w, 1, grab); Go(w, 3); Go(w, 1, grab); int t = 0; while (w.Drops.Count > 0 && t < 400) { Go(w, 1); t++; } check(t is > 170 and < 190, $"an untouched pudding bursts after 3 seconds ({t})");

        w = Make(); me = w.Fighters[0]; foe = w.Fighters[1]; Lay(w, "bounce_pad", 0.3f); Go(w, 1, grab); Go(w, 3); Go(w, 1, grab); Go(w, 40); foe.Place(new(0.75f, 0), -1); float top = 0; for (int i = 0; i < 60; i++) { Go(w, 1); top = MathF.Max(top, foe.Pos.Y); }
        check(top > 5 && foe.Damage == 0 && w.Drops.Count == 0, $"the bounce pad throws the next fighter up ({top:0.0} m) without hurting");
        w = Make(); me = w.Fighters[0]; foe = w.Fighters[1]; Lay(w, "banana", 0.3f); Go(w, 1, grab); Go(w, 3); Go(w, 1, grab); Go(w, 50); foe.Place(new(0.75f, 0), -1); Go(w, 3); check(foe.State == State.Tripped, "the banana skin trips whoever steps on it");
        w = Make(); me = w.Fighters[0]; Lay(w, "balloon", 0.3f); Go(w, 1, grab); Go(w, 3); Go(w, 1, grab); Go(w, 60); check(w.Drops.Count == 1 && w.Drops[0].Pos.Y > 0.6f, "the decoy balloon floats up"); w.Drops[0].Pos = new(1, 0.1f); w.Step([new() { Attack = true }, default]); Go(w, 10); check(w.Drops.Count == 0, "and pops when hit");
        w = Make(); me = w.Fighters[0]; foe = w.Fighters[1]; foe.Place(new(1.3f, 0), -1); Lay(w, "banana", 0.2f); Go(w, 1, grab); Go(w, 5); me.TakeHit(new HitDef { Base = 10 }, 9, 1, -1, 1, 5); Go(w, 1); check(me.Item == null && w.Drops.Count == 1 && w.Drops[0].State != ItemState.Held, "a solid hit knocks an item loose");
        w = Make(items: false); Go(w, 4000); check(w.Drops.Count == 0, "no items appear when they are off");
        w = Make(); int most = 0, seen = 0; for (int i = 0; i < 8000; i++) { Go(w, 1); most = Math.Max(most, w.Drops.Count); seen += w.Events.Count(e => e.Type == Ev.Item && e.Text == "drop"); } check(seen >= 8 && most <= data.Rules.ItemMost, $"items drop now and then ({seen} in 8000 frames, most at once {most})");

        foreach (var stage in new[] { "snowy_mountain", "village_fete", "night_dockyard", "sky_ruins" })
        {
            w = Make(stage, false, true); me = w.Fighters[0]; foe = w.Fighters[1]; foe.Place(new(0, 3), 1); int warned = -1, on = -1, hit = -1, over = -1; string kind = data.Stages[stage].Hazard!.Kind;
            // One stands in the middle; the other hangs well clear above
            for (int i = 0; i < 1600 && over < 0; i++)
            {
                if (hit < 0) me.Pos.X = 0; foe.Pos = new(0, 7); foe.Vel = default;
                Go(w, 1); foreach (var e in w.Events) { if (e.Type == Ev.Hazard && e.Value == 0) warned = i; if (e.Type == Ev.Hazard && e.Value == 1) on = i; if (e.Type == Ev.Hit && e.Fighter == 0) hit = i; }
                if (on > 0 && !w.HazardOn) over = i;
            }
            check(on - warned == 120, $"{kind}: two seconds of warning"); check(hit > on && me.Damage > 0 || me.Falls > 0, $"{kind}: hits a fighter standing in its way"); check(foe.Damage == 0, $"{kind}: misses a fighter above it"); check(over > on && over - on < 400, $"{kind}: goes away again ({over - on} frames)");
            w = Make(stage, false, false); Go(w, 3000); check(!w.HazardOn && w.HazardWait == -1, $"{kind}: never comes when hazards are off");
            w = Make(stage, false, true); me = w.Fighters[0]; for (int i = 0; i < 1400; i++) { me.Pos.X = 0; Go(w, 1, new() { Shield = w.HazardWarning is > 0 and < 5 || w.HazardOn }); } check(me.Damage == 0, $"{kind}: a shield blocks it");
        }
        // Same seed, same fight, with everything on
        string Play() { var m = new Match(data, new MatchRules { Items = true, Hazards = true }, "night_dockyard", "balanced", [new() { Fighter = "cal", Cpu = 9 }, new() { Fighter = "luc", Cpu = 9 }, new() { Fighter = "gog", Cpu = 5 }, new() { Fighter = "james", Cpu = 3 }], 77); while (m.Phase != Phase.Over) m.Step([]); return $"{m.World.Tick} {string.Join(",", m.Tallies.Select(t => t.Dealt))}"; }
        check(Play() == Play(), "a match with items and hazards repeats exactly from the same seed");
    }
}
