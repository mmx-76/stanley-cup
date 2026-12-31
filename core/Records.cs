using System.Text.Json;

namespace StanleyCup.Core;

/// A file that survives a crash or a power cut: written beside the old one, then swapped in, with the last good copy kept.
public static class SafeFile
{
    public static void Save<T>(string path, T value)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        string text = JsonSerializer.Serialize(value, GameData.Json), next = path + ".new";
        using (var f = new FileStream(next, FileMode.Create, FileAccess.Write)) { f.Write(System.Text.Encoding.UTF8.GetBytes(text)); f.Flush(true); }
        // Only a file that still reads properly may become the backup
        if (File.Exists(path) && Try<T>(path) != null) File.Move(path, path + ".backup", true);
        File.Move(next, path, true);
    }

    // Bonk took over from an earlier fighter, so old saves that name that one now mean Bonk
    static T? Try<T>(string path) { try { return JsonSerializer.Deserialize<T>(File.ReadAllText(path).Replace("\"gantry\"", "\"bonk\"").Replace("\"gantry/", "\"bonk/").Replace("\"kettle\"", "\"ajay\"").Replace("\"kettle/", "\"ajay/"), GameData.Json); } catch (Exception e) when (e is JsonException or IOException or InvalidDataException or NotSupportedException or UnauthorizedAccessException) { return default; } }

    /// The file, or its backup if the file is damaged or missing. A damaged file is kept aside, never thrown away.
    public static T Load<T>(string path, out string note) where T : new()
    {
        note = "";
        if (File.Exists(path))
        {
            if (Try<T>(path) is { } good) return good;
            string aside = path + ".damaged"; for (int i = 2; File.Exists(aside); i++) aside = $"{path}.damaged{i}";
            try { File.Move(path, aside); } catch (IOException) { }
            note = "A save file was damaged. ";
        }
        if (File.Exists(path + ".backup") && Try<T>(path + ".backup") is { } old) { note += "The backup copy was used."; return old; }
        if (note != "") note += "There was no backup, so it starts empty.";
        return new T();
    }
}

public sealed class MoveRecord { public int Kos { get; set; } public float Damage { get; set; } }

public sealed class PlayerStats
{
    public int Matches { get; set; }
    public int Wins { get; set; }
    public int Kos { get; set; }
    public int Falls { get; set; }
    public float Damage { get; set; }
    /// How often each fighter was played, and what each of their moves did ("fighter/move").
    public Dictionary<string, int> Fighters { get; set; } = [];
    public Dictionary<string, MoveRecord> Moves { get; set; } = [];

    public string? MostPlayed => Fighters.Count == 0 ? null : Fighters.OrderByDescending(f => f.Value).ThenBy(f => f.Key, StringComparer.Ordinal).First().Key;
    /// The move with the most KOs, then the most damage.
    public string? BestMove => Moves.Count == 0 ? null : Moves.OrderByDescending(m => m.Value.Kos).ThenByDescending(m => m.Value.Damage).ThenBy(m => m.Key, StringComparer.Ordinal).First().Key;
}

public sealed class Profile
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public int Colour { get; set; }
    public string Favourite { get; set; } = "perfect_tom";
    /// This person's own controls, or null for the ones everybody shares.
    public Dictionary<string, Dictionary<string, List<string>>>? Controls { get; set; }
    /// What the right stick does for this person: true for tilts, false for smashes, null for whatever Options says.
    public bool? StickTilts { get; set; }
    public int Cups { get; set; }
    /// Matches between people, and matches with a computer player in them.
    public PlayerStats People { get; set; } = new();
    public PlayerStats WithCpu { get; set; } = new();
}

/// Two players' history. First is the one whose id sorts first.
public sealed class Rivals
{
    public int Matches { get; set; }
    public int First { get; set; }
    public int Second { get; set; }
}

/// Everybody's profiles and records. Saved on this computer only.
public sealed class Records
{
    public const int RivalryAt = 5, NameLength = 14;
    public List<Profile> Players { get; set; } = [];
    public Dictionary<string, Rivals> Pairs { get; set; } = [];

