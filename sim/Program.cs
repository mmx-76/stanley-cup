// Plays thousands of computer-against-computer matches without opening the game.
//   dotnet run --project sim -c Release -- check             every fighter on every stage, in twos and fours: does each match finish?
//   dotnet run --project sim -c Release -- balance 1000      that many matches for each of the 66 pairings, then a report
//   dotnet run --project sim -c Release -- tune 10 300       ten rounds of small stat changes, 300 matches a pairing each
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using StanleyCup.Core;

CultureInfo.DefaultThreadCurrentCulture = CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
Process.GetCurrentProcess().PriorityClass = ProcessPriorityClass.BelowNormal;   // stay out of the way of anything else
var data = GameData.Load("data");
string[] ids = data.Fighters.Keys.Order().ToArray();
string[] stages = ["snowy_mountain", "village_fete", "night_dockyard"];
int threads = Math.Max(1, Environment.ProcessorCount * 6 / 10);
var clock = Stopwatch.StartNew();
int Arg(int i, int d) => args.Length > i && int.TryParse(args[i], out int v) ? v : d;

return (args.Length > 0 ? args[0] : "balance") switch { "check" => CheckAll(), "tune" => Tune(Arg(1, 8), Arg(2, 300)), _ => Balance(Arg(1, 1000)) };

Match Play(string stage, string[] who, int seed, int level = 9, MatchRules? rules = null)
{
    var m = new Match(data, rules ?? new MatchRules(), stage, "balanced", who.Select((f, i) => new Entrant { Fighter = f, Name = $"{i}", Team = i % 2, Cpu = level }).ToArray(), seed);
    while (!m.Done && m.Phase != Phase.Over) m.Step([]);
    return m;
}

int CheckAll()
{
    var bad = new ConcurrentBag<string>(); var length = new ConcurrentBag<double>(); int timeUps = 0, falls = 0, own = 0;
    var jobs = new List<(string st, string[] who, int seed, int level, MatchRules r)>();
    int s = 1;
    foreach (var st in stages.Append("practice_yard"))
        for (int a = 0; a < 12; a++)
            for (int k = 0; k < 12; k++)
            {
                jobs.Add((st, [ids[a], ids[(a + k) % 12]], s++, 1 + s % 9, new() { Timed = k == 5, Minutes = k == 5 ? 3 : 8 }));
                if (k % 3 == 0) jobs.Add((st, [ids[a], ids[(a + k + 1) % 12], ids[(a + 5) % 12], ids[(a + 8) % 12]], s++, 1 + s % 9, new() { Teams = k == 3, TeamDamage = k == 3, Items = k == 6, Hazards = k >= 6 }));
            }
    Parallel.ForEach(jobs, new() { MaxDegreeOfParallelism = threads }, j =>
    {
        string name = $"{j.st}: {string.Join(" v ", j.who)}, level {j.level}, seed {j.seed}";
        try
        {
            var m = Play(j.st, j.who, j.seed, j.level, j.r);
            if (m.Phase != Phase.Over) bad.Add(name + " did not finish");
            if (!j.r.Timed) { length.Add((8 * 3600 - m.TimeLeft) / 3600.0); if (m.TimeLeft <= 0) Interlocked.Increment(ref timeUps); }
            Interlocked.Add(ref falls, m.Tallies.Sum(t => t.Falls)); Interlocked.Add(ref own, m.Tallies.Sum(t => t.SelfKos));
        }
        catch (Exception e) { bad.Add(name + ": " + e.ToString().Split('\n')[0] + e.StackTrace?.Split('\n')[0]); }
    });
    var l = length.Order().ToArray();
    Console.WriteLine($"{jobs.Count} matches: {jobs.Count - bad.Count} finished, {timeUps} of them on the clock. Typical length {l[l.Length / 2]:0.0} minutes, longest {l[^1]:0.0}. {100.0 * own / falls:0}% of lives lost without being hit off. {clock.Elapsed.TotalSeconds:0} s");
    foreach (var b in bad.Take(10)) Console.WriteLine("FAIL  " + b);
    return bad.IsEmpty ? 0 : 1;
}

