namespace StanleyCup.Core;

public sealed class Entrant
{
    public string Fighter = "perfect_tom";
    public string Name = "";
    public int Team;
    /// 0 is a person, 1 to 9 a computer player.
    public int Cpu;
}

public sealed class MatchRules
{
    public bool Timed, Teams, TeamDamage, Items, Hazards;
    public int Lives = 3, Minutes = 8;
    public MatchRules Clone() => (MatchRules)MemberwiseClone();
}

public enum Phase { Countdown, Fight, Decider, Over }

/// What one fighter did during a match.
public sealed class Tally
{
    public int Kos, Falls, SelfKos, Moves, Landed, BestCombo, Place, Lives, Survived;
    public float Dealt, Taken, BigCombo;   // BigCombo is the most damage in one combo
    public readonly Dictionary<string, int> Used = [], Hits = [];
    public readonly Dictionary<string, float> DamageBy = [];
    public readonly Dictionary<string, int> KoBy = [];
    /// KOs against each other fighter, by number.
    public readonly int[] KoOf = new int[4];
}

/// One match from the countdown to the final placings. The rules live here; the fighting is in World.
public sealed class Match
{
    public const int CountdownFrames = 180, OverFrames = 150;
    public readonly World World;
    public readonly MatchRules Rules;
    public readonly Entrant[] Entrants;
    public readonly Tally[] Tallies;
    public readonly Cpu?[] Cpus;
    public Phase Phase = Phase.Countdown;
    public int Frame;            // in this phase
    public int TimeLeft;
    public bool Done => Phase == Phase.Over && Frame >= OverFrames;
    public string Winner = "";
    readonly InputFrame[] inputs;
    readonly int[] combo, comboOwner;
    readonly string[] lastHit;
    readonly float[] comboDamage;

    public Match(GameData data, MatchRules rules, string stage, string feel, Entrant[] entrants, int seed)
    {
        Rules = rules; Entrants = entrants;
        World = new World(data.Rules, data.Feels[feel], data.StageFor(stage, entrants.Length), rules.Teams ? entrants.Select(e => e.Team).ToArray() : null, entrants.Select(e => data.Fighters[e.Fighter]).ToArray())
        { TeamDamage = rules.TeamDamage, Hazards = rules.Hazards, Items = rules.Items, Rng = new Random(seed), ItemDefs = data.Items };
        foreach (var f in World.Fighters) f.Lives = rules.Timed ? -1 : rules.Lives;
        Tallies = entrants.Select(_ => new Tally()).ToArray();
        Cpus = entrants.Select((e, i) => e.Cpu > 0 ? new Cpu(e.Cpu, seed * 31 + i) : null).ToArray();
        TimeLeft = rules.Minutes * 3600;
        int n = entrants.Length;
        inputs = new InputFrame[n]; combo = new int[n]; comboOwner = new int[n]; lastHit = new string[n]; comboDamage = new float[n];
    }

    public bool SameSide(int a, int b) => a == b || Rules.Teams && Entrants[a].Team == Entrants[b].Team;

    /// People's controls go in; computer players think for themselves.
    public void Step(ReadOnlySpan<InputFrame> people)
    {
        Frame++;
        if (Phase == Phase.Countdown)
        {
            World.Events.Clear();
            if (Frame >= CountdownFrames) { Phase = Phase.Fight; Frame = 0; }
            return;
        }
        for (int i = 0; i < inputs.Length; i++) inputs[i] = Phase == Phase.Over ? default : Cpus[i] is { } c ? c.Think(World, World.Fighters[i]) : i < people.Length ? people[i] : default;
        World.Step(inputs);
        if (Phase == Phase.Over) return;
        Count();
        if (Phase == Phase.Fight)
        {
            TimeLeft--;
            if (!Rules.Timed && Sides().Count(s => s.Any(Alive)) <= 1) Finish();
            else if (TimeLeft <= 0) TimeUp();
        }
        else
        {
            // Nobody can stall a decider: damage climbs for everyone after half a minute
            if (Frame > 1800 && Frame % 30 == 0) foreach (var f in World.Fighters) if (f.Lives != 0) f.Damage += 2;
            if (Sides().Count(s => s.Any(Alive)) <= 1) Finish();
        }
    }

    bool Alive(int i) => World.Fighters[i].Lives != 0;

    /// Fighters grouped by side: a team, or one fighter each.
    public List<int[]> Sides() => Enumerable.Range(0, Entrants.Length).GroupBy(i => Rules.Teams ? Entrants[i].Team : 100 + i).Select(g => g.ToArray()).ToList();

