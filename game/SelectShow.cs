using Godot;
using StanleyCup.Core;

namespace StanleyCup;

/// How Champion Selection looks and moves. Who has picked what is in ScreenSelect.cs.
/// The boxes share the width between whoever is there: people playing get the most, controllers waiting to join some, empty places little.
public sealed partial class Screens
{
    const float Slant = 0.12f, PanelTop = 468, PanelHigh = 374;
    readonly float[] share = [1, 1, 1, 1], swell = new float[Main.Roster.Length]; readonly int[] joinAt = new int[4], pickAt = new int[4], turnAt = new int[4]; readonly bool[] wasOn = new bool[4], wasSet = new bool[4]; readonly string[] wasShown = ["", "", "", ""];
    int allAt = -999; bool wasAll;
    sealed class Shard { public Vector2 P, V; public Color C; public float Size, Turn, Spin; public int Age, Life; }
    readonly List<Shard> shards = [];

    static float Ease(float t) { t = Math.Clamp(t, 0, 1); return 1 - MathF.Pow(1 - t, 3); }
    static float Pop(float t) { t = Math.Clamp(t, 0, 1); return 1 + 2.6f * MathF.Pow(t - 1, 3) + 1.6f * MathF.Pow(t - 1, 2); }     // goes a little too far, then settles
    int Places => InTournament ? 2 : 4;
    /// Controllers that are plugged in but not playing yet.
    List<int> Waiting => InTournament ? [] : Enumerable.Range(2, 4).Where(d => Controls.Connected(d) && SlotOf(d) < 0).ToList();

    static Rect2 CellRect(int i) => new(101 + RowGap(i) * 140.6f + i % Cols * 140.6f, 146 + i / Cols * 156, 134, 146);
    public Rect2 CellAt(int i) => CellRect(i);
    public Rect2 PanelAt(int i) => PanelRect(i);
    Rect2 PanelRect(int i)
    {
        float gap = 16, room = 1500 - gap * (Places - 1), all = 0, x = 50; for (int k = 0; k < Places; k++) all += share[k];
        for (int k = 0; k < i; k++) x += room * share[k] / all + gap; return new(x, PanelTop, i < Places ? room * share[i] / all : 0, PanelHigh);
    }

    void ResetShow()
    {
        shards.Clear(); allAt = -999; wasAll = AllReady;
        for (int i = 0; i < 4; i++) { joinAt[i] = clock - 6 + i * 2; pickAt[i] = turnAt[i] = -999; wasOn[i] = Slots[i].On; wasSet[i] = Slots[i].On && Slots[i].Ready; wasShown[i] = Slots[i].On ? Shown(i) : ""; share[i] = 1; }
    }

    void TickShow()
    {
        var waiting = Waiting; int empty = 0;
        for (int i = 0; i < Places; i++)
        {
            var s = Slots[i]; float want = s.On ? s.Ready ? 1.08f : 1 : InTournament ? 1 : empty++ < waiting.Count ? 0.66f : 0.58f; share[i] += (want - share[i]) * 0.14f;
            if (s.On && !wasOn[i]) { joinAt[i] = clock; var r = PanelRect(i); Burst(r.GetCenter(), Panel(i), 16, 9); }
            string id = s.On ? Shown(i) : ""; if (s.On && id != wasShown[i]) turnAt[i] = clock;
            bool set = s.On && s.Ready; if (set && (!wasSet[i] || id != wasShown[i])) Picked(i, id);
            wasOn[i] = s.On; wasSet[i] = set; wasShown[i] = id;
            if (clock - pickAt[i] == 16) { var r = PanelRect(i); Burst(new(r.GetCenter().X, r.End.Y - 50), Lettering.Fill(id), 22, 13); }
        }
        bool all = AllReady && pickAt.Max() < clock - 48; if (all && !wasAll) { allAt = clock; Game.Sfx.Play("hit_heavy", -7, 0); } wasAll = all;
        for (int i = 0; i < Main.Roster.Length; i++) { bool on = Over(CellRect(i)) || marks.Values.Any(m => m.Zone == Zone.Grid && m.Cell == i); swell[i] += ((on ? 1 : 0) - swell[i]) * 0.28f; }
        for (int i = shards.Count - 1; i >= 0; i--) { var s = shards[i]; if (++s.Age > s.Life) { shards.RemoveAt(i); continue; } s.P += s.V; s.V = s.V * 0.93f + new Vector2(0, 0.32f); s.Turn += s.Spin; }
    }

    void Picked(int i, string id)
    {
        pickAt[i] = clock; stands[i].Put(Game, id, SkinOf(i)); stands[i].Flourish(); Game.Sfx.Play("pick", -5, 0.03f);
        var c = CellRect(CellOf(id)); Burst(c.GetCenter(), Lettering.Fill(id), 14, 10);
    }

    void Burst(Vector2 at, Color c, int n, float fast)
    {
        for (int k = 0; k < n && shards.Count < 160; k++) { float a = k * MathF.Tau / n + Random.Shared.NextSingle() * 0.4f, v = fast * (0.5f + 0.7f * Random.Shared.NextSingle()); shards.Add(new() { P = at, V = new(MathF.Cos(a) * v * 1.5f, MathF.Sin(a) * v - 2), C = k % 3 == 0 ? Colors.White : c, Size = 7 + 15 * Random.Shared.NextSingle(), Turn = a, Spin = 0.25f * (Random.Shared.NextSingle() - 0.5f), Life = 24 + Random.Shared.Next(18) }); }
    }

