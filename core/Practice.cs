using System.Numerics;

namespace StanleyCup.Core;

public enum DummyMode { Stand, Return, Player2 }

/// The practice dummy: how it behaves, and what damage it goes back to between hits.
public sealed class Practice
{
    public DummyMode Mode = DummyMode.Stand;
    /// Null leaves damage to build up. A number resets the dummy to it once it has recovered.
    public float? HoldDamage;
    int calm;

    public InputFrame Think(World w, Fighter d)
    {
        var i = new InputFrame();
        if (Mode == DummyMode.Player2) return i;
        var s = w.Stage;
        bool off = d.Pos.X < s.Left || d.Pos.X > s.Right;
        bool below = d.Pos.Y < s.Top;
        if (d.State == State.Down) i.Y = d.Frame > w.Rules.DownMin + 8 ? 1 : 0;
        if (Mode == DummyMode.Return && !d.Grounded && off && d.Actionable)
        {
            i.X = d.Pos.X < 0 ? 1 : -1;
            if (below && d.Vel.Y < 0)
            {
                if (d.JumpsLeft > 0) i.Jump = w.Tick % 4 < 2;
                else if (!d.UsedRecovery && d.Pos.Y < s.Top - 1) { i.Y = 1; i.X = 0; i.Special = w.Tick % 4 < 2; }
            }
        }
        else if (Mode == DummyMode.Return && !d.Grounded && off) i.X = d.Pos.X < 0 ? 1 : -1;
        return i;
    }

    public void AfterStep(Fighter d)
    {
        bool still = d.Grounded && d.State == State.Idle && d.Hitstop == 0 && d.GrabbedBy == null;
        calm = still ? calm + 1 : 0;
        if (HoldDamage is float v && calm >= 45) d.Damage = v;
    }
}