    public Profile? Find(string? id) => string.IsNullOrEmpty(id) ? null : Players.FirstOrDefault(p => p.Id == id);
    public Profile? Named(string name) => Players.FirstOrDefault(p => p.Name.Equals(name.Trim(), StringComparison.OrdinalIgnoreCase));

    /// What is wrong with a name, or null if it can be used.
    public string? NameProblem(string name, Profile? own = null)
    {
        name = name.Trim();
        if (name == "") return "Type a name first";
        if (name.Length > NameLength) return $"Names can have up to {NameLength} letters";
        return Named(name) is { } p && p != own ? "Somebody already has that name" : null;
    }

    public Profile Add(string name)
    {
        if (NameProblem(name) is { } bad) throw new ArgumentException(bad);
        var used = Players.Select(p => p.Colour).ToHashSet(); int c = 0; while (used.Contains(c) && c < 11) c++;
        var p = new Profile { Id = Guid.NewGuid().ToString("N")[..12], Name = name.Trim(), Colour = c }; Players.Add(p); return p;
    }

    public void Remove(Profile p) { Players.Remove(p); foreach (var k in Pairs.Keys.Where(k => k.Split('|').Contains(p.Id)).ToList()) Pairs.Remove(k); }

    static (string key, bool swapped) Key(string a, string b) => string.CompareOrdinal(a, b) <= 0 ? ($"{a}|{b}", false) : ($"{b}|{a}", true);

    /// How often a has met b, and who won.
    public (int matches, int a, int b) Between(string a, string b)
    {
        var (k, swap) = Key(a, b); return Pairs.TryGetValue(k, out var r) ? swap ? (r.Matches, r.Second, r.First) : (r.Matches, r.First, r.Second) : (0, 0, 0);
    }

    public bool Rivalry(string a, string b) => Between(a, b).matches >= RivalryAt;

    /// The pair in a match with the longest rivalry, by their places in the list, or null.
    public (int a, int b)? BiggestRivalry(IReadOnlyList<string?> ids)
    {
        (int, int)? best = null; int most = RivalryAt - 1;
        for (int a = 0; a < ids.Count; a++) for (int b = a + 1; b < ids.Count; b++)
            if (Find(ids[a]) != null && Find(ids[b]) != null && Between(ids[a]!, ids[b]!).matches is var n && n > most) { most = n; best = (a, b); }
        return best;
    }

    /// Adds a finished match. ids gives each entrant's profile, or null for guests and computer players.
    public void Add(Match m, IReadOnlyList<string?> ids)
    {
        if (m.Phase != Phase.Over) return;
        bool cpu = m.Entrants.Any(e => e.Cpu > 0);
        for (int i = 0; i < ids.Count; i++)
        {
            if (Find(ids[i]) is not { } p) continue;
            var s = cpu ? p.WithCpu : p.People; var t = m.Tallies[i]; string f = m.Entrants[i].Fighter;
            s.Matches++; if (t.Place == 1) s.Wins++; s.Kos += t.Kos; s.Falls += t.Falls; s.Damage += t.Dealt;
            s.Fighters[f] = s.Fighters.GetValueOrDefault(f) + 1;
            foreach (var move in t.DamageBy.Keys.Union(t.KoBy.Keys))
            {
                if (!s.Moves.TryGetValue($"{f}/{move}", out var r)) s.Moves[$"{f}/{move}"] = r = new();
                r.Kos += t.KoBy.GetValueOrDefault(move); r.Damage += t.DamageBy.GetValueOrDefault(move);
            }
        }
        if (cpu) return;
        for (int a = 0; a < ids.Count; a++) for (int b = a + 1; b < ids.Count; b++)
        {
            if (Find(ids[a]) == null || Find(ids[b]) == null || ids[a] == ids[b] || m.SameSide(a, b)) continue;
            var (k, swap) = Key(ids[a]!, ids[b]!); if (!Pairs.TryGetValue(k, out var r)) Pairs[k] = r = new();
            r.Matches++; int pa = m.Tallies[a].Place, pb = m.Tallies[b].Place; if (pa == pb) continue;
            if (pa < pb != swap) r.First++; else r.Second++;
        }
    }
}