    // ---------------------------------------------------------------- slanted shapes

    static Vector2 Lean(Rect2 r, float x, float y) => new(x + (r.GetCenter().Y - y) * Slant, y);
    static Vector2[] Shape(Rect2 r) => [Lean(r, r.Position.X, r.Position.Y), Lean(r, r.End.X, r.Position.Y), Lean(r, r.End.X, r.End.Y), Lean(r, r.Position.X, r.End.Y)];
    void Slab(Rect2 r, Color top, Color? bottom = null) { if (r.Size.X < 1 || r.Size.Y < 1) return; var b = bottom ?? top; DrawPolygon(Shape(r), [top, top, b, b]); }
    /// Part of a slanted box: from x0 to x1 across it, cut off at its sides.
    void Strip(Rect2 r, float x0, float x1, Color top, Color bottom) { x0 = Math.Clamp(x0, 0, r.Size.X); x1 = Math.Clamp(x1, 0, r.Size.X); if (x1 - x0 < 1) return; DrawPolygon([Lean(r, r.Position.X + x0, r.Position.Y), Lean(r, r.Position.X + x1, r.Position.Y), Lean(r, r.Position.X + x1, r.End.Y), Lean(r, r.Position.X + x0, r.End.Y)], [top, top, bottom, bottom]); }
    void Inside(Vector2[] box, Vector2[] shape, Color c) { foreach (var p in Geometry2D.IntersectPolygons(box, shape)) if (p.Length >= 3 && Geometry2D.TriangulatePolygon(p).Length > 0) DrawColoredPolygon(p, c); }
    void Zoomed(Vector2 about, float scale, float turn, Action draw) { DrawSetTransform(Shift + about * Fit, turn, Vector2.One * Fit * scale); draw(); DrawSetTransform(Shift, 0, Vector2.One * Fit); }

    // ---------------------------------------------------------------- what kind of fighter

    static Color ClassColour(string c) => new(c switch { "Heavy" => "d8392b", "Nimble" => "1fa85a", "Ranged" => "2f7fe0", _ => "d99a12" });

    /// The class as a coloured badge with its own little sign: a weight, a dart, a target or a star.
    void Badge(Rect2 b, string kind)
    {
        var c = ClassColour(kind); float h = b.Size.Y; Slab(b.Grow(2), Colors.White); Slab(b, c, c.Darkened(0.25f)); var o = b.Position + new Vector2(h * 0.72f, h / 2); float z = h * 0.30f; var w = Colors.White;
        switch (kind)
        {
            case "Heavy": DrawColoredPolygon([o + new Vector2(-z * 0.6f, -z * 0.3f), o + new Vector2(z * 0.6f, -z * 0.3f), o + new Vector2(z, z), o + new Vector2(-z, z)], w); DrawArc(o + new Vector2(0, -z * 0.55f), z * 0.4f, 0, MathF.Tau, 16, w, z * 0.28f, true); break;
            case "Nimble": foreach (float x in new[] { -0.55f, 0.25f }) DrawPolyline([o + new Vector2(z * (x - 0.3f), -z * 0.8f), o + new Vector2(z * (x + 0.5f), 0), o + new Vector2(z * (x - 0.3f), z * 0.8f)], w, z * 0.38f, true); break;
            case "Ranged": DrawArc(o, z * 0.85f, 0, MathF.Tau, 24, w, z * 0.26f, true); DrawCircle(o, z * 0.32f, w); break;
            default: { var p = new Vector2[10]; for (int i = 0; i < 10; i++) { float a = -MathF.PI / 2 + i * MathF.PI / 5, d = i % 2 == 0 ? z * 1.15f : z * 0.5f; p[i] = o + new Vector2(MathF.Cos(a), MathF.Sin(a)) * d; } DrawColoredPolygon(p, w); break; }
        }
        float x0 = b.Position.X + h * 1.2f, room = b.End.X - x0 - h * 0.25f; Text(Bold, new(x0, b.Position.Y + h * 0.74f), kind, Lettering.Fit(Bold, kind, (int)(h * 0.70f), room), Colors.White, HorizontalAlignment.Center, room, Math.Max(3, (int)(h * 0.16f)));
    }