Results Run(int each)
{
    var all = new ConcurrentBag<Results>();
    var jobs = new List<(int a, int b, int n)>();
    for (int a = 0; a < 12; a++) for (int b = a + 1; b < 12; b++) for (int n = 0; n < each; n += 20) jobs.Add((a, b, n));
    // Shuffled so that the work spreads evenly
    var order = new Random(1); jobs = [.. jobs.OrderBy(_ => order.Next())];
    Parallel.ForEach(jobs, new() { MaxDegreeOfParallelism = threads }, () => new Results(), (j, _, r) =>
    {
        for (int k = 0; k < 20 && j.n + k < each; k++)
        {
            int n = j.n + k; bool swap = (n / 3) % 2 == 1; int a = swap ? j.b : j.a, b = swap ? j.a : j.b;
            var m = Play(stages[n % 3], [ids[a], ids[b]], j.a * 1000003 + j.b * 10007 + n);
            r.Add(m, a, b, n % 3);
        }
        return r;
    }, r => all.Add(r));
    var sum = new Results(); foreach (var r in all) sum.Merge(r); return sum;
}

int Balance(int each)
{
    var r = Run(each);
    var text = new StringBuilder();
    void W(string s) => text.AppendLine(s);
    double Rate(int a, int b) => 100.0 * r.Wins[a, b] / Math.Max(1, r.Wins[a, b] + r.Wins[b, a]);
    var pairs = (from a in Enumerable.Range(0, 12) from b in Enumerable.Range(a + 1, 11 - a) select (a, b, rate: Rate(a, b))).ToList();
    var miss = pairs.Where(p => p.rate is < 45 or > 55).OrderByDescending(p => Math.Abs(p.rate - 50)).ToList();
    string N(int i) => data.Fighters[ids[i]].Name;
    W("# Balance report"); W("");
    W($"{each:N0} matches for each of the 66 pairings ({each * 66:N0} in all), level 9 computer players, Stock with 3 lives, spread evenly over the three stages, sides swapped, items and hazards off. Made by `scripts\\balance.ps1`."); W("");
    W($"**{66 - miss.Count} of 66 pairings are inside 45 to 55%.** With this many matches a rate is accurate to about ±{98 / Math.Sqrt(each):0.0} points."); W("");
    W("Computer players show whether the numbers are fair for *them*. They space, combo and recover less cleverly than people, so friends may find different favourites."); W("");
    W("## Overall"); W(""); W("| Fighter | Class | Wins | Best against | Hardest against | Weight | Speed | Damage |"); W("|---|---|---|---|---|---|---|---|");
    foreach (int a in Enumerable.Range(0, 12).OrderByDescending(a => Enumerable.Range(0, 12).Where(b => b != a).Average(b => Rate(a, b))))
    {
        var o = Enumerable.Range(0, 12).Where(b => b != a).OrderByDescending(b => Rate(a, b)).ToArray(); var f = data.Fighters[ids[a]];
        W($"| {f.Name} | {f.Class} | {o.Average(b => Rate(a, b)):0.0}% | {N(o[0])} {Rate(a, o[0]):0}% | {N(o[^1])} {Rate(a, o[^1]):0}% | {f.Weight:0.#} | {f.Speed:0.#} | {f.Damage:0.#} |");
    }
    W(""); W("## Every pairing"); W(""); W("The row's win rate against the column."); W(""); W("| | " + string.Join(" | ", ids.Select((_, i) => N(i))) + " |"); W("|---|" + string.Concat(Enumerable.Repeat("---|", 12)));
    for (int a = 0; a < 12; a++) W($"| **{N(a)}** | " + string.Join(" | ", Enumerable.Range(0, 12).Select(b => a == b ? "" : Rate(a, b) is < 45 or > 55 ? $"**{Rate(a, b):0}**" : $"{Rate(a, b):0}")) + " |");
    W(""); W("## Pairings outside the target"); W("");
    if (miss.Count == 0) W("None.");
    foreach (var (a, b, rate) in miss) W($"- {(rate > 50 ? $"{N(a)} beats {N(b)}" : $"{N(b)} beats {N(a)}")} {Math.Max(rate, 100 - rate):0.0}% of the time. {Why(r, rate > 50 ? a : b, rate > 50 ? b : a)}");
    W(""); W("## Moves"); W("");
    int flagged = 0;
    for (int a = 0; a < 12; a++)
    {
        var f = data.Fighters[ids[a]]; var use = r.Used[a]; double total = use.Values.Sum(), dmg = r.Damage[a].Values.Sum(), kos = r.Kos[a].Values.Sum();
        foreach (var id in f.Moves.Where(m => !m.Value.Hidden).Select(m => m.Key))
            if (use.GetValueOrDefault(id) < r.Matches[a] * 0.02) { W($"- **Hardly used:** {f.Name}, {f.Moves[id].Name} ({id}): once in {(use.GetValueOrDefault(id) == 0 ? "no matches" : $"{r.Matches[a] / (double)use[id]:0} matches")}"); flagged++; }
        foreach (var (id, v) in r.Damage[a]) if (v / dmg > 0.30) { W($"- **Dominant:** {f.Name}, {Screen(f, id)} does {100 * v / dmg:0}% of all their damage"); flagged++; }
        foreach (var (id, v) in r.Kos[a]) if (v / kos > 0.45) { W($"- **Dominant:** {f.Name}, {Screen(f, id)} takes {100 * v / kos:0}% of their KOs"); flagged++; }
    }
    if (flagged == 0) W("No move is unused (under 2% of matches) and none dominates (over 30% of a fighter's damage or 45% of their KOs).");
    W(""); W("## Combos"); W(""); W("Hits landed in a row without the target getting a chance to act. An infinite would show up as a very long chain."); W(""); W("| Fighter | Longest seen | Matches with 8 or more | Most damage in one combo |"); W("|---|---|---|---|");
    for (int a = 0; a < 12; a++) W($"| {N(a)} | {r.Longest[a]} hits | {100.0 * r.LongOnes[a] / r.Matches[a]:0.0}% | {r.BigCombo[a]:0}% |");
    W(""); W("## Matches"); W(""); double mins = r.Frames / 3600.0 / r.Games;
    W($"Average length {mins:0.0} minutes. {100.0 * r.TimeUps / r.Games:0.00}% went to the clock. {100.0 * r.Own / Math.Max(1, r.Falls):0.0}% of lives were lost without being hit off."); W(""); W("Win rate by stage, for whoever strays furthest from their usual:"); W("");
    for (int a = 0; a < 12; a++) for (int s = 0; s < 3; s++) { double at = 100.0 * r.StageWins[a, s] / r.StageGames[a, s], us = 100.0 * Enumerable.Range(0, 3).Sum(x => r.StageWins[a, x]) / Enumerable.Range(0, 3).Sum(x => r.StageGames[a, x]); if (Math.Abs(at - us) > 4) W($"- {N(a)} on {data.Stages[stages[s]].Name}: {at:0}% (usually {us:0}%)"); }
    Directory.CreateDirectory("docs"); File.WriteAllText(args.Contains("dry") ? Path.Combine(Path.GetTempPath(), "stanley-balance.md") : "docs/BALANCE.md", text.ToString());
    Console.WriteLine(text); Console.WriteLine($"{r.Games:N0} matches, {r.Frames / 1e6:0} million frames in {clock.Elapsed.TotalSeconds:0} s");
    return 0;
}

