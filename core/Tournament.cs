namespace StanleyCup.Core;

public sealed class Seat
{
    public string Name { get; set; } = "";
    /// A saved player, or null for somebody just visiting.
    public string? Profile { get; set; }
    public int Cpu { get; set; }
    public string Fighter { get; set; } = "";
}

/// One meeting in the bracket, first to more than half of its matches.
public sealed class Bout
{
    public const int Open = -1, Bye = -2;
    public string Part { get; set; } = "winners";     // winners, losers, final, decider
    public int Round { get; set; }
    public int Order { get; set; }
    public int A { get; set; } = Open;
    public int B { get; set; } = Open;
    public int WinsA { get; set; }
    public int WinsB { get; set; }
    public int BestOf { get; set; } = 1;
    public int Winner { get; set; } = Open;
    /// Where the winner and the loser go next: bout number and side (0 or 1), or -1.
    public int WinTo { get; set; } = -1;
    public int WinSide { get; set; }
    public int LoseTo { get; set; } = -1;
    public int LoseSide { get; set; }
    public bool Done => Winner != Open;
    public bool Ready => !Done && A >= 0 && B >= 0;
    public bool Played => Done && A >= 0 && B >= 0;
}

/// A knockout for 3 to 16 names. All of it can be saved after any match and carried on later.
public sealed class Tournament
{
    public const int Fewest = 3, Most = 16;
    public List<Seat> Seats { get; set; } = [];
    public List<Bout> Bouts { get; set; } = [];
    public bool Double { get; set; }
    public int BestOf { get; set; } = 1;
    public int FinalBestOf { get; set; } = 3;
    public int Champion { get; set; } = -1;
    public bool CupGiven { get; set; }

    public static Tournament Create(IEnumerable<Seat> people, bool twoLives, int bestOf, int finalBestOf, bool fillWithCpus, int cpuLevel, Random rng)
    {
        var seats = people.ToList();
        if (seats.Count is < Fewest or > Most) throw new ArgumentException($"A tournament needs {Fewest} to {Most} names");
        if (bestOf % 2 == 0 || finalBestOf % 2 == 0) throw new ArgumentException("Best of 1, 3 or 5");
        int size = 4; while (size < seats.Count) size *= 2;
        for (int k = 1; fillWithCpus && seats.Count < size; k++) seats.Add(new() { Name = $"CPU {k}", Cpu = cpuLevel });
        var t = new Tournament { Seats = seats, Double = twoLives, BestOf = bestOf, FinalBestOf = finalBestOf };
        // A random draw, placed so that a bye never meets a bye
        var draw = Enumerable.Range(0, seats.Count).OrderBy(_ => rng.Next()).ToList();
        int[] places = [0]; while (places.Length < size) { int n = places.Length * 2; places = places.SelectMany(p => new[] { p, n - 1 - p }).ToArray(); }
        int At(int i) => places[i] < draw.Count ? draw[places[i]] : Bout.Bye;

        int rounds = (int)Math.Round(Math.Log2(size));
        Bout New(string part, int round, int order, int best) { var b = new Bout { Part = part, Round = round, Order = order, BestOf = best }; t.Bouts.Add(b); return b; }
        void Win(Bout from, Bout to, int side) { from.WinTo = t.Bouts.IndexOf(to); from.WinSide = side; }
        void Lose(Bout from, Bout to, int side) { from.LoseTo = t.Bouts.IndexOf(to); from.LoseSide = side; }

        var win = new List<Bout[]>();
        for (int r = 0; r < rounds; r++)
        {
            win.Add(Enumerable.Range(0, size >> (r + 1)).Select(_ => New(r == rounds - 1 && !twoLives ? "final" : "winners", r, r * 4, r == rounds - 1 && !twoLives ? finalBestOf : bestOf)).ToArray());
            if (r > 0) for (int i = 0; i < win[r - 1].Length; i++) Win(win[r - 1][i], win[r][i / 2], i % 2);
        }
        for (int i = 0; i < size / 2; i++) { win[0][i].A = At(i * 2); win[0][i].B = At(i * 2 + 1); }
        if (twoLives)
        {
            // The losers' side: people dropping out of each round meet whoever is left there
            var low = win[0].Chunk(2).Select(_ => New("losers", 0, 2, bestOf)).ToArray();
            for (int i = 0; i < win[0].Length; i++) Lose(win[0][i], low[i / 2], i % 2);
            int lr = 1;
            for (int r = 1; r < rounds; r++)
            {
                var meet = low.Select(_ => New("losers", lr, r * 4 + 1, bestOf)).ToArray(); lr++;
                for (int i = 0; i < low.Length; i++) { Win(low[i], meet[i], 0); Lose(win[r][r % 2 == 1 ? low.Length - 1 - i : i], meet[i], 1); }
                low = meet;
                if (low.Length == 1) continue;
                var half = low.Chunk(2).Select(_ => New("losers", lr, r * 4 + 2, bestOf)).ToArray(); lr++;
                for (int i = 0; i < low.Length; i++) Win(low[i], half[i / 2], i % 2);
                low = half;
            }
            var final = New("final", 0, 900, finalBestOf); Win(win[^1][0], final, 0); Win(low[0], final, 1);
            New("decider", 1, 901, finalBestOf);          // only played if the final's first defeat goes to the unbeaten side
        }
        t.Settle();
        return t;
    }

