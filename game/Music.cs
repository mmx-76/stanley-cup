using Godot;
using StanleyCup.Core;

namespace StanleyCup;

public sealed class SongDef
{
    public float Bpm { get; set; } = 120;
    public int Beats { get; set; } = 4;
    public float Reverb { get; set; }          // 0 for a dry room, about 0.4 for a big hall
    public float Gain { get; set; } = 1.15f;
    public float Soft { get; set; }            // 0 as bright as it comes, 1 mellow: rounder instruments and less of the top
    public List<TrackDef> Tracks { get; set; } = [];
}

public sealed class TrackDef
{
    public string Inst { get; set; } = "pluck";
    public float Vol { get; set; } = 0.2f;
    public float Pan { get; set; }
    public string? Notes { get; set; }
    public string? Chords { get; set; }
    public string? Rhythm { get; set; }
    public string? Drums { get; set; }
    public float Step { get; set; } = 0.5f;     // beats for each drum mark
    public string? Accent { get; set; }         // same length as the rhythm: x marks are played louder
    public int Octave { get; set; } = 4;
}

/// Plays the tunes in data/music.json. They are turned into sound in the background when the game starts.
public sealed partial class Music : Node
{
    public const int Rate = 32000;
    readonly AudioStreamPlayer a = new(), b = new();
    readonly Dictionary<string, Task<byte[]>> made = [];
    readonly Dictionary<string, AudioStreamWav> streams = [];
    AudioStreamPlayer now = null!, old = null!;
    string playing = "";
    float fade, quick = 1.4f, nowGain = 1, oldGain = 1; double turn;      // how fast one tune gives way to the next, how much each is turned up, and where the one playing goes back to its start
    public float Volume = 0.6f, Duck = 1;
    public IReadOnlyDictionary<string, Task<byte[]>> Made => made;

    public void Load(string file)
    {
        AddChild(a); AddChild(b); now = a; old = b;
        // One after another, so starting the game stays quick
        Task before = Task.CompletedTask;
        foreach (var (id, s) in GameData.Read<Dictionary<string, SongDef>>(file)) { var prev = before; var t = Task.Run(async () => { await prev; return Render(s); }); made[id] = t; before = t.ContinueWith(_ => { }); }
    }

    readonly Dictionary<string, float> left = []; string paused = "";     // whose turn it was when the fight was paused
    public string Playing => playing;
    /// How often the tune playing has gone back to its start at a loop point. For tests.
    public int Turns; public double At => now.GetPlaybackPosition(); public void Seek(double to) => now.Seek((float)to);
    public void Want(string id, bool resume = false)
    {
        if (id == "select" && !Has(id)) id = "menu";
        if (id == playing) return; made.TryGetValue(id, out var t); if (!Has(id) && t is not { IsCompleted: true }) return;
        if (now.Playing && playing != "") left[playing] = now.GetPlaybackPosition();
        playing = id; string before = file; bool back = resume && own.TryGetValue(id, out var l) && l.Contains(paused);
        if (back) file = paused; else if (id == "pause") paused = before;
        if ((back ? Read(file) : Own(id)) is { } mine)
        {
            (now, old) = (old, now); oldGain = nowGain; nowGain = LevelOf(file); turn = LoopAt(file); if (turn >= mine.GetLength()) turn = 0; quick = 1.4f; now.Stream = mine; fade = 0; Tick(0); now.Play(resume && left.TryGetValue(id, out float from) ? from : 0); return;
        }
        file = ""; if (t == null) return;
        if (t.IsFaulted) { GD.PrintErr($"Tune '{id}': {t.Exception!.InnerException!.Message}"); return; }
        if (!streams.TryGetValue(id, out var s)) { var d = t.Result; streams[id] = s = new AudioStreamWav { Format = AudioStreamWav.FormatEnum.Format16Bits, MixRate = Rate, Stereo = true, Data = d, LoopMode = AudioStreamWav.LoopModeEnum.Forward, LoopBegin = 0, LoopEnd = d.Length / 4 }; }
        (now, old) = (old, now); oldGain = nowGain; nowGain = 1; turn = 0; quick = 1.4f;
        now.Stream = s; fade = 0; Tick(0);
        // After a pause the fight tune carries on from where it was
        now.Play(resume && left.TryGetValue(id, out float at) ? at : 0);
    }

