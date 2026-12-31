using StanleyCup.Core;

/// Profiles, records, rivalries, saving, and tournaments.
static class Nights
{
    public static void Run(GameData data, Action<bool, string> check)
    {
        string dir = Path.Combine(Path.GetTempPath(), "stanley-cup-tests-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(dir);
        try { Saving(dir, check); Stats(data, dir, check); Brackets(dir, check); }
        finally { Directory.Delete(dir, true); }
    }

    static void Saving(string dir, Action<bool, string> check)
    {
        string f = Path.Combine(dir, "players.json");
        var r = SafeFile.Load<Records>(f, out var note); check(r.Players.Count == 0 && note == "", "a first run starts with no players and no warning");
        r.Add("Ana"); SafeFile.Save(f, r); r.Add("Ben"); SafeFile.Save(f, r);
        check(SafeFile.Load<Records>(f, out note).Players.Count == 2 && note == "", "players are still there after closing and reopening");
        File.WriteAllText(f, "{ \"players\": [ {"); var back = SafeFile.Load<Records>(f, out note);
        check(back.Players.Count == 1 && back.Players[0].Name == "Ana" && note.Contains("backup"), "a damaged file falls back to the backup and says so");
        check(File.Exists(f + ".damaged"), "the damaged file is kept aside");
        SafeFile.Save(f, back); File.WriteAllText(f, "rubbish"); back.Add("Cy"); SafeFile.Save(f, back);
        check(SafeFile.Load<Records>(f + ".backup", out _).Players.Count >= 1, "saving over a damaged file never spoils the backup");
        File.Delete(f); check(SafeFile.Load<Records>(f, out note).Players.Count >= 1 && note != "", "a missing file also uses the backup");
        check(r.NameProblem("ana") != null && r.NameProblem(" ") != null && r.NameProblem(new string('x', 15)) != null && r.NameProblem("Dee") == null, "names must be new, not empty and not too long");
        check(r.NameProblem("ANA", r.Named("Ana")) == null, "you can keep your own name");
    }

    static Match Play(GameData data, int seed, bool cpu, params string[] fighters)
    {
        var m = new Match(data, new MatchRules { Lives = 1 }, "practice_yard", "balanced", fighters.Select((f, i) => new Entrant { Fighter = f, Cpu = 9 }).ToArray(), seed);
        while (m.Phase != Phase.Over) m.Step([]);
        if (!cpu) foreach (var e in m.Entrants) e.Cpu = 0;       // as if people had played it
        return m;
    }

    static void Stats(GameData data, string dir, Action<bool, string> check)
    {
        var r = new Records(); var a = r.Add("Ana"); var b = r.Add("Ben"); int won = 0, kos = 0; float dealt = 0;
        for (int i = 0; i < 6; i++)
        {
            check(r.Rivalry(a.Id, b.Id) == (i >= 5), $"after {i} matches a rivalry is {(i >= 5 ? "on" : "not yet on")}");
            var m = Play(data, i, false, "cal", "luc"); r.Add(m, [a.Id, b.Id]); if (m.Tallies[0].Place == 1) won++; kos += m.Tallies[0].Kos; dealt += m.Tallies[0].Dealt;
        }
        check(a.People.Matches == 6 && a.People.Wins == won && b.People.Wins == 6 - won && a.People.Kos == kos && MathF.Abs(a.People.Damage - dealt) < 0.1f, "matches, wins, KOs and damage add up");
        check(a.People.MostPlayed == "cal" && a.People.BestMove!.StartsWith("cal/"), "most-played fighter and best move are known");
        check(r.Between(a.Id, b.Id) == (6, won, 6 - won) && r.Between(b.Id, a.Id) == (6, 6 - won, won), "head-to-head reads the same from both sides");
        check(r.BiggestRivalry([a.Id, null, b.Id]) == (0, 2) && r.BiggestRivalry([a.Id, null]) == null, "the rivalry in a match is found");
        r.Add(Play(data, 50, true, "cal", "luc"), [a.Id, null]); check(a.WithCpu.Matches == 1 && a.People.Matches == 6, "matches with a computer player count separately");
        r.Add(Play(data, 51, false, "cal", "luc"), [null, null]); check(a.People.Matches == 6, "guests save nothing");
        var c = r.Add("Cy"); r.Add(Play(data, 52, false, "cal", "luc", "gog"), [a.Id, b.Id, c.Id]); check(r.Between(a.Id, c.Id).matches == 1 && r.Between(b.Id, c.Id).matches == 1 && r.Between(a.Id, b.Id).matches == 7, "a match of three counts for every pair");
        a.Controls = new() { ["keyboard1"] = new() { ["jump"] = ["Q"] } }; a.Cups = 2; string f = Path.Combine(dir, "stats.json"); SafeFile.Save(f, r); var x = SafeFile.Load<Records>(f, out _).Named("ana")!;
        check(x.People.Wins == a.People.Wins && x.People.Moves.Count == a.People.Moves.Count && x.Cups == 2 && x.Controls!["keyboard1"]["jump"][0] == "Q", "everything about a player survives saving");
        r.Remove(a); check(r.Find(a.Id) == null && r.Between(a.Id, b.Id).matches == 0 && r.Between(b.Id, c.Id).matches == 1, "removing a player removes only their records");
        // Stats never touch the fight
        check(!typeof(World).GetFields(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic).Any(q => q.FieldType == typeof(Records) || q.FieldType == typeof(Profile)), "the fight knows nothing about profiles");
    }

    static void Brackets(string dir, Action<bool, string> check)
    {
        string bad = ""; int runs = 0; string f = Path.Combine(dir, "cup.json");
        for (int n = 3; n <= 16; n++) foreach (bool two in new[] { false, true }) foreach (bool fill in new[] { false, true }) for (int seed = 0; seed < 6; seed++)
        {
            string id = $"{n} names, {(two ? "double" : "single")}, {(fill ? "CPUs" : "byes")}, seed {seed}"; runs++;
            var rng = new Random(seed * 977 + n); var t = Tournament.Create(Enumerable.Range(1, n).Select(i => new Seat { Name = "N" + i }), two, 1, 3, fill, 5, rng);
            int size = n <= 4 ? 4 : n <= 8 ? 8 : 16, seats = fill ? size : n; if (t.Seats.Count != seats) bad = id + ": wrong number of places";
            var lost = new int[seats]; int bouts = 0, steps = 0;
            while (t.Next is { } b)
            {
                if (++steps > 400) { bad = id + ": never ends"; break; }
                if (b.A == b.B || b.A < 0 || b.B < 0) { bad = id + ": somebody faces nobody"; break; }
                if (lost[b.A] >= (two ? 2 : 1) || lost[b.B] >= (two ? 2 : 1)) { bad = id + ": somebody knocked out came back"; break; }
                int a = b.A, c = b.B; t.Report(b, rng.Next(2));
                if (seed == 0) { SafeFile.Save(f, t); t = SafeFile.Load<Tournament>(f, out _); b = t.Bouts.First(x => x.A == a && x.B == c && x.WinsA + x.WinsB > 0 && x.Order == b.Order); }
                if (b.Done) { bouts++; lost[b.Winner == a ? c : a]++; }
            }
            if (t.Champion < 0) bad = id + ": no champion";
            else if (lost[t.Champion] > (two ? 1 : 0) || Enumerable.Range(0, seats).Any(i => i != t.Champion && lost[i] != (two ? 2 : 1))) bad = id + ": wrong number of defeats " + string.Join(",", lost);
            else if (!two && bouts != seats - 1 || two && bouts != 2 * seats - 2 && bouts != 2 * seats - 1) bad = $"{id}: {bouts} meetings";
        }
        check(bad == "", $"{runs} tournaments of 3 to 16 run from the draw to a champion {bad}");
        var q = Tournament.Create(Enumerable.Range(1, 5).Select(i => new Seat { Name = "N" + i }), false, 1, 3, false, 5, new Random(1));
        check(q.Bouts.Count(b => b.Part == "winners" && b.Round == 0 && b.Done && b.Winner >= 0) == 3 && q.Bouts.Single(b => b.Part == "final").BestOf == 3, "five names get three byes, and the final is best of 3");
        var draws = Enumerable.Range(0, 20).Select(s => string.Join(",", Tournament.Create(Enumerable.Range(1, 8).Select(i => new Seat { Name = "N" + i }), false, 1, 3, false, 5, new Random(s)).Bouts.Take(4).Select(b => $"{b.A}{b.B}"))).Distinct().Count(); check(draws > 15, "the draw is random");
        bool threw = false; try { Tournament.Create([new(), new()], false, 1, 3, false, 5, new Random(1)); } catch (ArgumentException) { threw = true; } check(threw, "two names are too few");
    }
}

/// Training: what the dummy does, and the combo counter.
static class Training
{
    public static void Run(GameData data, Action<bool, string> check)
    {
        World Make(string foe = "foxy") { var w = new World(data.Rules, data.Feels["balanced"], data.Stages["practice_yard"], data.Fighters["perfect_tom"], data.Fighters[foe]); w.Fighters[0].Place(new(0, 0), 1); w.Fighters[1].Place(new(3, 0), -1); return w; }
        int hurt = 0; HashSet<State> Watch(DummyMode mode, int frames, out World w, float at = 3)
        {
            hurt = 0; w = Make(); w.Fighters[1].Place(new(at, 0), -1); var p = new Practice { Mode = mode }; var seen = new HashSet<State>();
            for (int i = 0; i < frames; i++) { w.Step([default, p.Think(w, w.Fighters[1])]); p.AfterStep(w, w.Fighters[1]); seen.Add(w.Fighters[1].State); hurt += w.Events.Count(e => e.Type == Ev.Hit && e.Fighter == 0); }
            return seen;
        }
        check(Watch(DummyMode.Stand, 200, out _).SetEquals([State.Idle]), "the dummy stands");
        check(Watch(DummyMode.Jump, 200, out _).Contains(State.Air), "the dummy jumps");
        check(Watch(DummyMode.Shield, 100, out var ws).Contains(State.Shield) && ws.Fighters[1].Shielding, "the dummy shields");
        var d = Watch(DummyMode.Dodge, 700, out _); check(d.Contains(State.SpotDodge) && d.Contains(State.Roll), "the dummy dodges on the spot and rolls");
        check(Watch(DummyMode.Attack, 300, out var wa).Contains(State.Attack) && wa.Fighters[0].Damage > 0, "the dummy walks up and attacks");
        check(Watch(DummyMode.Cpu, 900, out _).Contains(State.Attack) && hurt > 0, "the dummy fights as a computer player");
        foreach (var mode in new[] { DummyMode.Jump, DummyMode.Shield, DummyMode.Attack, DummyMode.Return })
        {
            var w = Make(); var p = new Practice { Mode = mode }; w.Fighters[1].Place(new(w.Stage.Right + 1.5f, -1), -1); int falls = 0;
            for (int i = 0; i < 400; i++) { w.Step([default, p.Think(w, w.Fighters[1])]); falls = w.Fighters[1].Falls; if (w.Fighters[1].Grounded) break; }
            check(w.Fighters[1].Grounded && falls == 0, $"a dummy set to {mode} comes back when knocked off");
        }
        var h = Make(); var ph = new Practice { HoldDamage = 80 }; for (int i = 0; i < 80; i++) { h.Step([default, default]); ph.AfterStep(h, h.Fighters[1]); } check(h.Fighters[1].Damage == 80, "the dummy goes back to the damage set");
        // The meter: two quick hits, then one after the dummy could move
        var c = Make(); var m = new ComboMeter(); var t = c.Fighters[1]; c.Fighters[1].Place(new(3, 0), -1);
        void Hit(float dmg) { c.Events.Clear(); t.TakeHit(new HitDef { Base = 6 }, dmg, 1, 1, 0, 4); c.Events.Add(new GameEvent(Ev.Hit, t.Pos, 1, dmg, "jab1", 0)); m.Step(c, t); }
        void Wait(Func<bool> until) { int g = 0; while (!until() && g++ < 300) { c.Step([default, default]); m.Step(c, t); } }
        Hit(5); c.Step([default, default]); m.Step(c, t); Hit(6); check(m.Hits == 2 && m.Damage == 11 && !m.Escapable, "hits before the dummy can move are a true combo");
        Wait(() => m.Free >= 10); Hit(4); check(m.Hits == 3 && m.Damage == 15 && m.Escapable && m.Gap == 10, $"a late hit marks it escapable, by {m.Gap} frames");
        Wait(() => m.Free > ComboMeter.Grace); Hit(3); check(m.Hits == 1 && m.Damage == 3 && !m.Escapable, "after a real break it starts again");
    }
}
