using Godot;
using StanleyCup.Core;

namespace StanleyCup;

/// Dodges along the ground that each fighter does in his or her own way. How far, how long and how safe is the same for everyone; only the pace and the look change.
public sealed partial class FighterView
{
    /// How far through the moving part of a roll the fighter is: 0 at the start, 1 when it stops, and past 1 while getting up. Below 0 when not rolling.
    public float RollAt => F.State switch { State.Roll => F.Frame / (float)(F.Rules.DodgeRollFrames - 8), State.GetupRoll or State.TechRoll => F.Frame / (float)(F.Rules.RollFrames - 5), _ => -1 };
    public string RollStyle => RollAt < 0 ? "" : F.Def.Roll.Style;

    /// Goes through poses by time. Each has the moment it is reached.
    static Pose Through(float t, params (float at, Pose pose)[] keys)
    {
        for (int i = 1; i < keys.Length; i++) if (t < keys[i].at) { float u = Math.Clamp((t - keys[i - 1].at) / (keys[i].at - keys[i - 1].at), 0, 1); return Pose.Lerp(keys[i - 1].pose, keys[i].pose, u * u * (3 - 2 * u)); }
        return keys[^1].pose.Copy();
    }

    Pose OwnRoll()
    {
        float t = RollAt; Pose p; var stand = book["guard"]; var squat = book["squat"];
        switch (F.Def.Roll.Style)
        {
            case "commando":
                // Down on one shoulder, over in a tight ball, and up on one knee with the knives ready
                p = Through(t, (0, squat), (0.20f, book["roll_dive"]), (0.36f, book["roll_tuck"]), (0.80f, book["roll_tuck"]), (1.02f, book["roll_kneel"]), (1.16f, book["roll_kneel"]), (1.36f, stand));
                float over = Math.Clamp((t - 0.10f) / 0.84f, 0, 1); p.Flip = over >= 1 ? 0 : -360 * over; break;
            case "jet":
                // A crouch while it lights, a low flight on it, then heels down and a skid
                p = Through(t, (0, squat), (0.12f, book["roll_light"]), (0.30f, book["roll_fly"]), (0.80f, book["roll_fly"]), (1.0f, book["roll_skid"]), (1.14f, book["roll_skid"]), (1.36f, stand)); break;
            default:
                // Beer on the floor, then down on the belly and along it
                p = Through(t, (0, stand), (0.10f, book["roll_throw"]), (0.24f, book["roll_throw"]), (0.40f, book["roll_slide"]), (0.98f, book["roll_slide"]), (1.16f, book["roll_push"]), (1.36f, stand)); break;
        }
        // Always facing the way it goes, even when it goes backwards
        if (t < 1 && F.RollDir != F.Facing) p.Spin += F.Facing > 0 ? -124 : 124;
        return p;
    }
}