    /// Three words for them, what they are good at and what they are not.
    void DrawBio(string id, Rect2 r, float bottom)
    {
        if (!Game.Bios.TryGetValue(id, out var bio)) return; const float tall = 86; float y = bottom - tall; Vector2 At(float x, float yy) => Lean(r, x, yy);
        DrawPolygon([At(r.Position.X, y), At(r.End.X, y), At(r.End.X, bottom), At(r.Position.X, bottom)], [new(0.04f, 0.03f, 0.08f, 0.55f), new(0.04f, 0.03f, 0.08f, 0.55f), new(0.04f, 0.03f, 0.08f, 0.86f), new(0.04f, 0.03f, 0.08f, 0.86f)]);
        // Each word in its own box, as wide as its word needs
        float w = r.Size.X - 28, left = At(r.Position.X, y + 18).X + 12, gap = 7, room = w - gap * (bio.Tags.Length - 1); var need = bio.Tags.Select(q => 22 + Bold.GetStringSize(q, HorizontalAlignment.Left, -1, 18).X).ToArray(); float each = need.Sum(), spare = MathF.Max(0, room - each) / Math.Max(1, need.Length), squeeze = MathF.Min(1, room / each), x1 = left; var tint = Lettering.Fill(id);
        for (int i = 0; i < need.Length; i++)
        {
            var chip = new Rect2(x1, y + 5, need[i] * squeeze + spare, 27); x1 += chip.Size.X + gap; Slab(chip, tint); Slab(chip.Grow(-2), Lettering.Back(id).Darkened(0.55f), Lettering.Back(id).Darkened(0.75f));
            Text(Bold, new(chip.Position.X + 5, chip.Position.Y + 20), bio.Tags[i], Lettering.Fit(Bold, bio.Tags[i], 18, chip.Size.X - 14), Colors.White, HorizontalAlignment.Center, chip.Size.X - 10, 4);
        }
        foreach (var (line, good, dy) in new[] { (bio.Pro, true, 55f), (bio.Con, false, 78f) })
        {
            float x = At(r.Position.X, y + dy).X + 18; var c = new Color(good ? "4fd268" : "ff6a5a"); var m = new Vector2(x + 9, y + dy - 6); DrawCircle(m, 10, c); DrawRect(new(m.X - 6, m.Y - 1.75f, 12, 3.5f), Colors.White); if (good) DrawRect(new(m.X - 1.75f, m.Y - 6, 3.5f, 12), Colors.White);
            Text(Body, new(x + 27, y + dy), line, Lettering.Fit(Body, line, 19, w - 50), Colors.White, HorizontalAlignment.Left, -1, 5);
        }
    }

    // ---------------------------------------------------------------- the page

    void DrawSelect()
    {
        DrawBackdrop();
        Text(Bold, new(0, 60), bout != null ? $"{Cup!.NameOf(bout.A)} against {Cup.NameOf(bout.B)}" : "Champion Selection", 48, Gold, HorizontalAlignment.Center, 1600, 14);
        var r = Game.Prefs; var bar = new Rect2(330, 78, 940, 46); bool ruled = marks.Values.Any(m => m.Zone == Zone.Rules);
        if (ruled) Slab(bar.Grow(4), Gold); Slab(bar, ruled || Over(bar) ? new Color("e0602f") : Card);
        string rules = $"{(r.Timed ? "Timed" : $"Stock, {r.Lives} {(r.Lives == 1 ? "life" : "lives")}")}   ·   {r.Minutes} minutes   ·   {(TeamsOn ? "Teams" : InTournament ? "One against one" : "Free for all")}" + (TeamsOn && r.TeamDamage ? "   ·   Team damage" : "") + (r.Items ? "   ·   Items" : "") + (r.Hazards ? "   ·   Hazards" : "") + "      (change)";
        Text(Bold, new(340, 109), rules, Lettering.Fit(Bold, rules, 21, 900), Colors.White, HorizontalAlignment.Center, 920, 5);
        hot.Add((bar, () => { Go(Page.Rules); back.Push(Page.Select); }));

        foreach (int i in Enumerable.Range(0, Main.Roster.Length).OrderBy(i => swell[i])) DrawCell(i);
        // Everyone's marker: a coloured frame with a tab, stacked so shared cells stay readable
        var seen = new int[Main.Roster.Length]; var tabs = new List<Action>();
        foreach (var m in marks.Values)
        {
            if (m.Zone != Zone.Grid) continue;
            int t = m.Target, layer = seen[m.Cell]++; var c = CellRect(m.Cell).Grow(7 * swell[m.Cell] + 3 - layer * 7); var col = Panel(t); var p = Shape(c); float glow = 0.75f + 0.25f * MathF.Sin(clock * 0.15f + t);
            DrawPolyline([.. p, p[0], p[1]], col.Lightened(0.2f * glow), 7, true);
            var tab = new Rect2(CellRect(m.Cell).Position + new Vector2(16 + layer * 50, -16), new(Slots[t].Cpu > 0 ? 66 : 46, 28)); tabs.Add(() => { Slab(tab.Grow(2), Colors.White); Slab(tab, col); Text(Bold, tab.Position + new Vector2(0, 21), Slots[t].Cpu > 0 ? "CPU" : $"P{t + 1}", 18, Colors.White, HorizontalAlignment.Center, tab.Size.X, 5); });
        }
        foreach (var draw in tabs) draw();
        for (int i = 0; i < Places; i++) DrawBeam(i);
        for (int i = 0; i < Places; i++) DrawPanel(i);
        foreach (var s in shards)
        {
            float k = 1 - s.Age / (float)s.Life; var a = new Vector2(MathF.Cos(s.Turn), MathF.Sin(s.Turn)) * s.Size * (0.4f + k); var b = new Vector2(-a.Y, a.X) * 0.34f; DrawColoredPolygon([s.P + a, s.P + b, s.P - a * 0.7f, s.P - b], s.C with { A = MathF.Min(1, k * 1.6f) });
        }
        if (AllReady && wasAll) DrawReady();
        Foot($"Attack ({Game.Keys.Cap(0, "attack")} or {Game.Keys.Cap(1, "attack")}) or A joins, then picks.   Special goes back, jump picks at random.   The mouse can set up every box.   Esc leaves.");
    }

