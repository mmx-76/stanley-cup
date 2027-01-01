// Plays thousands of computer-against-computer matches without opening the game.
//   dotnet run --project sim -c Release -- check             every fighter on every stage, in twos and fours: does each match finish?
//   dotnet run --project sim -c Release -- balance 1000      that many matches for each of the pairings, then a report
//   dotnet run --project sim -c Release -- polish 8 900      after tune: plays the real numbers, corrects, and keeps the best set found
//   dotnet run --project sim -c Release -- tune 10 300       small stat changes: ten rounds, 300 matches a pairing each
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
string[] stages = ["snowy_mountain", "village_fete", "night_dockyard", "sky_ruins"];
int threads = int.TryParse(Environment.GetEnvironmentVariable("SIM_THREADS"), out int few) && few > 0 ? few : Math.Max(1, Environment.ProcessorCount * 6 / 10);
var clock = Stopwatch.StartNew();
int Arg(int i, int d) => args.Length > i && int.TryParse(args[i], out int v) ? v : d;

return (args.Length > 0 ? args[0] : "balance") switch { "check" => CheckAll(), "tune" => Tune(Arg(1, 8), Arg(2, 300)), "polish" => Polish(Arg(1, 8), Arg(2, 900)), _ => Balance(Arg(1, 1000)) };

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
        for (int a = 0; a < Lot.All; a++)
            for (int k = 0; k < Lot.All; k++)
            {
                jobs.Add((st, [ids[a], ids[(a + k) % Lot.All]], s++, 1 + s % 9, new() { Timed = k == 5, Minutes = k == 5 ? 3 : 8 }));
                if (k % 3 == 0) jobs.Add((data.Stages.ContainsKey(st + "_big") ? st + "_big" : st, [ids[a], ids[(a + k + 1) % Lot.All], ids[(a + 5) % Lot.All], ids[(a + 8) % Lot.All]], s++, 1 + s % 9, new() { Teams = k == 3, TeamDamage = k == 3, Items = k == 6, Hazards = k >= 6 }));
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
    for (int a = 0; a < Lot.All; a++) for (int b = a + 1; b < Lot.All; b++) for (int n = 0; n < each; n += 20) jobs.Add((a, b, n));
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
    var pairs = (from a in Enumerable.Range(0, Lot.All) from b in Enumerable.Range(a + 1, Lot.All - 1 - a) select (a, b, rate: Rate(a, b))).ToList();
    var miss = pairs.Where(p => p.rate is < 45 or > 55).OrderByDescending(p => Math.Abs(p.rate - 50)).ToList();
    string N(int i) => data.Fighters[ids[i]].Name;
    W("# Balance report"); W("");
    W($"{each:N0} matches for each of the {Lot.Pairs} pairings ({each * Lot.Pairs:N0} in all), level 9 computer players, Stock with 3 lives, spread evenly over the three stages, sides swapped, items and hazards off. Made by `scripts\\balance.ps1`."); W("");
    W($"**{Lot.Pairs - miss.Count} of {Lot.Pairs} pairings are inside 45 to 55%.** With this many matches a rate is accurate to about ±{98 / Math.Sqrt(each):0.0} points."); W("");
    W("Computer players show whether the numbers are fair for *them*. They space, combo and recover less cleverly than people, so friends may find different favourites."); W("");
    W("## Overall"); W(""); W("| Fighter | Class | Wins | Best against | Hardest against | Weight | Speed | Damage |"); W("|---|---|---|---|---|---|---|---|");
    foreach (int a in Enumerable.Range(0, Lot.All).OrderByDescending(a => Enumerable.Range(0, Lot.All).Where(b => b != a).Average(b => Rate(a, b))))
    {
        var o = Enumerable.Range(0, Lot.All).Where(b => b != a).OrderByDescending(b => Rate(a, b)).ToArray(); var f = data.Fighters[ids[a]];
        W($"| {f.Name} | {f.Class} | {o.Average(b => Rate(a, b)):0.0}% | {N(o[0])} {Rate(a, o[0]):0}% | {N(o[^1])} {Rate(a, o[^1]):0}% | {f.Weight:0.#} | {f.Speed:0.#} | {f.Damage:0.#} |");
    }
    W(""); W("## Every pairing"); W(""); W("The row's win rate against the column."); W(""); W("| | " + string.Join(" | ", ids.Select((_, i) => N(i))) + " |"); W("|---|" + string.Concat(Enumerable.Repeat("---|", Lot.All)));
    for (int a = 0; a < Lot.All; a++) W($"| **{N(a)}** | " + string.Join(" | ", Enumerable.Range(0, Lot.All).Select(b => a == b ? "" : Rate(a, b) is < 45 or > 55 ? $"**{Rate(a, b):0}**" : $"{Rate(a, b):0}")) + " |");
    W(""); W("## Pairings outside the target"); W("");
    if (miss.Count == 0) W("None.");
    foreach (var (a, b, rate) in miss) W($"- {(rate > 50 ? $"{N(a)} beats {N(b)}" : $"{N(b)} beats {N(a)}")} {Math.Max(rate, 100 - rate):0.0}% of the time. {Why(r, rate > 50 ? a : b, rate > 50 ? b : a)}");
    W(""); W("## Moves"); W("");
    int flagged = 0;
    for (int a = 0; a < Lot.All; a++)
    {
        var f = data.Fighters[ids[a]]; var use = r.Used[a]; double total = use.Values.Sum(), dmg = r.Damage[a].Values.Sum(), kos = r.Kos[a].Values.Sum();
        foreach (var id in f.Moves.Where(m => !m.Value.Hidden).Select(m => m.Key))
            if (use.GetValueOrDefault(id) < r.Matches[a] * 0.02) { W($"- **Hardly used:** {f.Name}, {f.Moves[id].Name} ({id}): once in {(use.GetValueOrDefault(id) == 0 ? "no matches" : $"{r.Matches[a] / (double)use[id]:0} matches")}"); flagged++; }
        foreach (var (id, v) in r.Damage[a]) if (v / dmg > 0.30) { W($"- **Dominant:** {f.Name}, {Screen(f, id)} does {100 * v / dmg:0}% of all their damage"); flagged++; }
        foreach (var (id, v) in r.Kos[a]) if (v / kos > 0.45) { W($"- **Dominant:** {f.Name}, {Screen(f, id)} takes {100 * v / kos:0}% of their KOs"); flagged++; }
    }
    if (flagged == 0) W("No move is unused (under 2% of matches) and none dominates (over 30% of a fighter's damage or 45% of their KOs).");
    W(""); W("## Combos"); W(""); W("Hits landed in a row without the target getting a chance to act. An infinite would show up as a very long chain."); W(""); W("| Fighter | Longest seen | Matches with 8 or more | Most damage in one combo |"); W("|---|---|---|---|");
    for (int a = 0; a < Lot.All; a++) W($"| {N(a)} | {r.Longest[a]} hits | {100.0 * r.LongOnes[a] / r.Matches[a]:0.0}% | {r.BigCombo[a]:0}% |");
    W(""); W("## Matches"); W(""); double mins = r.Frames / 3600.0 / r.Games;
    W($"Average length {mins:0.0} minutes. {100.0 * r.TimeUps / r.Games:0.00}% went to the clock. {100.0 * r.Own / Math.Max(1, r.Falls):0.0}% of lives were lost without being hit off."); W(""); W("Win rate by stage, for whoever strays furthest from their usual:"); W("");
    for (int a = 0; a < Lot.All; a++) for (int s = 0; s < 3; s++) { double at = 100.0 * r.StageWins[a, s] / r.StageGames[a, s], us = 100.0 * Enumerable.Range(0, 3).Sum(x => r.StageWins[a, x]) / Enumerable.Range(0, 3).Sum(x => r.StageGames[a, x]); if (Math.Abs(at - us) > 4) W($"- {N(a)} on {data.Stages[stages[s]].Name}: {at:0}% (usually {us:0}%)"); }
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

// Learns how each kind of small change affects each pairing by playing matches with random changes, then picks the changes that bring
// the pairings closest to even. Weight, speed and damage stay within 10% of the starting numbers kept in sim/start.
void KnowProjectiles(FighterDef[] all) { foreach (var f in all) foreach (var m in f.Moves.Values) if (m.Spawn != null) Knobs.Owner[m.Spawn] = m.Id switch { "special_side" => 10, "special_up" => 11, "special_down" or "special_down_land" => 12, _ => 9 }; }

int Tune(int rounds, int each)
{
    if (!Directory.Exists("sim/start")) { Directory.CreateDirectory("sim/start"); foreach (var id in ids) File.Copy($"data/fighters/{id}.json", $"sim/start/{id}.json"); }
    var start = ids.Select(id => GameData.Read<FighterDef>($"sim/start/{id}.json")).ToArray(); foreach (var f in start) foreach (var (id, m) in f.Moves) m.Id = id; KnowProjectiles(start);
    const int K = Knobs.Count; string saved = "sim/knobs.json"; var named = args.FirstOrDefault(a => a.StartsWith("new="))?[4..].Split(',') ?? []; var fresh = ids.Select(id => named.Contains(id)).ToArray(); bool some = named.Length > 0;
    var x = File.Exists(saved) && !args.Contains("fresh") ? JsonSerializer.Deserialize<double[][]>(File.ReadAllText(saved))! : ids.Select(_ => new double[K]).ToArray();
    if (some && x.Length == Lot.All - named.Length) { int at = 0; x = fresh.Select(f => f ? new double[K] : x[at++]).ToArray(); }     // somebody new starts in the middle
    for (int round = 1; round <= rounds; round++)
    {
        bool fine = args.Contains("fine"); double spread = args.Contains("slopes") ? 0.5 : fine ? 0.22 : round < rounds ? 0.45 : 0.3;
        var fit = new double[Lot.All, Lot.All][]; int[,] won = new int[Lot.All, Lot.All];
        var samples = new List<(double[] z, bool won)>[Lot.All, Lot.All]; for (int a = 0; a < Lot.All; a++) for (int b = a + 1; b < Lot.All; b++) samples[a, b] = [];
        var jobs = new List<(int a, int b, int n)>(); for (int a = 0; a < Lot.All; a++) for (int b = a + 1; b < Lot.All; b++) if (!some || fresh[a] || fresh[b]) for (int n = 0; n < each; n += 6) jobs.Add((a, b, n));
        var order = new Random(round); jobs = [.. jobs.OrderBy(_ => order.Next())];
        Parallel.ForEach(jobs, new() { MaxDegreeOfParallelism = threads }, j =>
        {
            // Six matches with the same random change: every stage from both sides
            var rng = new Random(HashCode.Combine(j.a, j.b, j.n, round)); var z = new double[2 * K]; var two = new FighterDef[2];
            for (int s = 0; s < 2; s++)
            {
                int f = s == 0 ? j.a : j.b; var k = (double[])x[f].Clone();
                for (int i = 0; i < K; i++) { k[i] = Math.Clamp(k[i] + (rng.NextDouble() * 2 - 1) * spread, -1, 1); z[s * K + i] = k[i] - x[f][i]; }
                two[s] = Knobs.Apply(start[f], k);
            }
            var d = new GameData { Rules = data.Rules, Feels = data.Feels, Stages = data.Stages, Fighters = new() { ["a"] = two[0], ["b"] = two[1] } };
            for (int q = 0; q < 6; q++)
            {
                string[] who = q % 2 == 0 ? ["a", "b"] : ["b", "a"];
                var m = new Match(d, new MatchRules(), stages[q / 2], "balanced", who.Select(f => new Entrant { Fighter = f, Cpu = 9 }).ToArray(), rng.Next()); while (m.Phase != Phase.Over) m.Step([]);
                bool w = m.Tallies[q % 2].Place == 1; lock (samples[j.a, j.b]) samples[j.a, j.b].Add((z, w));
            }
        });
        Parallel.For(0, Lot.All * Lot.All, ab => { int a = ab / Lot.All, b = ab % Lot.All; if (a < b && samples[a, b].Count > 0) fit[a, b] = Knobs.Fit(samples[a, b], 2 * K); });
        if (some)
        {
            var old = JsonSerializer.Deserialize<double[][]>(File.ReadAllText("sim/slopes.json"))!; int at = 0; bool grown = old.Length == Lot.Pairs; if (!grown && old.Length != (Lot.All - fresh.Count(f => f)) * (Lot.All - fresh.Count(f => f) - 1) / 2) throw new InvalidDataException("sim/slopes.json is for some other number of fighters");
            for (int a = 0; a < Lot.All; a++) for (int b = a + 1; b < Lot.All; b++) if (!fresh[a] && !fresh[b]) fit[a, b] = [.. old[at++], 0]; else if (grown) at++;
        }
        double Rate(double l) => 100 / (1 + Math.Exp(-l));
        var now = (from a in Enumerable.Range(0, Lot.All) from b in Enumerable.Range(a + 1, Lot.All - 1 - a) select Rate(fit[a, b][2 * K])).ToArray();
        // Choose the next centre: squared distance from even, plus a small preference for changing little
        var y = x.Select(r => (double[])r.Clone()).ToArray(); double trust = fine ? 0.25 : 0.55; double expect = 0;
        for (int it = 0; it < 4000; it++)
        {
            var g = y.Select(r => r.Select(v => 0.03 * v).ToArray()).ToArray(); expect = 0;
            for (int a = 0; a < Lot.All; a++) for (int b = a + 1; b < Lot.All; b++)
            {
                var w = fit[a, b]; double l = w[2 * K]; for (int i = 0; i < K; i++) l += w[i] * (y[a][i] - x[a][i]) + w[K + i] * (y[b][i] - x[b][i]);
                expect += l * l; double pull = l + Math.Sign(l) * 2 * Math.Max(0, Math.Abs(l) - 0.15); for (int i = 0; i < K; i++) { g[a][i] += pull * w[i]; g[b][i] += pull * w[K + i]; }
            }
            for (int a = 0; a < Lot.All; a++) for (int i = 0; i < K; i++) y[a][i] = Math.Clamp(y[a][i] - 0.02 * g[a][i], Math.Max(-1, x[a][i] - trust), Math.Min(1, x[a][i] + trust));
        }
        Console.WriteLine($"round {round}: {now.Count(r => r is >= 45 and <= 55)}/{Lot.Pairs} inside before this change, furthest {now.Max(r => Math.Abs(r - 50)):0} points out; expected spread afterwards {Rate(Math.Sqrt(expect / Lot.Pairs)) - 50:0.0} points. {clock.Elapsed.TotalSeconds:0} s");
        File.WriteAllText("sim/slopes.json", JsonSerializer.Serialize(from a in Enumerable.Range(0, Lot.All) from b in Enumerable.Range(a + 1, Lot.All - 1 - a) select fit[a, b][..(2 * K)]));
        if (args.Contains("slopes")) return 0;     // only wanted to know what each change does
        x = y; File.WriteAllText(saved, JsonSerializer.Serialize(x));
    }
    for (int a = 0; a < Lot.All; a++) { File.WriteAllText($"data/fighters/{ids[a]}.json", Knobs.Bake(File.ReadAllText($"sim/start/{ids[a]}.json"), start[a], x[a])); Console.WriteLine($"{ids[a],-12} " + string.Join("  ", Knobs.Names.Select((n, i) => $"{n} {100 * x[a][i] * Knobs.Size[i]:+0;-0;0}%"))); }
    return 0;
}

/// Plays the exact numbers, works out a small correction from what each change is known to do, and tries again. The best set wins.
int Polish(int rounds, int each)
{
    var start = ids.Select(id => GameData.Read<FighterDef>($"sim/start/{id}.json")).ToArray(); foreach (var f in start) foreach (var (id, m) in f.Moves) m.Id = id; KnowProjectiles(start); const int K = Knobs.Count, D = Lot.All * K;
    var pairs = (from a in Enumerable.Range(0, Lot.All) from b in Enumerable.Range(a + 1, Lot.All - 1 - a) select (a, b)).ToArray(); int P = pairs.Length;
    var x = JsonSerializer.Deserialize<double[][]>(File.ReadAllText("sim/knobs.json"))!.SelectMany(r => r).ToArray();
    var slopes = JsonSerializer.Deserialize<double[][]>(File.ReadAllText("sim/slopes.json"))!; var W = new double[P, D];
    for (int p = 0; p < P; p++) for (int i = 0; i < K; i++) { W[p, pairs[p].a * K + i] = slopes[p][i]; W[p, pairs[p].b * K + i] = slopes[p][K + i]; }
    double[] Measure(double[] at, int round)
    {
        var d = new GameData { Rules = data.Rules, Feels = data.Feels, Stages = data.Stages, Fighters = Enumerable.Range(0, Lot.All).ToDictionary(f => ids[f], f => Knobs.Apply(start[f], at[(f * K)..(f * K + K)])) };
        var wins = new int[P]; int n = each / 6 * 6;
        Parallel.For(0, P * n, new() { MaxDegreeOfParallelism = threads }, j =>
        {
            int p = j / n, q = j % 6; var (a, b) = pairs[p]; string[] who = q % 2 == 0 ? [ids[a], ids[b]] : [ids[b], ids[a]];
            var m = new Match(d, new MatchRules(), stages[q / 2], "balanced", who.Select(f => new Entrant { Fighter = f, Cpu = 9 }).ToArray(), HashCode.Combine(j, round, 5)); while (m.Phase != Phase.Over) m.Step([]);
            if (m.Tallies[q % 2].Place == 1) Interlocked.Increment(ref wins[p]);
        });
        return wins.Select(w => Math.Log((w + 0.5) / (n - w + 0.5))).ToArray();
    }
    double Pct(double l) => 100 / (1 + Math.Exp(-l)) - 50;
    double Score(double[] l) => l.Sum(v => Math.Pow(Math.Max(0, Math.Abs(Pct(v)) - 3), 2));
    double[] best = x, bestL = []; double bestScore = double.MaxValue; double trust = 0.35;
    for (int round = 1; round <= rounds; round++)
    {
        var l = Measure(x, round); double score = Score(l);
        Console.WriteLine($"polish {round}: {l.Count(v => Math.Abs(Pct(v)) <= 5)}/{Lot.Pairs} inside, furthest {l.Max(v => Math.Abs(Pct(v))):0.0} points out, score {score:0}. {clock.Elapsed.TotalSeconds:0} s");
        if (bestL.Length > 0)
        {
            // Learn from the difference between what was expected and what happened
            var dx = x.Zip(best, (p, q) => p - q).ToArray();
            for (int p = 0; p < P; p++)
            {
                double guess = 0, size = 0.15; foreach (int f in new[] { pairs[p].a, pairs[p].b }) for (int i = f * K; i < f * K + K; i++) { guess += W[p, i] * dx[i]; size += dx[i] * dx[i]; }
                double miss = 0.7 * (l[p] - bestL[p] - guess) / size; foreach (int f in new[] { pairs[p].a, pairs[p].b }) for (int i = f * K; i < f * K + K; i++) W[p, i] += miss * dx[i];
            }
        }
        if (score < bestScore) { bestScore = score; best = x; bestL = l; trust = Math.Min(0.4, trust * 1.2); } else trust *= 0.6;
        if (round == rounds) break;
        var y = (double[])best.Clone();
        for (int it = 0; it < 6000; it++)
        {
            var g = new double[D]; for (int i = 0; i < D; i++) g[i] = 0.25 * (y[i] - best[i]) + 0.01 * y[i];
            for (int p = 0; p < P; p++)
            {
                var (a, b) = pairs[p]; double v = bestL[p]; for (int i = a * K; i < a * K + K; i++) v += W[p, i] * (y[i] - best[i]); for (int i = b * K; i < b * K + K; i++) v += W[p, i] * (y[i] - best[i]);
                for (int i = a * K; i < a * K + K; i++) g[i] += v * W[p, i]; for (int i = b * K; i < b * K + K; i++) g[i] += v * W[p, i];
            }
            for (int i = 0; i < D; i++) y[i] = Math.Clamp(y[i] - 0.02 * g[i], Math.Max(-1, best[i] - trust), Math.Min(1, best[i] + trust));
        }
        x = y;
    }
    File.WriteAllText("sim/knobs.json", JsonSerializer.Serialize(Enumerable.Range(0, Lot.All).Select(f => best[(f * K)..(f * K + K)])));
    for (int f = 0; f < Lot.All; f++) { var k = best[(f * K)..(f * K + K)]; File.WriteAllText($"data/fighters/{ids[f]}.json", Knobs.Bake(File.ReadAllText($"sim/start/{ids[f]}.json"), start[f], k)); }
    Console.WriteLine($"kept the best: {bestL.Count(v => Math.Abs(Pct(v)) <= 5)}/{Lot.Pairs} inside, furthest {bestL.Max(v => Math.Abs(Pct(v))):0.0} points out"); return 0;
}

sealed class Results
{
    public readonly int[,] Wins = new int[Lot.All, Lot.All], StageWins = new int[Lot.All, 3], StageGames = new int[Lot.All, 3];
    public readonly Dictionary<string, double>[] Used = New(), Damage = New(), Kos = New();
    public readonly Dictionary<string, double>[,] PairDamage = new Dictionary<string, double>[Lot.All, Lot.All];
    public readonly int[] Matches = new int[Lot.All], Longest = new int[Lot.All], LongOnes = new int[Lot.All]; public readonly float[] BigCombo = new float[Lot.All];
    public long Frames; public int Games, TimeUps, Falls, Own;
    static Dictionary<string, double>[] New() => Enumerable.Range(0, Lot.All).Select(_ => new Dictionary<string, double>()).ToArray();
    public Results() { for (int a = 0; a < Lot.All; a++) for (int b = 0; b < Lot.All; b++) PairDamage[a, b] = []; }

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
        for (int a = 0; a < Lot.All; a++)
        {
            for (int b = 0; b < Lot.All; b++) { Wins[a, b] += o.Wins[a, b]; foreach (var (k, v) in o.PairDamage[a, b]) Sum(PairDamage[a, b], k, v); }
            for (int s = 0; s < 3; s++) { StageWins[a, s] += o.StageWins[a, s]; StageGames[a, s] += o.StageGames[a, s]; }
            foreach (var (k, v) in o.Used[a]) Sum(Used[a], k, v); foreach (var (k, v) in o.Damage[a]) Sum(Damage[a], k, v); foreach (var (k, v) in o.Kos[a]) Sum(Kos[a], k, v);
            Matches[a] += o.Matches[a]; Longest[a] = Math.Max(Longest[a], o.Longest[a]); LongOnes[a] += o.LongOnes[a]; BigCombo[a] = Math.Max(BigCombo[a], o.BigCombo[a]);
        }
        Frames += o.Frames; Games += o.Games; TimeUps += o.TimeUps; Falls += o.Falls; Own += o.Own;
    }
}