    /// The next meeting to play, or null when it's all over.
    public Bout? Next => Champion >= 0 ? null : Bouts.Where(b => b.Ready).MinBy(b => b.Order);
    public int Left => Champion >= 0 ? 0 : Bouts.Count(b => !b.Done && b.Part != "decider" && b.A != Bout.Bye && b.B != Bout.Bye);
    public static int Needed(Bout b) => b.BestOf / 2 + 1;

    /// Adds one match to a bout. Side is 0 for the first name and 1 for the second.
    public void Report(Bout b, int side)
    {
        if (!b.Ready) throw new InvalidOperationException("That meeting isn't ready to be played");
        if (side == 0) b.WinsA++; else b.WinsB++;
        if (Math.Max(b.WinsA, b.WinsB) >= Needed(b)) { Close(b, b.WinsA > b.WinsB ? b.A : b.B); Settle(); }
    }

    void Close(Bout b, int winner)
    {
        b.Winner = winner; int loser = winner == b.A ? b.B : b.A; if (b.A == Bout.Bye && b.B == Bout.Bye) loser = Bout.Bye;
        void Send(int to, int side, int who) { if (to < 0) return; if (side == 0) Bouts[to].A = who; else Bouts[to].B = who; }
        Send(b.WinTo, b.WinSide, winner); Send(b.LoseTo, b.LoseSide, loser);
        if (b.Part == "decider" || b.Part == "final" && (!Double || winner == b.A)) Champion = winner;
        else if (b.Part == "final") { var d = Bouts.First(x => x.Part == "decider"); d.A = b.A; d.B = b.B; }
    }

    /// Lets everybody with nobody to play go through.
    void Settle()
    {
        for (bool again = true; again;)
        {
            again = false;
            foreach (var b in Bouts)
                if (!b.Done && b.A != Bout.Open && b.B != Bout.Open && (b.A == Bout.Bye || b.B == Bout.Bye)) { Close(b, b.A == Bout.Bye ? b.B : b.A); again = true; }
        }
    }

    public string NameOf(int seat) => seat == Bout.Bye ? "bye" : seat < 0 ? "" : Seats[seat].Name;
    public string Title(Bout b)
    {
        if (b.Part == "decider") return "Deciding final"; if (b.Part == "final") return "Final"; if (b.Part == "losers") return $"Second chance, round {b.Round + 1}";
        int left = Bouts.Count(x => x.Part is "winners" && x.Round == b.Round); return Double && left == 1 ? "Winners' final" : left == 2 ? "Semi-final" : left == 4 ? "Quarter-final" : $"Round {b.Round + 1}";
    }
}
