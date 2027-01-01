using Godot;
using static StanleyCup.Rig;

namespace StanleyCup;

/// Models for things that aren't fighters: projectiles, traps, items and the props moves conjure up. All face +X.
public static class Props
{
    static ShaderMaterial M(string c, float line = 0.02f) => Mats.Make(new Color(c), line);
    static StandardMaterial3D Glass(string c, float a, bool front = false) { var k = new Color(c); k.A = a; return Mats.Flat(k, front); }

    /// Null if there is no such model. Paint-coloured things take the fighter's own colour.
    public static Node3D? Build(string id, Color own)
    {
        var n = new Node3D();
        var mine = Mats.Make(own, 0.02f);
        switch (id)
        {
            // ------------------------------------------------ projectiles
            case "volleyball": case "spike_ball":
                Ball(n, M("fff6dc"), 0, 0, 0, 0.32f, 0.32f, 0.32f); foreach (float a in new[] { 0f, 60, 120 }) Ring(n, M("2f6fd0", 0), 0, 0, 0, 0.310f, 0.028f, a, 0, a * 0.7f); break;
            case "tennis_ball": Ball(n, M("cdf23a"), 0, 0, 0, 0.19f, 0.19f, 0.19f); Ring(n, M("ffffff", 0), 0.05f, 0, 0, 0.175f, 0.014f, 90, 0, 60); break;
            case "hairball":
                Ball(n, M("5a4c6e"), 0, 0, 0, 0.24f, 0.22f, 0.24f);
                for (int i = 0; i < 14; i++) { float a = i * 2.4f, b = i * 1.3f; Cone(n, M("7a688f", 0.012f), MathF.Cos(a) * 0.2f, MathF.Sin(a) * 0.2f, MathF.Sin(b) * 0.14f, 0.07f, 0.003f, 0.2f, 0, 0, Mathf.RadToDeg(a) - 90); }
                break;
            case "paintball": Ball(n, mine, 0, 0, 0, 0.17f, 0.15f, 0.15f); Cone(n, mine, -0.2f, 0, 0, 0.1f, 0.01f, 0.28f, 0, 0, 90); Ball(n, M("ffffff", 0), 0.06f, 0.07f, 0.09f, 0.04f, 0.03f, 0.03f); break;
            case "chat_bubble":
                Box(n, M("2ee6b8"), 0, 0.03f, 0, 0.62f, 0.36f, 0.14f); Ball(n, M("2ee6b8"), -0.2f, -0.2f, 0, 0.09f, 0.09f, 0.06f);
                for (int i = -1; i <= 1; i++) Ball(n, M("ffffff", 0), i * 0.16f, 0.03f, 0.08f, 0.045f, 0.045f, 0.02f); break;
            case "bottle_rocket":
                Tube(n, M("6bd08a"), 0, 0, 0, 0.10f, 0.46f, 0, 0, 90); Cone(n, M("e2402f"), 0.30f, 0, 0, 0.10f, 0.01f, 0.2f, 0, 0, -90); foreach (int s in new[] { -1, 1 }) Box(n, M("ffffff"), -0.2f, 0.1f * s, 0, 0.16f, 0.12f, 0.03f, 0, 0, 20 * s);
                Cone(n, M("ffb52e", 0), -0.36f, 0, 0, 0.08f, 0.01f, 0.28f, 0, 0, 90).Name = "flame"; break;
            case "top_hat": { var hat = new Rig(0); hat.Sculpt("james", 0, 0); var piece = hat.Hat!; hat.Head.RemoveChild(piece); hat.Turn.Free(); n.AddChild(piece); piece.Position = new(0, -0.42f, 0); } break;
            case "bat": Bat(n, 1); break;
            case "flag":
            {
                // The flag of Ethiopia, held by its corners like a paraglider: green, yellow and red, with the star on its blue disc
                // It fills above her and leans back, so its whole face shows from the front
                Vector3 At(float u, float v, float off = 0) { float a = (u - 0.5f) * 2, b = (v - 0.5f) * 2, fill = 1 - a * a; return new(a * (1.02f - 0.06f * b), 0.34f * fill - b * 0.42f + 0.10f * (1 - b * b) + off * 0.66f, b * 0.36f + 0.16f * fill * (1 - b * b) + off * 0.75f); }
                foreach (int s in new[] { -1, 1 }) Sculptor.Pipe(n, M("f4efe2", 0), [At(s < 0 ? 0 : 1, 1), new(s * 0.62f, -0.60f, 0.2f), new(s * 0.27f, -0.78f, 0.06f)], _ => 0.012f);
                MeshInstance3D Sheet(Material m, Func<float, float, Vector3> at, int cols, int rows)
                {
                    var st = new SurfaceTool(); st.Begin(Mesh.PrimitiveType.Triangles);
                    for (int r = 0; r < rows; r++) for (int c = 0; c < cols; c++) foreach (var (i, j) in new[] { (0, 0), (0, 1), (1, 0), (1, 0), (0, 1), (1, 1) }) { st.SetNormal(new Vector3(0, 1, 0.9f).Normalized()); st.SetColor(Colors.White); st.AddVertex(at((c + i) / (float)cols, (r + j) / (float)rows)); }
                    var node = new MeshInstance3D { Mesh = st.Commit(), MaterialOverride = m }; n.AddChild(node); return node;
                }
                ShaderMaterial Cloth(string c) => Mats.Make(new(c), 0, bothSides: true);
                string[] bands = ["078930", "fcdd09", "da121a"]; for (int k = 0; k < 3; k++) { int band = k; Sheet(Cloth(bands[k]), (u, v) => At(u, (band + v) / 3f), 28, 4); }
                // Both faces of the cloth carry the emblem
                var disc = Cloth("0f47af"); var star = Cloth("fcdd09");
                foreach (int side in new[] { -1, 1 })
                {
                    Vector3 On(float x, float y, float off) => At(0.5f + x / 2.1f, 0.5f - y / 1.10f, off * side);
                    Sheet(disc, (u, v) => On(MathF.Cos(u * MathF.Tau) * v * 0.27f, MathF.Sin(u * MathF.Tau) * v * 0.27f, 0.008f), 32, 3);
                    for (int k = 0; k < 5; k++)
                    {
                        // The star is drawn as interlaced lines, with a ray between each pair of points
                        float a = Mathf.DegToRad(90 + k * 72), b = a + Mathf.DegToRad(144), mid = a + Mathf.DegToRad(36);
                        void Line(Vector2 p, Vector2 q, float w) { var d = (q - p).Normalized(); var s = new Vector2(-d.Y, d.X) * w; Sheet(star, (u, v) => { var o = p.Lerp(q, u) + s * (v * 2 - 1); return On(o.X, o.Y, 0.016f); }, 6, 1); }
                        Line(new Vector2(MathF.Cos(a), MathF.Sin(a)) * 0.21f, new Vector2(MathF.Cos(b), MathF.Sin(b)) * 0.21f, 0.011f); Line(new Vector2(MathF.Cos(mid), MathF.Sin(mid)) * 0.115f, new Vector2(MathF.Cos(mid), MathF.Sin(mid)) * 0.20f, 0.008f);
                    }
                }
                break;
            }
            // ------------------------------------------------ the salon
            // Tom himself is the handle: his arms are the guard, and the blade runs from his waist to past his feet
            case "knife_body":
            {
                Sculptor.Blob(n, M("cfdbe8"), 0.02f, 0.03f, Clay.Roll(new(0, 0.98f, 0), new(0, 0.25f, 0), 0.27f, 0.25f), Clay.Roll(new(0, 0.25f, 0), new(0.10f, -0.66f, 0), 0.25f, 0.012f)).Scale = new(1, 1, 0.42f);
                Sculptor.Pipe(n, M("ffffff", 0), [new(0.235f, 0.95f, 0.05f), new(0.225f, 0.25f, 0.05f), new(0.11f, -0.60f, 0.01f)], _ => 0.022f);
                Sculptor.Pipe(n, M("8ea2b8", 0), [new(-0.07f, 0.92f, 0.115f), new(-0.06f, 0.10f, 0.105f)], _ => 0.024f);
                Sculptor.Pipe(n, M("ffc936"), [new(-0.42f, 1.02f, 0.06f), new(0, 0.98f, 0.12f), new(0.42f, 1.02f, 0.06f)], _ => 0.06f);
                var trail = new Node3D { Name = "trail" }; n.AddChild(trail);
                foreach (var (x, y, w, h) in new[] { (-0.34f, 2.3f, 0.10f, 2.6f), (0.34f, 2.5f, 0.10f, 3.0f), (-0.62f, 1.7f, 0.05f, 1.8f), (0.62f, 1.9f, 0.05f, 2.0f), (0f, 3.0f, 0.16f, 2.4f) }) Ball(trail, Glass("e8f6ff", 0.8f), x, y, -0.25f, w, h / 2, 0.03f);
                break;
            }
            case "scissors": Scissors(n, 1.0f); break;
            case "scissors_up": { var g = Group(n, -0.1f, -0.75f, 0); g.RotationDegrees = new(0, 0, 90); Scissors(g, 1.15f); break; }
            case "scissors_down": { var g = Group(n, 0, 0.35f, 0); g.RotationDegrees = new(0, 0, -90); Scissors(g, 0.80f); break; }
            case "scissors_wide": { var g = Group(n, 0, 0, 0); g.RotationDegrees = new(0, 0, 90); Scissors(g, 0.95f); break; }
            case "comb": { var whole = n; n = Group(whole); Sculptor.Blob(n, M("ff5b8a"), 0.03f, 0.022f, Clay.Block(0, 0.16f, 0, 0.62f, 0.075f, 0.05f, 0.05f)); for (int i = 0; i < 13; i++) Sculptor.Pipe(n, M("ff5b8a", 0.012f), [new(-0.54f + i * 0.09f, 0.12f, 0), new(-0.54f + i * 0.09f, -0.10f, 0), new(-0.54f + i * 0.09f, -0.30f, 0)], t => 0.024f * Sculptor.Ends(t, 0, 0.25f), rings: 8); n.RotateZ(-0.7f); n = whole; break; }
            case "muffin": Muffin(n, 0.62f); break;
            case "muffin_big": { var g = Group(n, 0, 0.12f, 0); Muffin(g, 1.55f); break; }
            case "muffins_wide": Muffin(Group(n, 0.92f, 0, 0), 1.45f); Muffin(Group(n, -0.92f, 0, 0), 1.45f, true); break;
            case "muffin_tray": { Box(n, M("6b7480"), 0, -0.24f, 0, 1.55f, 0.06f, 0.55f); foreach (int s in new[] { -1, 1 }) Box(n, M("6b7480"), 0, -0.20f, 0.27f * s, 1.55f, 0.11f, 0.035f); for (int i = 0; i < 3; i++) Muffin(Group(n, (i - 1) * 0.50f, 0.02f, 0), 0.92f, i == 1); break; }
            case "oven": Oven(n); break;
            case "slick": Ball(n, M("ffd0e6"), 0, 0, 0, 0.72f, 0.05f, 0.36f); Ball(n, M("ffe6f2"), -0.25f, 0.02f, 0.10f, 0.36f, 0.05f, 0.24f); for (int i = 0; i < 9; i++) Ball(n, Glass("ffffff", 0.75f), MathF.Sin(i * 2.4f) * 0.55f, 0.07f + 0.03f * (i % 3), MathF.Cos(i * 2.4f) * 0.25f, 0.06f + 0.02f * (i % 3), 0.06f + 0.02f * (i % 3), 0.06f); break;
            case "curl_cream":
                // A swirled dollop with a curl on top
                Sculptor.Blob(n, M("fff3e2"), 0.09f, 0.022f, Clay.Egg(0, -0.04f, 0, 0.25f, 0.18f, 0.25f), Clay.Egg(0.02f, 0.10f, 0, 0.17f, 0.12f, 0.17f), Clay.Egg(-0.02f, 0.21f, 0, 0.09f, 0.09f, 0.09f));
                Sculptor.Pipe(n, M("ffb9cf", 0.010f), Enumerable.Range(0, 26).Select(i => { float a = i * 0.62f, u = i / 25f; return new Vector3(MathF.Cos(a) * (0.255f - 0.20f * u), -0.06f + 0.32f * u, MathF.Sin(a) * (0.255f - 0.20f * u)); }).ToArray(), t => 0.028f * Sculptor.Ends(t, 0.05f, 0.2f), rings: 90); break;
            case "shampoo":
                Sculptor.Blob(n, M("ff7fb0"), 0.05f, 0.022f, Clay.Block(0, 0.02f, 0, 0.17f, 0.24f, 0.11f, 0.09f), Clay.Roll(new(0, 0.24f, 0), new(0, 0.30f, 0), 0.07f, 0.055f)); Cone(n, M("ffffff"), 0, 0.36f, 0, 0.075f, 0.065f, 0.09f);
                Box(n, M("ffffff", 0), 0, 0.02f, 0.112f, 0.24f, 0.22f, 0.012f); Sculptor.Pipe(n, M("231714", 0), Enumerable.Range(0, 16).Select(i => { float a = i * 0.7f, r = 0.075f - i * 0.0042f; return new Vector3(MathF.Cos(a) * r, 0.02f + MathF.Sin(a) * r, 0.122f); }).ToArray(), _ => 0.012f, rings: 50);
                foreach (var (x, y, r) in new[] { (0.24f, 0.30f, 0.06f), (-0.22f, 0.20f, 0.045f), (0.16f, 0.46f, 0.04f) }) Ball(n, Glass("ffffff", 0.6f), x, y, 0.05f, r, r, r); break;
            case "rocket_sled": RocketSled(n); break;
            // ------------------------------------------------ Zogggy: a toy-like rifle, and cans of beer
            case "rifle": Rifle(n); break;
            case "rifle_back": { var g = Group(n, 0.60f, 0, 0); g.RotationDegrees = new(0, 180, 0); Rifle(g); break; }
            case "can": { var g = Group(n, 0.04f, 0, 0); g.RotationDegrees = new(0, 0, 90); Can(g, 1); break; }
            case "can_sip": { var g = Group(n, 0.10f, 0.02f, 0); g.RotationDegrees = new(0, 0, 215); Can(g, 1); break; }
            case "can_big": { var g = Group(n, 0.16f, 0, 0); g.RotationDegrees = new(0, 0, 90); Can(g, 2.1f); break; }
            case "can_flat": { var g = Group(n, 0.05f, 0, 0); g.RotationDegrees = new(0, 0, 90); g.Scale = new(1.25f, 0.35f, 1.25f); Can(g, 1); break; }
            case "beer_can": Can(Group(n, 0, 0.02f, 0), 1.35f); break;
            case "cans_wide": foreach (int s in new[] { -1, 1 }) { var g = Group(n, 0.95f * s - 0.6f, -0.05f, 0); g.RotationDegrees = new(0, 0, -34 * s); Can(g, 1.5f); } break;
            case "rifle_shot": Cone(n, M("ffcf4a"), 0.10f, 0, 0, 0.075f, 0.012f, 0.24f, 0, 0, -90); Tube(n, M("d98e1f"), -0.08f, 0, 0, 0.075f, 0.20f, 0, 0, 90); Cone(n, Glass("fff2b0", 0.7f), -0.62f, 0, 0, 0.055f, 0.005f, 0.9f, 0, 0, 90); break;
            case "muzzle": case "muzzle_big": for (int i = 0; i < 7; i++) { float a = (i - 3) * 26; float l = 0.62f - MathF.Abs(i - 3) * 0.10f; var g = Group(n); g.RotationDegrees = new(0, 0, a); Cone(g, M(i % 2 == 0 ? "ff8a1e" : "ffd23f", 0), l / 2, 0, 0, 0.10f, 0.004f, l, 0, 0, -90); } Ball(n, M("fffbe0", 0), 0.03f, 0, 0.05f, 0.11f, 0.09f, 0.08f); break;
            case "beer_spray":
                // Beer from her mouth: a fan of wobbling streams that breaks up into drops and froth
                var rng = new Random(4); float U(float lo, float hi) => lo + (hi - lo) * rng.NextSingle();
                for (int i = 0; i < 9; i++)
                {
                    float a = (i - 4) * 0.052f, l = 1.75f + 0.45f * MathF.Cos(i * 2.3f), w = U(0, 6); var path = Enumerable.Range(0, 7).Select(k => { float t = k / 6f; return new Vector3(t * l, MathF.Sin(a) * t * l + 0.03f * MathF.Sin(w + t * 8) * t, 0.03f * (i % 3)); }).ToArray();
                    Sculptor.Pipe(n, M(i % 3 == 0 ? "ffe08a" : i % 3 == 1 ? "ffbf35" : "f5a623", 0), path, t => 0.022f + 0.055f * MathF.Sin(MathF.PI * MathF.Pow(t, 0.8f)));
                }
                for (int i = 0; i < 34; i++) { float t = U(0.35f, 1.08f), y = U(-1, 1) * 0.24f * t, r = U(0.022f, 0.075f) * (0.5f + 0.6f * t); Ball(n, M(i % 3 == 0 ? "ffc542" : "fffaf0", 0.007f), t * 2.2f, y * 1.9f, U(0.02f, 0.18f), r * 1.25f, r, r); }
                break;
            case "burp": foreach (var (x, y, s) in new[] { (-0.28f, 0f, 0.22f), (0.02f, 0.12f, 0.32f), (0.32f, 0.02f, 0.22f), (0.05f, -0.16f, 0.2f) }) Ball(n, Glass("d9f0a0", 0.85f), x, y, 0, s, s * 0.85f, s * 0.7f); break;
            case "fizz": Cone(n, Glass("ffd05a", 0.75f), 0, -0.45f, 0, 0.09f, 0.26f, 0.9f); for (int i = 0; i < 12; i++) { float a = i * 2.4f, d = 0.10f + 0.20f * (i % 4) / 3f, r = 0.09f + 0.05f * (i % 3); Ball(n, M("fffaf0", 0.012f), MathF.Cos(a) * d, 0.02f + 0.16f * MathF.Sin(i * 1.7f), MathF.Sin(a) * d, r, r, r); } break;
            case "beer_puddle": Ball(n, M("f0b030"), 0, 0, 0, 0.74f, 0.05f, 0.36f); for (int i = 0; i < 14; i++) { float a = i * 2.4f, r = 0.05f + 0.03f * (i % 3); Ball(n, M("fffaf0", 0.01f), MathF.Cos(a) * 0.58f, 0.05f, MathF.Sin(a) * 0.28f, r, r * 0.8f, r); } break;
            case "tow_rope": Sculptor.Pipe(n, M("d43a3a"), [new(0, 0, -0.16f), new(0, 0, 0.16f)], _ => 0.028f); foreach (int s in new[] { -1, 1 }) Sculptor.Pipe(n, M("f4efe2", 0.010f), [new(0, 0, 0.15f * s), new(0.35f, 0.02f, 0.02f * s), new(1.5f, 0.05f, 0)], _ => 0.014f); Cone(n, Glass("ffffff", 0.0f), 0, 0, 0, 0.01f, 0.01f, 0.01f); break;
            case "root": Sculptor.Pipe(n, M("6b4a34"), [new(-2.2f, -0.5f, 0), new(-1.6f, -0.1f, 0.08f), new(-1.0f, -0.35f, -0.05f), new(-0.4f, 0.0f, 0.06f), new(0.1f, -0.1f, 0), new(0.35f, 0.25f, 0), new(0.2f, 0.45f, 0)], t => 0.17f - 0.12f * t); foreach (var (x, y) in new[] { (-1.6f, 0.05f), (-0.4f, 0.12f) }) Sculptor.Pipe(n, M("6b4a34"), [new(x, y - 0.1f, 0), new(x + 0.1f, y + 0.12f, 0.05f), new(x + 0.28f, y + 0.18f, 0.08f)], t => 0.05f - 0.035f * t); break;
            case "roots": foreach (int s in new[] { -1, 1 }) for (int i = 0; i < 3; i++) { float x = s * (0.1f + i * 0.45f); Sculptor.Pipe(n, M("6b4a34"), [new(x, -0.5f, 0), new(x + s * 0.12f, 0.15f, 0.05f), new(x + s * 0.34f, 0.42f - i * 0.05f, 0)], t => 0.12f - 0.09f * t); } break;
            case "vine": Sculptor.Pipe(n, M("6f8f3a"), Enumerable.Range(0, 14).Select(i => new Vector3(MathF.Sin(i * 1.1f) * 0.12f, i * 0.16f - 0.3f, MathF.Cos(i * 1.1f) * 0.12f)).ToArray(), _ => 0.045f, rings: 60); for (int i = 0; i < 7; i++) Ball(n, M(i % 2 == 0 ? "ef6a22" : "ffb03a", 0.01f), 0.17f * (i % 2 == 0 ? 1 : -1), i * 0.28f - 0.1f, 0.05f, 0.13f, 0.07f, 0.03f, 0, 0, i % 2 == 0 ? 30 : -30); break;
            case "leaf_ring": for (int i = 0; i < 22; i++) { float a = i * 0.571f, d = 1.1f + 0.45f * MathF.Sin(i * 2.3f); Ball(n, M(i % 3 == 0 ? "ef6a22" : i % 3 == 1 ? "ffb03a" : "b5361c", 0.01f), MathF.Cos(a) * d, MathF.Sin(i * 1.7f) * 0.75f, MathF.Sin(a) * d, 0.15f, 0.03f, 0.09f, i * 40, i * 25, 20); } break;
            case "bats": for (int i = 0; i < 3; i++) { var b = new Node3D { Position = new(i * 0.4f - 0.4f, MathF.Sin(i * 2.4f) * 0.25f, 0.1f * i) }; n.AddChild(b); Bat(b, 0.8f); } break;
            case "drone":
                Ball(n, M("e9edf5"), 0, 0, 0, 0.18f, 0.12f, 0.16f); Ball(n, M("2ee6b8", 0), 0.13f, -0.01f, 0, 0.06f, 0.05f, 0.08f);
                for (int i = 0; i < 4; i++) { float x = i < 2 ? 0.24f : -0.24f, z = i % 2 == 0 ? 0.2f : -0.2f; Box(n, M("39425a"), x / 2, 0.04f, z / 2, 0.3f, 0.03f, 0.04f, 0, i is 0 or 3 ? -40 : 40); Cone(n, Glass("bfe9ff", 0.6f), x, 0.11f, z, 0.16f, 0.16f, 0.015f).Name = "rotor" + i; } break;
            case "puddle": Ball(n, mine, 0, 0.0f, 0, 0.78f, 0.045f, 0.42f); Ball(n, mine, 0.5f, 0.0f, 0.2f, 0.38f, 0.035f, 0.25f); Ball(n, M("ffffff", 0), -0.2f, 0.035f, 0.18f, 0.16f, 0.015f, 0.06f); break;
            case "stag": Stag(n); break;
            case "snare": Ring(n, M("e0b65e", 0.016f), 0, 0.06f, 0, 0.46f, 0.04f); Ball(n, M("e0b65e", 0.016f), 0.46f, 0.08f, 0, 0.08f, 0.08f, 0.08f); Cone(n, M("7a4a25", 0.016f), -0.56f, 0.12f, 0, 0.03f, 0.06f, 0.32f, 0, 0, 14); break;

            // Marcus
            case "sax": Sax(n); break;
            case "hot_link":      // Arun's: three linked sausages with a plug on the end
                for (int k = 0; k < 3; k++)
                {
                    float a = 0.02f + k * 0.55f, y = k * 0.03f; Sculptor.Pipe(n, M("b8502a"), [new(a, y, 0), new(a + 0.18f, y - 0.035f, 0), new(a + 0.35f, y - 0.03f, 0), new(a + 0.53f, y + 0.02f, 0)], t => 0.165f * Sculptor.Ends(t, 0.20f, 0.20f), rings: 30);
                    for (int i = 0; i < 2; i++) Sculptor.Pipe(n, M("5e2a12", 0), [new(a + 0.15f + i * 0.17f, y + 0.075f, 0.095f), new(a + 0.18f + i * 0.17f, y - 0.02f, 0.160f), new(a + 0.21f + i * 0.17f, y - 0.14f, 0.095f)], t => 0.016f * Sculptor.Ends(t, 0.3f, 0.3f));
                    if (k > 0) Ball(n, M("8a3a1c"), a - 0.005f, y - 0.005f, 0, 0.045f, 0.035f, 0.035f);
                }
                Sculptor.Pipe(n, M("3dff9a", 0.012f), Enumerable.Range(0, 30).Select(i => new Vector3(0.10f + i * 0.051f, 0.112f + 0.028f * MathF.Sin(i * 1.9f) + 0.0022f * i, 0.08f)).ToArray(), _ => 0.018f, rings: 88);
                Box(n, M("eef2ff"), 1.73f, 0.085f, 0, 0.18f, 0.17f, 0.15f); foreach (int s in new[] { -1, 1 }) Box(n, M("d9a441", 0), 1.87f, 0.085f + 0.045f * s, 0, 0.13f, 0.034f, 0.04f); break;
            case "bratwurst": Sculptor.Pipe(n, M("b5622d"), [new(0.02f, 0, 0), new(0.35f, -0.05f, 0), new(0.75f, -0.04f, 0), new(1.16f, 0.08f, 0)], t => 0.125f * Sculptor.Ends(t, 0.10f, 0.10f), rings: 40); for (int i = 0; i < 5; i++) Sculptor.Pipe(n, M("5e2a12", 0), [new(0.28f + i * 0.17f, 0.075f, 0.06f), new(0.32f + i * 0.17f, 0.0f, 0.122f), new(0.36f + i * 0.17f, -0.11f, 0.075f)], t => 0.016f * Sculptor.Ends(t, 0.3f, 0.3f)); Sculptor.Pipe(n, M("ffc82e", 0.012f), Enumerable.Range(0, 15).Select(i => new Vector3(0.25f + i * 0.055f, 0.085f + 0.028f * MathF.Sin(i * 1.9f) + 0.004f * i, 0.07f)).ToArray(), _ => 0.020f, rings: 44); Cone(n, M("f6f1e2"), 0.06f, 0, 0, 0.145f, 0.150f, 0.17f, 0, 0, -90); break;
            case "ice_axe": Sculptor.Pipe(n, M("e0a02e"), [new(-0.12f, 0, 0), new(0.35f, 0.02f, 0), new(0.74f, 0, 0)], _ => 0.026f); Sculptor.Pipe(n, M("26262c", 0.012f), [new(-0.12f, 0, 0), new(0.10f, 0.012f, 0)], _ => 0.036f); Sculptor.Pipe(n, M("d5dde6"), [new(0.76f, -0.02f, 0), new(0.79f, 0.16f, 0), new(0.72f, 0.36f, 0), new(0.60f, 0.48f, 0)], t => 0.045f * (1 - 0.85f * t)).Scale = new(1, 1, 0.6f); Box(n, M("d5dde6"), 0.76f, -0.13f, 0, 0.04f, 0.20f, 0.11f, 0, 0, 12); for (int i = 0; i < 4; i++) Cone(n, M("d5dde6", 0.008f), 0.735f - i * 0.022f, 0.20f + i * 0.06f, 0, 0.018f, 0.002f, 0.05f, 0, 0, 70); break;
            case "pretzel": { Vector3 K(float t) { float a = Mathf.Lerp(-1.02f, 1.02f, t) * MathF.PI; float x = 0.36f * MathF.Sin(a) * (1 - 0.25f * MathF.Cos(a)), y = 0.30f * MathF.Cos(a); float tuck = MathF.Max(0, MathF.Abs(a) - 2.2f); return new(0.42f + y + tuck * 0.62f, x * (1 - tuck * 1.9f), 0.05f * MathF.Sin(a * 2) + (tuck > 0 ? 0.07f : 0)); } Sculptor.Pipe(n, M("9a5422"), Enumerable.Range(0, 41).Select(i => K(i / 40f)).ToArray(), t => 0.088f * Sculptor.Ends(t, 0.05f, 0.05f) * (0.72f + 0.45f * MathF.Sin(MathF.PI * t)), rings: 90); for (int i = 0; i < 20; i++) { var q = K(0.16f + 0.034f * i); Ball(n, M("fffdf4", 0), q.X + 0.02f * MathF.Sin(i * 2.1f), q.Y + 0.02f * MathF.Cos(i * 2.7f), q.Z + 0.085f, 0.017f, 0.014f, 0.013f, i * 30, i * 20); } break; }
            case "sound": for (int i = 0; i < 4; i++) { float x = -0.62f + i * 0.34f, r = 0.20f + i * 0.11f; Sculptor.Pipe(n, Glass(i % 2 == 0 ? "ffd45a" : "fff3cf", 0.85f - i * 0.12f), Enumerable.Range(0, 17).Select(k => { float a = -1.15f + 2.3f * k / 16; return new Vector3(x + MathF.Cos(a) * r * 0.8f, MathF.Sin(a) * r * 1.25f, 0); }).ToArray(), t => 0.055f * Sculptor.Ends(t, 0.4f, 0.4f), rings: 34); } break;
            case "cuckoo": Cuckoo(n); break;
            case "rope_ring": for (int k = 0; k < 2; k++) { int o = k; Sculptor.Pipe(n, M(k == 0 ? "e0402f" : "f0a53a"), Enumerable.Range(0, 49).Select(i => { float a = i * MathF.Tau / 48, r = 0.98f + 0.07f * MathF.Sin(a * 14 + o * MathF.PI); return new Vector3(MathF.Cos(a) * r, 0.04f * MathF.Cos(a * 14 + o * MathF.PI) + 0.10f * MathF.Sin(a * 2), MathF.Sin(a) * r); }).ToArray(), _ => 0.045f, rings: 150); } for (int i = 0; i < 3; i++) { float a = i * 2.09f; Ring(n, M(i == 0 ? "3f7fd0" : i == 1 ? "3aa06a" : "d5dde6", 0.012f), MathF.Cos(a) * 1.10f, -0.06f, MathF.Sin(a) * 1.10f, 0.11f, 0.028f, 60, i * 40); } break;
            case "crampons": foreach (int s in new[] { -1, 1 }) { Sculptor.Pipe(n, M("c3cad4"), [new(-0.13f, 0, 0.12f * s - 0.06f), new(0.20f, 0, 0.12f * s - 0.05f), new(0.25f, 0, 0.12f * s), new(0.20f, 0, 0.12f * s + 0.05f), new(-0.13f, 0, 0.12f * s + 0.06f), new(-0.13f, 0, 0.12f * s - 0.06f)], _ => 0.018f); for (int i = 0; i < 4; i++) foreach (int q in new[] { -1, 1 }) Cone(n, M("eef3f8", 0.012f), -0.11f + i * 0.10f, -0.12f, 0.12f * s + 0.05f * q, 0.004f, 0.034f, 0.24f); Cone(n, M("eef3f8", 0.012f), 0.32f, -0.05f, 0.12f * s, 0.03f, 0.003f, 0.16f, 0, 0, -115); } break;
            case "crash_mat": Sculptor.Blob(n, M("2f6fc4"), 0.05f, 0.045f, Clay.Block(0, 0.86f, 0, 0.17f, 0.84f, 0.55f, 0.09f)); Box(n, M("20242e", 0), 0.004f, 0.86f, 0, 0.362f, 0.05f, 1.12f); foreach (int s in new[] { -1, 1 }) { Box(n, M("f0c23a", 0.010f), 0.005f, 0.86f, 0.33f * s, 0.366f, 1.66f, 0.07f); Sculptor.Pipe(n, M("20242e"), [new(-0.17f, 1.28f, 0.33f * s), new(-0.27f, 1.12f, 0.33f * s), new(-0.17f, 0.96f, 0.33f * s)], _ => 0.026f); } for (int i = 0; i < 9; i++) Ball(n, M("ffffff", 0), 0.182f, 0.42f + 0.11f * i, 0.20f * MathF.Sin(i * 2.3f), 0.006f, 0.05f, 0.04f, i * 40); break;
            case "belay": Sculptor.Pipe(n, M("e0402f"), [new(-0.62f, 0.10f, 0), new(-0.40f, -0.02f, 0.02f), new(-0.12f, 0.03f, 0), new(0.06f, 0, 0)], _ => 0.034f); Ring(n, M("d5dde6"), 0.20f, 0, 0, 0.17f, 0.036f, 90).Scale = new(1.25f, 1, 1); Cone(n, M("3f7fd0"), 0.24f, 0.165f, 0, 0.045f, 0.045f, 0.16f, 0, 0, 90); break;
            case "blue_note": { var glow = M("4fa3ff"); var core = M("e8f4ff", 0); Ball(n, glow, -0.14f, -0.17f, 0, 0.145f, 0.105f, 0.10f, 0, 0, 22); Ball(n, glow, 0.22f, -0.10f, 0, 0.145f, 0.105f, 0.10f, 0, 0, 22); Tube(n, glow, -0.02f, 0.06f, 0, 0.028f, 0.46f); Tube(n, glow, 0.34f, 0.13f, 0, 0.028f, 0.46f); Box(n, glow, 0.16f, 0.32f, 0, 0.42f, 0.10f, 0.06f, 0, 0, 11); Ball(n, core, -0.17f, -0.13f, 0.09f, 0.05f, 0.03f, 0.02f, 0, 0, 22); Ball(n, core, 0.19f, -0.06f, 0.09f, 0.05f, 0.03f, 0.02f, 0, 0, 22); break; }

            // Hannah. Anything that starts with shout: is a word in a spiky balloon
            case var said when said.StartsWith("shout:"): Shout(n, said[6..], Shouts[said.Length % Shouts.Length], 0.56f); break;
            case var both when both.StartsWith("shouts:"): { var w = both[7..].Split('|'); foreach (int s in new[] { -1, 1 }) { var g = Group(n, 0.92f * s, 0, 0); g.Scale = new(0.80f, 0.80f, 1); Shout(g, w[s < 0 ? 0 : 1], Shouts[s < 0 ? 0 : 2], 0.50f); } break; }
            case "insult": { string w = Insults[insult++ % Insults.Length]; var g = Group(n); g.Scale = Vector3.One * 0.62f; Shout(g, w, Shouts[insult % Shouts.Length], 0.52f); break; }
            case "blah_ring": for (int i = 0; i < 6; i++) { float a = i * MathF.Tau / 6; var g = Group(n, MathF.Sin(a) * 1.02f, 0.05f * (i % 2), MathF.Cos(a) * 1.02f); g.RotationDegrees = new(0, Mathf.RadToDeg(a), i % 2 == 0 ? 7 : -7); Word(g, "BLAH", 0.40f, i % 2 == 0 ? "ffe14a" : "ff5aa8", 0, false); } break;
            case "megaphone": Cone(n, M("f4f1ea"), 0.44f, 0, 0, 0.075f, 0.24f, 0.50f, 0, 0, -90); Ring(n, M("e0267d"), 0.69f, 0, 0, 0.235f, 0.030f, 0, 0, 90); Cone(n, M("3a1030", 0), 0.685f, 0, 0, 0.20f, 0.215f, 0.01f, 0, 0, -90); Cone(n, M("e0267d"), 0.14f, 0, 0, 0.10f, 0.085f, 0.16f, 0, 0, -90); Tube(n, M("2a2430"), 0.02f, 0, 0, 0.060f, 0.12f, 0, 0, 90); Sculptor.Pipe(n, M("2a2430"), [new(0.12f, -0.08f, 0), new(0.06f, -0.20f, 0), new(0.0f, -0.10f, 0)], _ => 0.026f); break;
            case "scream": for (int i = 0; i < 4; i++) { float y = -0.15f - 0.30f * i, r = 0.20f + 0.13f * i; Sculptor.Pipe(n, Glass(i % 2 == 0 ? "ffe14a" : "ff5aa8", 0.9f - 0.15f * i), Enumerable.Range(0, 25).Select(k => { float a = MathF.PI * (1.08f + 0.84f * k / 24); float q = r * (k % 2 == 0 ? 1.10f : 0.90f); return new Vector3(MathF.Cos(a) * q, y + MathF.Sin(a) * q * 0.5f, 0); }).ToArray(), t => 0.050f * Sculptor.Ends(t, 0.3f, 0.3f), rings: 72); } { var g = Group(n, 0, -0.85f, 0.25f); g.Name = "read"; Word(g, "AAARGH!", 0.42f, "ffffff"); } break;
            case "cookie": Cookie(n, 0.40f); break;
            case "cookie_dunk": { var g = Group(n, 0, -0.14f, 0); g.RotationDegrees = new(74, 0, 0); Cookie(g, 0.50f); break; }
            case "big_hand": { var skin = M("ffd0b2"); var turned = Group(n); turned.RotationDegrees = new(0, -52, 0); Sculptor.Blob(turned, skin, 0.05f, 0.032f, [Clay.Block(0, 0.92f, 0, 0.11f, 0.34f, 0.34f, 0.10f), .. Enumerable.Range(0, 4).Select(i => Clay.Roll(new(0, 1.18f, -0.26f + i * 0.175f), new(-0.02f, 1.62f + (i is 1 or 2 ? 0.12f : 0) - (i == 3 ? 0.08f : 0), -0.31f + i * 0.205f), 0.090f, 0.078f)), Clay.Roll(new(0, 0.80f, 0.26f), new(0, 1.08f, 0.52f), 0.100f, 0.080f)]); Cone(n, M("1d1a24"), 0, 0.42f, 0, 0.24f, 0.22f, 0.30f); var g = Group(n, 0.04f, 0.46f, 0.55f); g.Name = "read"; Word(g, "NOPE!", 0.34f, "ffe14a"); break; }

            // Dan: a tank with no markings from any army, and a rugby ball
            case "rugby_ball": RugbyBall(Group(n, 0.20f, 0, 0), 0.27f); break;
            case "low_ball": RugbyBall(n, 0.26f); break;
            case "under_ball": { var g = Group(n, 0, -0.16f, 0); g.RotationDegrees = new(0, 0, 90); RugbyBall(g, 0.44f); break; }
            case "loose_ball": RugbyBall(n, 0.98f); break;
            case "up_ball": RugbyBall(n, 0.62f); break;
            case "gun_barrel": Tube(n, M(Olive), 0.55f, 0, 0, 0.085f, 1.15f, 0, 0, 90); Tube(n, M("6d7a40"), 0.50f, 0, 0, 0.115f, 0.26f, 0, 0, 90); Tube(n, M("3b4226"), 1.16f, 0, 0, 0.125f, 0.22f, 0, 0, 90); Cone(n, M("14150f", 0), 1.275f, 0, 0, 0.085f, 0.085f, 0.01f, 0, 0, -90); foreach (float x in new[] { 1.11f, 1.19f }) Box(n, M("14150f", 0), x, 0, 0, 0.03f, 0.10f, 0.256f); Ball(n, M("3b4226"), -0.04f, 0, 0, 0.14f, 0.13f, 0.13f); break;
            case "hatch": { var lid = Group(n, -0.56f, -0.50f, 0); lid.RotationDegrees = new(0, 0, 32); Cone(lid, M(Olive), 0.55f, 0, 0, 0.56f, 0.52f, 0.12f); Cone(lid, M("3b4226"), 0.55f, 0.075f, 0, 0.36f, 0.34f, 0.06f); Ring(lid, M("c9cdb4"), 0.55f, -0.10f, 0, 0.15f, 0.028f, 90); for (int i = 0; i < 8; i++) Ball(lid, M("8a9660", 0.008f), 0.55f + 0.45f * MathF.Cos(i * MathF.Tau / 8), 0.065f, 0.45f * MathF.Sin(i * MathF.Tau / 8), 0.035f, 0.025f, 0.035f); Tube(lid, M("3b4226"), -0.02f, 0, 0, 0.06f, 0.46f, 90); break; }
            case "main_gun":
                Sculptor.Blob(n, M(Olive), 0.07f, 0.034f, Clay.Block(-0.18f, 0, 0, 0.38f, 0.24f, 0.40f, 0.12f), Clay.Block(0.20f, 0, 0, 0.14f, 0.16f, 0.22f, 0.06f)); Cone(n, M("3b4226"), -0.24f, 0.27f, 0, 0.19f, 0.17f, 0.10f); Tube(n, M("6d7a40"), 0.48f, 0, 0, 0.115f, 0.36f, 0, 0, 90); Tube(n, M(Olive), 0.82f, 0, 0, 0.085f, 0.60f, 0, 0, 90); Tube(n, M("3b4226"), 1.10f, 0, 0, 0.135f, 0.20f, 0, 0, 90); for (int i = 0; i < 5; i++) Ball(n, M("8a9660", 0.008f), -0.42f + 0.12f * i, 0.16f, 0.37f, 0.026f, 0.026f, 0.026f);
                { var b = Group(n, 1.22f, 0, 0); b.Name = "blast"; for (int i = 0; i < 7; i++) { float a = (i - 3) * 0.42f; Cone(b, M(i % 2 == 0 ? "ff8a1e" : "ffc63a", 0), 0.24f * MathF.Cos(a), 0.26f * MathF.Sin(a), 0, 0.15f, 0.005f, 0.62f - 0.07f * MathF.Abs(i - 3), 0, 0, Mathf.RadToDeg(a) - 90); } Ball(b, M("fff6c4", 0), 0.12f, 0, 0.05f, 0.22f, 0.20f, 0.18f); } break;
            case "goal_posts": foreach (int s in new[] { -1, 1 }) { Tube(n, M("f7f5ee"), 0.52f * s, 1.75f, 0, 0.055f, 3.5f); Tube(n, M("2456b0"), 0.52f * s, 0.55f, 0, 0.13f, 1.1f); } Tube(n, M("f7f5ee"), 0, 1.95f, 0, 0.050f, 1.04f, 0, 0, 90); { var b = Group(n, 0, 3.0f, 0.3f); b.Name = "ball"; b.RotationDegrees = new(0, 0, 62); RugbyBall(b, 0.34f); } break;
            case "tracks": foreach (int s in new[] { -1, 1 }) { var t = Group(n, 0.86f * s, 0, 0); t.Name = s > 0 ? "track_a" : "track_b"; for (int i = 0; i < 3; i++) { var w = Group(t, (i - 1) * 0.34f, 0, 0); Cone(w, M("6d7a40"), 0, 0, 0, 0.21f, 0.21f, 0.26f, 90); Cone(w, M("c9cdb4", 0.010f), 0, 0, 0.14f, 0.08f, 0.07f, 0.04f, 90); } Tread(t, 0.34f, 0.27f, 0.34f); } break;
            case "dan_tank": Tank(n); break;
            case "shell": Tube(n, M("d9a832"), -0.10f, 0, 0, 0.145f, 0.36f, 0, 0, 90); Cone(n, M("b5482a"), 0.24f, 0, 0, 0.145f, 0.02f, 0.34f, 0, 0, -90); Ring(n, M("fff0b0", 0), 0.06f, 0, 0, 0.142f, 0.016f, 0, 0, 90); Cone(n, M("ffb52e", 0), -0.42f, 0, 0, 0.11f, 0.01f, 0.30f, 0, 0, 90); break;
            case "armour": Sculptor.Blob(n, M(Olive), 0.05f, 0.036f, Clay.Block(0, 1.0f, 0, 0.10f, 0.86f, 0.56f, 0.10f)); Box(n, M("6d7a40"), 0.10f, 1.62f, 0, 0.05f, 0.16f, 0.72f); Box(n, M("14150f", 0), 0.13f, 1.62f, 0, 0.012f, 0.07f, 0.56f); foreach (float y in new[] { 0.34f, 0.86f, 1.38f }) foreach (float z in new[] { -0.45f, 0.45f }) { Ball(n, M("c9cdb4", 0.010f), 0.105f, y, z, 0.03f, 0.05f, 0.05f); } for (int i = 0; i < 4; i++) Box(n, M(i % 2 == 0 ? "ffc63a" : "1c1d16", 0), 0.106f, 0.62f, -0.27f + i * 0.18f, 0.012f, 0.20f, 0.18f, 24); break;

            // Amelia: cutlery, and sums written in the air
            case "fork": Fork(n, 1.0f); break;
            case "fork_spaghetti": Fork(n, 1.0f); for (int k = 0; k < 3; k++) { int o = k; Sculptor.Pipe(n, M(k == 1 ? "ffe7a0" : "f5cf6a"), Enumerable.Range(0, 60).Select(i => { float a = i * 0.72f + o * 2.1f, t = i / 59f, r = 0.10f + 0.13f * MathF.Sin(MathF.PI * t); return new Vector3(0.90f + 0.30f * (t - 0.5f), MathF.Cos(a) * r, MathF.Sin(a) * r); }).ToArray(), _ => 0.030f, rings: 180); } Ball(n, M("b8401f"), 1.02f, 0.16f, 0.08f, 0.10f, 0.09f, 0.10f); break;
            case "fork_down": { var g = Group(n, 0, 0.45f, 0); g.RotationDegrees = new(0, 0, -90); g.Scale = Vector3.One * 0.98f; Fork(g, 1.0f); break; }
            case "chomp": foreach (int s in new[] { -1, 1 }) { var j = Group(n, -0.46f, 0, 0); j.Name = s > 0 ? "jaw_a" : "jaw_b"; Sculptor.Blob(j, M("f0647c"), 0.06f, 0.030f, Clay.Block(0.46f, 0.25f * s, 0, 0.44f, 0.10f, 0.27f, 0.10f)); for (int i = 0; i < 5; i++) Sculptor.Blob(j, M("fffdf2"), 0.02f, 0.020f, Clay.Block(0.14f + i * 0.165f, 0.10f * s, 0.15f, 0.072f, 0.095f, 0.10f, 0.035f)); } break;
            case "integral": { var g = Group(n); g.Name = "read"; Sum(g, 0.085f, [new(0.34f, 0.66f, 0), new(0.24f, 0.80f, 0), new(0.08f, 0.70f, 0), new(0, 0.30f, 0), new(0, -0.30f, 0), new(-0.08f, -0.70f, 0), new(-0.24f, -0.80f, 0), new(-0.34f, -0.66f, 0)]); Sum(g, 0.040f, [new(0.34f, -0.12f, 0), new(0.60f, 0.20f, 0)], "ffd23f"); Sum(g, 0.040f, [new(0.34f, 0.20f, 0), new(0.60f, -0.12f, 0)], "ffd23f"); break; }
            case "cubed": Sum(n, 0.085f, [new(-0.52f, -0.42f, 0), new(0.10f, 0.28f, 0)]); Sum(n, 0.085f, [new(-0.52f, 0.28f, 0), new(0.10f, -0.42f, 0)]); Sum(n, 0.070f, [new(0.26f, 0.72f, 0), new(0.50f, 0.78f, 0), new(0.56f, 0.60f, 0), new(0.36f, 0.48f, 0)], "ffd23f"); Sum(n, 0.070f, [new(0.36f, 0.48f, 0), new(0.62f, 0.38f, 0), new(0.52f, 0.14f, 0), new(0.24f, 0.18f, 0)], "ffd23f"); break;
            case "plus_minus": Sum(n, 0.105f, [new(0.52f, 0, 0), new(1.22f, 0, 0)], "8ff0a8"); Sum(n, 0.105f, [new(0.87f, -0.35f, 0), new(0.87f, 0.35f, 0)], "8ff0a8"); Sum(n, 0.115f, [new(-0.50f, 0, 0), new(-1.26f, 0, 0)], "ff7d8c"); break;
            case "equals_wide": foreach (int s in new[] { -1, 1 }) foreach (float y in new[] { -0.15f, 0.15f }) Sum(n, 0.075f, [new(0.50f * s, y, 0), new(1.22f * s, y, 0)], "ffd23f"); break;
            case "divide": Sum(n, 0.085f, [new(-0.42f, 0, 0), new(0.42f, 0, 0)]); foreach (int s in new[] { -1, 1 }) Ball(n, M("ffd23f"), 0, 0.27f * s, 0, 0.115f, 0.115f, 0.09f); break;
            case "minus": Sum(n, 0.095f, [new(-0.42f, 0, 0), new(0.42f, 0, 0)], "ff7d8c"); break;
            case "times": Sum(n, 0.090f, [new(-0.34f, -0.34f, 0), new(0.34f, 0.34f, 0)], "ffd23f"); Sum(n, 0.090f, [new(-0.34f, 0.34f, 0), new(0.34f, -0.34f, 0)], "ffd23f"); break;
            case "less_than": Sum(n, 0.090f, [new(-0.44f, 0.38f, 0), new(0.40f, 0, 0), new(-0.44f, -0.38f, 0)]); break;
            case "sq_root": Sum(n, 0.070f, [new(-0.92f, -0.10f, 0), new(-0.74f, 0.02f, 0), new(-0.52f, -0.44f, 0), new(-0.28f, 0.40f, 0), new(0.84f, 0.40f, 0), new(0.84f, 0.24f, 0)]); { var g = Group(n, 0.26f, -0.04f, 0); Word(g, "9", 0.52f, "ffd23f", font: "amelia"); } break;
            case "pi_ring": for (int i = 0; i < 9; i++) { float a = i * MathF.Tau / 9; var g = Group(n, MathF.Sin(a) * 1.0f, 0.06f * MathF.Sin(i * 2.1f), MathF.Cos(a) * 1.0f); g.RotationDegrees = new(0, Mathf.RadToDeg(a), 0); Word(g, "3.1415926"[i].ToString(), 0.52f, i % 2 == 0 ? "ffffff" : "ffd23f", 0, false, "amelia"); } break;
            case "curve": Sum(n, 0.075f, Enumerable.Range(0, 14).Select(i => { float x = i / 13f; return new Vector3(-1.05f + 1.25f * x, -0.75f + 1.55f * MathF.Pow(x, 3.2f), 0); }).ToArray(), "8ff0a8"); Sum(n, 0.030f, [new(-1.15f, 0.55f, -0.05f), new(-1.15f, -0.85f, -0.05f), new(0.35f, -0.85f, -0.05f)]); break;
            case "chalk_stick": Tube(n, M("ffffff"), 0.12f, 0, 0, 0.045f, 0.34f, 0, 0, 90); break;
            case "sine": Sum(n, 0.060f, Enumerable.Range(0, 25).Select(i => new Vector3(-0.50f + i / 24f, 0.24f * MathF.Sin(i / 24f * MathF.Tau * 1.25f), 0)).ToArray(), "8ff0a8"); Ball(n, M("ffffff"), 0.50f, 0.24f, 0, 0.10f, 0.10f, 0.09f); break;
            case "pi_pie":
                Cone(n, M("c9cdd6"), 0, 0.03f, 0, 0.24f, 0.37f, 0.15f); Sculptor.Blob(n, M("d9973f"), 0.05f, 0.026f, [Clay.Egg(0, 0.12f, 0, 0.36f, 0.12f, 0.36f), .. Enumerable.Range(0, 14).Select(i => Clay.Egg(0.36f * MathF.Cos(i * MathF.Tau / 14), 0.13f, 0.36f * MathF.Sin(i * MathF.Tau / 14), 0.075f, 0.055f, 0.075f))]);
                { var g = Group(n, 0, 0.56f, 0.02f); Sum(g, 0.050f, [new(-0.24f, 0.15f, 0), new(-0.18f, 0.20f, 0), new(0.25f, 0.20f, 0)]); Sum(g, 0.046f, [new(-0.09f, 0.18f, 0), new(-0.11f, -0.05f, 0), new(-0.18f, -0.20f, 0)]); Sum(g, 0.046f, [new(0.10f, 0.18f, 0), new(0.10f, -0.10f, 0), new(0.20f, -0.19f, 0)]); } break;
            case "luc_sled": RocketSled(n, true); break;

            // Kieran. Anything that starts with slip: is an argument brushed on a strip of paper; the rest is ink with a bad temper
            case var said when said.StartsWith("slip:"): Slip(n, said[5..], 0.50f); break;
            case "slip_ring": { string[] w = ["A", "SO", "B", "SO", "C", "SO", "A", "SO"]; for (int i = 0; i < 8; i++) { float a = i * MathF.Tau / 8; var g = Group(n, MathF.Sin(a) * 1.0f, 0.06f * MathF.Sin(i * 1.9f), MathF.Cos(a) * 1.0f); g.RotationDegrees = new(0, Mathf.RadToDeg(a), 0); Strip(g, w[i], 0.56f, 0.40f, false); } break; }
            case "spirit_fist": Spirit(n, 0.62f); break;
            case "spirit_jab": Spirit(n, 0.42f); break;
            case "spirit_up": { var g = Group(n); g.RotationDegrees = new(0, 0, 90); Spirit(g, 0.44f); break; }
            case "two_sides": foreach (int s in new[] { -1, 1 }) { var g = Group(n, 1.15f * s, 0, 0); g.RotationDegrees = new(0, s > 0 ? 0 : 180, 0); Spirit(g, 0.46f); } break;
            case "low_ink": Sculptor.Pipe(n, M("2a1245", 0), [new(-0.75f, -0.02f, 0), new(-0.2f, 0.05f, 0.1f), new(0.35f, 0, 0), new(0.55f, 0.24f, 0)], t => 0.11f * Sculptor.Ends(t, 0.5f, 0.3f)); Sculptor.Pipe(n, M("a57bff", 0), [new(-0.55f, 0.07f, 0.08f), new(-0.1f, 0.14f, 0.16f), new(0.35f, 0.08f, 0.08f)], t => 0.035f * Sculptor.Ends(t, 0.4f, 0.4f)); break;
            case "question": { Flames(n, 0.40f, 9); var q = Group(n, 0, 0, 0.12f); Sum(q, 0.070f, [new(-0.15f, 0.10f, 0.16f), new(-0.10f, 0.24f, 0.16f), new(0.06f, 0.26f, 0.16f), new(0.15f, 0.13f, 0.16f), new(0.03f, 0.0f, 0.16f), new(0.0f, -0.10f, 0.16f)], "efe6ff"); Ball(q, M("efe6ff"), 0, -0.23f, 0.16f, 0.060f, 0.060f, 0.05f); break; }
            case "straw_man": StrawMan(n); break;
            case "high_ground": Sculptor.Blob(n, M("8d8799"), 0.16f, 0.040f, [Clay.Block(0, 0.9f, 0, 0.26f, 0.95f, 0.24f, 0.06f), Clay.Block(0.02f, 2.10f, 0, 0.50f, 0.30f, 0.34f, 0.10f), Clay.Block(-0.02f, 2.62f, 0, 0.42f, 0.28f, 0.30f, 0.10f), Clay.Block(0.16f, 1.5f, 0.1f, 0.20f, 0.25f, 0.20f, 0.06f), Clay.Block(-0.22f, 0.5f, 0.1f, 0.18f, 0.28f, 0.20f, 0.06f)]); for (int i = 0; i < 3; i++) Sculptor.Pipe(n, M("a57bff", 0), [new(-0.28f + 0.20f * i, 0.3f + 0.5f * i, 0.30f), new(-0.10f + 0.12f * i, 0.8f + 0.5f * i, 0.37f), new(-0.20f + 0.18f * i, 1.3f + 0.5f * i, 0.37f)], t => 0.030f * Sculptor.Ends(t, 0.3f, 0.3f)); { var g = Group(n, 0, 3.0f, 0.1f); Strip(g, "HIGH GROUND", 1.05f, 0.30f); } break;
            case "gavel": Gavel(n, 1.0f); break;
            case "gavel_side": { var g = Group(n); g.RotationDegrees = new(0, 0, -35); Gavel(g, 0.8f); break; }
            case "ink_trail": for (int i = 0; i < 5; i++) { float y = (i - 2) * 0.17f, l = 1.5f - 0.25f * MathF.Abs(i - 2); Sculptor.Pipe(n, M(i % 2 == 0 ? "2a1245" : "a57bff", 0), [new(0.25f, y * 0.5f, 0), new(-l * 0.4f, y + 0.05f, 0), new(-l, y * 1.3f, 0)], t => 0.085f * Sculptor.Ends(t, 0.25f, 0.8f)); } break;
            case "chamber":
                // Floor, back wall and a rail of slips, exactly as wide as the move reaches
                Cone(n, Glass("1a0b2e", 0.80f), 0, 0.01f, 0, 1.90f, 1.90f, 0.02f); Ring(n, M("a57bff", 0), 0, 0.03f, 0, 1.88f, 0.030f); Ring(n, M("efe6ff", 0), 0, 0.03f, 0, 1.55f, 0.014f);
                { var wall = new MeshInstance3D { Mesh = new SphereMesh { Radius = 1.90f, Height = 1.90f, IsHemisphere = true, RadialSegments = 48, Rings = 16 }, MaterialOverride = Glass("24103f", 0.42f), Position = new(0, 0, -0.35f), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }; n.AddChild(wall); }
                foreach (int s in new[] { -1, 1 }) { Sculptor.Blob(n, M("3a2158"), 0.03f, 0.030f, Clay.Block(1.35f * s, 0.42f, -0.55f, 0.20f, 0.42f, 0.16f, 0.04f), Clay.Block(1.33f * s, 0.88f, -0.52f, 0.27f, 0.06f, 0.22f, 0.03f)); Flames(Group(n, 1.35f * s, 1.15f, -0.5f), 0.22f, 7); }
                { var g = Group(n, 0, 1.05f, 0); g.Name = "slips"; string[] w = ["FOR", "AGAINST", "PROOF", "SOURCE?", "HENCE", "THUS"]; for (int i = 0; i < 6; i++) { float a = i * MathF.Tau / 6; var k = Group(g, MathF.Sin(a) * 1.55f, 0.18f * MathF.Sin(i * 2.2f), MathF.Cos(a) * 1.55f); k.RotationDegrees = new(0, Mathf.RadToDeg(a), 0); Strip(k, w[i], 0.72f, 0.28f); } } break;

            // Alex: a basketball, a skateboard with its own artwork, and ghost light from the city at night. Our own designs, no brands
            case "basketball": Basketball(Group(n, 0.17f, 0, 0), 0.185f); break;
            case "pass_ball": Basketball(n, 0.20f); for (int i = 0; i < 3; i++) Sculptor.Pipe(n, Glass("ffb36b", 0.55f), [new(-0.80f, 0.11f * (i - 1), 0), new(-0.22f, 0.12f * (i - 1), 0)], t => 0.022f * Sculptor.Ends(t, 0.8f, 0.1f)); break;
            case "ball_finger": Basketball(n, 0.24f); foreach (float y in new[] { -0.10f, 0.10f }) Ring(n, Glass("ffffff", 0.55f), 0, y, 0, 0.36f, 0.012f); break;
            case "bank_ball": Basketball(n, 0.24f); break;
            case "skateboard": { var g = Group(n, 0.50f, 0, 0); g.RotationDegrees = new(90, 0, 0); Skateboard(g, 1.15f); break; }
            case "board_ride" or "board_under" or "board_low" or "board_flip": Skateboard(Group(n), id == "board_low" ? 0.95f : 1.05f); break;
            case "board_over": { var g = Group(n); g.RotationDegrees = new(0, 0, 0); Skateboard(g, 1.35f); break; }
            case "board_ring": foreach (int s in new[] { -1, 1 }) { var g = Group(n, 0, -0.05f, 0.95f * s); g.RotationDegrees = new(s * 38, 0, 0); Skateboard(g, s > 0 ? 1.15f : 0.01f); Soulfire(Group(n, 0, 0, -0.95f * s), 0.26f, 7); } break;
            case "board_sweep": foreach (int s in new[] { -1, 1 }) { var g = Group(n, 0.95f * s, 0, 0); Skateboard(g, 0.9f); } break;
            case "board_grind":
            {
                Skateboard(Group(n, 0, 0.16f, 0), 1.10f); var rail = Group(n); rail.Name = "rail"; Sculptor.Pipe(rail, M(Soul, 0), [new(-1.5f, 0.10f, 0), new(0, 0.10f, 0), new(1.15f, 0.10f, 0)], t => 0.045f * Sculptor.Ends(t, 0.35f, 0.15f)); Sculptor.Pipe(rail, Glass(Soul, 0.35f), [new(-1.6f, 0.10f, 0), new(0, 0.10f, 0), new(1.2f, 0.10f, 0)], t => 0.13f * Sculptor.Ends(t, 0.4f, 0.2f));
                for (int i = 0; i < 3; i++) Sculptor.Pipe(rail, M("1d5f58"), [new(-0.9f + 0.8f * i, -0.02f, 0), new(-0.9f + 0.8f * i, 0.08f, 0)], _ => 0.030f); break;
            }
            case "ghost_hoop":
            {
                // A hoop of ghost light: backboard, ring and a net that fades away
                Box(n, Glass(Soul, 0.28f), -0.10f, 0.42f, -0.52f, 1.10f, 0.72f, 0.03f); foreach (var (x, y, w, h) in new[] { (-0.10f, 0.79f, 1.14f, 0.045f), (-0.10f, 0.05f, 1.14f, 0.045f), (-0.66f, 0.42f, 0.045f, 0.76f), (0.46f, 0.42f, 0.045f, 0.76f), (-0.10f, 0.46f, 0.44f, 0.030f), (-0.10f, 0.20f, 0.44f, 0.030f), (-0.31f, 0.33f, 0.030f, 0.28f), (0.11f, 0.33f, 0.030f, 0.28f) }) Box(n, M(Soul, 0), x, y, -0.50f, w, h, 0.04f);
                Ring(n, M("ff8a3c"), -0.05f, 0, 0, 0.46f, 0.030f); for (int i = 0; i < 12; i++) { float a = i * MathF.Tau / 12, b = a + MathF.Tau / 12; foreach (float e in new[] { b, a - MathF.Tau / 12 }) Sculptor.Pipe(n, M("dffff3", 0), [new(-0.05f + 0.45f * MathF.Cos(a), 0, 0.45f * MathF.Sin(a)), new(-0.05f + 0.34f * MathF.Cos(e), -0.25f, 0.34f * MathF.Sin(e)), new(-0.05f + 0.27f * MathF.Cos(a), -0.48f, 0.27f * MathF.Sin(a))], _ => 0.009f); }
                var ball = Group(n); ball.Name = "ball"; Basketball(ball, 0.22f); break;
            }
            case "seance":
            {
                // A circle of chalk and candlelight, as wide as the move, with a wisp rising at each end
                Cone(n, Glass("0d2b2a", 0.72f), 0, 0.01f, 0, 1.74f, 1.74f, 0.015f); Hex(n, 1.72f, 0.030f); foreach (int s in new[] { -1, 1 }) { Soulfire(Group(n, 0.95f * s, 0.10f, 0.05f), 0.52f, 11); Soulfire(Group(n, 1.45f * s, 0.06f, 0), 0.30f, 7); Soulfire(Group(n, 0.48f * s, 0.06f, 0.1f), 0.26f, 7); } break;
            }
            case "hex_mark":
            {
                Cone(n, Glass("0d2b2a", 0.72f), 0, -0.07f, 0, 0.48f, 0.48f, 0.015f); var ring = Group(n, 0, -0.055f, 0); ring.Name = "ring"; Hex(ring, 0.46f, 0.018f); var hand = Group(n, 0, 0, 0); hand.Name = "hand"; GhostHand(hand, 1.0f); break;
            }
            case "cold_hand": { var g = Group(n, -0.25f, 0, 0); g.RotationDegrees = new(0, 0, -90); GhostHand(g, 0.95f); break; }
            case "ghost_line":
                // A line of light strung through the air, with the trolley Alex hangs from
                Sculptor.Pipe(n, M(Soul, 0), [new(-1.5f, 0, 0), new(0, 0, 0), new(0.85f, 0, 0)], t => 0.030f * Sculptor.Ends(t, 0.5f, 0.1f)); Sculptor.Pipe(n, Glass(Soul, 0.35f), [new(-1.7f, 0, 0), new(0, 0, 0), new(0.9f, 0, 0)], t => 0.10f * Sculptor.Ends(t, 0.5f, 0.2f)); foreach (int s in new[] { -1, 1 }) Soulfire(Group(n, -0.45f + 0.3f * s, 0, 0), 0.16f, 5); Box(n, M("2b2d36"), 0, -0.05f, 0, 0.22f, 0.10f, 0.10f); break;

            // Ethan. The car is a made-up red Italian sports car: no badge or name
            case "horn": Cone(n, M("e6b23a"), 0.30f, 0, 0, 0.035f, 0.07f, 0.42f, 0, 0, -90); Cone(n, M("e6b23a"), 0.57f, 0, 0, 0.07f, 0.20f, 0.14f, 0, 0, -90); Ring(n, M("fff0b0", 0.010f), 0.64f, 0, 0, 0.19f, 0.020f, 0, 0, 90); Ball(n, M("26262c"), 0.0f, 0, 0, 0.145f, 0.125f, 0.125f); break;
            case "airbag": Sculptor.Blob(n, M("f4f2ec"), 0.10f, 0.035f, Clay.Egg(0, 0, 0, 0.27f, 0.42f, 0.42f), Clay.Egg(0.05f, 0.20f, 0, 0.20f, 0.20f, 0.30f), Clay.Egg(0.05f, -0.20f, 0, 0.20f, 0.20f, 0.30f)); Ring(n, M("c9c5bb", 0), 0.06f, 0, 0, 0.36f, 0.010f, 0, 0, 90); Ring(n, M("23232a"), -0.27f, 0, 0, 0.25f, 0.034f, 0, 0, 90); break;
            case "car_door": Sculptor.Blob(n, M(Red), 0.04f, 0.028f, Clay.Block(0.56f, -0.10f, 0, 0.50f, 0.25f, 0.045f, 0.04f)); Sculptor.Pipe(n, M(Red), [new(0.08f, 0.12f, 0), new(0.34f, 0.46f, 0), new(0.86f, 0.46f, 0), new(1.03f, 0.12f, 0)], _ => 0.032f); Box(n, Glass("a8d8ee", 0.55f), 0.58f, 0.28f, 0, 0.58f, 0.32f, 0.02f); Box(n, M("e8edf2", 0.010f), 0.24f, 0.02f, 0.055f, 0.17f, 0.035f, 0.03f); Box(n, M("f6f2e8", 0), 0.56f, -0.21f, 0.048f, 0.96f, 0.04f, 0.006f); Sculptor.Blob(n, M(Red), 0.02f, 0.02f, Clay.Egg(0.96f, 0.18f, 0.10f, 0.05f, 0.05f, 0.08f)); break;
            case "driver": case "wedge":
            {
                // A golf club: grip, steel shaft, and either a fat wooden-looking head or a thin slanted blade. No maker's name
                bool wood = id == "driver"; float l = wood ? 1.12f : 0.98f; Sculptor.Pipe(n, M("26262c"), [new(-0.20f, 0, 0), new(0.02f, 0, 0), new(0.22f, 0, 0)], t => 0.034f - 0.008f * t); for (int i = 0; i < 4; i++) Ring(n, M(Red, 0), -0.14f + 0.09f * i, 0, 0, 0.032f, 0.006f, 0, 0, 90); Sculptor.Pipe(n, M("d5dde6", 0.012f), [new(0.20f, 0, 0), new(0.6f, 0, 0), new(l, 0, 0)], _ => 0.018f);
                if (wood) { Sculptor.Blob(n, M(Red), 0.05f, 0.026f, Clay.Egg(l + 0.02f, -0.06f, 0.02f, 0.115f, 0.16f, 0.15f), Clay.Roll(new(l - 0.14f, 0, 0), new(l, -0.02f, 0), 0.030f, 0.055f)); Box(n, M("e8edf2", 0.010f), l + 0.02f, 0.095f, 0.02f, 0.16f, 0.02f, 0.20f); Ball(n, M("f6f2e8", 0), l - 0.08f, -0.07f, 0.02f, 0.02f, 0.10f, 0.03f); }
                else { Sculptor.Blob(n, M("dfe6ec"), 0.03f, 0.024f, Clay.Block(l + 0.02f, 0.0f, 0.10f, 0.095f, 0.030f, 0.15f, 0.03f)).RotationDegrees = new(0, 0, 0); for (int i = 0; i < 4; i++) Box(n, M("6c7885", 0), l - 0.04f + 0.04f * i, 0.032f, 0.11f, 0.010f, 0.006f, 0.20f); }
                break;
            }
            case "bonnet": { var lid = Group(n, -0.62f, -1.0f, 0); lid.RotationDegrees = new(0, 0, 62); Sculptor.Blob(lid, M(Red), 0.06f, 0.034f, Clay.Block(0.62f, 0, 0, 0.60f, 0.045f, 0.46f, 0.04f), Clay.Egg(0.62f, 0.05f, 0, 0.42f, 0.07f, 0.16f)); foreach (int s in new[] { -1, 1 }) Box(lid, M("26262c", 0), 0.60f, 0.058f, 0.29f * s, 0.34f, 0.02f, 0.05f); Tube(n, M("c3cad4"), 0.02f, -0.42f, 0.30f, 0.022f, 0.90f, 0, 0, -8); break; }
            case "oil_can": Cone(n, M("c4161f"), 0.10f, 0, 0, 0.17f, 0.17f, 0.30f); Cone(n, M("e8edf2"), 0.10f, 0.19f, 0, 0.17f, 0.05f, 0.09f); Sculptor.Pipe(n, M("c3cad4"), [new(0.20f, 0.06f, 0), new(0.42f, 0.20f, 0), new(0.72f, 0.10f, 0)], t => 0.045f - 0.030f * t); Ball(n, M("f6f2e8", 0), 0.10f, 0, 0.165f, 0.09f, 0.07f, 0.01f); break;
            case "oil_slick": Ball(n, M("17161c", 0), 0, 0, 0, 0.74f, 0.045f, 0.36f); Ball(n, M("17161c", 0), 0.42f, 0, 0.16f, 0.34f, 0.040f, 0.20f); for (int i = 0; i < 3; i++) Ball(n, Glass(i == 0 ? "6a4fd0" : i == 1 ? "2fa8a0" : "d8b04a", 0.55f), -0.12f + 0.05f * i, 0.030f + 0.008f * i, 0.04f, 0.44f - 0.13f * i, 0.018f, 0.20f - 0.055f * i); break;
            case "propeller": Ball(n, M(Red), 0, 0.05f, 0, 0.13f, 0.17f, 0.13f); foreach (int s in new[] { -1, 1 }) { Sculptor.Blob(n, M("c98a4b"), 0.04f, 0.028f, Clay.Roll(new(0.10f * s, 0, 0), new(0.95f * s, 0, 0), 0.075f, 0.105f)).Scale = new(1, 0.34f, 1); Ball(n, M("ffd23c", 0), 0.98f * s, 0, 0, 0.09f, 0.042f, 0.11f); } Cone(n, Glass("ffffff", 0.20f), 0, 0, 0, 1.05f, 1.05f, 0.012f); Tube(n, M("8a97a8"), 0, -0.32f, 0, 0.035f, 0.55f); break;
            case "burnout": foreach (int s in new[] { -1, 1 }) { var t = Group(n, 0.92f * s, 0, 0); t.Name = s > 0 ? "tyre_a" : "tyre_b"; Tyre(t, 0.38f, 0.24f); } break;
            case "exhaust": foreach (int s in new[] { -1, 1 }) { Sculptor.Pipe(n, M("c3cad4"), [new(-0.72f, 0.08f, 0.10f * s), new(-0.45f, 0, 0.10f * s), new(-0.20f, 0, 0.10f * s)], _ => 0.075f); Ball(n, M("17161c", 0), -0.165f, 0, 0.10f * s, 0.012f, 0.055f, 0.055f); Cone(n, M("ff8a1e", 0), 0.14f, 0, 0.10f * s, 0.15f, 0.01f, 0.64f, 0, 0, -90); Cone(n, M("fff0a0", 0), 0.02f, 0, 0.10f * s, 0.09f, 0.01f, 0.38f, 0, 0, -90); } break;
            case "seat_belt": Sculptor.Pipe(n, M("2c2d36"), [new(-0.60f, 0.12f, 0), new(-0.36f, 0, 0), new(-0.08f, 0.04f, 0), new(0.08f, 0, 0)], _ => 0.060f).Scale = new(1, 1, 0.35f); Box(n, M("d5dde6"), 0.16f, 0, 0, 0.18f, 0.13f, 0.03f); Sculptor.Blob(n, M(Red), 0.02f, 0.02f, Clay.Block(0.34f, 0, 0, 0.12f, 0.10f, 0.06f, 0.03f)); break;
            case "plane_wing": Sculptor.Blob(n, M("f4f1ea"), 0.04f, 0.030f, Clay.Block(0.55f, 0, 0, 0.54f, 0.045f, 0.20f, 0.04f)); Box(n, M(Red), 0.98f, 0, 0, 0.18f, 0.10f, 0.41f); Box(n, M(Red), 0.30f, 0, 0, 0.10f, 0.10f, 0.41f); foreach (int s in new[] { -1, 1 }) Ball(n, M("2a63c0", 0), 0.64f, 0.05f * s, 0, 0.12f, 0.006f, 0.12f); break;
            case "plane": { var toy = Group(n, 0.06f, 0.02f, 0); toy.RotationDegrees = new(0, 0, 6); Plane(toy, 1, false); break; }
            case "fly_by": { var toy = Group(n); toy.Scale = Vector3.One * 0.62f; Plane(toy, 1, true); break; }
            case "tyre": Tyre(n, 0.40f, 0.26f); break;
            case "spare_wheel": Tyre(n, 0.40f, 0.24f); break;
            case "car_front": Car(n, false); break;
            case "red_car": Car(n, true); break;

            // ------------------------------------------------ items
            case "pie": Cone(n, M("d99a4e"), 0, 0.09f, 0, 0.24f, 0.32f, 0.18f); Ball(n, M("f2c277"), 0, 0.18f, 0, 0.31f, 0.13f, 0.31f); for (int i = 0; i < 9; i++) Ball(n, M("c98438", 0.01f), MathF.Cos(i * 0.698f) * 0.3f, 0.19f, MathF.Sin(i * 0.698f) * 0.3f, 0.07f, 0.05f, 0.07f); Ball(n, M("e2402f", 0.01f), 0, 0.33f, 0, 0.06f, 0.06f, 0.06f); break;
            case "pudding": Ball(n, M("5a3222"), 0, 0.26f, 0, 0.30f, 0.27f, 0.30f); Ball(n, M("fff8ea"), 0, 0.38f, 0, 0.27f, 0.17f, 0.27f); Ball(n, M("e2402f", 0.01f), 0.03f, 0.56f, 0, 0.05f, 0.05f, 0.05f); foreach (int s in new[] { -1, 1 }) Ball(n, M("4fae52", 0.01f), 0.10f * s, 0.54f, 0, 0.1f, 0.03f, 0.05f, 0, 0, 20 * s); Cone(n, M("d9b36a", 0.008f), 0.14f, 0.62f, 0, 0.015f, 0.015f, 0.2f, 0, 0, -30); Ball(n, M("ffd23f", 0), 0.19f, 0.72f, 0, 0.05f, 0.05f, 0.05f).Name = "flame"; break;
            case "bounce_pad": Cone(n, M("3b4452"), 0, 0.05f, 0, 0.44f, 0.40f, 0.1f); for (int i = 0; i < 3; i++) Ring(n, M("c3cad4", 0.012f), 0, 0.13f + i * 0.06f, 0, 0.2f, 0.025f); Cone(n, M("ff4f9a"), 0, 0.33f, 0, 0.42f, 0.42f, 0.08f); Ring(n, M("ffffff", 0), 0, 0.37f, 0, 0.25f, 0.03f); break;
            case "banana": for (int i = 0; i < 4; i++) { var p = new Node3D { RotationDegrees = new(0, i * 90 + 20, 0), Position = new(0, 0.18f, 0) }; n.AddChild(p); Ball(p, M("ffd93b"), 0.17f, -0.07f, 0, 0.2f, 0.035f, 0.08f, 0, 0, -32); Ball(p, M("fff3c4", 0), 0.16f, -0.095f, 0, 0.17f, 0.025f, 0.06f, 0, 0, -32); } Cone(n, M("ffd93b"), 0, 0.24f, 0, 0.07f, 0.035f, 0.16f); Cone(n, M("6b4a1f", 0), 0, 0.33f, 0, 0.035f, 0.03f, 0.03f); break;
            case "balloon": Ball(n, mine, 0, 0.42f, 0, 0.25f, 0.30f, 0.25f); Cone(n, mine, 0, 0.12f, 0, 0.05f, 0.01f, 0.07f); Tube(n, M("ffffff", 0), 0, -0.05f, 0, 0.012f, 0.3f); Ball(n, M("ffffff", 0), 0.1f, 0.54f, 0.17f, 0.05f, 0.08f, 0.03f); break;

            // ------------------------------------------------ move props
            case "pint": Cone(n, M("d98e1f"), 0, 0, 0, 0.17f, 0.22f, 0.5f); Cone(n, M("fff8e6"), 0, 0.3f, 0, 0.23f, 0.24f, 0.14f); Ball(n, M("fff8e6"), 0.05f, 0.38f, 0, 0.2f, 0.1f, 0.2f); Ring(n, M("e9f3f7"), -0.24f, 0, 0, 0.13f, 0.035f, 90); break;
            case "barrel": Barrel(n, 0.42f, 0.8f, 0); break;
            case "coupe": Coupe(n); break;
            case "paws": foreach (int s in new[] { -1, 1 }) { Ball(n, M("2f2b38"), 0, 0.2f * s, 0, 0.34f, 0.24f, 0.26f); for (int i = -1; i <= 1; i++) Cone(n, M("f7f2e4", 0.01f), 0.36f, 0.2f * s + i * 0.1f, 0.06f, 0.045f, 0.003f, 0.26f, 0, 0, -90); } break;
            case "claws": for (int i = -1; i <= 1; i++) Ball(n, M("ffffff", 0.012f), 0.05f - MathF.Abs(i) * 0.06f, i * 0.13f, 0.1f, 0.38f, 0.025f, 0.02f, 0, 0, -12); break;
            case "curtain": Box(n, M("c4456f"), 0, 0.25f, -0.35f, 0.7f, 1.7f, 0.05f); for (int i = 0; i < 4; i++) Tube(n, M("a83358", 0), -0.27f + i * 0.18f, 0.25f, -0.32f, 0.04f, 1.7f); break;
            case "cat_flap": Box(n, M("ffffff"), 0, 0, 0, 0.75f, 0.1f, 0.6f, 0, 0, 12); Box(n, M("9fd8f0", 0), 0, 0.03f, 0, 0.5f, 0.1f, 0.4f, 0, 0, 12); break;
            case "wrecking_ball": Ball(n, M("4b5566"), 0, 0, 0, 0.55f, 0.55f, 0.55f); Ball(n, M("9aa6b8", 0), 0.15f, 0.22f, 0.4f, 0.12f, 0.08f, 0.08f); for (int i = 0; i < 6; i++) Ring(n, M("8a97a8", 0.01f), -0.6f - i * 0.17f, 0.04f * i, 0, 0.08f, 0.025f, i % 2 * 90); break;
            case "girder": foreach (int s in new[] { -1, 1 }) Box(n, M("e2502f"), 0.16f * s, 0, 0, 0.08f, 2.2f, 0.42f); Box(n, M("c43f22"), 0, 0, 0, 0.3f, 2.2f, 0.06f); break;
            case "hook": Ball(n, M("e2402f"), -0.12f, 0.12f, 0, 0.13f, 0.13f, 0.13f); for (int i = 0; i < 9; i++) { float a = Mathf.DegToRad(120 - i * 34); Ball(n, M("8a97a8"), 0.08f + MathF.Cos(a) * 0.2f, -0.1f + MathF.Sin(a) * 0.2f, 0, 0.065f, 0.065f, 0.065f); } break;
            case "magnet": for (int i = 0; i < 9; i++) { float a = Mathf.DegToRad(90 + i * 22.5f); Ball(n, M("e2402f"), MathF.Cos(a) * 0.36f, MathF.Sin(a) * 0.36f, 0, 0.13f, 0.13f, 0.13f); } foreach (int s in new[] { -1, 1 }) { Box(n, M("e2402f"), 0.12f, 0.36f * s, 0, 0.3f, 0.24f, 0.24f); Box(n, M("eef2f6"), 0.34f, 0.36f * s, 0, 0.16f, 0.25f, 0.25f); } break;
            case "crate": Box(n, M("c58b4e"), 0, 0, 0, 0.7f, 0.6f, 0.6f); foreach (int s in new[] { -1, 1 }) { Box(n, M("8f5f2f", 0), 0, 0.25f * s, 0.02f, 0.72f, 0.1f, 0.6f); Box(n, M("8f5f2f", 0), 0.3f * s, 0, 0.02f, 0.1f, 0.62f, 0.6f); } break;
            case "container": Container(n, "2f8fc4", 1.5f, 0.75f, 0.75f); break;
            case "bucket": Cone(n, M("b9c4cf"), 0, 0, 0, 0.26f, 0.36f, 0.6f, 0, 0, -70); Cone(n, mine, 0.28f, 0.1f, 0, 0.34f, 0.34f, 0.04f, 0, 0, -70); Ring(n, M("8d99a6"), 0.28f, 0.1f, 0, 0.36f, 0.03f, 0, 0, -70); break;
            case "brush": Tube(n, M("c98a4b"), -0.4f, 0, 0, 0.05f, 0.7f, 0, 0, 90); Box(n, M("8d99a6"), 0, 0, 0, 0.18f, 0.34f, 0.12f); Box(n, mine, 0.24f, 0, 0, 0.32f, 0.36f, 0.12f); break;
            case "roller": Cone(n, mine, 0, 0, 0, 0.2f, 0.2f, 0.75f, 90); Cone(n, M("5a6470"), 0, 0, 0, 0.07f, 0.07f, 0.85f, 90); Box(n, M("5a6470"), -0.3f, 0.12f, 0, 0.6f, 0.05f, 0.05f, 0, 0, -20); break;
            case "cursor": { var w = Mats.Make(new("ffffff"), 0.035f); Tri(n, w, new(0.55f, 0.35f, 0), new(-0.45f, 0.05f, 0), new(0.05f, -0.55f, 0), 0.12f); Box(n, w, -0.38f, -0.42f, 0, 0.75f, 0.22f, 0.12f, 0, 0, 42); break; }
            case "server": for (int i = 0; i < 4; i++) { Box(n, M("2b3240"), 0, -0.75f + i * 0.5f, 0, 0.8f, 0.44f, 0.6f); for (int k = 0; k < 5; k++) Ball(n, M(k % 2 == 0 ? "2ee6b8" : "ffd23f", 0), -0.28f + k * 0.12f, -0.75f + i * 0.5f, 0.31f, 0.03f, 0.03f, 0.02f); } break;
            case "brackets": foreach (int s in new[] { -1, 1 }) { Box(n, M("2ee6b8"), 0.95f * s, 0, 0, 0.12f, 1.0f, 0.12f); foreach (int k in new[] { -1, 1 }) Box(n, M("2ee6b8"), 0.82f * s, 0.46f * k, 0, 0.3f, 0.12f, 0.12f); } break;
            case "data_bolt": Tri(n, M("2ee6b8"), new(0.5f, 0.02f, 0), new(-0.1f, 0.24f, 0), new(-0.1f, -0.1f, 0), 0.12f); Tri(n, M("2ee6b8"), new(-0.55f, -0.02f, 0), new(0.08f, 0.1f, 0), new(0.08f, -0.24f, 0), 0.12f); break;
            case "window": Box(n, M("eef2ff"), 0, 0, 0, 0.95f, 0.65f, 0.08f); Box(n, M("5b55d6", 0), 0, 0.27f, 0.01f, 0.95f, 0.13f, 0.08f); Ball(n, M("ff5f57", 0), 0.38f, 0.27f, 0.06f, 0.035f, 0.035f, 0.02f); for (int i = 0; i < 3; i++) Box(n, M("9aa6c8", 0), -0.08f, 0.08f - i * 0.12f, 0.05f, 0.6f - i * 0.12f, 0.05f, 0.02f); break;
            case "cloud": foreach (var (x, y, s) in new[] { (-0.35f, 0f, 0.26f), (0f, 0.1f, 0.36f), (0.36f, 0f, 0.24f) }) Ball(n, M("ffffff"), x, y, 0, s, s * 0.85f, s * 0.8f); break;
            case "firewall": for (int y = 0; y < 5; y++) for (int z = 0; z < 2; z++) Box(n, M(y % 2 == 0 ? "ff7a3d" : "ffb347"), 0, -0.7f + y * 0.36f, -0.3f + z * 0.6f + y % 2 * 0.1f, 0.2f, 0.33f, 0.56f); break;
            case "selection": foreach (int s in new[] { -1, 1 }) for (int i = -2; i <= 2; i++) { Box(n, M("49f0c2", 0), i * 0.22f, 0.5f * s, 0, 0.13f, 0.05f, 0.05f); Box(n, M("49f0c2", 0), 0.5f * s, i * 0.22f, 0, 0.05f, 0.13f, 0.05f); } break;
            case "bin": Cone(n, M("9fc2d8"), 0, 0, 0, 0.3f, 0.4f, 0.7f); Ring(n, M("6f93aa"), 0, 0.35f, 0, 0.4f, 0.04f); break;
            case "cable": for (int i = 0; i < 7; i++) Ball(n, M("26313a", 0.01f), -0.15f - i * 0.15f, 0.08f * MathF.Sin(i * 1.3f), 0, 0.1f, 0.03f, 0.03f); Box(n, M("eef2ff"), 0.02f, 0, 0, 0.2f, 0.15f, 0.12f); foreach (int s in new[] { -1, 1 }) Box(n, M("d9a441", 0), 0.15f, 0.04f * s, 0, 0.1f, 0.03f, 0.03f); break;
            case "bone": Tube(n, M("fbf3df"), 0, 0, 0, 0.13f, 1.0f, 0, 0, 90); foreach (int s in new[] { -1, 1 }) foreach (int k in new[] { -1, 1 }) Ball(n, M("fbf3df"), 0.5f * s, 0.13f * k, 0, 0.18f, 0.18f, 0.16f); break;
            case "ring_blast": for (int i = 0; i < 3; i++) Ring(n, Glass("fff2a0", 0.8f - i * 0.2f), -0.3f + i * 0.35f, 0, 0, 0.25f + i * 0.17f, 0.03f, 0, 0, 90); break;
            case "frisbee": Cone(n, M("ff5a5a"), 0, 0, 0, 0.45f, 0.4f, 0.1f); Ring(n, M("ffffff", 0), 0, 0.05f, 0, 0.25f, 0.03f); break;
            case "net": for (int i = 0; i <= 5; i++) { Box(n, M("ffffff", 0), 0, -0.5f + i * 0.2f, 0, 0.03f, 0.03f, 1.0f); Box(n, M("ffffff", 0), 0, 0, -0.5f + i * 0.2f, 0.03f, 1.0f, 0.03f); } Box(n, M("ffd23f"), 0, 0.52f, 0, 0.06f, 0.09f, 1.05f); break;
            case "pillow": Ball(n, M("f3f1ff"), 0, 0, 0, 0.55f, 0.38f, 0.26f); foreach (int s in new[] { -1, 1 }) foreach (int k in new[] { -1, 1 }) Ball(n, M("f3f1ff"), 0.42f * s, 0.27f * k, 0, 0.12f, 0.1f, 0.08f); break;
            case "coffin": Box(n, M("5b3a52"), 0, 0, 0, 1.5f, 0.24f, 0.7f); Box(n, M("d9a441", 0), 0.2f, 0.13f, 0, 0.5f, 0.02f, 0.08f); Box(n, M("d9a441", 0), 0.28f, 0.13f, 0, 0.08f, 0.02f, 0.36f); break;
            case "duvet": Ring(n, M("5d74c8"), 0, 0, 0, 0.8f, 0.2f); Ring(n, M("f3f1ff", 0), 0, 0.02f, 0, 0.8f, 0.205f, 4, 0, 4).Scale = new(1, 0.4f, 1); break;
            case "cape": Ball(n, M("a83a6a"), 0, 0, 0, 0.6f, 0.4f, 0.06f, 0, 0, 14); Ball(n, M("2a2338"), 0, 0, -0.05f, 0.64f, 0.44f, 0.05f, 0, 0, 14); break;
            case "fangs": foreach (int k in new[] { -1, 1 }) foreach (int s in new[] { -1, 1 }) Cone(n, M("ffffff"), 0.16f * s, 0.24f * k, 0.1f, 0.09f, 0.004f, 0.34f, k > 0 ? 180 : 0); break;
            case "flame": foreach (var (c, s) in new[] { ("ff5a26", 1f), ("ffa62e", 0.72f), ("fff2a0", 0.42f) }) { Ball(n, M(c, 0), 0.05f, 0, (1 - s) * 0.3f, 0.5f * s, 0.34f * s, 0.3f * s); Cone(n, M(c, 0), 0.5f * s, 0, (1 - s) * 0.3f, 0.26f * s, 0.01f, 0.6f * s, 0, 0, -90); } break;
            case "nose_cone": Cone(n, M("ffffff"), 0, 0, 0, 0.34f, 0.03f, 0.65f); Cone(n, M("e2402f"), 0, -0.26f, 0, 0.36f, 0.32f, 0.12f); Ball(n, M("e2402f"), 0, 0.33f, 0, 0.06f, 0.09f, 0.06f); break;
            case "planets": for (int i = 0; i < 3; i++) { float a = i * 2.094f; Ball(n, M(i == 0 ? "ffb347" : i == 1 ? "6fb7e8" : "e2785f"), MathF.Cos(a) * 1.0f, 0, MathF.Sin(a) * 1.0f, 0.2f, 0.2f, 0.2f); } Ring(n, Glass("ffffff", 0.7f), 0, 0, 0, 1.0f, 0.015f); break;
            case "clamp": foreach (int s in new[] { -1, 1 }) { Box(n, M("cfd6de"), -0.1f, 0.24f * s, 0, 0.4f, 0.09f, 0.2f); Box(n, M("dc2f2f"), 0.12f, 0.19f * s, 0, 0.1f, 0.18f, 0.2f); } Box(n, M("cfd6de"), -0.3f, 0, 0, 0.09f, 0.5f, 0.2f); break;
            case "cheese": Cone(n, M("f5c542"), 0, 0, 0, 1.6f, 1.6f, 1.1f, 90); Cone(n, M("e09a2a"), 0, 0, 0, 1.63f, 1.63f, 0.8f, 90); for (int i = 0; i < 9; i++) Ball(n, M("d99b1f", 0), MathF.Cos(i * 2.4f) * (0.4f + i % 3 * 0.4f), MathF.Sin(i * 2.4f) * (0.4f + i % 3 * 0.4f), 0.55f, 0.16f, 0.16f, 0.04f); break;
            // The cup itself: a cheerful gold goblet with big ears, on a wide teal foot that carries the winner's name
            case "cup":
            {
                var gold = M("ffc93b"); var deep = M("e79a1c"); var teal = M("1f8f96"); var ink = M("3a2410", 0); var white = M("ffffff", 0);
                Cone(n, teal, 0, -0.02f, 0, 0.44f, 0.36f, 0.24f); Cone(n, M("f6dc8a"), 0, 0.07f, 0, 0.375f, 0.36f, 0.15f); Cone(n, deep, 0, 0.24f, 0, 0.17f, 0.08f, 0.2f); Ball(n, gold, 0, 0.36f, 0, 0.13f, 0.09f, 0.13f);
                Ball(n, gold, 0, 0.62f, 0, 0.40f, 0.26f, 0.40f); Cone(n, gold, 0, 0.80f, 0, 0.40f, 0.50f, 0.36f); Ring(n, deep, 0, 0.98f, 0, 0.50f, 0.05f); Cone(n, ink, 0, 0.985f, 0, 0.45f, 0.45f, 0.02f);
                foreach (int s in new[] { -1, 1 }) { Ring(n, deep, 0.56f * s, 0.80f, 0, 0.17f, 0.05f, 90); Ball(n, white, 0.14f * s, 0.80f, 0.40f, 0.085f, 0.11f, 0.05f); Ball(n, ink, 0.14f * s + 0.015f, 0.79f, 0.445f, 0.04f, 0.055f, 0.02f); Ball(n, M("ff9a5a", 0), 0.27f * s, 0.68f, 0.345f, 0.055f, 0.035f, 0.03f); }
                for (int i = 0; i < 7; i++) { float a = Mathf.DegToRad(-60 + i * 20); Ball(n, ink, 0.13f * MathF.Sin(a), 0.70f - 0.06f * MathF.Cos(a), 0.415f, 0.024f, 0.018f, 0.02f); }
                break;
            }
            default: n.Free(); return null;
        }
        return n;
    }