    /// The colours of whoever is there, each above their own box, always drifting.
    void DrawBackdrop()
    {
        float l = -Shift.X / Fit - 160, w = 1600 - 2 * l, up = -Shift.Y / Fit; var all = new Rect2(l, up, w, 900 - 2 * up); Slab(all, new("191430"), new("0b0818"));
        for (int i = 0; i < Places; i++)
        {
            var p = PanelRect(i); float x0 = i == 0 ? l : p.Position.X - 8, x1 = i == Places - 1 ? l + w : p.End.X + 8; var c = Slots[i].On ? Lettering.Back(Shown(i)) : new Color("2b2446"); float glow = Slots[i].On ? 1 : 0.4f; var box = new Rect2(x0, all.Position.Y, x1 - x0, all.Size.Y);
            Slab(box, c.Darkened(0.62f) with { A = 0.75f * glow }, c.Darkened(0.2f) with { A = 0.85f * glow });
            for (int k = 0; k < 3; k++) { float wide = 30 + 34 * k, at = (clock * (0.5f + 0.35f * k) + k * 173 + i * 61) % (box.Size.X + 260) - 130; Strip(box, at, at + wide, c.Lightened(0.2f) with { A = 0 }, c.Lightened(0.3f) with { A = 0.16f * glow }); }
        }
        for (int k = 0; k < 34; k++) { float n = k * 0.6180f % 1, m = k * 0.3547f % 1, y = 900 - (clock * (0.35f + n * 0.9f) + k * 97) % 960; var at = new Vector2(l + w * m + 18 * MathF.Sin(clock * 0.012f + k), y); float z = 2 + 4 * n; DrawColoredPolygon([at + new Vector2(0, -z), at + new Vector2(z * 0.6f, 0), at + new Vector2(0, z), at - new Vector2(z * 0.6f, 0)], Gold with { A = 0.10f + 0.22f * n }); }
        Slab(new(l, 132, w, 328), new Color(0, 0, 0, 0.30f), new Color(0, 0, 0, 0.12f));
    }

    void DrawCell(int i)
    {
        int k = i; var home = CellRect(i); string id = Main.Roster[i]; float s = swell[i], enter = Pop((clock - opened + 3 - i % Cols * 0.7f - i / Cols * 1.5f) / 9f); var c = home.Grow(9 * s - 40 * (1 - MathF.Min(1, enter))); var col = Lettering.Back(id); if (enter <= 0.05f) return;
        int hit = Enumerable.Range(0, 4).Where(p => Slots[p].On && Shown(p) == id).Select(p => clock - pickAt[p]).Where(t => t >= 0).DefaultIfEmpty(999).Min(); var taken = Enumerable.Range(0, 4).Where(p => Slots[p].On && Slots[p].Ready && Slots[p].Fighter == id).ToArray();
        Slab(new(c.Position + new Vector2(5, 7), c.Size), new Color(0, 0, 0, 0.45f)); Slab(c.Grow(2.5f), taken.Length > 0 ? Panel(taken[0]) : col.Lightened(0.25f + 0.3f * s)); Slab(c, col.Darkened(0.55f - 0.35f * s), col.Lightened(0.08f * s));
        // A glint runs over the whole grid now and then, and across a cell when somebody comes to it
        float shine = (clock * 3.2f - i % Cols * 46 - i / Cols * 30) % 1500 - 60; Strip(c, shine, shine + 26, new(1, 1, 1, 0.20f), new(1, 1, 1, 0.04f));
        if (Pics.Face(id, 0) is { } face) { var a = new Rect2(c.GetCenter().X - 84 - 8 * s, c.Position.Y - 6 - 8 * s, 168 + 16 * s, 126 + 12 * s); DrawTextureRectRegion(face, a, new(10, 10, 236, 177), taken.Length > 0 && s < 0.5f ? new(0.72f, 0.72f, 0.8f) : Colors.White); }
        var strip = new Rect2(c.Position.X, c.End.Y - 32, c.Size.X, 32); DrawPolygon([Lean(c, strip.Position.X, strip.Position.Y), Lean(c, strip.End.X, strip.Position.Y), Lean(c, strip.End.X, strip.End.Y), Lean(c, strip.Position.X, strip.End.Y)], [new(0, 0, 0, 0.25f), new(0, 0, 0, 0.25f), new(0, 0, 0, 0.65f), new(0, 0, 0, 0.65f)]);
        Lettering.Name(this, id, Game.Data.Fighters[id].Name, new(c.Position.X + 2, c.End.Y - 9), 25 + (int)(3 * s), HorizontalAlignment.Center, c.Size.X - 20);
        if (taken.Length == 0) { string kind = Game.Data.Fighters[id].Class; Badge(new(c.End.X - (kind.Length > 7 ? 96 : 78), c.Position.Y + 5, kind.Length > 7 ? 90 : 72, 20), kind); }
        for (int q = 0; q < taken.Length; q++) { var tag = new Rect2(c.End.X - 50 - q * 44, c.Position.Y - 6, 42, 24); Slab(tag, Panel(taken[q])); Text(Bold, tag.Position + new Vector2(0, 19), Slots[taken[q]].Cpu > 0 ? "CPU" : $"P{taken[q] + 1}", 15, Colors.White, HorizontalAlignment.Center, 42, 4); }
        if (hit < 26) { float t = hit / 26f; var ring = Shape(c.Grow(64 * Ease(t))); DrawPolyline([.. ring, ring[0], ring[1]], Lettering.Fill(id) with { A = 1 - t }, 12 * (1 - t) + 1, true); Slab(c, new Color(1, 1, 1, 0.24f * (1 - t))); }
        hot.Add((home, () => ClickFighter(k)));
    }

