using Godot;
using StanleyCup.Core;

namespace StanleyCup;

public sealed class NameStyle
{
    public string Fill { get; set; } = "ffffff"; public string Edge { get; set; } = "150d1a"; public string Back { get; set; } = "4a3f6b"; public float Size { get; set; } = 1;
}

/// The game's own lettering: one pair of fonts for everything, and one for each fighter's name.
/// A fighter without a font of their own is written in the main one, so a new one works before its name has been drawn.
public static class Lettering
{
    public static readonly Font Display = Load("display")!, Text = Load("body")!;
    static readonly Dictionary<string, Font?> names = [];
    static Dictionary<string, NameStyle> styles = [];
    static readonly NameStyle plain = new();

    static Font? Load(string id) => ResourceLoader.Exists($"res://fonts/{id}.ttf") ? GD.Load<Font>($"res://fonts/{id}.ttf") : null;
    public static void Read(string dataDir) => styles = GameData.Read<Dictionary<string, NameStyle>>(Path.Combine(dataDir, "names.json"));
    public static bool HasOwn(string fighter) => Of(fighter) != Display;
    public static Font Of(string fighter) { if (!names.TryGetValue(fighter, out var f)) names[fighter] = f = Load(fighter); return f ?? Display; }
    public static NameStyle Style(string fighter) => styles.GetValueOrDefault(fighter, plain);
    public static Color Fill(string fighter) => new(Style(fighter).Fill);
    public static Color Edge(string fighter) => new(Style(fighter).Edge);
    public static Color Back(string fighter) => new(Style(fighter).Back);

    /// The size that fits the width.
    public static int Fit(Font f, string s, int size, float width) { float w = f.GetStringSize(s, HorizontalAlignment.Left, -1, size).X; return width > 0 && w > width ? Math.Max(8, (int)(size * width / w)) : size; }

    /// A fighter's name in their own style, made smaller if it wouldn't fit.
    public static void Name(CanvasItem c, string fighter, string name, Vector2 at, int size, HorizontalAlignment a = HorizontalAlignment.Left, float width = -1, float line = 0.30f, float alpha = 1, Color? fill = null)
    {
        var f = Of(fighter); size = Fit(f, name, (int)(size * Style(fighter).Size), width); int edge = Math.Max(3, (int)(size * line)); var drop = new Vector2(size * 0.05f, size * 0.07f);
        c.DrawStringOutline(f, at + drop, name, a, width, size, edge, new Color(0, 0, 0, 0.55f * alpha));
        c.DrawStringOutline(f, at, name, a, width, size, edge, Edge(fighter) with { A = alpha });
        c.DrawString(f, at, name, a, width, size, (fill ?? Fill(fighter)) with { A = alpha });
    }
}