    public void Tick(float dt)
    {
        // At its loop point a tune starts again on the other player, just as far in as it had run over, so the beat doesn't stumble
        if (turn > 0 && now.Playing && now.GetPlaybackPosition() + AudioServer.GetTimeSinceLastMix() is var at && at >= turn && at < turn + 2) { (now, old) = (old, now); oldGain = nowGain; quick = 25; fade = 0; now.Stream = old.Stream; now.Play((float)(at - turn)); Turns++; }
        fade = MathF.Min(1, fade + dt * quick);
        now.VolumeDb = Mathf.LinearToDb(MathF.Max(0.0001f, Volume * Duck * 0.62f * nowGain * fade));
        old.VolumeDb = Mathf.LinearToDb(MathF.Max(0.0001f, Volume * Duck * 0.62f * oldGain * (1 - fade)));
        if (fade >= 1 && old.Playing) old.Stop();
    }

    // ---------------------------------------------------------------- turning a tune into sound

    static readonly Dictionary<char, int> Steps = new() { ['C'] = 0, ['D'] = 2, ['E'] = 4, ['F'] = 5, ['G'] = 7, ['A'] = 9, ['B'] = 11 };
    static float Hz(int semis) => 440 * MathF.Pow(2, (semis - 57) / 12f);      // semis counted from C0

    static int Letter(string s, out string rest)
    {
        int n = Steps[s[0]]; int i = 1;
        if (s.Length > 1 && s[1] == '#') { n++; i++; } else if (s.Length > 1 && s[1] == 'b') { n--; i++; }
        rest = s[i..]; return n;
    }

