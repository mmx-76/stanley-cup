using System.Text.Json;
using Godot;
using StanleyCup.Core;

namespace StanleyCup;

/// Reads the keyboard for both players. A tap shorter than one frame still counts.
public sealed class Controls
{
    public static readonly string[] Actions = ["left", "right", "up", "down", "jump", "attack", "special", "shield", "grab", "gentle"];
    public readonly Dictionary<string, Key>[] Keys = [[], []];
    readonly HashSet<Key> held = [], tapped = [];
    public IReadOnlyCollection<Key> Held => held;

    public Controls(string path)
    {
        using var doc = JsonDocument.Parse(File.ReadAllText(path), new() { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
        for (int p = 0; p < 2; p++)
            foreach (var a in Actions)
            {
                string name = doc.RootElement.GetProperty("player" + (p + 1)).GetProperty(a).GetString()!;
                if (!Enum.TryParse<Key>(name, true, out var k) || k == Key.None) throw new InvalidDataException($"controls.json: unknown key '{name}'");
                Keys[p][a] = k;
            }
    }

    public void OnKey(InputEventKey e)
    {
        if (e.Echo) return;
        var k = e.PhysicalKeycode != Key.None ? e.PhysicalKeycode : e.Keycode;
        if (e.Pressed) { held.Add(k); tapped.Add(k); } else held.Remove(k);
    }

    public void Clear() { held.Clear(); tapped.Clear(); }
    public bool Down(Key k) => held.Contains(k) || tapped.Contains(k);

    public InputFrame Read(int player)
    {
        bool K(string a) => Down(Keys[player][a]);
        float size = K("gentle") ? 0.5f : 1;
        return new InputFrame
        {
            X = ((K("right") ? 1 : 0) - (K("left") ? 1 : 0)) * size,
            Y = ((K("up") ? 1 : 0) - (K("down") ? 1 : 0)) * size,
            Jump = K("jump"), Attack = K("attack"), Special = K("special"), Shield = K("shield"), Grab = K("grab"),
        };
    }

    public void EndFrame() => tapped.Clear();
}