    Color Panel(int i) => TeamsOn ? Overlay.Palette[Slots[i].Team] : Game.SideColours(Slots)[i];

    /// A streak of light from the picture picked down to the box it fills.
    void DrawBeam(int i)
    {
        int t = clock - pickAt[i]; if (t is < 0 or > 14 || !Slots[i].On) return; var from = CellRect(CellOf(Shown(i))).GetCenter(); var r = PanelRect(i); var to = new Vector2(r.GetCenter().X, r.Position.Y + 60); float head = Ease(t / 7f), tail = Ease((t - 5) / 9f); var a = from.Lerp(to, tail); var b = from.Lerp(to, head); var n = (to - from).Orthogonal().Normalized(); var c = Lettering.Fill(Shown(i));
        if (a.DistanceTo(b) > 4) { DrawPolygon([a, b + n * 46, b - n * 46], [c with { A = 0 }, c with { A = 0.7f }, c with { A = 0.7f }]); DrawPolygon([a, b + n * 14, b - n * 14], [new(1, 1, 1, 0), Colors.White, Colors.White]); }
    }

    void DrawPanel(int i)
    {
        var s = Slots[i]; int k = i, t = clock - pickAt[i]; var r = PanelRect(i); float arrive = Pop((clock - joinAt[i]) / 16f); r.Position += new Vector2(0, 60 * (1 - arrive)); if (t is >= 16 and < 28) r.Position += new Vector2(MathF.Sin(t * 2.6f) * 5, MathF.Cos(t * 3.1f) * 6) * (1 - (t - 16) / 12f);
        var on = marks.Where(m => m.Value.Zone == Zone.Panels && m.Value.Panel == i).Select(m => m.Key == Host ? Host : SlotOf(m.Key)).OrderByDescending(x => x).ToList(); float pulse = 0.5f + 0.5f * MathF.Sin(clock * 0.09f + i);
        hot.Add((PanelRect(i), () => ClickBox(k)));
        if (on.Count > 0) Slab(r.Grow(8), on[0] == Host ? Colors.White with { A = 0.5f + 0.4f * pulse } : Overlay.Palette[on[0]].Lightened(0.35f * pulse));
        if (!s.On) { DrawEmpty(i, r, pulse); return; }

        string id = Shown(i); var f = Game.Data.Fighters[id]; var mine = Panel(i); var col = Lettering.Back(id); var fill = Lettering.Fill(id); var box = Shape(r); var mid = new Vector2(r.GetCenter().X, r.Position.Y + 165);
        Slab(new(r.Position + new Vector2(7, 9), r.Size), new Color(0, 0, 0, 0.45f)); Slab(r.Grow(4), mine); Slab(r, col.Darkened(s.Ready ? 0.35f : 0.68f), col.Lightened(s.Ready ? 0.12f : -0.25f));
        for (int q = 0; q < 4; q++) { float at = (clock * 0.9f + q * r.Size.X / 3.4f) % (r.Size.X * 1.2f) - 40; Strip(r, at, at + 34, new(1, 1, 1, 0.02f), new(1, 1, 1, 0.09f)); }
        if (s.Ready)
        {
            // Rays turning slowly behind them, and rushing out at the moment they are picked
            float far = 620, grow = Ease((t - 6) / 12f), turn = clock * 0.004f + (t < 60 ? (1 - Ease(t / 60f)) * 1.6f : 0);
            for (int q = 0; q < 14 && grow > 0; q++) { float a = turn + q * MathF.Tau / 14, w = 0.10f; Inside(box, [mid, mid + new Vector2(MathF.Cos(a - w), MathF.Sin(a - w)) * far * grow, mid + new Vector2(MathF.Cos(a + w), MathF.Sin(a + w)) * far * grow], fill with { A = 0.13f + (t < 40 ? 0.25f * (1 - t / 40f) : 0) }); }
        }
        // Three blades of colour sweep through
        if (t is >= 0 and < 30) for (int q = 0; q < 3; q++) { float w = r.Size.X * 1.05f; Strip(r, w * Ease((t - 5 - q * 4) / 9f), w * Ease((t - q * 4) / 9f), new[] { fill, mine, Lettering.Edge(id) }[q], new[] { fill, mine, Lettering.Edge(id) }[q].Darkened(0.2f)); }

        // The fighter, stepping forward out of the box
        var view = stands[i].GetTexture(); float high = (r.Size.Y - 34) * (s.Ready ? 0.92f : 0.80f), scale = high / stands[i].Size.Y, wide = MathF.Min(stands[i].Size.X, (r.Size.X + 70) / scale), slide = clock - turnAt[i] < 10 && !s.Ready ? 46 * (1 - Ease((clock - turnAt[i]) / 10f)) : 0;
        DrawTextureRectRegion(view, new(r.GetCenter().X + (s.Ready ? 0 : 34) - wide * scale / 2 + slide, r.End.Y - 122 - high + (s.Ready ? 16 : 0), wide * scale, high), new((stands[i].Size.X - wide) / 2, 0, wide, stands[i].Size.Y), s.Ready ? Colors.White : new(0.86f, 0.86f, 0.92f, 1 - slide / 60));
        if (t is >= 9 and < 34) for (int q = 0; q < 20; q++)
        {
            // Speed lines
            float a = q * 2.399f, near = 150 + 60 * (q * 0.37f % 1) + (t - 9) * 9, w = 0.012f + 0.014f * (q * 0.71f % 1); var d = new Vector2(MathF.Cos(a), MathF.Sin(a)); var e = d.Orthogonal(); Inside(box, [mid + d * near, mid + d * 700 + e * 700 * w, mid + d * 700 - e * 700 * w], new(1, 1, 1, 0.75f * (1 - (t - 9) / 25f)));
        }
        if (t is >= 3 and < 17) { float q = Ease((t - 3) / 6f), fade = 1 - Math.Clamp((t - 9) / 8f, 0, 1); var a = new Vector2(r.End.X + 60, r.Position.Y - 20); var b = a.Lerp(new(r.Position.X - 60, r.End.Y - 60), q); var n = (b - a).Orthogonal().Normalized() * 15 * fade; if (a.DistanceTo(b) > 5) DrawColoredPolygon([a, a.Lerp(b, 0.5f) + n, b, a.Lerp(b, 0.5f) - n], new(1, 1, 1, 0.95f)); }
        if (t is >= 0 and < 12) Slab(r, new Color(1, 1, 1, 0.24f * (1 - t / 12f)));

        if (s.Open) DrawCall(i, r, pulse); else DrawBio(id, r, r.End.Y - 74);
        // Their name lands on the bottom of the box
        var foot = new Rect2(r.Position.X, r.End.Y - 74, r.Size.X, 74); DrawPolygon([Lean(r, r.Position.X, foot.Position.Y), Lean(r, r.End.X, foot.Position.Y), Lean(r, r.End.X, r.End.Y), Lean(r, r.Position.X, r.End.Y)], [mine.Darkened(0.5f) with { A = 0.80f }, mine.Darkened(0.5f) with { A = 0.80f }, mine.Darkened(0.72f), mine.Darkened(0.72f)]);
        if (t is < 0 or >= 10)
        {
            float land = t is >= 0 and < 17 ? 1 + 2.2f * (1 - (t - 10) / 7f) : t is >= 17 and < 26 ? 1 - 0.10f * MathF.Sin((t - 17) / 9f * MathF.PI) : 1; float room = r.Size.X - 40;
            Zoomed(new(r.GetCenter().X - 5, foot.Position.Y + 38), land, s.Ready ? -0.03f : 0, () => Lettering.Name(this, id, f.Name, new(-room / 2, s.Ready ? 7 : 4), s.Ready ? 52 : 40, HorizontalAlignment.Center, room, 0.34f));
        }
        if (!s.Ready && !s.Open) Text(Body, new(r.Position.X + 6, r.End.Y - 9), "choosing" + new string('.', 1 + clock / 20 % 3), 16, Gold, HorizontalAlignment.Center, r.Size.X - 60, 5);
        Badge(new(r.End.X - 146, r.Position.Y + 34, 138, 34), f.Class);

        // Who it is
        var tag = new Rect2(r.Position + new Vector2(22, -14), new(s.Cpu > 0 ? 96 : 78, 48)); Slab(tag.Grow(3), Colors.White); Slab(tag, mine, mine.Darkened(0.25f)); Text(Bold, tag.Position + new Vector2(0, 37), s.Cpu > 0 ? "CPU" : $"P{i + 1}", 34, Colors.White, HorizontalAlignment.Center, tag.Size.X);
        if (s.Ready && !s.Open && t > 26) { float q = Pop((t - 26) / 10f); var ok = new Rect2(r.End.X - 122, r.Position.Y - 12, 118, 34); Zoomed(ok.GetCenter(), q, 0.05f, () => { var b = new Rect2(-59, -17, 118, 34); Slab(b, Gold); Text(Bold, new(-59, 9), "READY", 24, Colors.White, HorizontalAlignment.Center, 118); }); }
        var at0 = r.Position + new Vector2(14, 0);
        if (s.Cpu == 0)
        {
            Text(Body, at0 + new Vector2(8, 58), s.Open ? "Nobody yet" : Controls.DeviceName(s.Device), 15, s.Open ? Gold : Colors.White, HorizontalAlignment.Left, 150, 5); DrawName(i, new(at0 + new Vector2(-8, -14), r.Size));
            if (!InTournament && !s.Open) Button(new(at0 + new Vector2(6, 134), new(128, 32)), "Change controls", () => LetGo(k), null, 14);
            if (s.Open) { Button(new(at0 + new Vector2(6, 118), new(128, 32)), "Make computer", () => { SetKind(k, 3); Point(k); }, null, 14); Button(new(at0 + new Vector2(6, 156), new(94, 32)), "Remove", () => Empty(k), null, 16); }
        }
        else
        {
            Text(Body, at0 + new Vector2(8, 60), $"Level {s.Cpu}", 20, Colors.White); if (InTournament) Text(Bold, at0 + new Vector2(8, 90), s.Name, 20, Colors.White);
            if (!InTournament)
            {
                Button(new(at0 + new Vector2(6, 72), new(44, 36)), "-", () => s.Cpu = Math.Max(1, s.Cpu - 1)); Button(new(at0 + new Vector2(56, 72), new(44, 36)), "+", () => s.Cpu = Math.Min(9, s.Cpu + 1));
                Button(new(at0 + new Vector2(6, 118), new(128, 32)), "Make person", () => { SetKind(k, 0); Point(k); }, null, 14); Button(new(at0 + new Vector2(6, 156), new(94, 32)), "Remove", () => Empty(k), null, 16);
            }
        }
        if (Models.HasOther(id)) { Button(new(r.End.X - 154, r.Position.Y + 76, 146, 34), s.Alt ? "Look: stump" : "Look: main", () => OtherLook(k), mine.Darkened(0.35f), 16); if (s.Cpu == 0 || !s.Ready) Text(Body, new(r.End.X - 154, r.Position.Y + 128), "Shield: other look", 14, Colors.White, HorizontalAlignment.Center, 146, 5); }
        if (TeamsOn) Button(new(at0 + new Vector2(2, 198), new(94, 34)), Overlay.TeamNames[s.Team], () => NextTeam(s), mine.Darkened(0.35f), 17);
        if (on.Count > 0 && s.Cpu > 0) Text(Body, new(r.Position.X + 10, r.End.Y - 166), "Jump: level   Grab: team   Shield: remove", 14, Colors.White, HorizontalAlignment.Center, r.Size.X - 20, 5);
    }