    public static byte[] Render(SongDef s)
    {
        float beat = 60 / s.Bpm; var notes = new List<(TrackDef t, float at, float len, int note, float loud)>(); int bars = 0;
        foreach (var t in s.Tracks)
        {
            if (t.Notes != null)
            {
                var split = t.Notes.Split('|', StringSplitOptions.TrimEntries);
                for (int k = 0; k < split.Length; k++)
                {
                    float at = 0;
                    foreach (var tok in split[k].Split(' ', StringSplitOptions.RemoveEmptyEntries))
                    {
                        var p = tok.Split('/'); float len = p.Length > 1 ? float.Parse(p[1], System.Globalization.CultureInfo.InvariantCulture) : 1;
                        if (p[0] == "-") notes[^1] = notes[^1] with { len = notes[^1].len + len };      // held over from the bar before
                        else if (p[0] != ".") { int n = Letter(p[0], out var oct); notes.Add((t, k * s.Beats + at, len * 0.94f, n + 12 * int.Parse(oct), 1)); }
                        at += len;
                    }
                    if (MathF.Abs(at - s.Beats) > 0.01f) throw new InvalidDataException($"{t.Inst}: bar {k + 1} is {at} beats long, not {s.Beats}");
                }
                bars = Math.Max(bars, split.Length);
            }
            if (t.Drums != null && t.Drums.Contains('|')) bars = Math.Max(bars, t.Drums.Split('|').Length);
            if (t.Chords != null)
            {
                var ch = t.Chords.Split(' ', StringSplitOptions.RemoveEmptyEntries); bars = Math.Max(bars, ch.Length); float step = s.Beats / (float)t.Rhythm!.Length;
                for (int k = 0; k < ch.Length; k++)
                {
                    if (ch[k] == ".") continue;
                    int root = Letter(ch[k], out var kind) + 12 * t.Octave; int[] tones = [root, root + (kind == "m" ? 3 : 4), root + 7];
                    for (int i = 0; i < t.Rhythm.Length; i++)
                        foreach (int n in t.Rhythm[i] switch { 'x' => tones, 'R' or '1' => [tones[0]], '3' => [tones[1]], '5' => [tones[2]], '8' => [root + 12], _ => Array.Empty<int>() })
                            notes.Add((t, k * s.Beats + i * step, (Held(t.Inst) ? Until(t.Rhythm, i) : t.Inst == "bass" ? 1.6f : 0.9f) * step, n, t.Accent == null || t.Accent[i % t.Accent.Length] == 'x' ? 1 : 0.5f));
                }
            }
        }
        int size = (int)(bars * s.Beats * beat * Rate); var l = new float[size]; var r = new float[size];
        void Lay(TrackDef t, float at, float len, Func<float, float> f, float loud = 1, float side = 0)
        {
            float pan = Math.Clamp(t.Pan + side, -1, 1);
            int from = (int)(at * beat * Rate), n = (int)(len * Rate); float gl = loud * t.Vol * MathF.Min(1, 1 - pan), gr = loud * t.Vol * MathF.Min(1, 1 + pan);
            for (int i = 0; i < n; i++) { float v = f(i / (float)Rate) * MathF.Min(1, (n - i) / 300f); int k = (from + i) % size; l[k] += v * gl; r[k] += v * gr; }
        }
        foreach (var (t, at, len, note, loud) in notes)
        {
            float sec = len * beat, f = Hz(note);
            // Groups of players sit across the stage: two different halves, left and right
            if (Orchestra.Tail(t.Inst) is float tail) { if (t.Inst == "low") { Lay(t, at, sec + tail, Orchestra.Voice(t.Inst, f, sec, note * 31 + (int)(at * 16), s.Soft), loud); continue; } for (int h = 0; h < 2; h++) Lay(t, at, sec + tail, Orchestra.Voice(t.Inst, f, sec, note * 31 + (int)(at * 16) * 7 + h, s.Soft), loud * 0.7f, h == 0 ? -0.55f : 0.55f); continue; }
            Lay(t, at, sec + Tail(t.Inst), Voice(t.Inst, f, sec), loud);
        }
        foreach (var t in s.Tracks)
            if (t.Drums != null)
            {
                var pat = t.Drums.Split('|', StringSplitOptions.TrimEntries); int per = (int)MathF.Round(s.Beats / t.Step); string all = string.Concat(pat);
                if (pat.Length > 1) for (int k = 0; k < pat.Length; k++) if (pat[k].Length != per) throw new InvalidDataException($"{t.Inst}: bar {k + 1} has {pat[k].Length} marks, not {per}");
                for (int i = 0; i < bars * per; i++)
                {
                    char c = all[i % all.Length];
                    if (Orchestra.Drum(c, i, s.Beats * beat) is var (big, sec)) Lay(t, i * t.Step, sec, big);
                    else if (Drum(c) is { } d) Lay(t, i * t.Step, c == 'h' ? 0.06f : 0.24f, d);
                }
            }
        if (s.Reverb > 0) Orchestra.Hall(l, r, s.Reverb);
        // Mellow tunes lose the glare at the top. Run through once first, so the loop has no click
        if (s.Soft > 0)
        {
            float k = 1 - MathF.Exp(-MathF.Tau * Mathf.Lerp(12000, 4200, s.Soft) / Rate);
            foreach (var c in new[] { l, r }) { float p = 0, q = 0; for (int i = size - 4000; i < size; i++) { p += k * (c[i] - p); q += k * (p - q); } for (int i = 0; i < size; i++) { p += k * (c[i] - p); c[i] = q += k * (p - q); } }
        }
        // A short echo that also wraps round the loop, then a soft limit
        int e1 = (int)(beat * 0.75f * Rate); float echo = s.Reverb > 0 ? 0 : 0.16f; var data = new byte[size * 4];
        for (int i = 0; i < size; i++)
        {
            int k = (i - e1 + size) % size;
            short a = (short)(MathF.Tanh((l[i] + r[k] * echo) * s.Gain) * 30000), b = (short)(MathF.Tanh((r[i] + l[k] * echo) * s.Gain) * 30000);
            data[i * 4] = (byte)a; data[i * 4 + 1] = (byte)(a >> 8); data[i * 4 + 2] = (byte)b; data[i * 4 + 3] = (byte)(b >> 8);
        }
        return data;
    }

    static bool Held(string inst) => inst is "strings" or "choir" or "horns" or "low";
    /// How many steps until the next mark, so held chords join up.
    static float Until(string rhythm, int i) { int n = 1; while (i + n < rhythm.Length && rhythm[i + n] is '.' or '-') n++; return n * 0.98f; }