    const string Red = "c4161f", Olive = "55632f";
    static readonly string[] Shouts = ["ffe14a", "ff5aa8", "ffffff", "5fe0ff"], Insults = ["MUPPET!", "NUMPTY!", "WALLY!", "PLONKER!", "CLOWN!", "DONUT!", "YOU MELT!", "LOSER!", "BORING!"]; static int insult;

    /// Shouted lettering: a fat outline over a dark copy of itself set down and to the right.
    static void Word(Node3D n, string text, float tall, string colour, float tilt = 0, bool both = true, string font = "hannah")
    {
        for (int pass = 0; pass < 2; pass++) n.AddChild(new Label3D { Text = text, Font = Lettering.Of(font), FontSize = 120, PixelSize = tall / 92, OutlineSize = 34, Modulate = new(pass == 0 ? "1c0a22" : colour), OutlineModulate = new("1c0a22"), Position = pass == 0 ? new(0.03f, -0.045f, 0) : new(0, 0, 0.02f), RotationDegrees = new(0, 0, tilt), Shaded = false, DoubleSided = both, AlphaCut = Label3D.AlphaCutMode.OpaquePrepass, RenderPriority = 2 + pass * 2, OutlineRenderPriority = 1 + pass * 2, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
    }

    /// A strip of paper with brushwork on it, its edges alight.
    static void Strip(Node3D n, string text, float wide, float tall, bool both = true)
    {
        float room = Lettering.Of("kieran").GetStringSize(text, HorizontalAlignment.Left, -1, 120).X, size = MathF.Min(tall * 0.62f / 92, wide * 0.84f / room);
        Flat(n, "7a45e0", -0.012f, Torn(wide + 0.07f, tall + 0.07f, 3)); Flat(n, "f4ecd8", 0, Torn(wide, tall, 1));
        n.AddChild(new Label3D { Text = text, Font = Lettering.Of("kieran"), FontSize = 120, PixelSize = size, OutlineSize = 0, Modulate = new("1a0c28"), Position = new(0, 0, 0.012f), Shaded = false, DoubleSided = both, AlphaCut = Label3D.AlphaCutMode.OpaquePrepass, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
    }
    static Vector2[] Torn(float w, float h, int seed) => [.. Enumerable.Range(0, 32).Select(i => { float t = i / 8f % 1 * 2 - 1, j = 0.018f * MathF.Sin(i * 5.3f + seed); return (i / 8) switch { 0 => new Vector2(w / 2 + j * 2, t * h / 2), 1 => new(-t * w / 2, h / 2 + j), 2 => new(-w / 2 + j * 2, -t * h / 2), _ => new(t * w / 2, -h / 2 + j) }; })];

    /// The same size as one of Hannah's balloons, but he only ever raises his voice on paper.
    static void Slip(Node3D n, string text, float tall) { var g = Group(n); g.Name = "read"; for (int i = 0; i < 3; i++) Sculptor.Pipe(g, M(i == 1 ? "a57bff" : "2a1245", 0), [new(-0.95f - 0.1f * i, -0.18f + 0.18f * i, -0.06f), new(-0.3f, -0.26f + 0.26f * i, -0.08f), new(0.62f, -0.20f + 0.22f * i, -0.06f)], t => 0.050f * Sculptor.Ends(t, 0.7f, 0.2f)); Strip(g, text, 1.36f, tall * 0.92f); }

    /// Dark ink flames with a violet heart.
    static void Flames(Node3D n, float r, int tongues)
    {
        Ball(n, M("2a1245", 0), 0, 0, 0, r * 0.80f, r * 0.80f, r * 0.55f); Ball(n, M("7a45e0", 0), 0, -0.02f, r * 0.28f, r * 0.56f, r * 0.56f, r * 0.36f);
        for (int i = 0; i < tongues; i++) { float a = i * MathF.Tau / tongues, l = r * (1.15f + 0.30f * MathF.Sin(i * 2.6f)); Sculptor.Pipe(n, M(i % 3 == 0 ? "a57bff" : "2a1245", 0), [new(MathF.Cos(a) * r * 0.5f, MathF.Sin(a) * r * 0.5f, 0), new(MathF.Cos(a + 0.18f) * r * 0.95f, MathF.Sin(a + 0.18f) * r * 0.95f, 0), new(MathF.Cos(a + 0.10f) * l, MathF.Sin(a + 0.10f) * l + r * 0.22f, 0)], t => r * 0.26f * (1 - t) + 0.004f); }
    }

    /// A big clenched hand made of ink, knuckles towards +X, trailing off behind. r is roughly half its height.
    static void Spirit(Node3D n, float r)
    {
        var ink = M("35195c", 0.020f); Sculptor.Blob(n, ink, 0.05f * r / 0.5f, r * 0.055f, [Clay.Egg(-0.08f * r, 0, 0, 0.66f * r, 0.80f * r, 0.50f * r), Clay.Egg(0.22f * r, 0.02f, 0.02f, 0.44f * r, 0.78f * r, 0.42f * r), .. Enumerable.Range(0, 4).Select(i => Clay.Roll(new(0.42f * r, (0.58f - 0.38f * i) * r, 0.18f * r), new(0.74f * r, (0.56f - 0.37f * i) * r, -0.05f * r), 0.23f * r, 0.21f * r)), Clay.Roll(new(-0.10f * r, 0.35f * r, 0.45f * r), new(0.55f * r, 0.02f, 0.52f * r), 0.19f * r, 0.16f * r)]);
        for (int i = 0; i < 4; i++) Ball(n, M("c9a8ff", 0), 0.93f * r, (0.56f - 0.37f * i) * r, 0.10f * r, 0.05f * r, 0.10f * r, 0.10f * r);
        for (int i = 0; i < 6; i++) { float y = (0.60f - 0.24f * i) * r, l = (1.5f + 0.5f * MathF.Sin(i * 2.4f)) * r; Sculptor.Pipe(n, M(i % 2 == 0 ? "35195c" : "a57bff", 0), [new(-0.25f * r, y, 0), new(-0.5f * r - l * 0.4f, y * 1.15f + 0.03f, 0), new(-0.5f * r - l, y * 1.3f + 0.16f * r, 0)], t => 0.20f * r * (1 - t) + 0.004f); }
    }

    /// Head down, as it lands.
    const string Soul = "5cf2c4";

    /// An orange ball with black seams that follow its round shape.
    static void Basketball(Node3D n, float r)
    {
        Ball(n, M("e8792b"), 0, 0, 0, r, r, r); var seam = M("2a130a", 0); float w = r * 0.045f;
        Ring(n, seam, 0, 0, 0, r * 1.0f, w); Ring(n, seam, 0, 0, 0, r * 1.0f, w, 90);
        foreach (int s in new[] { -1, 1 }) { var line = new Vector3[25]; for (int i = 0; i < 25; i++) { float a = i * MathF.Tau / 24; line[i] = new Vector3(s * (0.62f + 0.20f * MathF.Cos(2 * a)), 0.80f * MathF.Cos(a), 0.80f * MathF.Sin(a)).Normalized() * r; } Sculptor.Pipe(n, seam, line, _ => w, rings: 48); }
    }

    /// Alex's board, wheels down, a metre long at size 1 and centred over its wheels. Underneath: a moon with one open eye, hand-drawn for this game.
    static void Skateboard(Node3D n, float k)
    {
        var at = Group(n); at.Scale = Vector3.One * k; const float Half = 0.46f, Wide = 0.125f;
        Vector3 deck(float u, float v, float up) { float x = (u * 2 - 1) * Half, e = MathF.Abs(x) / Half, w = Wide * MathF.Sqrt(MathF.Max(0.02f, 1 - MathF.Pow(MathF.Max(0, (e - 0.74f) / 0.27f), 2))), z = (v * 2 - 1) * w, kick = MathF.Max(0, MathF.Abs(x) - 0.30f); return new(x, 0.115f + up + 0.55f * kick + 0.35f * z * z, z); }
        Tailor.Surface(at, M("1b1c22"), (u, v) => deck(u, v, 0.012f), 0, 1, 0, 1, 40, 8); Tailor.Surface(at, M("7a4fd0", 0), (u, v) => deck(u, 1 - v, -0.006f), 0, 1, 0, 1, 40, 8);
        var rim = new Vector3[65]; for (int i = 0; i < 65; i++) { float a = i * MathF.Tau / 64; float u = 0.5f + 0.5f * MathF.Cos(a), v = 0.5f + 0.5f * MathF.Sign(MathF.Sin(a)) * MathF.Min(1, MathF.Abs(MathF.Sin(a)) * 3.2f); rim[i] = deck(u, v, 0.003f); } Sculptor.Pipe(at, M("d8a860"), rim, _ => 0.011f, rings: 96);
        // The artwork faces down, so it shows when the board flips
        Cone(at, M("f2e6b8", 0), 0, 0.103f, 0, 0.088f, 0.088f, 0.006f); Cone(at, M("14252b", 0), 0, 0.100f, 0, 0.050f, 0.050f, 0.006f); Cone(at, M(Soul, 0), 0, 0.097f, 0, 0.030f, 0.030f, 0.006f); Cone(at, M("14252b", 0), 0, 0.094f, 0, 0.012f, 0.012f, 0.006f); foreach (int s in new[] { -1, 1 }) for (int i = 0; i < 3; i++) Box(at, M(i == 1 ? Soul : "f2e6b8", 0), s * (0.15f + 0.045f * i), 0.104f, 0, 0.018f, 0.006f, 0.17f - 0.04f * i);
        foreach (int s in new[] { -1, 1 }) { Box(at, M("aeb6c0", 0.008f), 0.245f * s, 0.082f, 0, 0.075f, 0.030f, 0.060f); Sculptor.Pipe(at, M("aeb6c0", 0.008f), [new(0.245f * s, 0.055f, -0.13f), new(0.245f * s, 0.062f, 0), new(0.245f * s, 0.055f, 0.13f)], _ => 0.018f); foreach (int z in new[] { -1, 1 }) { var w = Group(at, 0.245f * s, 0.050f, 0.125f * z); w.Name = $"wheel{s}{z}"; Cone(w, M("f4efe2"), 0, 0, 0, 0.050f, 0.050f, 0.060f, 90); Cone(w, M(Soul, 0), 0, 0, 0, 0.020f, 0.020f, 0.064f, 90); } }
    }

    /// Cold flames of ghost light, thicker at the bottom.
    static void Soulfire(Node3D n, float r, int count)
    {
        for (int i = 0; i < count; i++) { float a = i * 2.4f, out_ = r * 0.55f * MathF.Sqrt((i + 0.5f) / count), x = out_ * MathF.Cos(a), z = out_ * MathF.Sin(a), h = r * (2.3f - 1.3f * i / count), c = r * 0.30f * MathF.Sin(i * 1.7f); Sculptor.Pipe(n, i % 3 == 0 ? M("dffff3", 0) : i % 3 == 1 ? M(Soul, 0) : M("1b7f78", 0), [new(x, 0, z), new(x + c, h * 0.35f, z), new(x - c * 0.6f, h * 0.70f, z), new(x + c * 0.5f, h, z)], t => r * 0.20f * Sculptor.Ends(t, 0.12f, 0.75f), rings: 14); }
    }

    /// A chalk circle with a seven-pointed star in it.
    static void Hex(Node3D n, float r, float w)
    {
        foreach (float k in new[] { 1f, 0.86f }) Ring(n, M(k == 1 ? Soul : "dffff3", 0), 0, 0.02f, 0, r * k, w * (k == 1 ? 1 : 0.6f)); for (int i = 0; i < 7; i++) { float a = i * MathF.Tau / 7, b = (i + 3) * MathF.Tau / 7; Sculptor.Pipe(n, M(Soul, 0), [new(r * 0.86f * MathF.Cos(a), 0.02f, r * 0.86f * MathF.Sin(a)), new(r * 0.43f * (MathF.Cos(a) + MathF.Cos(b)), 0.02f, r * 0.43f * (MathF.Sin(a) + MathF.Sin(b))), new(r * 0.86f * MathF.Cos(b), 0.02f, r * 0.86f * MathF.Sin(b))], _ => w * 0.55f); float q = a + MathF.Tau / 14; Ball(n, M("ffd98a", 0), r * 0.93f * MathF.Cos(q), 0.03f, r * 0.93f * MathF.Sin(q), w * 1.6f, w * 2.4f, w * 1.6f); }
    }

    /// A hand of ghost light reaching up out of the ground, a metre tall at size 1.
    static void GhostHand(Node3D n, float k)
    {
        var g = Group(n); g.Scale = Vector3.One * k; var skin = M(Soul); var parts = new List<Clay> { Clay.Roll(new(0, 0, 0), new(0.01f, 0.42f, 0), 0.13f, 0.085f), Clay.Egg(0.01f, 0.56f, 0, 0.155f, 0.155f, 0.085f) };
        for (int i = 0; i < 4; i++) { float x = -0.105f + 0.072f * i, lean = (i - 1.5f) * 0.055f, h = i is 1 or 2 ? 0.20f : 0.16f; parts.Add(Clay.Roll(new(x, 0.64f, 0), new(x + lean, 0.64f + h, 0.02f), 0.042f, 0.036f)); parts.Add(Clay.Roll(new(x + lean, 0.64f + h, 0.02f), new(x + lean * 0.7f, 0.64f + h * 1.75f, 0.10f), 0.036f, 0.022f)); }
        parts.Add(Clay.Roll(new(0.11f, 0.52f, 0), new(0.24f, 0.62f, 0.03f), 0.050f, 0.038f)); parts.Add(Clay.Roll(new(0.24f, 0.62f, 0.03f), new(0.25f, 0.73f, 0.08f), 0.038f, 0.024f)); Sculptor.Blob(g, skin, 0.030f, 0.024f, [.. parts]); Soulfire(Group(g, 0, 0, -0.05f), 0.20f, 7);
    }

    static void Gavel(Node3D n, float k)
    {
        var g = Group(n); g.Scale = Vector3.One * k; var wood = M("7a4526"); var dark = M("4f2a17"); var brass = M("e0b04a", 0.010f); Tube(g, wood, 0, 0, 0, 0.27f, 0.78f, 0, 0, 90); foreach (int s in new[] { -1, 1 }) { Tube(g, dark, 0.36f * s, 0, 0, 0.31f, 0.16f, 0, 0, 90); Ring(g, brass, 0.25f * s, 0, 0, 0.275f, 0.024f, 0, 0, 90); } Tube(g, wood, 0, 0.78f, 0, 0.060f, 1.10f); Ball(g, dark, 0, 1.34f, 0, 0.095f, 0.095f, 0.095f);
        for (int i = 0; i < 4; i++) Sculptor.Pipe(g, M("a57bff", 0), [new(-0.45f + 0.3f * i, 0.15f, -0.2f), new(-0.40f + 0.27f * i, 0.55f, -0.2f), new(-0.48f + 0.32f * i, 0.95f, -0.2f)], t => 0.05f * (1 - t) + 0.004f);
    }

    /// An argument nobody made, easily knocked over. Runs towards +X; its feet are at y = 0.
    static void StrawMan(Node3D n)
    {
        var straw = M("e0b650"); var dark = M("b5862e", 0.010f); var coat = M("4a3aa0"); var rope = M("7a4526", 0.008f); var ink = M("2a1245", 0);
        foreach (int s in new[] { -1, 1 }) { var leg = Group(n, 0, 0.52f, 0.11f * s); leg.Name = s > 0 ? "leg_a" : "leg_b"; Sculptor.Pipe(leg, straw, [new(0, 0, 0), new(0.01f, -0.25f, 0), new(0.03f, -0.44f, 0)], t => 0.085f + 0.02f * t); for (int i = 0; i < 5; i++) Sculptor.Pipe(leg, dark, [new(0.02f, -0.38f, 0), new(-0.06f + 0.05f * i, -0.53f, 0.05f * MathF.Sin(i * 2f))], _ => 0.014f); }
        Sculptor.Blob(n, coat, 0.06f, 0.028f, Clay.Egg(0, 0.72f, 0, 0.20f, 0.27f, 0.25f), Clay.Roll(new(0, 0.88f, 0.15f), new(0.34f, 0.98f, 0.36f), 0.090f, 0.075f), Clay.Roll(new(0, 0.88f, -0.15f), new(0.34f, 0.98f, -0.36f), 0.090f, 0.075f)); foreach (int s in new[] { -1, 1 }) for (int i = 0; i < 5; i++) Sculptor.Pipe(n, straw, [new(0.33f, 0.98f, 0.35f * s), new(0.52f, 0.92f + 0.05f * i, (0.36f + 0.03f * MathF.Sin(i * 2.2f)) * s)], t => 0.020f * (1 - 0.6f * t)); Ring(n, rope, 0, 0.58f, 0, 0.205f, 0.026f);
        Ball(n, straw, 0.03f, 1.18f, 0, 0.20f, 0.21f, 0.20f); Ring(n, rope, 0.01f, 0.99f, 0, 0.115f, 0.026f); foreach (int s in new[] { -1, 1 }) foreach (float t in new[] { -1f, 1f }) Sculptor.Pipe(n, ink, [new(0.205f, 1.215f - 0.04f * t, 0.08f * s - 0.035f), new(0.205f, 1.215f + 0.04f * t, 0.08f * s + 0.035f)], _ => 0.014f); Sculptor.Pipe(n, ink, [new(0.200f, 1.10f, -0.09f), new(0.225f, 1.075f, 0), new(0.200f, 1.10f, 0.09f)], _ => 0.013f);
        Cone(n, dark, 0, 1.335f, 0, 0.34f, 0.32f, 0.035f); Cone(n, straw, 0, 1.43f, 0, 0.20f, 0.13f, 0.18f); Flames(Group(n, -0.14f, 0.75f, -0.1f), 0.16f, 6);
    }

    /// A flat shape facing the camera, from its middle and a ring of points.
    static void Flat(Node3D n, string colour, float z, Vector2[] rim)
    {
        var t = new SurfaceTool(); t.Begin(Mesh.PrimitiveType.Triangles); for (int i = 0; i < rim.Length; i++) { var a = rim[i]; var b = rim[(i + 1) % rim.Length]; t.AddVertex(new(0, 0, z)); t.AddVertex(new(a.X, a.Y, z)); t.AddVertex(new(b.X, b.Y, z)); }
        var m = Mats.Flat(new Color(colour)); m.CullMode = BaseMaterial3D.CullModeEnum.Disabled; n.AddChild(new MeshInstance3D { Mesh = t.Commit(), MaterialOverride = m, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
    }

    /// A word in a spiky balloon about 1.5 wide, its tail pointing back to whoever said it (-X).
    static void Shout(Node3D n, string text, string colour, float tall)
    {
        float wide = Lettering.Of("hannah").GetStringSize(text, HorizontalAlignment.Left, -1, 120).X * tall / 92, k = MathF.Min(1, 1.30f / wide); tall *= k; wide *= k; const int N = 26;
        Vector2[] Rim(float fat) => [.. Enumerable.Range(0, N).Select(i => { float a = i * MathF.Tau / N, spike = (i % 2 == 0 ? 1.20f + 0.14f * MathF.Sin(i * 2.7f) : 0.98f) + (i == N / 2 ? 0.30f : 0); return new Vector2(MathF.Cos(a) * ((wide * 0.58f + 0.08f) * spike + fat), MathF.Sin(a) * ((tall * 0.72f + 0.08f) * spike + fat)); })];
        Flat(n, "1c0a22", -0.06f, Rim(0.045f)); Flat(n, colour, -0.04f, Rim(0)); var g = Group(n); g.Name = "read"; Word(g, text, tall, colour == "ffffff" ? "ff3d7f" : "ffffff", 4);
    }

    /// Chocolate chip, with a bite out of it. Lies in the plane of the screen.
    static void Cookie(Node3D n, float r)
    {
        Sculptor.Blob(n, M("c98a45"), 0.04f, r * 0.075f, Clay.Egg(0, 0, 0, r, r, r * 0.30f), Clay.Dent(r * 0.86f, r * 0.62f, 0, r * 0.34f, r * 0.34f, r), Clay.Dent(r * 0.50f, r * 0.96f, 0, r * 0.28f, r * 0.28f, r));
        for (int i = 0; i < 11; i++) { float a = i * 2.4f, q = r * 0.78f * MathF.Sqrt((i + 0.5f) / 11); if (MathF.Cos(a) * q > r * 0.35f && MathF.Sin(a) * q > r * 0.25f) continue; foreach (int s in new[] { -1, 1 }) Ball(n, M("3a1c10", 0.008f), MathF.Cos(a) * q, MathF.Sin(a) * q, s * r * 0.30f * MathF.Sqrt(MathF.Max(0.1f, 1 - q * q / r / r)), r * 0.11f, r * 0.095f, r * 0.07f); }
    }

    /// A white rugby ball with a stripe round each end, long way along X. r is half its length.
    static void RugbyBall(Node3D n, float r)
    {
        Ball(n, M("f6f1e2"), 0, 0, 0, r, r * 0.64f, r * 0.64f); foreach (int s in new[] { -1, 1 }) Ring(n, M("2c7a45", 0), 0.52f * r * s, 0, 0, r * 0.545f, r * 0.05f, 0, 0, 90); foreach (float a in new[] { 0.5f, 2.1f, 3.64f, 5.2f }) Sculptor.Pipe(n, M("b9ae92", 0), Enumerable.Range(0, 13).Select(i => { float x = -0.96f + 0.16f * i, q = 0.645f * MathF.Sqrt(MathF.Max(0, 1 - x * x)); return new Vector3(x * r, MathF.Cos(a) * q * r, MathF.Sin(a) * q * r); }).ToArray(), _ => r * 0.016f); for (int i = 0; i < 5; i++) Box(n, M("3a3a42", 0), (-0.2f + 0.1f * i) * r, 0.40f * r, 0.50f * r, r * 0.022f, r * 0.10f, r * 0.02f, -40);
    }

    /// Fourteen links running round an oval half as long as span and r high. Props.Link moves one along.
    static void Tread(Node3D t, float span, float r, float w) { for (int i = 0; i < 14; i++) { var k = Group(t); k.Name = "link" + i; k.SetMeta("span", span); k.SetMeta("r", r); Box(k, M("2b2d22"), 0, 0, 0, 0.165f, 0.055f, w); Box(k, M("4a4d3a", 0), 0, 0.036f, 0, 0.05f, 0.03f, w * 0.98f); Link(k, i / 14f); } }
    public static void Link(Node3D k, float u)
    {
        float span = (float)k.GetMeta("span"), r = (float)k.GetMeta("r"), flat = 2 * span, bend = MathF.PI * r, all = 2 * (flat + bend), d = (u % 1 + 1) % 1 * all; Vector2 p; float a;
        if (d < flat) { p = new(-span + d, r); a = MathF.PI / 2; } else if (d < flat + bend) { a = MathF.PI / 2 - (d - flat) / r; p = new(span + MathF.Cos(a) * r, MathF.Sin(a) * r); } else if (d < 2 * flat + bend) { p = new(span - (d - flat - bend), -r); a = -MathF.PI / 2; } else { a = -MathF.PI / 2 - (d - 2 * flat - bend) / r; p = new(-span + MathF.Cos(a) * r, MathF.Sin(a) * r); }
        k.Position = new(p.X, p.Y, 0); k.RotationDegrees = new(0, 0, Mathf.RadToDeg(a) - 90);
    }

    /// A small round-shouldered tank, gun towards +X, with the hatch open for its driver. Standing on y = 0.
    static void Tank(Node3D n)
    {
        var olive = M(Olive); var pale = M("7a8848"); var dark = M("3b4226"); var steel = M("c9cdb4", 0.010f);
        Sculptor.Blob(n, olive, 0.05f, 0.034f, Clay.Block(0, 0.46f, 0, 0.78f, 0.15f, 0.34f, 0.08f), Clay.Block(0.52f, 0.52f, 0, 0.30f, 0.10f, 0.33f, 0.08f)); Sculptor.Blob(n, pale, 0.07f, 0.034f, Clay.Egg(-0.10f, 0.72f, 0, 0.46f, 0.20f, 0.37f), Clay.Block(0.26f, 0.74f, 0, 0.14f, 0.10f, 0.16f, 0.05f)); Ring(n, dark, -0.16f, 0.90f, 0, 0.25f, 0.035f);
        Tube(n, olive, 0.78f, 0.76f, 0, 0.070f, 0.90f, 0, 0, 90); Tube(n, dark, 1.24f, 0.76f, 0, 0.105f, 0.18f, 0, 0, 90); foreach (int s in new[] { -1, 1 })
        {
            var t = Group(n, 0, 0.27f, 0.46f * s); for (int i = 0; i < 4; i++) { Cone(t, pale, -0.54f + 0.36f * i, 0, 0, 0.18f, 0.18f, 0.20f, 90); Cone(t, steel, -0.54f + 0.36f * i, 0, 0.11f * s, 0.07f, 0.07f, 0.03f, 90); } Tread(t, 0.58f, 0.24f, 0.24f); Box(n, olive, 0, 0.565f, 0.46f * s, 1.55f, 0.05f, 0.30f); Ball(n, M("fffbe0", 0), 0.83f, 0.55f, 0.24f * s, 0.03f, 0.055f, 0.055f);
            for (int i = 0; i < 3; i++) Ball(n, steel, -0.5f + 0.4f * i, 0.45f, 0.345f * s, 0.022f, 0.022f, 0.014f);
        }
        // A rugby ball painted on the side of the turret, where another tank would have a badge
        Ball(n, M("f6f1e2", 0), -0.16f, 0.72f, 0.368f, 0.10f, 0.06f, 0.012f); Tube(n, dark, -0.80f, 0.60f, 0.16f, 0.045f, 0.22f, 0, 0, 30);
    }

    static void Fork(Node3D n, float k)
    {
        var steel = M("d5dde6"); Sculptor.Pipe(n, steel, [new(-0.16f, 0, 0), new(0.25f, 0.02f, 0), new(0.66f, 0, 0)], t => (0.052f - 0.026f * t) * k); Sculptor.Blob(n, steel, 0.05f, 0.022f, Clay.Block(0.76f, 0, 0, 0.08f, 0.14f, 0.030f, 0.03f)); for (int i = 0; i < 4; i++) { float y = -0.126f + 0.084f * i; Sculptor.Pipe(n, steel, [new(0.80f, y, 0), new(0.98f, y * 1.04f, 0.015f), new(1.20f, y * 1.08f, 0)], t => 0.027f * (1 - 0.6f * t * t)); }
    }

    /// One stroke of a sum, drawn in thick chalk.
    static void Sum(Node3D n, float fat, Vector3[] path, string colour = "ffffff") => Sculptor.Pipe(n, M(colour, 0.026f), path, t => fat * Sculptor.Ends(t, 0.06f, 0.06f), rings: Math.Max(16, path.Length * 6));

    /// A gold tenor saxophone, held by the body with the bell towards +X and the mouthpiece back towards the player.
    static void Sax(Node3D n)
    {
        var gold = M("e8ae35"); var shine = M("fff0b8", 0); var dark = M("1c1a20", 0.010f); var pearl = M("fbf6ea", 0.006f);
        Sculptor.Pipe(n, dark, [new(-0.40f, 0.33f, 0), new(-0.29f, 0.385f, 0)], t => 0.022f + 0.010f * t); Sculptor.Pipe(n, gold, [new(-0.30f, 0.38f, 0), new(-0.17f, 0.43f, 0), new(-0.06f, 0.36f, 0), new(-0.02f, 0.24f, 0)], t => 0.026f + 0.010f * t);
        Sculptor.Pipe(n, gold, [new(-0.02f, 0.27f, 0), new(0.03f, 0.05f, 0), new(0.09f, -0.22f, 0), new(0.17f, -0.36f, 0), new(0.30f, -0.37f, 0), new(0.38f, -0.24f, 0), new(0.42f, 0.02f, 0), new(0.50f, 0.20f, 0)], t => 0.040f + 0.075f * t * t + (t > 0.86f ? (t - 0.86f) * 0.62f : 0), rings: 70);
        var bell = Group(n, 0.515f, 0.235f, 0); bell.RotationDegrees = new(0, 0, -26); Cone(bell, gold, 0, 0, 0, 0.19f, 0.235f, 0.07f); Ring(bell, shine, 0, 0.036f, 0, 0.228f, 0.016f); Cone(bell, M("7a4a10", 0), 0, 0.038f, 0, 0.17f, 0.21f, 0.006f);
        for (int i = 0; i < 7; i++) { float t = i / 6f; Ball(n, pearl, 0.055f + 0.075f * t, 0.17f - 0.42f * t, 0.075f + 0.012f * t, 0.027f, 0.027f, 0.012f); } Sculptor.Pipe(n, shine, [new(0.05f, 0.20f, 0.045f), new(0.10f, -0.05f, 0.062f), new(0.17f, -0.27f, 0.070f)], _ => 0.009f); Sculptor.Pipe(n, shine, [new(0.33f, -0.22f, 0.09f), new(0.36f, 0.00f, 0.115f)], _ => 0.010f);
    }

    /// A little carved clock house, and a bird that shoots out of the roof on a spring.
    static void Cuckoo(Node3D n)
    {
        var wood = M("7a4524"); var pale = M("c98a4b", 0.012f); var leaf = M("4c8a3a", 0.010f); var roof = M("4a2a18"); Box(n, wood, 0, -0.02f, 0, 0.46f, 0.40f, 0.34f); foreach (int s in new[] { -1, 1 }) Box(n, roof, 0.15f * s, 0.27f, 0, 0.42f, 0.06f, 0.44f, 0, 0, -42 * s);
        Cone(n, M("fff6dd", 0.010f), 0, -0.02f, 0.18f, 0.15f, 0.15f, 0.03f, 90); Box(n, M("1c1a20", 0), 0, 0.035f, 0.200f, 0.018f, 0.11f, 0.01f); Box(n, M("1c1a20", 0), 0.035f, -0.02f, 0.200f, 0.08f, 0.018f, 0.01f); for (int i = 0; i < 6; i++) Ball(n, leaf, 0.24f * MathF.Cos(i * 1.05f), 0.0f + 0.22f * MathF.Sin(i * 1.05f), 0.19f, 0.06f, 0.035f, 0.02f, 0, 0, i * 60);
        foreach (int s in new[] { -1, 1 }) { Tube(n, pale, 0.09f * s, -0.34f, 0.05f, 0.008f, 0.28f); Ball(n, pale, 0.09f * s, -0.50f, 0.05f, 0.035f, 0.075f, 0.035f); }
        var bird = Group(n, 0, 0.30f, 0); bird.Name = "bird"; Sculptor.Pipe(bird, M("c3cad4", 0.010f), Enumerable.Range(0, 50).Select(i => new Vector3(MathF.Cos(i * 0.75f) * 0.085f, i * 0.0098f, MathF.Sin(i * 0.75f) * 0.085f)).ToArray(), _ => 0.016f, rings: 160);
        var b = Group(bird, 0, 0.62f, 0); Sculptor.Blob(b, M("4f9be0"), 0.06f, 0.026f, Clay.Egg(-0.03f, 0, 0, 0.23f, 0.18f, 0.18f), Clay.Egg(0.13f, 0.17f, 0, 0.135f, 0.13f, 0.13f)); Ball(b, M("ffd9a0", 0.010f), 0.07f, -0.03f, 0, 0.15f, 0.14f, 0.13f); Cone(b, M("ffb020"), 0.34f, 0.18f, 0, 0.075f, 0.004f, 0.22f, 0, 0, -90); foreach (int s in new[] { -1, 1 }) { Ball(b, M("ffffff", 0.008f), 0.21f, 0.23f, 0.085f * s, 0.04f, 0.05f, 0.03f); Ball(b, M("15131a", 0), 0.24f, 0.23f, 0.105f * s, 0.02f, 0.028f, 0.014f); Ball(b, M("2f74bd"), -0.06f, 0.03f, 0.18f * s, 0.16f, 0.10f, 0.03f, 0, 14 * s, 18); }
        Cone(b, M("2f74bd"), -0.30f, 0.06f, 0, 0.09f, 0.03f, 0.22f, 0, 0, 72);
    }

    /// A fat black tyre on a five-spoke wheel, lying in the plane of the screen.
    static void Tyre(Node3D n, float r, float w)
    {
        var rubber = M("1f1e25"); Ring(n, rubber, 0, 0, 0, r * 0.76f, r * 0.24f, 90).Scale = new(1, w / (r * 0.48f), 1); for (int i = 0; i < 20; i++) { float a = i * MathF.Tau / 20; Box(n, M("34323c", 0), MathF.Cos(a) * r * 0.985f, MathF.Sin(a) * r * 0.985f, 0, r * 0.05f, r * 0.14f, w * 0.92f, 0, 0, Mathf.RadToDeg(a)); }
        var alloy = M("d8dee6", 0.010f); Cone(n, M("4a4d58", 0), 0, 0, 0, r * 0.62f, r * 0.62f, w * 0.35f, 90); Ring(n, alloy, 0, 0, w * 0.30f, r * 0.58f, r * 0.06f, 90); for (int i = 0; i < 5; i++) { float a = i * MathF.Tau / 5; Ball(n, alloy, MathF.Cos(a) * r * 0.31f, MathF.Sin(a) * r * 0.31f, w * 0.30f, r * 0.30f, r * 0.085f, w * 0.12f, 0, 0, Mathf.RadToDeg(a)); } Ball(n, M(Red, 0), 0, 0, w * 0.42f, r * 0.12f, r * 0.12f, w * 0.06f);
    }

    /// An open red sports car, nose towards +X, standing on y = 0. Only the front half unless whole.
    static void Car(Node3D n, bool whole)
    {
        var red = M(Red); var dark = M("1f1e25", 0.010f); var chrome = M("e2e8ee", 0.010f); var stripe = M("f6f2e8", 0); float back = whole ? -1.0f : -0.55f;
        var clay = new List<Clay> { Clay.Block(0.10f, 0.36f, 0, whole ? 1.05f : 0.72f, 0.15f, 0.44f, 0.13f), Clay.Egg(0.72f, 0.36f, 0, 0.44f, 0.17f, 0.46f), Clay.Egg(0.45f, 0.48f, 0, 0.55f, 0.11f, 0.30f) };
        foreach (int s in new[] { -1, 1 }) { clay.Add(Clay.Egg(0.62f, 0.47f, 0.37f * s, 0.36f, 0.17f, 0.13f)); if (whole) clay.Add(Clay.Egg(-0.70f, 0.48f, 0.36f * s, 0.38f, 0.19f, 0.14f)); clay.Add(Clay.Dent(0.62f, 0.20f, 0.50f * s, 0.29f, 0.27f, 0.20f)); if (whole) clay.Add(Clay.Dent(-0.66f, 0.20f, 0.50f * s, 0.29f, 0.27f, 0.20f)); }
        if (whole) clay.Add(Clay.Dent(-0.22f, 0.66f, 0, 0.38f, 0.26f, 0.30f)); Sculptor.Blob(n, red, 0.07f, 0.036f, [.. clay]);
        foreach (int s in new[] { -1, 1 })
        {
            foreach (float x in whole ? new[] { 0.62f, -0.66f } : [0.62f]) { var w = Group(n, x, 0.24f, 0.40f * s); w.Name = "wheel" + (x > 0 ? "f" : "b") + (s > 0 ? "r" : "l"); if (s < 0) w.Scale = new(1, 1, -1); Tyre(w, 0.24f, 0.16f); }
            Ball(n, chrome, 0.93f, 0.52f, 0.33f * s, 0.07f, 0.09f, 0.09f); Ball(n, M("fffbe0", 0), 0.965f, 0.525f, 0.33f * s, 0.05f, 0.07f, 0.07f); Sculptor.Pipe(n, chrome, [new(1.13f, 0.25f, 0.13f * s), new(1.09f, 0.25f, 0.28f * s), new(0.96f, 0.26f, 0.42f * s)], _ => 0.022f); Box(n, dark, 1.085f, 0.31f, 0.27f * s, 0.05f, 0.05f, 0.16f, 0, -14 * s); Sculptor.Pipe(n, stripe, [new(1.03f, 0.50f, 0.055f * s), new(0.75f, 0.585f, 0.055f * s), new(0.40f, 0.595f, 0.055f * s), new(0.12f, 0.565f, 0.055f * s)], _ => 0.014f);
        }
        // A tall narrow shield of a grille with chrome bars
        var grille = Group(n, 1.155f, 0.36f, 0); foreach (int s in new[] { -1, 1 }) Sculptor.Pipe(grille, chrome, [new(0, -0.15f, 0), new(0, 0.0f, 0.075f * s), new(-0.02f, 0.11f, 0.105f * s), new(-0.03f, 0.13f, 0)], _ => 0.014f); Box(grille, dark, -0.03f, 0.03f, 0, 0.05f, 0.17f, 0.13f); for (int i = 0; i < 3; i++) Box(grille, chrome, 0, 0.075f - i * 0.05f, 0, 0.012f, 0.010f, 0.15f - i * 0.03f);
        if (whole) { Box(n, Glass("bfe4f4", 0.45f), 0.20f, 0.72f, 0, 0.02f, 0.24f, 0.62f, 0, 0, 24); Sculptor.Pipe(n, chrome, [new(0.24f, 0.60f, -0.33f), new(0.14f, 0.83f, -0.30f), new(0.14f, 0.83f, 0.30f), new(0.24f, 0.60f, 0.33f)], _ => 0.016f); Ring(n, dark, 0.06f, 0.70f, 0, 0.13f, 0.020f, 0, 0, 62); Box(n, M("8a5a34"), -0.50f, 0.66f, 0, 0.09f, 0.30f, 0.52f, 0, 0, 10); foreach (int s in new[] { -1, 1 }) { Ball(n, M("ff5a3c", 0), back - 0.14f, 0.46f, 0.30f * s, 0.03f, 0.05f, 0.08f); Tube(n, chrome, back - 0.14f, 0.24f, 0.16f * s, 0.035f, 0.18f, 0, 0, 90); } }
    }

    /// Cal's car: a 1970s Japanese fastback coupe got up for a rally, nose towards +X. He is too big for it and drives it through the sunroof.
    static void Coupe(Node3D n)
    {
        var paint = M("f3ead2"); var dark = M("1f1e25", 0.010f); var chrome = M("e2e8ee", 0.010f); var glass = M("7fa6b8", 0.008f); var gold = M("e8a51f", 0); var orange = M("dd5a1c", 0); var brown = M("7a2f16", 0);
        var clay = new List<Clay> { Clay.Block(0.12f, 0.335f, 0, 1.05f, 0.165f, 0.45f, 0.08f), Clay.Block(0.72f, 0.46f, 0, 0.42f, 0.07f, 0.41f, 0.06f), Clay.Block(-0.68f, 0.48f, 0, 0.27f, 0.07f, 0.41f, 0.06f) }; foreach (float x in new[] { 0.78f, -0.56f }) foreach (int s in new[] { -1, 1 }) clay.Add(Clay.Dent(x, 0.20f, 0.52f * s, 0.235f, 0.225f, 0.20f)); Sculptor.Blob(n, paint, 0.05f, 0.032f, [.. clay]);
        // The cabin: dark glass all round under a cream roof with a hole in it, sloping away to the tail
        Sculptor.Blob(n, glass, 0.05f, 0.030f, Clay.Block(-0.12f, 0.60f, 0, 0.40f, 0.14f, 0.36f, 0.05f), Clay.Block(-0.50f, 0.56f, 0, 0.20f, 0.08f, 0.35f, 0.05f)); Sculptor.Blob(n, paint, 0.04f, 0.028f, Clay.Block(-0.14f, 0.77f, 0, 0.33f, 0.022f, 0.36f, 0.02f)); Ring(n, dark, -0.10f, 0.800f, 0, 0.29f, 0.028f);
        foreach (int s in new[] { -1, 1 })
        {
            Sculptor.Pipe(n, paint, [new(0.34f, 0.52f, 0.365f * s), new(0.17f, 0.77f, 0.345f * s)], _ => 0.028f); Sculptor.Pipe(n, paint, [new(-0.44f, 0.77f, 0.345f * s), new(-0.86f, 0.54f, 0.365f * s)], _ => 0.040f); Sculptor.Pipe(n, paint, [new(-0.16f, 0.53f, 0.385f * s), new(-0.18f, 0.77f, 0.365f * s)], _ => 0.022f);
            foreach (var (mat, y) in new[] { (gold, 0.435f), (orange, 0.395f), (brown, 0.355f) }) Box(n, mat, 0.11f, y, 0.462f * s, 0.86f, 0.034f, 0.012f);     // three stripes down each side
            foreach (float x in new[] { 0.78f, -0.56f }) { var w = Group(n, x, 0.205f, 0.41f * s); w.Name = "wheel" + (x > 0 ? "f" : "b") + (s > 0 ? "r" : "l"); if (s < 0) w.Scale = new(1, 1, -1); Tyre(w, 0.205f, 0.15f); Box(n, dark, x - 0.25f, 0.13f, 0.41f * s, 0.02f, 0.13f, 0.15f); }
            foreach (float z in new[] { 0.19f, 0.33f }) { Cone(n, chrome, 1.165f, 0.40f, z * s, 0.068f, 0.068f, 0.05f, 0, 0, -90); Ball(n, M("fffbe0", 0), 1.185f, 0.40f, z * s, 0.022f, 0.052f, 0.052f); } Ball(n, M("ff5a3c", 0), -0.945f, 0.42f, 0.30f * s, 0.02f, 0.045f, 0.10f);
            Ball(n, dark, 0.46f, 0.60f, 0.43f * s, 0.05f, 0.035f, 0.05f); Tube(n, chrome, -0.96f, 0.22f, 0.20f * s, 0.032f, 0.16f, 0, 0, 90);
        }
        Box(n, dark, 1.155f, 0.40f, 0, 0.03f, 0.13f, 0.78f); Sculptor.Pipe(n, chrome, [new(1.02f, 0.26f, -0.46f), new(1.19f, 0.26f, -0.38f), new(1.22f, 0.26f, 0), new(1.19f, 0.26f, 0.38f), new(1.02f, 0.26f, 0.46f)], _ => 0.032f); Sculptor.Pipe(n, chrome, [new(-0.88f, 0.28f, -0.46f), new(-0.98f, 0.28f, -0.36f), new(-0.98f, 0.28f, 0.36f), new(-0.88f, 0.28f, 0.46f)], _ => 0.030f);
        for (int i = 0; i < 4; i++) Box(n, dark, -0.52f - i * 0.085f, 0.715f - i * 0.045f, 0, 0.075f, 0.014f, 0.60f, 0, 0, 4);     // slats over the back window
        foreach (float z in new[] { -0.14f, 0.14f }) { Cone(n, dark, 1.17f, 0.56f, z, 0.075f, 0.085f, 0.07f, 0, 0, -90); Ball(n, M("ffe680", 0), 1.205f, 0.56f, z, 0.02f, 0.07f, 0.07f); } foreach (int s in new[] { -1, 1 }) Box(n, dark, 0.80f, 0.535f, 0.12f * s, 0.62f, 0.008f, 0.07f);
    }

    /// A stubby red and cream propeller plane, nose towards +X. With a pilot when nobody is wearing it.
    static void Plane(Node3D n, float k, bool pilot)
    {
        var red = M(Red); var cream = M("f4f1ea"); var steel = M("c3cad4", 0.010f); var blue = M("2a63c0", 0);
        Sculptor.Blob(n, red, 0.08f, 0.036f, Clay.Roll(new(-0.95f, 0.06f, 0), new(0.35f, 0, 0), 0.075f, 0.27f), Clay.Egg(0.42f, 0, 0, 0.24f, 0.26f, 0.26f)); Cone(n, cream, 0.62f, 0, 0, 0.235f, 0.20f, 0.12f, 0, 0, -90); Cone(n, M("1f1e25", 0), 0.685f, 0, 0, 0.17f, 0.17f, 0.01f, 0, 0, -90);
        foreach (int s in new[] { -1, 1 }) { Sculptor.Blob(n, cream, 0.04f, 0.036f, Clay.Block(0.10f, -0.10f, 0.72f * s, 0.21f, 0.035f, 0.56f, 0.035f)); Box(n, red, 0.10f, -0.10f, 1.16f * s, 0.44f, 0.085f, 0.14f); foreach (int u in new[] { -1, 1 }) Ball(n, blue, 0.10f, -0.10f + 0.038f * u, 0.82f * s, 0.14f, 0.006f, 0.14f); Box(n, cream, -0.86f, 0.10f, 0.22f * s, 0.20f, 0.035f, 0.34f); }
        Box(n, cream, -0.90f, 0.28f, 0, 0.20f, 0.32f, 0.035f, 0, 0, 14); Box(n, red, -0.95f, 0.40f, 0, 0.18f, 0.09f, 0.045f, 0, 0, 14); foreach (int s in new[] { -1, 1 }) { Tube(n, steel, 0.24f, -0.28f, 0.16f * s, 0.018f, 0.24f, 20 * s); var w = Group(n, 0.24f, -0.40f, 0.21f * s); Tyre(w, 0.11f, 0.08f); }
        var spin = Group(n, 0.72f, 0, 0); spin.Name = "spinner"; Ball(spin, red, 0.03f, 0, 0, 0.10f, 0.07f, 0.07f); foreach (int s in new[] { -1, 1 }) Ball(spin, M("c98a4b"), 0.02f, 0.21f * s, 0, 0.022f, 0.21f, 0.055f, 0, 20 * s); Cone(spin, Glass("ffffff", 0.16f), 0.02f, 0, 0, 0.42f, 0.42f, 0.008f, 0, 0, 90);
        if (pilot) { Ball(n, M("f2c4a6"), -0.05f, 0.34f, 0, 0.13f, 0.14f, 0.13f); Ball(n, M("6b4326"), -0.08f, 0.39f, 0, 0.145f, 0.125f, 0.145f); foreach (int s in new[] { -1, 1 }) Ball(n, M("bfe4f4", 0.010f), 0.07f, 0.36f, 0.055f * s, 0.03f, 0.045f, 0.045f); Sculptor.Pipe(n, cream, [new(-0.06f, 0.24f, 0.05f), new(-0.30f, 0.30f, 0.06f), new(-0.58f, 0.24f, 0.02f)], t => 0.05f - 0.02f * t); }
    }

    public static void Barrel(Node3D n, float r, float h, float roll)
    {
        Cone(n, M("a8652f"), 0, 0, h / 4, r, r * 0.84f, h / 2, 90); Cone(n, M("a8652f"), 0, 0, -h / 4, r * 0.84f, r, h / 2, 90); foreach (float z in new[] { -0.3f, 0.3f }) Ring(n, M("5b6677"), 0, 0, z * h, r * 0.94f, 0.035f, 90); Ball(n, M("5a3216", 0), 0, 0, h / 2, 0.07f, 0.07f, 0.02f);
    }

    public static void Container(Node3D n, string colour, float w, float h, float d)
    {
        Box(n, M(colour), 0, 0, 0, w, h, d); var dark = Mats.Make(new Color(colour).Darkened(0.22f), 0); int ribs = (int)(w / 0.22f);
        for (int i = 0; i < ribs; i++) Box(n, dark, -w / 2 + (i + 0.5f) * w / ribs, 0, 0.01f, w / ribs * 0.4f, h * 0.84f, d + 0.02f);
    }

    static void Tri(Node3D n, Material m, Vector3 a, Vector3 b, Vector3 c, float thick)
    {
        var st = new SurfaceTool(); st.Begin(Mesh.PrimitiveType.Triangles);
        var z = new Vector3(0, 0, thick / 2); Vector3[] p = [a, b, c];
        void T(Vector3 x, Vector3 y, Vector3 w) { var nn = (w - x).Cross(y - x).Normalized(); foreach (var v in new[] { x, y, w }) { st.SetNormal(nn); st.AddVertex(v); } }
        if ((b - a).Cross(c - a).Z > 0) (p[1], p[2]) = (p[2], p[1]);
        T(p[0] + z, p[1] + z, p[2] + z); T(p[2] - z, p[1] - z, p[0] - z);
        for (int i = 0; i < 3; i++) { var u = p[i]; var v = p[(i + 1) % 3]; T(u - z, v - z, v + z); T(u - z, v + z, u + z); }
        n.AddChild(new MeshInstance3D { Mesh = st.Commit(), MaterialOverride = m });
    }

    static void Wings(Node3D n, float z, float y) { foreach (int s in new[] { -1, 1 }) for (int i = 0; i < 3; i++) Cone(n, M("4a3a63"), 0, y - i * 0.05f, (z + i * 0.085f) * s, 0.075f, 0.005f, 0.19f, (70 + i * 16) * s); }

    static void Bat(Node3D n, float k)
    {
        Ball(n, M("3a3050"), 0, 0, 0, 0.14f * k, 0.15f * k, 0.13f * k); foreach (int s in new[] { -1, 1 })
        {
            Cone(n, M("3a3050"), 0.02f, 0.17f * k, 0.07f * s * k, 0.05f * k, 0.004f, 0.13f * k); Ball(n, M("ffd23f", 0), 0.12f * k, 0.03f * k, 0.05f * s * k, 0.02f, 0.03f, 0.025f);
            var w = new Node3D { Name = s < 0 ? "wingL" : "wingR", Position = new(0, 0.03f, 0.1f * s * k) }; n.AddChild(w); Ball(w, M("5a4a78"), 0, 0.02f, 0.17f * s * k, 0.09f * k, 0.02f, 0.2f * k); Cone(w, M("5a4a78"), -0.05f, 0, 0.3f * s * k, 0.08f * k, 0.004f, 0.2f * k, 80 * s);
        }
    }

    static void Stag(Node3D n)
    {
        var coat = M("a8622f", 0.022f); var pale = M("f0d2a4", 0.022f); var horn = M("f3e3bd", 0.016f); var hoof = M("3a2618"); var black = M("1c1418", 0); var white = M("ffffff", 0); var red = M("e2402f");
        Tube(n, coat, -0.15f, 0.98f, 0, 0.31f, 1.25f, 0, 0, 90); Ball(n, pale, 0.36f, 0.95f, 0, 0.26f, 0.30f, 0.26f); Ball(n, pale, -0.80f, 1.12f, 0, 0.13f, 0.17f, 0.10f, 0, 0, 30);
        Tube(n, coat, 0.55f, 1.32f, 0, 0.16f, 0.72f, 0, 0, -38); Ring(n, red, 0.55f, 1.28f, 0, 0.19f, 0.05f, 0, 0, -38); Ball(n, coat, 0.82f, 1.62f, 0, 0.25f, 0.19f, 0.18f, 0, 0, -14); Ball(n, pale, 1.04f, 1.54f, 0, 0.15f, 0.12f, 0.13f); Ball(n, black, 1.17f, 1.58f, 0, 0.05f, 0.045f, 0.06f);
        foreach (int s in new[] { -1, 1 })
        {
            Ball(n, white, 0.94f, 1.71f, 0.12f * s, 0.05f, 0.07f, 0.05f); Ball(n, black, 0.98f, 1.71f, 0.14f * s, 0.022f, 0.035f, 0.025f); Ball(n, coat, 0.68f, 1.76f, 0.22f * s, 0.06f, 0.05f, 0.14f, -20 * s);
            Tube(n, horn, 0.66f, 2.02f, 0.22f * s, 0.035f, 0.62f, 28 * s, 0, 16); Tube(n, horn, 0.80f, 2.06f, 0.27f * s, 0.03f, 0.34f, 20 * s, 0, -46); Tube(n, horn, 0.74f, 2.28f, 0.36f * s, 0.03f, 0.34f, 40 * s, 0, -40); Tube(n, horn, 0.52f, 2.28f, 0.36f * s, 0.03f, 0.30f, 30 * s, 0, 40);
        }
        for (int i = 0; i < 4; i++)
        {
            var leg = new Node3D { Name = "leg" + i, Position = new(i < 2 ? 0.30f : -0.60f, 0.86f, i % 2 == 0 ? 0.16f : -0.16f) }; n.AddChild(leg);
            Tube(leg, coat, 0, -0.33f, 0, 0.075f, 0.76f); Ball(leg, hoof, 0.02f, -0.76f, 0, 0.10f, 0.08f, 0.09f);
        }
    }

    /// Hairdresser's scissors, far too big. They point along +X from the pivot, and the two halves are named so they can snip.
    static void Scissors(Node3D n, float size)
    {
        var steel = M("dfe7ef"); var edge = M("ffffff", 0); var grip = M("e8344a"); var pin = M("ffc936");
        var all = Group(n, -0.95f * size, 0, 0); all.Scale = Vector3.One * size;
        foreach (int s in new[] { -1, 1 })
        {
            var half = Group(all, 0, 0, 0.02f * s); half.Name = s > 0 ? "blade_a" : "blade_b";
            Sculptor.Blob(half, steel, 0.02f, 0.022f, Clay.Roll(new(-0.10f, 0.02f * s, 0), new(0.85f, 0.05f * s, 0), 0.095f, 0.075f), Clay.Roll(new(0.85f, 0.05f * s, 0), new(1.55f, 0.01f * s, 0), 0.075f, 0.012f)).Scale = new(1, 1, 0.38f);
            Sculptor.Pipe(half, edge, [new(0.05f, -0.055f * s, 0.03f), new(0.85f, -0.02f * s, 0.03f), new(1.48f, 0, 0.012f)], _ => 0.010f);
            Sculptor.Pipe(half, steel, [new(0, 0, 0), new(-0.25f, -0.06f * s, 0), new(-0.42f, -0.15f * s, 0)], _ => 0.045f); Ring(half, grip, -0.60f, -0.22f * s, 0, 0.17f, 0.045f, 90);
        }
        Ball(all, pin, 0, 0, 0.05f, 0.05f, 0.05f, 0.04f);
    }

    /// Moves for which Zogggy takes the rifle off her back.
    public static readonly HashSet<string> Rifled = ["jab1", "jab2", "jab3", "tilt_side", "smash_side", "smash_up", "air_neutral", "air_back", "air_down", "throw_forward", "special_neutral", "special_up", "ledge_attack"];

    /// A chunky toy of a hunting rifle, held by the grip and pointing along +X.
    static void Rifle(Node3D n)
    {
        var wood = M("a5642f"); var steel = M("4a5364"); var shine = M("b9c6d6", 0); var cap = M("ff7a2a");
        Sculptor.Blob(n, wood, 0.05f, 0.018f, Clay.Roll(new(-0.40f, -0.10f, 0), new(-0.10f, 0.01f, 0), 0.085f, 0.055f), Clay.Roll(new(-0.10f, 0.01f, 0), new(0.48f, 0.035f, 0), 0.058f, 0.044f), Clay.Egg(-0.42f, -0.12f, 0, 0.05f, 0.11f, 0.05f)).Scale = new(1, 1, 0.8f);
        Sculptor.Pipe(n, steel, [new(-0.06f, 0.075f, 0), new(0.45f, 0.078f, 0), new(0.98f, 0.078f, 0)], _ => 0.030f); Cone(n, cap, 1.00f, 0.078f, 0, 0.045f, 0.045f, 0.08f, 0, 0, -90);
        Sculptor.Pipe(n, steel, [new(-0.06f, 0.155f, 0), new(0.28f, 0.155f, 0)], t => t < 0.2f || t > 0.8f ? 0.040f : 0.028f); Ball(n, shine, 0.30f, 0.155f, 0, 0.012f, 0.030f, 0.030f); foreach (float x in new[] { 0.02f, 0.20f }) Box(n, steel, x, 0.115f, 0, 0.03f, 0.06f, 0.03f);
        Sculptor.Pipe(n, steel, [new(-0.02f, 0.07f, 0.02f), new(-0.03f, 0.05f, 0.08f), new(-0.04f, 0.02f, 0.10f)], _ => 0.012f); Ball(n, steel, -0.04f, 0.01f, 0.10f, 0.022f, 0.022f, 0.022f); Ring(n, steel, 0.0f, -0.055f, 0, 0.045f, 0.010f, 90);
    }

    /// A gold can of beer standing up, with a made-up label: a white mountain on a red band.
    static void Can(Node3D n, float size)
    {
        var c = Group(n); c.Scale = Vector3.One * size; Cone(c, M("f2b632"), 0, 0, 0, 0.078f, 0.078f, 0.20f); Cone(c, M("d6dde6"), 0, 0.112f, 0, 0.078f, 0.062f, 0.026f); Cone(c, M("d6dde6"), 0, -0.112f, 0, 0.062f, 0.078f, 0.026f); Cone(c, M("d03a2c", 0), 0, 0, 0, 0.0795f, 0.0795f, 0.085f);
        foreach (int s in new[] { -1, 1 }) Tri(c, M("ffffff", 0), new(-0.045f, -0.032f, 0.080f * s), new(0.045f, -0.032f, 0.080f * s), new(0, 0.034f, 0.080f * s), 0.006f); Ball(c, M("8b95a3", 0), 0.02f, 0.127f, 0, 0.026f, 0.006f, 0.016f);
    }

    /// A muffin with a pleated paper case and a cracked, domed top. The case is about 0.26 tall at size 1.
    static void Muffin(Node3D n, float size, bool berry = false)
    {
        var g = Group(n); g.Scale = Vector3.One * size; var paper = M(berry ? "8fb7e8" : "ff8fb8"); var cake = M("c98a45"); var bit = M(berry ? "3b3f8f" : "3d2114", 0.008f);
        Cone(g, paper, 0, -0.10f, 0, 0.165f, 0.235f, 0.25f); for (int i = 0; i < 18; i++) { float a = i * MathF.Tau / 18; Sculptor.Pipe(g, paper, [new(MathF.Cos(a) * 0.166f, -0.222f, MathF.Sin(a) * 0.166f), new(MathF.Cos(a) * 0.238f, 0.022f, MathF.Sin(a) * 0.238f)], _ => 0.017f, rings: 3); }
        Sculptor.Blob(g, cake, 0.07f, 0.024f, Clay.Egg(0, 0.07f, 0, 0.285f, 0.125f, 0.285f), Clay.Egg(0.03f, 0.17f, 0.02f, 0.195f, 0.120f, 0.195f), Clay.Egg(-0.10f, 0.14f, 0.09f, 0.115f, 0.085f, 0.115f));
        for (int i = 0; i < 13; i++) { float a = i * 2.4f, r = 0.045f + 0.017f * i, y = 0.07f + 0.125f * MathF.Sqrt(1 - r * r / 0.0812f); if (r < 0.19f) y = MathF.Max(y, 0.17f + 0.12f * MathF.Sqrt(1 - r * r / 0.038f)); Ball(g, bit, 0.02f + MathF.Cos(a) * r, y, 0.01f + MathF.Sin(a) * r, 0.032f, 0.028f, 0.032f); }
    }

    /// A small steel oven on castors, pushed along +X from the handle at the back. The door is at the front and drops open at the end of the run.
    static void Oven(Node3D n)
    {
        var steel = M("c9d0d8"); var dark = M("23252d", 0.012f); var red = M("d8383f"); var chrome = M("e9eef3", 0.010f); var hot = M("ffb347", 0); var glow = M("ffe29a", 0);
        Sculptor.Blob(n, red, 0.05f, 0.032f, Clay.Block(0, 0.58f, 0, 0.36f, 0.40f, 0.33f, 0.05f)); Box(n, steel, 0, 1.00f, 0, 0.78f, 0.07f, 0.72f); Box(n, dark, 0, 0.165f, 0, 0.70f, 0.05f, 0.62f);
        foreach (int s in new[] { -1, 1 })
        {
            Box(n, chrome, 0.02f, 0.52f, 0.335f * s, 0.54f, 0.44f, 0.022f); Box(n, dark, 0.02f, 0.52f, 0.343f * s, 0.46f, 0.36f, 0.020f); Box(n, hot, 0.02f, 0.52f, 0.352f * s, 0.41f, 0.31f, 0.012f); Box(n, glow, 0.02f, 0.43f, 0.356f * s, 0.37f, 0.08f, 0.012f);
            foreach (float y in new[] { 0.46f, 0.60f }) { Box(n, dark, 0.02f, y, 0.362f * s, 0.41f, 0.014f, 0.010f); for (int i = 0; i < 3; i++) { Ball(n, M("a8662c", 0), 0.02f + (i - 1) * 0.13f, y + 0.055f, 0.362f * s, 0.052f, 0.035f, 0.012f); Box(n, M("ff8fb8", 0), 0.02f + (i - 1) * 0.13f, y + 0.026f, 0.364f * s, 0.066f, 0.036f, 0.012f); } }
            for (int i = 0; i < 4; i++) { Cone(n, dark, -0.21f + i * 0.14f, 0.86f, 0.345f * s, 0.040f, 0.034f, 0.045f, 90 * s); Box(n, chrome, -0.21f + i * 0.14f, 0.875f, 0.372f * s, 0.010f, 0.030f, 0.008f); }
            foreach (float x in new[] { 0.27f, -0.27f }) { var w = Group(n, x, 0.085f, 0.27f * s); w.Name = "wheel" + (x > 0 ? "f" : "b") + (s > 0 ? "r" : "l"); Tyre(w, 0.085f, 0.06f); }
            Sculptor.Pipe(n, chrome, [new(-0.34f, 0.92f, 0.24f * s), new(-0.50f, 0.95f, 0.24f * s), new(-0.52f, 0.95f, 0)], _ => 0.026f);
        }
        // The mouth of the oven, hidden until the door drops
        Box(n, dark, 0.362f, 0.52f, 0, 0.02f, 0.50f, 0.54f); Box(n, hot, 0.372f, 0.52f, 0, 0.012f, 0.42f, 0.46f);
        var door = Group(n, 0.385f, 0.26f, 0); door.Name = "door"; Box(door, red, 0.02f, 0.26f, 0, 0.045f, 0.52f, 0.56f); Box(door, hot, 0.046f, 0.24f, 0, 0.010f, 0.26f, 0.38f); Sculptor.Pipe(door, chrome, [new(0.05f, 0.44f, -0.20f), new(0.10f, 0.45f, -0.18f), new(0.10f, 0.45f, 0.18f), new(0.05f, 0.44f, 0.20f)], _ => 0.018f);
        for (int i = 0; i < 3; i++) Muffin(Group(n, (i - 1) * 0.24f, 1.13f, i == 1 ? 0.10f : -0.04f), 0.50f, i == 1);
        var batch = Group(n); batch.Name = "batch"; for (int i = 0; i < 8; i++) Muffin(Group(batch), 0.62f + 0.10f * (i % 3), i % 3 == 1);
    }

    /// Amelia's turn to call: Luc in his puffer coat on the same sled.
    static void LucRides(Node3D n)
    {
        ShaderMaterial S(string c, float line = 0.016f) => Mats.Styled(Style.Lifelike, new(c), line, null, 0, 0.3f); var red = S("dc2f2f"); var dark = S("23252d"); var denim = S("5f8fd6"); var shoe = S("f6f3ea"); var glove = S("3b3f4a"); var strap = S("2b2d36");
        var r = Group(n, -0.18f, 0.55f, 0); r.Name = "rider"; Sculptor.Blob(r, denim, 0.08f, 0.024f, Clay.Egg(0, 0.05f, 0, 0.18f, 0.14f, 0.21f), Clay.Roll(new(0.02f, 0.03f, 0.12f), new(0.34f, 0.03f, 0.22f), 0.110f, 0.095f), Clay.Roll(new(0.02f, 0.03f, -0.12f), new(0.34f, 0.03f, -0.22f), 0.110f, 0.095f), Clay.Roll(new(0.34f, 0.02f, 0.22f), new(0.40f, -0.32f, 0.24f), 0.092f, 0.080f), Clay.Roll(new(0.34f, 0.02f, -0.22f), new(0.40f, -0.32f, -0.24f), 0.092f, 0.080f));
        for (int i = 0; i < 4; i++) { float y = 0.15f + 0.115f * i; Sculptor.Blob(r, i == 3 ? dark : red, 0.03f, 0.026f, Clay.Egg(0, y, 0, 0.190f, 0.085f, 0.235f - 0.012f * i)); } Tube(r, S("f1bd9c"), 0.01f, 0.61f, 0, 0.060f, 0.18f);
        foreach (int s in new[] { -1, 1 })
        {
            Ball(r, shoe, 0.47f, -0.43f, 0.24f * s, 0.145f, 0.070f, 0.080f); int k = s > 0 ? 1 : 0; var hold = Group(r); hold.Name = "hold" + k; var thumb = Group(r); thumb.Name = "thumb" + k; thumb.Visible = false;
            Sculptor.Blob(hold, red, 0.04f, 0.022f, Clay.Egg(0.04f, 0.44f, 0.24f * s, 0.105f, 0.095f, 0.095f), Clay.Egg(0.13f, 0.34f, 0.27f * s, 0.095f, 0.085f, 0.085f), Clay.Egg(0.26f, 0.27f, 0.23f * s, 0.095f, 0.080f, 0.080f), Clay.Egg(0.38f, 0.25f, 0.17f * s, 0.085f, 0.072f, 0.072f)); Ball(hold, glove, 0.50f, 0.24f, 0.11f * s, 0.075f, 0.068f, 0.068f);
            Sculptor.Blob(thumb, red, 0.04f, 0.022f, Clay.Egg(0.04f, 0.44f, 0.24f * s, 0.105f, 0.095f, 0.095f), Clay.Egg(0.15f, 0.34f, 0.33f * s, 0.095f, 0.085f, 0.085f), Clay.Egg(0.28f, 0.42f, 0.35f * s, 0.085f, 0.085f, 0.080f)); Sculptor.Blob(thumb, glove, 0.03f, 0.020f, Clay.Egg(0.37f, 0.54f, 0.36f * s, 0.078f, 0.070f, 0.074f), Clay.Roll(new(0.37f, 0.58f, 0.36f * s), new(0.36f, 0.74f, 0.36f * s), 0.034f, 0.030f));
        }
        Sculptor.Pipe(n, strap, [new(0.30f, 0.76f, 0.15f), new(0.62f, 0.60f, 0.06f), new(0.66f, 0.54f, 0), new(0.62f, 0.60f, -0.06f), new(0.30f, 0.76f, -0.15f)], _ => 0.014f);
        var head = Group(r, 0.02f, 0.66f, 0); head.RotationDegrees = new(0, 0, 10); var made = new Rig(0) { Look = Style.Lifelike }; made.Sculpt("luc", 0.04f, 0.075f); made.Turn.RemoveChild(made.Body); made.Head.GetParent()?.RemoveChild(made.Head); head.AddChild(made.Head); made.Head.Position = default; made.Shut.Visible = made.MouthOpen.Visible = false; made.Turn.Free(); made.Body.Free();
    }

    /// Luc's rocket sled with Amelia at the reins: long dark hair, plain cap, rocket goggles, blue T-shirt, striped shorts, walking boots and a big red rucksack.
    static void RocketSled(Node3D n, bool luc = false)
    {
        ShaderMaterial S(string c, float line = 0.016f) => Mats.Styled(Style.Lifelike, new(c), line, null, 0, 0.3f);
        var red = S("dc2f2f"); var white = S("f6f6f6"); var blue = S("2456b8"); var steel = S("cfd6de"); var skin = S("f3c5a6"); var tee = S("8fc7ee"); var hair = S("4a2f20"); var pack = S("d62828"); var strap = S("2b2d36"); var boot = S("7d6a58"); var sock = S("3d6fc4");
        // The sled: a rocket on runners
        Sculptor.Blob(n, red, 0.06f, 0.028f, Clay.Roll(new(-0.80f, 0.34f, 0), new(0.55f, 0.34f, 0), 0.20f, 0.21f)); Cone(n, white, 0.86f, 0.34f, 0, 0.205f, 0.02f, 0.46f, 0, 0, -90); Ring(n, white, 0.10f, 0.34f, 0, 0.21f, 0.022f, 0, 0, 90); Cone(n, S("3b3f4a"), -0.96f, 0.34f, 0, 0.20f, 0.13f, 0.16f, 0, 0, -90);
        foreach (int s in new[] { -1, 1 })
        {
            Box(n, blue, -0.72f, 0.34f + 0.03f, 0.27f * s, 0.36f, 0.03f, 0.22f, 12 * s); Sculptor.Pipe(n, steel, [new(-0.75f, 0.06f, 0.25f * s), new(0.10f, 0.04f, 0.25f * s), new(0.72f, 0.05f, 0.25f * s), new(0.98f, 0.18f, 0.23f * s), new(0.96f, 0.32f, 0.21f * s)], _ => 0.030f);
            foreach (float x in new[] { -0.45f, 0.35f }) Sculptor.Pipe(n, steel, [new(x, 0.05f, 0.25f * s), new(x, 0.18f, 0.21f * s), new(x, 0.28f, 0.15f * s)], _ => 0.022f);
        }
        Box(n, blue, -0.74f, 0.60f, 0, 0.34f, 0.24f, 0.03f, 0, 0, 24); var flame = Group(n, -1.05f, 0.34f, 0); flame.Name = "flame"; Cone(flame, M("ff8a1e", 0), -0.24f, 0, 0, 0.15f, 0.01f, 0.50f, 0, 0, 90); Cone(flame, M("fff0a0", 0), -0.14f, 0, 0, 0.09f, 0.01f, 0.30f, 0, 0, 90);
        if (luc) { LucRides(n); return; }
        // The rider sits astride, leaning into it
        var r = Group(n, -0.18f, 0.55f, 0); r.Name = "rider";
        Sculptor.Blob(r, Mats.Styled(Style.Lifelike, new Color("f4f7fb"), 0.014f, new Color("4a86d8"), -9, 0.2f), 0.08f, 0.024f, Clay.Egg(0, 0.05f, 0, 0.17f, 0.13f, 0.20f), Clay.Roll(new(0.02f, 0.03f, 0.12f), new(0.30f, 0.03f, 0.21f), 0.105f, 0.095f), Clay.Roll(new(0.02f, 0.03f, -0.12f), new(0.30f, 0.03f, -0.21f), 0.105f, 0.095f));
        Sculptor.Blob(r, tee, 0.10f, 0.024f, Clay.Egg(0, 0.20f, 0, 0.135f, 0.15f, 0.170f), Clay.Egg(0.01f, 0.40f, 0, 0.140f, 0.16f, 0.195f), Clay.Roll(new(0.01f, 0.48f, 0.17f), new(0.07f, 0.38f, 0.25f), 0.078f, 0.074f), Clay.Roll(new(0.01f, 0.48f, -0.17f), new(0.07f, 0.38f, -0.25f), 0.078f, 0.074f));
        // A small sunset badge
        Ball(r, M("26324e", 0), 0.143f, 0.44f, -0.075f, 0.010f, 0.040f, 0.040f, 0, 22); Ball(r, M("ff8a3c", 0), 0.150f, 0.432f, -0.075f, 0.008f, 0.022f, 0.028f, 0, 22);
        Tube(r, skin, 0.01f, 0.60f, 0, 0.055f, 0.20f);
        foreach (int s in new[] { -1, 1 })
        {
            Sculptor.Blob(r, skin, 0.05f, 0.022f, Clay.Roll(new(0.28f, 0.03f, 0.21f * s), new(0.36f, 0.01f, 0.225f * s), 0.072f, 0.070f), Clay.Roll(new(0.36f, 0.01f, 0.225f * s), new(0.40f, -0.18f, 0.235f * s), 0.070f, 0.058f));
            Sculptor.Pipe(r, sock, [new(0.40f, -0.17f, 0.235f * s), new(0.41f, -0.25f, 0.235f * s), new(0.41f, -0.34f, 0.235f * s)], _ => 0.066f); Sculptor.Blob(r, boot, 0.05f, 0.022f, Clay.Roll(new(0.41f, -0.32f, 0.235f * s), new(0.42f, -0.40f, 0.235f * s), 0.078f, 0.080f), Clay.Egg(0.50f, -0.43f, 0.235f * s, 0.135f, 0.062f, 0.080f)); Box(r, strap, 0.48f, -0.485f, 0.235f * s, 0.27f, 0.03f, 0.15f);
            int k = s > 0 ? 1 : 0; var hold = Group(r); hold.Name = "hold" + k; var thumb = Group(r); thumb.Name = "thumb" + k; thumb.Visible = false;
            Sculptor.Blob(hold, skin, 0.05f, 0.020f, Clay.Roll(new(0.06f, 0.40f, 0.245f * s), new(0.20f, 0.25f, 0.26f * s), 0.054f, 0.048f), Clay.Roll(new(0.20f, 0.25f, 0.26f * s), new(0.47f, 0.24f, 0.13f * s), 0.048f, 0.040f), Clay.Egg(0.51f, 0.24f, 0.11f * s, 0.060f, 0.055f, 0.055f));
            Sculptor.Blob(thumb, skin, 0.04f, 0.018f, Clay.Roll(new(0.06f, 0.40f, 0.245f * s), new(0.17f, 0.30f, 0.34f * s), 0.054f, 0.048f), Clay.Roll(new(0.17f, 0.30f, 0.34f * s), new(0.34f, 0.50f, 0.36f * s), 0.048f, 0.042f), Clay.Egg(0.37f, 0.55f, 0.36f * s, 0.070f, 0.062f, 0.066f), Clay.Roll(new(0.37f, 0.60f, 0.36f * s), new(0.36f, 0.73f, 0.36f * s), 0.030f, 0.026f));
            Sculptor.Pipe(r, strap, [new(-0.10f, 0.52f, 0.12f * s), new(0.05f, 0.565f, 0.13f * s), new(0.145f, 0.44f, 0.12f * s), new(0.12f, 0.26f, 0.15f * s), new(-0.08f, 0.18f, 0.15f * s)], _ => 0.022f);
        }
        Sculptor.Pipe(n, strap, [new(0.30f, 0.76f, 0.15f), new(0.62f, 0.60f, 0.06f), new(0.66f, 0.54f, 0), new(0.62f, 0.60f, -0.06f), new(0.30f, 0.76f, -0.15f)], _ => 0.014f);
        // The rucksack: a tall main bag, a rolled mat underneath and a lid
        Sculptor.Blob(r, pack, 0.07f, 0.026f, Clay.Block(-0.29f, 0.38f, 0, 0.14f, 0.27f, 0.18f, 0.10f), Clay.Block(-0.29f, 0.68f, 0, 0.15f, 0.075f, 0.17f, 0.07f), Clay.Block(-0.42f, 0.32f, 0, 0.06f, 0.14f, 0.13f, 0.05f)); Tube(r, S("5b7a8c"), -0.31f, 0.055f, 0, 0.078f, 0.46f, 90); foreach (int s in new[] { -1, 1 }) Box(r, strap, -0.31f, 0.055f, 0.13f * s, 0.17f, 0.17f, 0.025f);
        // The head comes from Blender like everybody else's
        var head = Group(r, 0.02f, 0.66f, 0); head.RotationDegrees = new(0, 0, 10); var made = new Rig(0) { Look = Style.Lifelike }; made.Sculpt("amelia", 0.045f, 0.07f); foreach (var c in new[] { made.Turn }) c.RemoveChild(made.Body); made.Head.GetParent()?.RemoveChild(made.Head); head.AddChild(made.Head); made.Head.Position = default; made.Shut.Visible = made.MouthOpen.Visible = false; made.Turn.Free(); made.Body.Free();
        var top = made.Head; Sculptor.Blob(top, S("20242e"), 0.05f, 0.020f, Clay.Egg(-0.03f, 0.375f, 0, 0.222f, 0.120f, 0.200f), Clay.Egg(0.24f, 0.335f, 0, 0.125f, 0.014f, 0.135f));
        // Goggles pushed up on the cap
        Sculptor.Pipe(top, strap, Enumerable.Range(0, 13).Select(i => { float a = -1.5f + i * 0.25f; return new Vector3(-0.03f + MathF.Cos(a) * 0.226f, 0.392f, MathF.Sin(a) * 0.206f); }).ToArray(), _ => 0.017f, rings: 40);
        foreach (int s in new[] { -1, 1 }) { Ring(top, steel, 0.182f, 0.405f, 0.066f * s, 0.052f, 0.014f, 0, 0, 74); Ball(top, M("ffb84a", 0), 0.186f, 0.406f, 0.066f * s, 0.016f, 0.046f, 0.046f, 0, 0, -16); }
    }
}