    void DrawEmpty(int i, Rect2 r, float pulse)
    {
        if (InTournament)
        {
            Slab(r, Card); Text(Bold, r.Position + new Vector2(0, 160), Cup!.NameOf(reserved[i]), 48, Panel(i), HorizontalAlignment.Center, r.Size.X); Text(Body, r.Position + new Vector2(0, 215), "Press attack or A to join", 24, Colors.White with { A = 0.6f + 0.4f * pulse }, HorizontalAlignment.Center, r.Size.X); return;
        }
        // The first empty boxes speak to the controllers that are plugged in and waiting
        int nth = Enumerable.Range(0, i).Count(q => !Slots[q].On); var waiting = Waiting; float w = r.Size.X - 24, x = r.Position.X + 12;
        if (nth < waiting.Count)
        {
            var c = new Color("3a7fd8"); Slab(r.Grow(3), c.Lightened(0.4f * pulse) with { A = 0.6f + 0.4f * pulse }); Slab(r, c.Darkened(0.72f), c.Darkened(0.45f)); float at = (clock * 2.4f) % (r.Size.X + 200) - 100; Strip(r, at, at + 50, new(1, 1, 1, 0.02f), new(1, 1, 1, 0.12f)); DrawPad(new(r.GetCenter().X, r.Position.Y + 128 + 5 * MathF.Sin(clock * 0.08f)), 1 + 0.05f * pulse, c.Lightened(0.55f));
            string who = Controls.DeviceName(waiting[nth]); Text(Bold, new(x, r.Position.Y + 236), who, Lettering.Fit(Bold, who, 28, w - 30), Colors.White, HorizontalAlignment.Center, w); Text(Body, new(x, r.Position.Y + 266), "is connected", 18, Faint, HorizontalAlignment.Center, w, 5); Text(Bold, new(x, r.Position.Y + 312), "Press A to join", Lettering.Fit(Bold, "Press A to join", 26, w - 30), Gold with { A = 0.55f + 0.45f * pulse }, HorizontalAlignment.Center, w); Kinds(i, new(x + 8, r.End.Y - 46, w - 16, 36), true);
            return;
        }
        Slab(r, new Color(0.10f, 0.08f, 0.17f, 0.62f), new Color(0.06f, 0.05f, 0.10f, 0.72f)); Text(Bold, new(x, r.Position.Y + 160), "+", 92, Faint with { A = 0.35f + 0.25f * pulse }, HorizontalAlignment.Center, w);
        Kinds(i, new(x + 12, r.Position.Y + 186, w - 24, 104), false);
        string[] lines = ["Or just press", JoinKeys]; for (int q = 0; q < lines.Length; q++) Text(Body, new(x, r.Position.Y + 320 + q * 23), lines[q], Lettering.Fit(Body, lines[q], 18, w - 20), q == 1 ? Colors.White : Faint, HorizontalAlignment.Center, w, 5);
    }

