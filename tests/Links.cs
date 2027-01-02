using StanleyCup.Core;

/// No attack on the ground may link into itself for ever. The attacker repeats it the moment they can; the rival jumps away the moment they can.
static class Links
{
    public static void Run(GameData data, Action<bool, string> check)
    {
        int worst = 0; string who = "";
        foreach (var (id, def) in data.Fighters) foreach (string slot in new[] { "jab1", "tilt_side", "tilt_up", "tilt_down", "smash_side", "smash_up", "smash_down", "special_neutral", "special_side", "special_down" })
            for (int start = 0; start <= 150; start += 15)
            {
                var w = new World(data.Rules, data.Feels["balanced"], data.Stages["practice_yard"], def, data.Fighters["cal"]); var (a, b) = (w.Fighters[0], w.Fighters[1]); a.Place(new(0, 0), 1); b.Place(new(0.8f, 0), -1); b.Damage = start; int hits = 0; float was = b.Damage; bool free = false;
                for (int i = 0; i < 1200 && !free; i++)
                {
                    if (a.State is State.Idle or State.Walk or State.Dash or State.Run or State.Crouch) a.StartMove(def.Moves[slot]);
                    bool can = hits > 0 && b.Hitstop == 0 && b.State is not (State.Hitstun or State.Landing); w.Step([default, hits > 0 ? new() { X = 1, Jump = i % 2 == 0, Shield = false } : default]);
                    if (b.Damage > was) { hits++; was = b.Damage; } else if (can && b.State != State.Hitstun) free = true;
                }
                if (hits > worst) { worst = hits; who = $"{def.Name} {slot} from {start}%"; }
                check(hits <= 6, $"{def.Name}'s {slot} links into itself {hits} times from {start}%");
            }
        Console.WriteLine($"  longest link of one attack into itself: {worst} ({who})");
    }
}