/// The small changes the tuner may make. Each runs from -1 to 1 and scales some numbers by up to its size.
static class Knobs
{
    public const int Count = 16;
    public static readonly string[] Names = ["damage", "weight", "speed", "tilts", "side smash", "up smash", "down smash", "neutral and forward air", "other airs", "neutral special", "side special", "up special", "down special", "throws", "smash launch", "recovery"];
    public static readonly double[] Size = [0.10, 0.10, 0.10, 0.2, 0.2, 0.2, 0.2, 0.2, 0.2, 0.25, 0.25, 0.25, 0.25, 0.25, 0.12, 0.15];

    static int Kind(string id) => id switch
    {
        "smash_side" => 4, "smash_up" => 5, "smash_down" => 6, "air_neutral" or "air_forward" => 7, "special_neutral" => 9, "special_side" => 10, "special_up" => 11,
        _ => id.StartsWith("air_") ? 8 : id.StartsWith("special_down") ? 12 : id.StartsWith("throw") || id == "pummel" ? 13 : 3,
    };
    /// Which special makes each projectile, filled in when the fighters are read. Projectile names are not shared between fighters with different specials.
    public static readonly ConcurrentDictionary<string, int> Owner = [];
    static float R(double v, int places) => (float)Math.Round(v, places);

    /// The new value of one number in a fighter's file, or null to leave it alone.
    public static float? Change(string[] path, float v, double[] k)
    {
        double M(int i) => 1 + k[i] * Size[i];
        if (path.Length == 1) return path[0] switch { "damage" => R(v * M(0), 1), "weight" => R(v * M(1), 1), "speed" => R(v * M(2), 1), _ => null };
        if (path[0] == "projectiles") return path[^1] == "damage" ? R(v * M(Owner.GetValueOrDefault(path[1], 9)), 1) : null;
        if (path[0] != "moves") return null;
        int kind = Kind(path[1]);
        if (path.Length == 3 && path[2] == "recovery" && !path[1].StartsWith("throw") && path[1] is not ("pummel" or "grab" or "getup_attack" or "ledge_attack") && !path[1].StartsWith("jab")) return (float)Math.Round(v * M(15));
        if (path.Length > 3 && path[2] == "hits") return path[^1] switch { "damage" when v > 0 => R(v * M(kind), 1), "growth" when kind is 4 or 5 or 6 => R(v * M(14), 3), _ => null };
        return null;
    }