    /// Who should fill an empty box: a person or a computer player.
    void Kinds(int i, Rect2 r, bool across)
    {
        int lit = marks.Values.FirstOrDefault(m => m.Zone == Zone.Panels && m.Panel == i)?.Kind ?? -1;
        for (int q = 0; q < 2; q++)
        {
            int k = q; var b = across ? new Rect2(r.Position.X + q * (r.Size.X + 6) / 2, r.Position.Y, (r.Size.X - 6) / 2, r.Size.Y) : new Rect2(r.Position.X, r.Position.Y + q * (r.Size.Y + 8) / 2, r.Size.X, (r.Size.Y - 8) / 2);
            if (lit == q) Plate(b.Grow(4), Gold); string word = q == 0 ? "Person" : "Computer"; Button(b, word, () => Add(i, k == 1), lit == q ? new("e0602f") : null, Lettering.Fit(Bold, word, across ? 17 : 24, b.Size.X - 12));
        }
    }

    /// On a person's box that nobody has taken: what to press, large enough to read from the sofa.
    void DrawCall(int i, Rect2 r, float pulse)
    {
        bool next = i == FirstOpen; var b = new Rect2(r.Position.X, r.End.Y - 74 - 92, r.Size.X, 92); float w = r.Size.X - 36; var at = Lean(r, r.Position.X, b.GetCenter().Y).X + 14;
        DrawPolygon([Lean(r, b.Position.X, b.Position.Y), Lean(r, b.End.X, b.Position.Y), Lean(r, b.End.X, b.End.Y), Lean(r, b.Position.X, b.End.Y)], [.. Enumerable.Repeat(next ? new Color("e0602f").Lerp(new("b8341f"), pulse) : new Color(0.04f, 0.03f, 0.08f, 0.8f), 4)]);
        string top = next ? $"Player {i + 1}, press" : "Then the next person", low = next ? JoinKeys : "presses attack"; if (next) Text(Body, new(at, b.Position.Y + 84), JoinWho, Lettering.Fit(Body, JoinWho, 18, w), Colors.White, HorizontalAlignment.Center, w, 5); Text(Bold, new(at, b.Position.Y + (next ? 27 : 34)), top, Lettering.Fit(Bold, top, 24, w), Colors.White, HorizontalAlignment.Center, w); Text(Bold, new(at, b.Position.Y + (next ? 62 : 74)), low, Lettering.Fit(Bold, low, 36, w), next ? Gold : Colors.White, HorizontalAlignment.Center, w);
    }

