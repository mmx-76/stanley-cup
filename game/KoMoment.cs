using Godot;
using StanleyCup.Core;

namespace StanleyCup;

/// The moment a hit is certain to knock someone out. With two fighters left the camera dives in and tilts, the fight slows for half a second and lightning strikes behind them:
/// blue when it takes a life, red when it wins the match. With more still fighting it is only a small flash, so nobody else is interrupted.
public sealed partial class Main
{
    public const int MomentFrames = 40, MomentSlow = 30, MomentGap = 4;
    int moment, sinceStep; Vector3 momentAt; float tilt, lastTilt, tiltTo; readonly float[] struck = new float[4];   // damage when last looked at, so each hit is judged once
    public int Moment => moment;
    public bool MomentRed { get; private set; }
    public int MomentsBig, MomentsSmall;
    bool MomentSlows => moment > MomentFrames - MomentSlow;

    void ClearMoment() { moment = sinceStep = 0; tilt = lastTilt = 0; Array.Fill(struck, -1); fx.EndStorm(); }

    void WatchKos()
    {
        foreach (var f in World.Fighters)
        {
            if (!f.AboutToFly) { struck[f.Id] = -1; continue; }
            if (struck[f.Id] == f.Damage) continue;
            struck[f.Id] = f.Damage; if (moment == 0 && f.SureKo()) StartMoment(f);
        }
    }

    void StartMoment(Fighter f)
    {
        bool last = f.Lives == 1; var left = World.Fighters.Where(o => o.State != State.Out && !(last && o == f)).Select(o => o.Team).Distinct().Count();
        bool wins = last && left == 1; var by = f.LastHitBy >= 0 && f.LastHitBy != f.Id ? World.Fighters[f.LastHitBy] : f;
        var at = new Vector3(f.Pos.X, f.Pos.Y + f.Def.Height * 0.5f, 0);
        if (World.Fighters.Count(o => o.State != State.Out) > 2) { MomentsSmall++; fx.Glint(at, wins); return; }
        MomentsBig++; MomentRed = wins; moment = MomentFrames;
        bool near = MathF.Abs(by.Pos.X - f.Pos.X) < 4 && MathF.Abs(by.Pos.Y - f.Pos.Y) < 3;
        var with = near ? new Vector3(by.Pos.X, by.Pos.Y + by.Def.Height * 0.5f, 0) : at;
        momentAt = at.Lerp(with, 0.45f); tiltTo = (f.Pos.X >= by.Pos.X ? 1 : -1) * 0.13f;
        fx.Storm(momentAt, wins, World.Stage.Top); Sfx.Play(wins ? "thunder_win" : "thunder", 1, 0.02f);
    }

    /// Whether this tick should be left out, to slow the fight down.
    bool SkipForMoment() => moment > 0 && MomentSlows && (MomentFrames - moment) % MomentGap != 0;

    void TickMoment(ref Vector3 want, ref float speed)
    {
        lastTilt = tilt;
        if (moment > 0)
        {
            moment--;
            if (moment > MomentFrames - MomentSlow - 2)
            {
                float dist = 5.6f / (2 * MathF.Tan(Mathf.DegToRad(Cam.Fov / 2)));
                want = new Vector3(momentAt.X, momentAt.Y + 0.1f, dist); speed = 0.3f;
            }
        }
        tilt = Mathf.Lerp(tilt, MomentSlows ? tiltTo : 0, MomentSlows ? 0.28f : 0.14f);
    }
}