static string Screen(FighterDef f, string id) => f.Moves.TryGetValue(id, out var m) ? m.Name : f.Moves.Values.FirstOrDefault(x => x.Spawn == id)?.Name ?? id;

string Why(Results r, int win, int lose)
{
    var top = r.PairDamage[win, lose].OrderByDescending(x => x.Value).Take(2).Select(x => $"{Screen(data.Fighters[ids[win]], x.Key)} ({100 * x.Value / r.PairDamage[win, lose].Values.Sum():0}% of the damage)");
    return $"Most of it comes from {string.Join(" and ", top)}.";
}

// Nudges weight, speed and damage, staying within 10% of where each fighter started (data/balance.json keeps the starting numbers).
int Tune(int rounds, int each)
{
    string file = "data/balance.json"; Dictionary<string, float[]> start;
    if (File.Exists(file)) start = JsonSerializer.Deserialize<Dictionary<string, float[]>>(File.ReadAllText(file))!;
    else { start = ids.ToDictionary(i => i, i => new[] { data.Fighters[i].Weight, data.Fighters[i].Speed, data.Fighters[i].Damage }); File.WriteAllText(file, JsonSerializer.Serialize(start, new JsonSerializerOptions { WriteIndented = true })); }
    var best = (score: double.MaxValue, stats: Snap());
    for (int round = 1; round <= rounds; round++)
    {
        var r = Run(each); double Rate(int a, int b) => 100.0 * r.Wins[a, b] / Math.Max(1, r.Wins[a, b] + r.Wins[b, a]);
        double score = 0; int inside = 0; for (int a = 0; a < 12; a++) for (int b = a + 1; b < 12; b++) { double d = Math.Abs(Rate(a, b) - 50); score += Math.Max(0, d - 3) * Math.Max(0, d - 3); if (d <= 5) inside++; }
        var mean = Enumerable.Range(0, 12).Select(a => Enumerable.Range(0, 12).Where(b => b != a).Average(b => Rate(a, b))).ToArray();
        Console.WriteLine($"round {round}: {inside}/66 inside, score {score:0}   " + string.Join("  ", ids.Select((id, i) => $"{id[..Math.Min(4, id.Length)]} {mean[i]:0}")) + $"   {clock.Elapsed.TotalSeconds:0} s");
        if (score < best.score) best = (score, Snap());
        float step = 1f - 0.6f * round / rounds;
        for (int i = 0; i < 12; i++)
        {
            var f = data.Fighters[ids[i]]; var s = start[ids[i]]; float k = (float)Math.Clamp((50 - mean[i]) / 100, -0.12, 0.12) * step;
            f.Damage = Math.Clamp(f.Damage * (1 + k * 0.35f), s[2] * 0.9f, s[2] * 1.1f); f.Weight = Math.Clamp(f.Weight * (1 + k * 0.35f), s[0] * 0.9f, s[0] * 1.1f); f.Speed = Math.Clamp(f.Speed * (1 + k * 0.2f), s[1] * 0.9f, s[1] * 1.1f);
        }
    }
    foreach (var (id, s) in best.stats)
    {
        string path = $"data/fighters/{id}.json", t = File.ReadAllText(path);
        foreach (var (k, v) in new[] { ("weight", s[0]), ("speed", s[1]), ("damage", s[2]) }) { var rx = new System.Text.RegularExpressions.Regex($"\"{k}\":\\s*[\\d.]+"); t = rx.Replace(t, $"\"{k}\": {v:0.#}", 1); }
        File.WriteAllText(path, t);
    }
    Console.WriteLine($"Saved the best round (score {best.score:0}).");
    return 0;
    Dictionary<string, float[]> Snap() => ids.ToDictionary(i => i, i => new[] { data.Fighters[i].Weight, data.Fighters[i].Speed, data.Fighters[i].Damage });
}

