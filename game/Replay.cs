using System.Diagnostics;
using Godot;
using StanleyCup.Core;

namespace StanleyCup;

/// Every knockout again. The fight is exactly repeatable, so the match keeps only what was pressed and plays itself a second time, quickly through the parts in between.
public sealed partial class Main
{
    const int Lead = 78, After = 26, Most = 12;
    readonly List<InputFrame[]> tape = [];
    readonly List<(int step, int who, int by)> kos = [];
    readonly Stopwatch watch = new();
    List<(int step, int who, int by)> clips = [];
    Match? again; int stepped, clip, still, slow;
    SubViewport? corner; Camera3D? cornerCam;

    /// Playing: a knockout is on the screen now. Shown: every one has been shown at least once. Honest: the second telling matches the first.
    public bool ClipPlaying, ClipsShown, ClipsHonest = true;
    public int ClipCount => clips.Count;
    public int ClipNumber => clip + 1;
    public (int who, int by) ClipAbout => clip < clips.Count ? (clips[clip].who, clips[clip].by) : (0, -1);
    public Texture2D? ClipPicture => corner?.GetTexture();
    public int ClipFlash; public bool ClipEver;

    void ForgetTape() { tape.Clear(); kos.Clear(); }
    void KeepInputs(Phase was) { if (was != Phase.Countdown) tape.Add(inputs[..Playing.Length]); }
    void KeepKos() { foreach (var e in Match!.World.Events) if (e.Type == Ev.Ko) kos.Add((tape.Count - 1, e.Fighter, e.Other)); }

    /// For the self-test: several steps of a fight at once, without drawing them.
    public void Hurry(int steps) { for (int i = 0; i < steps && Match!.Phase != Phase.Over; i++) { if (i == steps - 1) { StepFight(); return; } var was = Match.Phase; Array.Clear(inputs); KeepInputs(was); Match.Step(inputs.AsSpan(0, Playing.Length)); if (was != Phase.Countdown) KeepKos(); if (Match.Phase == Phase.Over) { for (int k = 0; k < Views.Count; k++) { Views[k].Won = Match.Tallies[k].Place == 1; Views[k].Lost = !Views[k].Won; } } } }

    public void OpenReplays()
    {
        clips = kos.TakeLast(Most).ToList(); ClipsShown = clips.Count == 0; ClipsHonest = true; ClipEver = false;
        if (corner == null)
        {
            corner = new SubViewport { Size = new(960, 540), OwnWorld3D = false, Msaa3D = Viewport.Msaa.Msaa2X, RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled }; AddChild(corner);
            corner.AddChild(cornerCam = new Camera3D { Fov = Cam.Fov, Current = true });
        }
        GetViewport().Disable3D = true; Rewind();
    }

    /// The corner picture is small, so its camera stays closer and follows whoever is about to go.
    Vector3 cornerAt;
    void AimCorner()
    {
        if (cornerCam == null || !ClipPlaying || World.Fighters.Count <= ClipAbout.who) return;
        var (who, by) = ClipAbout; var f = World.Fighters[who]; var s = World.Stage; bool gone = f.State is State.Dead or State.Out; float dist = Math.Clamp(Cam.Position.Z * 0.66f, 11, 19);
        var p = gone ? new Vector3(cornerAt.X, cornerAt.Y, 0) : new(Math.Clamp(f.Pos.X, s.BlastLeft + 4, s.BlastRight - 4), Math.Clamp(f.Pos.Y + 1, s.BlastBottom + 3, s.BlastTop - 3), 0);
        if (!gone && by >= 0 && World.Fighters[by].State is not (State.Dead or State.Out)) p = p.Lerp(new(World.Fighters[by].Pos.X, World.Fighters[by].Pos.Y + 1, 0), 0.25f);
        cornerAt = cornerAt.Z == 0 ? new(p.X, p.Y, dist) : cornerAt.Lerp(new(p.X, p.Y, dist), 0.12f); cornerCam.Fov = Cam.Fov; cornerCam.Position = cornerAt + new Vector3(0, 0.5f, 0); cornerCam.LookAt(new(cornerAt.X, cornerAt.Y, 0), Vector3.Up);
    }

    void Rewind()
    {
        clip = 0; stepped = 0; ClipPlaying = false; corner!.RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled; if (clips.Count == 0) return;
        var m = Match!; again = new Match(Data, m.Rules, StageId, "balanced", m.Entrants, seed); again.World.Feel = m.World.Feel; again.Phase = Phase.Fight; again.Frame = 0; World = again.World;
        for (int i = 0; i < Views.Count; i++) Views[i].Follow(World.Fighters[i]); fx.Clear();
    }

    bool StepAgain()
    {
        again!.Step(stepped < tape.Count ? tape[stepped] : new InputFrame[Playing.Length]); stepped++;
        if (clip < clips.Count && stepped - 1 == clips[clip].step) { if (!World.Events.Any(e => e.Type == Ev.Ko && e.Fighter == clips[clip].who)) ClipsHonest = false; return true; }
        return false;
    }

    public void TickReplays()
    {
        if (ClipFlash > 0) ClipFlash--;
        if (clips.Count == 0 || !ClipsHonest || again == null) { ClipPlaying = false; if (!ClipsHonest) ClipsShown = true; return; }
        if (still > 0) { still--; return; }
        int at = clips[clip].step, from = Math.Max(at - Lead, clip > 0 ? clips[clip - 1].step + 1 : 0);
        if (!ClipPlaying)
        {
            // Hurry to just before it
            watch.Restart(); while (stepped < from && watch.ElapsedMilliseconds < 5) StepAgain();
            if (stepped < from) return;
            ClipPlaying = true; ClipEver = true; slow = 0; cornerAt = default; fx.Clear(); for (int i = 0; i < Views.Count; i++) Views[i].Follow(World.Fighters[i]);
            foreach (var v in Views) { v.Tick([]); v.Tick([]); }
            koFrames = 0; for (int i = 0; i < 120; i++) MoveCamera(); lastCam = camPos; shake = 0; corner!.RenderTargetUpdateMode = SubViewport.UpdateMode.Always;
        }
        if (stepped > at - 5 && stepped < at + 6 && ++slow % 3 != 0) return;       // slow for the moment itself
        if (StepAgain()) ClipFlash = 10;
        ShowStep(); AimCorner();
        bool close = clip + 1 < clips.Count && stepped >= clips[clip + 1].step - 20;
        if (stepped <= at + After && !close) return;
        ClipPlaying = false; still = 8;
        if (++clip >= clips.Count) { ClipsShown = true; still = 40; Rewind(); }
    }

    public void CloseReplays()
    {
        GetViewport().Disable3D = false; if (corner != null) corner.RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled;
        ClipPlaying = false; again = null; if (Match == null) return; World = Match.World; fx.Clear(); koFrames = 0; shake = 0;
        for (int i = 0; i < Views.Count; i++) { Views[i].Follow(World.Fighters[i]); Views[i].Won = Match.Tallies[i].Place == 1; Views[i].Lost = !Views[i].Won; Views[i].Tick([]); }
        for (int i = 0; i < 200; i++) MoveCamera(); lastCam = camPos;
    }
}
