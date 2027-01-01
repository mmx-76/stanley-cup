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

    static string Plain(string s) => new string(s.ToLowerInvariant().Where(char.IsLetterOrDigit).ToArray()).Replace("practiceyard", "practice").Replace("frenchvillage", "village").Replace("theme", "fight");

    /// Looks in the folder again. Several files for one moment, such as "fight 1" and "fight 2", take turns.
    public void Look()
    {
        own.Clear(); Odd.Clear();
        if (Directory.Exists(Folder))
            foreach (var f in Directory.EnumerateFiles(Folder).Where(f => Kinds.Contains(Path.GetExtension(f).ToLowerInvariant())).Order())
            {
                string name = Plain(Path.GetFileNameWithoutExtension(f)).TrimEnd("0123456789".ToCharArray()); var m = Moments.FirstOrDefault(m => Plain(m.file) == name);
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
            + "\r\n\r\nFor more than one tune for a moment, add a number: fight 1.mp3, fight 2.mp3. They take turns.\r\nOGG and WAV files work too. You can add files while the game is open: click back on the game and they are picked up.\r\nEvery new version of the game uses this same folder.\r\n");
        if (show) OS.ShellOpen(Folder);
    }
}