    void Count()
    {
        for (int i = 0; i < Tallies.Length; i++)
        {
            var f = World.Fighters[i];
            Tallies[i].Lives = f.Lives;
            if (Alive(i)) Tallies[i].Survived++;
            if (combo[i] > 0 && f.State is not (State.Hitstun or State.Held or State.Stunned or State.Tripped) && f.Hitstop == 0) combo[i] = 0;
        }
        foreach (var e in World.Events)
        {
            if (e.Fighter < 0 || e.Fighter >= Tallies.Length) continue;
            var mine = Tallies[e.Fighter];
            switch (e.Type)
            {
                case Ev.MoveStart: mine.Moves++; Add(mine.Used, e.Text); break;
                case Ev.Hit when e.Other >= 0:
                    var by = Tallies[e.Other];
                    mine.Taken += e.Value;
                    lastHit[e.Fighter] = e.Text;
                    if (e.Other == e.Fighter) break;
                    by.Dealt += e.Value; by.Landed++; Add(by.Hits, e.Text);
                    by.DamageBy[e.Text] = by.DamageBy.GetValueOrDefault(e.Text) + e.Value;
                    combo[e.Fighter] = comboOwner[e.Fighter] == e.Other ? combo[e.Fighter] + 1 : 1;
                    comboDamage[e.Fighter] = combo[e.Fighter] == 1 ? e.Value : comboDamage[e.Fighter] + e.Value;
                    by.BigCombo = Math.Max(by.BigCombo, comboDamage[e.Fighter]);
                    comboOwner[e.Fighter] = e.Other;
                    by.BestCombo = Math.Max(by.BestCombo, combo[e.Fighter]);
                    break;
                case Ev.Ko:
                    mine.Falls++;
                    if (e.Other >= 0 && e.Other != e.Fighter) { Tallies[e.Other].Kos++; Tallies[e.Other].KoOf[e.Fighter]++; Add(Tallies[e.Other].KoBy, lastHit[e.Fighter] ?? ""); }
                    else mine.SelfKos++;
                    break;
            }
        }
    }

    static void Add(Dictionary<string, int> d, string k) => d[k] = d.GetValueOrDefault(k) + 1;

    /// Bigger is better. Timed: KOs. Stock: lives left, then the least damage.
    (float, float) Score(int[] side) => Rules.Timed
        ? (side.Sum(i => Tallies[i].Kos), 0)
        : (side.Sum(i => Math.Max(0, World.Fighters[i].Lives)), -MathF.Round(side.Where(Alive).Sum(i => World.Fighters[i].Damage)));

    void TimeUp()
    {
        var ranked = Sides().OrderByDescending(Score).ToList();
        var tied = ranked.Where(s => Score(s).Equals(Score(ranked[0]))).ToList();
        if (tied.Count == 1) { Finish(); return; }
        // An exact tie: everyone level at the top gets one life, already hurt so it ends quickly
        standings = ranked.Skip(tied.Count).ToList();
        foreach (var f in World.Fighters)
        {
            bool in_ = tied.Any(s => s.Contains(f.Id));
            f.Release();
            if (in_) { f.Lives = 1; World.Restart(f); f.Damage = 100; }
            else { f.Lives = 0; f.Set(State.Out); }
        }
        World.Entities.Clear(); World.Drops.Clear();
        Phase = Phase.Decider; Frame = 0;
    }

    List<int[]>? standings;      // sides already placed when a decider starts

    void Finish()
    {
        var sides = Sides();
        List<int[]> ranked;
        if (standings != null || !Rules.Timed && TimeLeft > 0)
            ranked = sides.Where(s => standings == null || !standings.Contains(s, new SideEq()))
                .OrderByDescending(s => s.Any(Alive)).ThenByDescending(s => s.Max(i => Tallies[i].Survived)).ToList();
        else ranked = sides.OrderByDescending(Score).ToList();
        if (standings != null) ranked.AddRange(standings);
        for (int p = 0; p < ranked.Count; p++) foreach (int i in ranked[p]) Tallies[i].Place = p + 1;
        // Equal scores further down share a place
        if (standings == null && Rules.Timed)
            for (int p = 1; p < ranked.Count; p++) if (Score(ranked[p]).Equals(Score(ranked[p - 1]))) foreach (int i in ranked[p]) Tallies[i].Place = Tallies[ranked[p - 1][0]].Place;
        Winner = Rules.Teams ? $"Team {Entrants[ranked[0][0]].Team + 1}" : Entrants[ranked[0][0]].Name;
        Phase = Phase.Over; Frame = 0;
    }

    sealed class SideEq : IEqualityComparer<int[]>
    {
        public bool Equals(int[]? a, int[]? b) => a![0] == b![0];
        public int GetHashCode(int[] a) => a[0];
    }
}