    static float Tail(string inst) => inst switch { "bell" => 0.9f, "pluck" => 0.25f, "bass" => 0.08f, _ => 0.07f };

    static Func<float, float> Voice(string inst, float f, float len)
    {
        float ph = 0, ph2 = 0.3f, lp = 0; const float T = MathF.Tau;
        float Env(float t, float attack) => MathF.Min(1, t / attack) * (t < len ? 1 : MathF.Max(0, 1 - (t - len) / 0.07f));
        float Saw(float p) { p -= MathF.Floor(p); return 2 * p - 1; }
        float Low(float x, float c) => lp += (1 - MathF.Exp(-T * c / Rate)) * (x - lp);
        return inst switch
        {
            "brass" => t => { float v = 1 + 0.006f * MathF.Sin(t * 34) * MathF.Min(1, t * 4); ph += f * v / Rate; ph2 += f * 1.004f * v / Rate; return Low(Saw(ph) + Saw(ph2), 700 + 2600 * MathF.Min(1, t * 16) * MathF.Exp(-t * 1.6f)) * 0.6f * Env(t, 0.022f); },
            "accordion" => t => { ph += f / Rate; ph2 += f * 1.008f / Rate; return Low(Saw(ph) + Saw(ph2) + 0.5f * Saw(ph * 2), 2900) * 0.42f * Env(t, 0.03f) * (0.93f + 0.07f * MathF.Sin(t * 36)); },
            "organ" => t => { ph += f / Rate; return (MathF.Sin(T * ph) + 0.6f * MathF.Sin(T * ph * 2) + 0.35f * MathF.Sin(T * ph * 3)) * 0.5f * Env(t, 0.008f) * MathF.Exp(-t * 2); },
            "flute" => t => { ph += f * (1 + 0.005f * MathF.Sin(t * 33) * MathF.Min(1, t * 3)) / Rate; return (MathF.Sin(T * ph) + 0.22f * MathF.Sin(T * ph * 2) + 0.1f * MathF.Sin(T * ph * 3)) * 0.85f * Env(t, 0.035f); },
            "bell" => t => (MathF.Sin(T * f * t) * MathF.Exp(-t * 4) + 0.4f * MathF.Sin(T * f * 2.76f * t) * MathF.Exp(-t * 9)) * MathF.Min(1, t * 900),
            "bass" => t => { ph += f / Rate; return MathF.Tanh((MathF.Sin(T * ph) + 0.45f * MathF.Sin(T * ph * 2) * MathF.Exp(-t * 7)) * 1.5f) * 0.85f * Env(t, 0.006f) * MathF.Exp(-t * 1.4f); },
            _ => t => { ph += f / Rate; return Low(Saw(ph) + 0.4f * MathF.Sin(T * ph), 500 + 4200 * MathF.Exp(-t * 14)) * MathF.Exp(-t * 6) * MathF.Min(1, t * 600); },
        };
    }

    static Func<float, float>? Drum(char c)
    {
        var n = new Random(c * 7); float lp = 0, ph = 0; float N() => (float)n.NextDouble() * 2 - 1;
        return c switch
        {
            'k' => t => { ph += (46 + 120 * MathF.Exp(-t * 34)) / Rate; return MathF.Sin(MathF.Tau * ph) * MathF.Exp(-t * 14); },
            's' => t => { lp += 0.5f * (N() - lp); return (lp * 1.1f * MathF.Exp(-t * 20) + 0.5f * MathF.Sin(MathF.Tau * 190 * t) * MathF.Exp(-t * 26)) * 0.8f; },
            'h' => t => { float x = N(); lp += 0.4f * (x - lp); return (x - lp) * 0.32f * MathF.Exp(-t * 70); },
            'c' => t => (MathF.Sin(MathF.Tau * 523 * t) + MathF.Sin(MathF.Tau * 1187 * t) + 0.7f * MathF.Sin(MathF.Tau * 2411 * t)) * 0.22f * MathF.Exp(-t * 18),
            't' => t => { ph += (90 + 60 * MathF.Exp(-t * 14)) / Rate; return MathF.Sin(MathF.Tau * ph) * MathF.Exp(-t * 11); },
            _ => null,
        };
    }
}
