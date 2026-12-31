using System.Numerics;

namespace StanleyCup.Core;

public enum DummyMode { Stand, Jump, Shield, Dodge, Attack, Cpu, Return, Player2 }

/// The training dummy: how it behaves, and what damage it goes back to between hits.
public sealed class Practice
{
    public DummyMode Mode = DummyMode.Stand;
    public int Level = 5;
    /// Null leaves damage to build up. A number resets the dummy to it once it has recovered.
    public float? HoldDamage;
    public readonly ComboMeter Combo = new();
    int calm, turn;
    Cpu? cpu; int cpuLevel;

    public InputFrame Think(World w, Fighter d)
    {
        var i = new InputFrame();
        if (Mode == DummyMode.Player2) return i;
        if (Mode == DummyMode.Cpu) { if (cpu == null || cpuLevel != Level) cpu = new Cpu(cpuLevel = Level, 99); return cpu.Think(w, d); }
        cpu = null;
        var s = w.Stage;
        bool off = d.Pos.X < s.Left || d.Pos.X > s.Right;
        bool below = d.Pos.Y < s.Top;
        if (d.State == State.Down) i.Y = d.Frame > w.Rules.DownMin + 8 ? 1 : 0;
        // Everything but a plain stander finds its way back
        bool back = Mode != DummyMode.Stand && !d.Grounded && off;
        if (back && d.State == State.Ledge) { i.Y = 1; return i; }
        if (back && d.Actionable)
        {
            i.X = d.Pos.X < 0 ? 1 : -1;
            if (below && d.Vel.Y < 0)
            {
                if (d.JumpsLeft > 0) i.Jump = w.Tick % 4 < 2;
                else if (!d.UsedRecovery && d.Pos.Y < s.Top - 1) { i.Y = 1; i.X = 0; i.Special = w.Tick % 4 < 2; }
            }
            return i;
        }
        if (back) { i.X = d.Pos.X < 0 ? 1 : -1; return i; }
        if (d.State == State.Ledge) { i.Y = 1; return i; }
        var foe = w.Fighters[0]; float side = foe.Pos.X >= d.Pos.X ? 1 : -1, gap = MathF.Abs(foe.Pos.X - d.Pos.X);
        switch (Mode)
        {
            case DummyMode.Jump: i.Jump = d.Grounded && w.Tick % 30 < 8; break;
            case DummyMode.Shield: i.Shield = d.Grounded; break;
            case DummyMode.Dodge:
                // On the spot, then a roll away, then one towards
                if (!d.Grounded || !d.Actionable && !d.Shielding) break;
                i.Shield = true; if (d.Shielding && w.Tick % 40 > 20) { int k = turn % 3; if (k == 0) i.Y = -1; else i.X = k == 1 ? -side : side; }
                if (d.Shielding && w.Tick % 40 == 21) turn++;
                break;
            case DummyMode.Attack:
                if (!d.Grounded) break;
                if (gap > 1.3f) i.X = side * 0.5f; else { i.X = d.Facing == (int)side ? 0 : side * 0.5f; i.Attack = w.Tick % 24 < 3; }
                break;
        }
        return i;
    }

    public void AfterStep(World w, Fighter d)
    {
        Combo.Step(w, d);
        bool still = d.Grounded && d.State is State.Idle or State.Walk or State.Shield && d.Hitstop == 0 && d.GrabbedBy == null;
        calm = still ? calm + 1 : 0;
        if (HoldDamage is float v && calm >= 45) d.Damage = v;
    }
}

/// Counts hits in a row, and whether the target had a chance to get out between them.
public sealed class ComboMeter
{
    /// Hits this close together after the target could move still count as one string, marked escapable.
    public const int Grace = 40, Linger = 120;
    public int Hits, Best, Free, Gap;       // Gap: the longest time the target was free between hits, in frames
    public float Damage;
    int since;
    public bool Escapable => Gap > 0;
    public bool Showing => Hits > 1 && since < Linger;

    public void Clear() { Hits = Free = Gap = since = 0; Damage = 0; }

    static bool Stuck(World w, Fighter d) => d.Hitstop > 0 || d.State is State.Hitstun or State.Held or State.Released or State.Stunned or State.Tripped || d.State == State.Down && d.Frame <= w.Rules.DownMin;

    public void Step(World w, Fighter d)
    {
        since++;
        foreach (var e in w.Events)
        {
            if (e.Type == Ev.Ko && e.Fighter == d.Id) { Free = Grace + 1; continue; }
            if (e.Type != Ev.Hit || e.Fighter != d.Id || e.Other == d.Id) continue;
            if (Hits == 0 || Free > Grace) { Hits = 0; Damage = 0; Gap = 0; }
            else Gap = Math.Max(Gap, Free);
            Hits++; Damage += e.Value; Free = 0; since = 0; Best = Math.Max(Best, Escapable ? 0 : Hits);
        }
        if (Hits > 0) Free = Stuck(w, d) ? Free : Free + 1;
    }
}