sealed class Results
{
    public readonly int[,] Wins = new int[12, 12], StageWins = new int[12, 3], StageGames = new int[12, 3];
    public readonly Dictionary<string, double>[] Used = New(), Damage = New(), Kos = New();
    public readonly Dictionary<string, double>[,] PairDamage = new Dictionary<string, double>[12, 12];
    public readonly int[] Matches = new int[12], Longest = new int[12], LongOnes = new int[12]; public readonly float[] BigCombo = new float[12];
    public long Frames; public int Games, TimeUps, Falls, Own;
    static Dictionary<string, double>[] New() => Enumerable.Range(0, 12).Select(_ => new Dictionary<string, double>()).ToArray();
    public Results() { for (int a = 0; a < 12; a++) for (int b = 0; b < 12; b++) PairDamage[a, b] = []; }

    public void Add(Match m, int a, int b, int stage)
    {
        int[] who = [a, b]; int w = m.Tallies[0].Place == 1 ? 0 : 1; Wins[who[w], who[1 - w]]++; Games++; Frames += m.World.Tick; if (m.TimeLeft <= 0) TimeUps++;
        for (int i = 0; i < 2; i++)
        {
            int f = who[i]; var t = m.Tallies[i]; Matches[f]++; StageGames[f, stage]++; if (i == w) StageWins[f, stage]++;
            foreach (var (k, v) in t.Used) Sum(Used[f], k, v); foreach (var (k, v) in t.DamageBy) { Sum(Damage[f], k, v); Sum(PairDamage[f, who[1 - i]], k, v); } foreach (var (k, v) in t.KoBy) Sum(Kos[f], k, v);
            Longest[f] = Math.Max(Longest[f], t.BestCombo); if (t.BestCombo >= 8) LongOnes[f]++; BigCombo[f] = Math.Max(BigCombo[f], t.BigCombo); Falls += t.Falls; Own += t.SelfKos;
        }
    }

    static void Sum(Dictionary<string, double> d, string k, double v) => d[k] = d.GetValueOrDefault(k) + v;

    public void Merge(Results o)
    {
        for (int a = 0; a < 12; a++)
        {
            for (int b = 0; b < 12; b++) { Wins[a, b] += o.Wins[a, b]; foreach (var (k, v) in o.PairDamage[a, b]) Sum(PairDamage[a, b], k, v); }
            for (int s = 0; s < 3; s++) { StageWins[a, s] += o.StageWins[a, s]; StageGames[a, s] += o.StageGames[a, s]; }
            foreach (var (k, v) in o.Used[a]) Sum(Used[a], k, v); foreach (var (k, v) in o.Damage[a]) Sum(Damage[a], k, v); foreach (var (k, v) in o.Kos[a]) Sum(Kos[a], k, v);
            Matches[a] += o.Matches[a]; Longest[a] = Math.Max(Longest[a], o.Longest[a]); LongOnes[a] += o.LongOnes[a]; BigCombo[a] = Math.Max(BigCombo[a], o.BigCombo[a]);
        }
        Frames += o.Frames; Games += o.Games; TimeUps += o.TimeUps; Falls += o.Falls; Own += o.Own;
    }
}
