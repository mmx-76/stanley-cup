using Godot;
using StanleyCup.Core;

namespace StanleyCup;

/// What is drawn over the finish show: who won, the knockouts again in the corner, and a sweep of colour to begin with.
public sealed partial class Screens
{
    FinishShow? show; int finishAt;
    const int Watch = 210;      // the winner's dance can't be skipped before this many frames, or a fight's last button presses would do it

    void OpenFinish(Match m)
    {
        over = m; finishAt = clock;
        AddChild(show = new FinishShow(Game, m, new((int)Size.X, (int)Size.Y))); Game.OpenReplays();
        Game.Sfx.Play("cheer", 0, 0); Game.Sfx.Play("dazzle", -4, 0);
    }

    void CloseFinish() { show?.QueueFree(); show = null; Game.CloseReplays(); }

    void TickFinish()
    {
        if (show == null) return;
        int t = clock - finishAt; if (show.Size != (Vector2I)Size) show.Size = (Vector2I)Size;
        show.Step(1 / 60f); Game.TickReplays();
        if (t == 26) Game.Sfx.Play("slam", -3, 0);
        // Long enough to see everything once, then on to the numbers
        if (t > 660 && Game.ClipsShown || t > 2700) EndFinish();
    }

    void EndFinish() { var m = over!; Go(Page.Results); ShowResults(m); }

    void DrawFinish()
    {
        if (show == null || over is not { } m) return;
        int t = clock - finishAt; DrawSetTransform(Vector2.Zero, 0, Vector2.One); DrawTextureRect(show.GetTexture(), new(Vector2.Zero, Size), false);
        float blink = MathF.Max(1 - t / 16f, 0.55f * (1 - show.Cut / 9f)); if (blink > 0) DrawRect(new(Vector2.Zero, Size), new(1, 1, 1, blink));
        DrawSetTransform(Shift, 0, Vector2.One * Fit);

        int first = Array.FindIndex(m.Tallies, x => x.Place == 1); string id = m.Entrants[first].Fighter; bool teams = m.Rules.Teams; var side = Overlay.Side[first];
        float x0 = -Shift.X / Fit - 60, x1 = 1660 + Shift.X / Fit, y0 = -Shift.Y / Fit, y1 = 900 + Shift.Y / Fit;
        void Blade(float left, float right, float top, float bottom, Color c) { if (right - left > 1) DrawPolygon([new(left + 70, top), new(right + 70, top), new(right, bottom), new(left, bottom)], [c]); }
        // Blades of colour rush across to open
        if (t < 34) for (int i = 0; i < 4; i++) { float a = Ease((t - i * 3) / 14f), b = Ease((t - 10 - i * 3) / 14f); Blade(Mathf.Lerp(x0 - 100, x1, b), Mathf.Lerp(x0 - 100, x1, a), y0 + (y1 - y0) * i / 4f, y0 + (y1 - y0) * (i + 1) / 4f, i % 2 == 0 ? side : Lettering.Fill(id)); }

        // The name, thrown onto a slanted band
        float come = Ease((t - 14) / 14f), high = 150, foot = 846; if (come > 0)
        {
            Blade(x0, Mathf.Lerp(x0, 930, come), foot - high - 8, foot + 8, side); Blade(x0, Mathf.Lerp(x0, 905, come), foot - high, foot, Lettering.Back(id).Darkened(0.45f) with { A = 0.94f }); Blade(x0, Mathf.Lerp(x0, 560, come), foot - high - 58, foot - high - 8, Gold);
            string who = teams ? $"{Overlay.TeamNames[m.Entrants[first].Team]} team wins!" : $"{m.Entrants[first].Name} wins!"; float shift = 500 * (1 - come);
            DrawString(Bold, new(50 - shift, foot - high - 20), who, HorizontalAlignment.Left, 500, Lettering.Fit(Bold, who, 38, 480), new("3a2208"));
        }
        if (t >= 22)
        {
            float land = t < 30 ? 1 + 1.8f * (1 - (t - 22) / 8f) : t < 42 ? 1 - 0.07f * MathF.Sin((t - 30) / 12f * MathF.PI) : 1; var names = Enumerable.Range(0, m.Entrants.Length).Where(i => m.Tallies[i].Place == 1).ToArray(); float each = 820f / names.Length;
            for (int i = 0; i < names.Length; i++) { int q = i; Zoomed(new(50 + each * (i + 0.5f), foot - high / 2), land, -0.025f, () => Lettering.Name(this, m.Entrants[names[q]].Fighter, m.World.Fighters[names[q]].Def.Name, new(-each / 2, 34), names.Length > 1 ? 70 : 112, HorizontalAlignment.Center, each - 24, 0.30f)); }
        }

        // The knockouts, in the corner
        if (Game.ClipCount > 0 && Game.ClipsHonest && t > 40)
        {
            float slide = 720 * (1 - Ease((t - 40) / 16f)); var r = new Rect2(942 + slide, 24, 620, 348.75f); int kick = Game.ClipFlash; if (kick > 0) r.Position += new Vector2(MathF.Sin(kick * 2.3f), MathF.Cos(kick * 3.1f)) * kick;
            DrawSetTransform(Shift + r.GetCenter() * Fit, 0.018f, Vector2.One * Fit); var o = new Rect2(-r.Size / 2, r.Size);
            Plate(new(o.Position - new Vector2(9, 9), o.Size + new Vector2(18, 74)), new(0.06f, 0.04f, 0.1f, 0.95f), 4, Gold, 10);
            if (Game.ClipEver && Game.ClipPicture is { } pic) DrawTextureRect(pic, o, false, Game.ClipPlaying ? Colors.White : new(0.45f, 0.42f, 0.55f)); else DrawRect(o, new(0.10f, 0.08f, 0.16f));
            if (kick > 0) DrawRect(o, new(1, 1, 1, kick / 14f));
            if (clock / 24 % 2 == 0) DrawCircle(o.Position + new Vector2(24, 26), 9, new("ff3b30")); Text(Bold, o.Position + new Vector2(42, 35), "Replay", 24, Colors.White, HorizontalAlignment.Left, -1, 6);
            Text(Bold, o.Position + new Vector2(0, 35), $"{Math.Min(Game.ClipNumber, Game.ClipCount)} of {Game.ClipCount}", 24, Gold, HorizontalAlignment.Right, o.Size.X - 14, 6);
            var (v, by) = Game.ClipAbout; string name = m.World.Fighters[v].Def.Name, line = by >= 0 && by != v ? $"{m.World.Fighters[by].Def.Name} knocks out {name}" : $"{name} falls"; Text(Bold, new(o.Position.X, o.End.Y + 40), line, Lettering.Fit(Bold, line, 28, o.Size.X - 20), Colors.White, HorizontalAlignment.Center, o.Size.X, 6);
            DrawSetTransform(Shift, 0, Vector2.One * Fit);
        }
        if (t > Watch) Text(Body, new(1100, 880), "Attack, A or Enter to carry on", 20, Colors.White, HorizontalAlignment.Right, 470, 6);
        hot.Add((new(x0, y0, x1 - x0, y1 - y0), () => { if (clock - finishAt > Watch) EndFinish(); }));
    }
}
