using Godot;
using StanleyCup.Core;

namespace StanleyCup;

/// What everyone has left, shown large for a moment after a life is lost. The fight goes on behind it.
public sealed partial class Overlay
{
    const int RemindWait = 14, RemindLong = 92;
    int remind = -1, remindWho;
    /// Showing the lives now, for the tests.
    public bool Reminding => remind >= RemindWait;

    void TickStocks(World w)
    {
        if (remind >= 0 && ++remind > RemindWait + RemindLong) remind = -1;
        if (Game.Match is not { Phase: Core.Phase.Fight } m || m.Rules.Timed) { remind = -1; return; }
        foreach (var e in w.Events) if (e.Type == Ev.Ko) { remind = 0; remindWho = e.Fighter; }
    }

    void DrawStocks(World w)
    {
        if (!Reminding) return;
        int t = remind - RemindWait; float come = 1 - MathF.Pow(1 - MathF.Min(1, t / 9f), 3), a = MathF.Min(come, Math.Clamp((RemindLong - t) / 22f, 0, 1)), pop = 1 + 0.45f * MathF.Pow(1 - MathF.Min(1, t / 11f), 2);
        Color ink = new(0.05f, 0.04f, 0.08f, 0.62f * a), white = new(1, 1, 1, a); int n = w.Fighters.Count;
        void Number(Fighter f, Vector2 mid, int size, Color c)
        {
            int s = (int)(size * (f.Id == remindWho ? pop : 1)); string x = $"{Math.Max(0, f.Lives)}"; float wide = s * 2;
            Text(Bold, new(mid.X - wide / 2, mid.Y + s * 0.36f), x, s, c with { A = a }, HorizontalAlignment.Center, wide, s / 7);
        }
        void Heads(Fighter f, float x, float y, float size, float room, int way)
        {
            int lives = Math.Max(0, f.Lives); float step = lives > 1 ? MathF.Min(size * 1.06f, (room - size) / (lives - 1)) : 0;
            for (int k = lives - 1; k >= 0; k--) DrawTextureRect(Head(who[f.Id].id), new(x + way * (k * step + size / 2) - size / 2, y - size / 2, size, size), false, white);
        }
        if (n == 2)
        {
            // One on one: a strip from each side, the number standing out of it and the heads beside it
            float y = Size.Y * 0.47f, slide = (1 - come) * 260, end = Size.X * 0.375f;
            foreach (int way in Ways)
            {
                var f = w.Fighters[way < 0 ? 0 : 1]; float X(float v) => way < 0 ? v - slide : Size.X - v + slide;
                DrawColoredPolygon([new(X(-300), y - 4), new(X(end), y - 4), new(X(end + 38), y + 88), new(X(-300), y + 88)], ink);
                DrawColoredPolygon([new(X(-300), y + 88), new(X(end + 38), y + 88), new(X(end + 41), y + 95), new(X(-300), y + 95)], Side[f.Id] with { A = a });
                Number(f, new(X(end - 72), y + 2), 210, Colors.White); Heads(f, X(end - 168), y + 43, 62, end - 200, way);
            }
            DrawRect(new(Size.X / 2 - 50, y - 16, 100, 36), ink with { A = a }); DrawRect(new(Size.X / 2 - 42, y - 8, 84, 20), white);
            return;
        }
        // Three or four: one smaller number each, in their colour, above the middle so the fight stays in sight
        float cell = 218, left = (Size.X - n * cell) / 2, top = Size.Y * 0.19f - (1 - come) * 40;
        DrawColoredPolygon([new(left - 30, top + 30), new(left + n * cell + 8, top + 30), new(left + n * cell + 30, top + 128), new(left - 8, top + 128)], ink);
        foreach (var f in w.Fighters)
        {
            float x = left + f.Id * cell; bool out_ = f.Lives <= 0; var c = out_ ? new("8d8798") : Side[f.Id].Lightened(0.15f);
            Number(f, new(x + cell / 2, top + 42), 104, c); Heads(f, x + cell / 2 - Spread(f, 34, cell - 40) / 2, top + 106, 34, cell - 40, 1);
        }
    }

    static readonly int[] Ways = [-1, 1];
    static float Spread(Fighter f, float size, float room) { int l = Math.Max(0, f.Lives); return l < 2 ? size : size + MathF.Min(size * 1.06f, (room - size) / (l - 1)) * (l - 1); }
}