    /// Rewrites the numbers inside the file's own text, so comments and layout stay.
    public static string Bake(string text, FighterDef start, double[] k)
    {
        var o = new StringBuilder(); var path = new List<string>(); var arrays = new Stack<bool>(); string key = "";
        for (int i = 0; i < text.Length;)
        {
            char c = text[i];
            if (c == '/' && text[i + 1] == '/') { int e = text.IndexOf('\n', i); if (e < 0) e = text.Length; o.Append(text, i, e - i); i = e; continue; }
            if (c == '"') { int e = text.IndexOf('"', i + 1); string s = text[(i + 1)..e]; o.Append(text, i, e - i + 1); i = e + 1; int n = i; while (n < text.Length && char.IsWhiteSpace(text[n])) n++; if (n < text.Length && text[n] == ':') key = s; continue; }
            if (c is '{' or '[') { path.Add(key); arrays.Push(c == '['); key = c == '[' ? "" : key; }
            else if (c is '}' or ']') { path.RemoveAt(path.Count - 1); arrays.Pop(); }
            else if (char.IsDigit(c) || c == '-')
            {
                int e = i + 1; while (e < text.Length && (char.IsDigit(text[e]) || text[e] is '.' or 'e' or 'E' or '-' or '+')) e++;
                string num = text[i..e]; bool inArray = arrays.Peek();
                var where = path.Skip(1).Where(p => p != "").Append(key).ToArray();
                float? to = inArray ? null : Change(where, float.Parse(num), k);
                o.Append(to is float t ? t.ToString("0.###") : num); i = e; continue;
            }
            o.Append(c); i++;
        }
        return o.ToString();
    }

