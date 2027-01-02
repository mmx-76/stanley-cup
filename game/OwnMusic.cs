using Godot;

namespace StanleyCup;

/// Your own MP3s. A file in the music folder named after a moment plays, looping, instead of the game's tune for it. The folder is outside the game, so every version finds it.
public sealed partial class Music
{
    /// What to call the files, the tune each one replaces, and when it plays.
    public static readonly (string file, string tune, string when)[] Moments =
    [
        ("menu", "menu", "the home screen and the menus"), ("select", "select", "choosing fighters and voting for a stage (without it, the menu music carries on)"), ("fight", "theme", "every fight"),
        ("village fete", "village_fete", "fights at the French Village Fete, instead of fight"), ("night dockyard", "night_dockyard", "fights at the Night Dockyard, instead of fight"), ("sky ruins", "sky_ruins", "fights in the Sky Ruins, instead of fight"), ("snowy mountain", "snowy_mountain", "fights on the Snowy Mountain, instead of fight"),
        ("practice", "practice_yard", "training"), ("victory", "victory", "the winner's dance"), ("results", "results", "the results and the trophy"), ("pause", "pause", "the pause menu"),
    ];
    static readonly string[] Kinds = [".mp3", ".ogg", ".wav"];
    readonly Dictionary<string, List<string>> own = []; readonly Dictionary<string, (DateTime at, AudioStream? s)> read = []; readonly Random pick = new(); string file = "";
    public string Folder = "";
    /// Files that couldn't be played, or whose names match no moment.
    public readonly List<string> Odd = [];
    public int OwnCount => own.Values.Sum(l => l.Count);
    public bool Has(string tune) => own.ContainsKey(tune);
    /// The file playing now, or nothing when it is one of the game's tunes.
    public string OwnFile => file;
    public bool Sounding => now.Playing;

    static string Plain(string s) => new string(s.ToLowerInvariant().Where(char.IsLetterOrDigit).ToArray()).Replace("practiceyard", "practice").Replace("frenchvillage", "village").Replace("menutheme", "menu").Replace("theme", "fight");

    /// "menu (loop 2.33).mp3" plays as far as 2 minutes 33 and goes back to the start there. Seconds, or nothing when the name doesn't say.
    static readonly System.Text.RegularExpressions.Regex LoopName = new(@"[\(\[]?\s*loop\s*(\d+)[.:m\-_ ](\d{1,2}(?:[.,]\d+)?)\s*s?\s*[\)\]]?", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
    public static double LoopAt(string f) => LoopName.Match(Path.GetFileNameWithoutExtension(f)) is { Success: true } m ? int.Parse(m.Groups[1].Value) * 60 + double.Parse(m.Groups[2].Value.Replace(',', '.'), System.Globalization.CultureInfo.InvariantCulture) : 0;

    /// Music comes at very different strengths. This is how much to turn a file up or down so that it sits with the game's own tunes.
    readonly Dictionary<AudioStream, float> level = [];
    public float LevelOf(string f) => read.TryGetValue(f, out var r) && r.s != null && level.TryGetValue(r.s, out float g) ? g : 1;
    public const float Usual = 0.21f;      // about how strong the game's own tunes are on average
    public static float Strength(AudioStream s, out float peak)
    {
        peak = 0; double sum = 0; int n = 0; var p = s.InstantiatePlayback(); double length = s.GetLength(); const int Pieces = 48;
        for (int i = 0; i < Pieces; i++) { p.Start(length * (i + 0.5) / Pieces); foreach (var v in p.MixAudio(1, 2048)) { sum += (v.X * v.X + v.Y * v.Y) / 2; peak = MathF.Max(peak, MathF.Max(MathF.Abs(v.X), MathF.Abs(v.Y))); n++; } }
        p.Stop(); return n == 0 ? 0 : (float)Math.Sqrt(sum / n);
    }

    /// Looks in the folder again. Several files for one moment, such as "fight 1" and "fight 2", take turns.
    public void Look()
    {
        own.Clear(); Odd.Clear();
        if (Directory.Exists(Folder))
            foreach (var f in Directory.EnumerateFiles(Folder).Where(f => Kinds.Contains(Path.GetExtension(f).ToLowerInvariant())).Order())
            {
                string name = Plain(LoopName.Replace(Path.GetFileNameWithoutExtension(f), "")).TrimEnd("0123456789".ToCharArray()); var m = Moments.FirstOrDefault(m => Plain(m.file) == name);
                if (m.tune == null || Read(f) == null) { Odd.Add(Path.GetFileName(f)); continue; }
                if (!own.TryGetValue(m.tune, out var l)) own[m.tune] = l = []; l.Add(f);
            }
        if (file != "" ? !own.Values.Any(l => l.Contains(file)) : own.ContainsKey(playing)) playing = "";      // changed while it was playing, so choose again
    }

    AudioStream? Read(string f)
    {
        var at = File.GetLastWriteTimeUtc(f); if (read.TryGetValue(f, out var r) && r.at == at) return r.s;
        AudioStream? s = null;
        try
        {
            switch (Path.GetExtension(f).ToLowerInvariant())
            {
                case ".mp3": s = new AudioStreamMP3 { Data = File.ReadAllBytes(f), Loop = true }; break;
                case ".ogg": if (AudioStreamOggVorbis.LoadFromFile(f) is { } o) { o.Loop = true; s = o; } break;
                case ".wav": if (AudioStreamWav.LoadFromFile(f) is { } w) { w.LoopMode = AudioStreamWav.LoopModeEnum.Forward; w.LoopEnd = (int)(w.GetLength() * w.MixRate); s = w; } break;
            }
            if (s != null && s.GetLength() < 0.5) s = null;
            if (s != null && Strength(s, out float peak) is > 0.001f and var strong) level[s] = Math.Clamp(MathF.Min(Usual / strong, 1.4f / MathF.Max(0.01f, peak)), 0.25f, 2.5f);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { GD.PrintErr($"{f}: {e.Message}"); }
        read[f] = (at, s); return s;
    }

    AudioStream? Own(string tune)
    {
        if (!own.TryGetValue(tune, out var l)) return null;
        var rest = l.Count > 1 ? l.Where(f => f != file).ToList() : l; file = rest[pick.Next(rest.Count)]; return Read(file);
    }

    /// Makes the folder if it isn't there, with a note about what to call the files, and opens it.
    public void Open(bool show = true)
    {
        Directory.CreateDirectory(Folder); string note = Path.Combine(Folder, "WHAT TO CALL YOUR MUSIC.txt");
        if (!File.Exists(note)) File.WriteAllText(note, "Put MP3 files in this folder and name each one after the moment it should play.\r\nEach one loops until the moment is over. A moment without a file keeps the game's own tune.\r\n\r\n" + string.Join("\r\n", Moments.Select(m => $"{m.file + ".mp3",-20} {m.when}"))
            + "\r\n\r\nTo go back to the start before the end of a file, say where in its name: menu (loop 2.33).mp3 plays to 2 minutes 33 and starts again.\r\nFor more than one tune for a moment, add a number: fight 1.mp3, fight 2.mp3. They take turns.\r\nOGG and WAV files work too. You can add files while the game is open: click back on the game and they are picked up.\r\nEvery new version of the game uses this same folder.\r\n");
        if (show) OS.ShellOpen(Folder);
    }
}
