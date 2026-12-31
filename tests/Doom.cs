using StanleyCup.Core;

/// The knockout moment is announced before the fighter has left, so it must never be wrong.
static class Doom
{
    public static void Run(GameData data, Action<bool, string> check)
    {
        int kos = 0, called = 0, right = 0, saved = 0; string first = ""; var ids = data.Fighters.Keys.Order().ToArray();
        foreach (var stage in data.Stages.Keys.Where(s => s != "practice_yard").Order())
            for (int n = 0; n < 60; n++)
            {
                var m = new Match(data, new MatchRules(), stage, "balanced", [new() { Fighter = ids[n % ids.Length], Cpu = 9 }, new() { Fighter = ids[(n * 5 + 3) % ids.Length], Cpu = 9 }], n + 1);
                var due = new int[2]; var struck = new float[] { -1, -1 };
                while (m.Phase != Phase.Over)
                {
                    m.Step([]);
                    foreach (var f in m.World.Fighters)
                    {
                        if (m.World.Events.Any(e => e.Type == Ev.Ko && e.Fighter == f.Id)) { kos++; if (due[f.Id] > 0) right++; due[f.Id] = 0; continue; }
                        bool now = f.AboutToFly && struck[f.Id] != f.Damage; if (now || !f.AboutToFly) struck[f.Id] = now ? f.Damage : -1;
                        if (now)
                        {
                            if (due[f.Id] > 0) { saved++; due[f.Id] = 0; }      // hit again on the way out
                            if (f.SureKo()) { called++; due[f.Id] = 1; }
                        }
                        else if (due[f.Id] > 0 && f.Hitstop == 0 && f.State != State.Hitstun) { if (first == "") first = $"{f.Def.Name} on {stage}, match {n}: {f.State} at {f.Pos}"; due[f.Id] = 0; check(false, "a sure knockout was survived: " + first); }
                    }
                }
            }
        Console.WriteLine($"  sure knockouts: {called} called, {right} came true, {saved} changed by another hit; {kos} knockouts in all");
        check(right > kos / 4, "too few knockouts are seen coming"); check(called - right - saved <= 2, "every one called is a knockout");
    }
}
