using System.Text.Json;
using StanleyCup.Core;

/// Everybody has a three-hit combo, and no two fighters strike the same way.
static class Combos
{
    static readonly JsonDocumentOptions Loose = new() { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };
    static readonly string[] Parts = ["aR", "fR", "aL", "fL", "ch", "tR", "tL"];

    class Two { public int Kept { get; set; } = 1; }
    /// Settings saved by an older version must survive one of them being dropped.
    public static void OldSettings(Action<bool, string> check)
    {
        string f = Path.GetTempFileName(); File.WriteAllText(f, "{\"kept\": 7, \"dropped\": true}"); check(GameData.ReadSaved<Two>(f).Kept == 7, "a dropped setting must not lose the others"); File.Delete(f);
    }

    public static void Run(GameData data, string dir, Action<bool, string> check)
    {
        JsonElement Read(string id) => JsonDocument.Parse(File.ReadAllText(Path.Combine(dir, "poses", id + ".json")), Loose).RootElement;
        var shared = Read("shared"); var all = new List<(string Who, float[] Pose)>();
        foreach (var (id, def) in data.Fighters)
        {
            check(def.Moves.Keys.Count(k => k.StartsWith("jab")) == 3, $"{def.Name}'s combo has three hits");
            var own = Read(id); var three = new List<float[]>();
            for (int n = 1; n <= 3; n++)
            {
                bool has = own.TryGetProperty($"jab{n}", out var move); check(has, $"{def.Name} has poses for hit {n}"); if (!has) continue;
                var angles = new List<float>();
                foreach (string phase in new[] { "windup", "strike" }) foreach (string part in Parts) { var v = Find(own, shared, move, phase, part); for (int i = 0; i < 3; i++) angles.Add(v is { } a && i < a.GetArrayLength() ? a[i].GetSingle() : 0); }
                three.Add([.. angles]);
            }
            for (int a = 0; a < three.Count; a++) { for (int b = 0; b < a; b++) check(Apart(three[a], three[b]) > 8, $"{def.Name}'s hits {b + 1} and {a + 1} look different ({Apart(three[a], three[b]):0} degrees apart)"); }
            for (int a = 0; a < three.Count; a++) { foreach (var o in all) check(Apart(three[a], o.Pose) > 8, $"{def.Name}'s hit {a + 1} looks like {o.Who} ({Apart(three[a], o.Pose):0} degrees apart)"); }
            for (int a = 0; a < three.Count; a++) all.Add(($"{def.Name}'s hit {a + 1}", three[a]));
        }
    }

    /// How far apart two poses are: the usual difference over every joint.
    static float Apart(float[] a, float[] b) => MathF.Sqrt(a.Zip(b, (x, y) => (x - y) * (x - y)).Sum() / a.Length);

    static JsonElement? Find(JsonElement own, JsonElement shared, JsonElement move, string phase, string part)
    {
        for (int i = 0; i < 4; i++)
        {
            string? next = move.ValueKind == JsonValueKind.String ? move.GetString() : null;
            if (next == null)
            {
                if (move.TryGetProperty(phase, out var p) && p.TryGetProperty(part, out var v)) return v;
                if (move.TryGetProperty("use", out var use)) next = use.GetString(); else break;
            }
            if (!shared.TryGetProperty(next!, out move)) break;
        }
        return own.TryGetProperty("guard", out var g) && g.TryGetProperty(part, out var w) || shared.GetProperty("guard").TryGetProperty(part, out w) ? w : null;
    }
}