    /// A game controller, drawn by hand.
    void DrawPad(Vector2 at, float size, Color c) => Zoomed(at, size, 0, () =>
    {
        var line = new List<Vector2>(); foreach (int s in new[] { 1, -1 }) { Vector2[] half = [new(0, -26), new(34, -30), new(58, -22), new(74, 16), new(70, 40), new(56, 42), new(36, 18), new(0, 16)]; line.AddRange(s == 1 ? half : half.Reverse().Select(p => new Vector2(-p.X, p.Y))); }
        DrawPolyline([.. line, line[0]], c, 5, true); DrawArc(new(-36, -6), 10, 0, MathF.Tau, 20, c, 4, true); DrawArc(new(16, 6), 7, 0, MathF.Tau, 20, c, 3, true); foreach (var p in new Vector2[] { new(40, -16), new(40, 2), new(31, -7), new(49, -7) }) DrawCircle(p, 4, c);
    });

    /// Two slabs slam together across the page when everybody has picked.
    void DrawReady()
    {
        int t = clock - allAt; float l = -Shift.X / Fit - 60, all = 1600 - 2 * l, near = Ease(t / 9f), y = 404 + (t is >= 9 and < 18 ? MathF.Sin(t * 2.8f) * 5 * (1 - (t - 9) / 9f) : 0), p = 0.5f + 0.5f * MathF.Sin(clock * 0.12f); var hot1 = new Color("e0602f"); var hot2 = new Color("b8341f");
        Slab(new(l - all * (1 - near), y - 5, all / 2 + 30, 58), Gold.Darkened(0.1f * p)); Slab(new(800 - 30 + all * (1 - near), y - 5, all / 2 + 30, 58), Gold.Darkened(0.1f * p)); Slab(new(l - all * (1 - near), y, all / 2 + 20, 48), hot1, hot2); Slab(new(800 - 20 + all * (1 - near), y, all / 2 + 20, 48), hot1, hot2);
        if (t < 8) return; var b = new Rect2(l, y, all, 48); float glint = (clock * 14f) % (all + 500) - 200; Strip(b, glint, glint + 90, new(1, 1, 1, 0.05f), new(1, 1, 1, 0.28f)); if (t < 24) { float q = (t - 8) / 16f; Slab(b.Grow(60 * Ease(q)), Gold with { A = 0.22f * (1 - q) }); }
        float land = t < 15 ? 1 + 1.6f * (1 - (t - 8) / 7f) : 1 + 0.015f * p; Zoomed(new(800, y + 24), land, 0, () => { Text(Bold, new(-800, 14), "READY!", 44, Gold, HorizontalAlignment.Center, 760, 16); Text(Bold, new(-90, 9), "Press Start, Enter or attack to choose a stage", 26, Colors.White, HorizontalAlignment.Left, 800, 10); }); hot.Add((b, Begin));
    }
}

/// What Champion Selection says about a fighter. The words are in data/bios.json.
public sealed class Bio { public string[] Tags { get; set; } = []; public string Pro { get; set; } = ""; public string Con { get; set; } = ""; }