    static readonly ConcurrentDictionary<FighterDef, string> Text = [];
    public static FighterDef Apply(FighterDef from, double[] k)
    {
        var d = JsonSerializer.Deserialize<FighterDef>(Bake(Text.GetOrAdd(from, f => JsonSerializer.Serialize(f, GameData.Json)), from, k), GameData.Json)!;
        foreach (var (id, m) in d.Moves) m.Id = id; foreach (var (id, p) in d.Projectiles) p.Id = id;
        return d;
    }

    /// Logistic regression with a little shrinkage. The last number is the log-odds of a win with no change.
    public static double[] Fit(List<(double[] z, bool won)> data, int n)
    {
        int N = n + 1; var w = new double[N];
        for (int it = 0; it < 12; it++)
        {
            var g = new double[N]; var h = new double[N, N];
            foreach (var (z, won) in data)
            {
                double l = w[n]; for (int i = 0; i < n; i++) l += w[i] * z[i]; double p = 1 / (1 + Math.Exp(-l)), e = (won ? 1 : 0) - p, v = Math.Max(1e-4, p * (1 - p));
                for (int i = 0; i < N; i++) { double a = i < n ? z[i] : 1; g[i] += e * a; for (int j = 0; j <= i; j++) h[i, j] += v * a * (j < n ? z[j] : 1); }
            }
            for (int i = 0; i < N; i++) { double r = i < n ? 6 : 0.5; g[i] -= r * w[i]; h[i, i] += r; for (int j = 0; j < i; j++) h[j, i] = h[i, j]; }
            // Solve h * step = g
            for (int c = 0; c < N; c++) { double d = h[c, c]; for (int r = c + 1; r < N; r++) { double m = h[r, c] / d; if (m == 0) continue; for (int q = c; q < N; q++) h[r, q] -= m * h[c, q]; g[r] -= m * g[c]; } }
            double size = 0; for (int r = N - 1; r >= 0; r--) { for (int q = r + 1; q < N; q++) g[r] -= h[r, q] * g[q]; g[r] /= h[r, r]; w[r] += g[r]; size += Math.Abs(g[r]); }
            if (size < 1e-5) break;
        }
        return w;
    }
}

/// How many fighters there are, and how many pairs that makes.
static class Lot { public const int All = 20, Pairs = All * (All - 1) / 2; }
