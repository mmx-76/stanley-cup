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
            case "dryer": Dryer(n); break;
            case "dryer_up": { var g = Group(n, -0.1f, -0.05f, 0); g.RotationDegrees = new(0, 0, 90); g.Scale = Vector3.One * 0.8f; Dryer(g); break; }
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

            // ------------------------------------------------ items
            case "pie": Cone(n, M("d99a4e"), 0, 0.09f, 0, 0.24f, 0.32f, 0.18f); Ball(n, M("f2c277"), 0, 0.18f, 0, 0.31f, 0.13f, 0.31f); for (int i = 0; i < 9; i++) Ball(n, M("c98438", 0.01f), MathF.Cos(i * 0.698f) * 0.3f, 0.19f, MathF.Sin(i * 0.698f) * 0.3f, 0.07f, 0.05f, 0.07f); Ball(n, M("e2402f", 0.01f), 0, 0.33f, 0, 0.06f, 0.06f, 0.06f); break;
            case "pudding": Ball(n, M("5a3222"), 0, 0.26f, 0, 0.30f, 0.27f, 0.30f); Ball(n, M("fff8ea"), 0, 0.38f, 0, 0.27f, 0.17f, 0.27f); Ball(n, M("e2402f", 0.01f), 0.03f, 0.56f, 0, 0.05f, 0.05f, 0.05f); foreach (int s in new[] { -1, 1 }) Ball(n, M("4fae52", 0.01f), 0.10f * s, 0.54f, 0, 0.1f, 0.03f, 0.05f, 0, 0, 20 * s); Cone(n, M("d9b36a", 0.008f), 0.14f, 0.62f, 0, 0.015f, 0.015f, 0.2f, 0, 0, -30); Ball(n, M("ffd23f", 0), 0.19f, 0.72f, 0, 0.05f, 0.05f, 0.05f).Name = "flame"; break;
            case "bounce_pad": Cone(n, M("3b4452"), 0, 0.05f, 0, 0.44f, 0.40f, 0.1f); for (int i = 0; i < 3; i++) Ring(n, M("c3cad4", 0.012f), 0, 0.13f + i * 0.06f, 0, 0.2f, 0.025f); Cone(n, M("ff4f9a"), 0, 0.33f, 0, 0.42f, 0.42f, 0.08f); Ring(n, M("ffffff", 0), 0, 0.37f, 0, 0.25f, 0.03f); break;
            case "banana": for (int i = 0; i < 4; i++) { var p = new Node3D { RotationDegrees = new(0, i * 90 + 20, 0), Position = new(0, 0.18f, 0) }; n.AddChild(p); Ball(p, M("ffd93b"), 0.17f, -0.07f, 0, 0.2f, 0.035f, 0.08f, 0, 0, -32); Ball(p, M("fff3c4", 0), 0.16f, -0.095f, 0, 0.17f, 0.025f, 0.06f, 0, 0, -32); } Cone(n, M("ffd93b"), 0, 0.24f, 0, 0.07f, 0.035f, 0.16f); Cone(n, M("6b4a1f", 0), 0, 0.33f, 0, 0.035f, 0.03f, 0.03f); break;
            case "balloon": Ball(n, mine, 0, 0.42f, 0, 0.25f, 0.30f, 0.25f); Cone(n, mine, 0, 0.12f, 0, 0.05f, 0.01f, 0.07f); Tube(n, M("ffffff", 0), 0, -0.05f, 0, 0.012f, 0.3f); Ball(n, M("ffffff", 0), 0.1f, 0.54f, 0.17f, 0.05f, 0.08f, 0.03f); break;

            // ------------------------------------------------ move props
            case "pint": Cone(n, M("d98e1f"), 0, 0, 0, 0.17f, 0.22f, 0.5f); Cone(n, M("fff8e6"), 0, 0.3f, 0, 0.23f, 0.24f, 0.14f); Ball(n, M("fff8e6"), 0.05f, 0.38f, 0, 0.2f, 0.1f, 0.2f); Ring(n, M("e9f3f7"), -0.24f, 0, 0, 0.13f, 0.035f, 90); break;
            case "barrel": Barrel(n, 0.42f, 0.8f, 0); break;
            case "barrel_roll": break;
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

    /// A hair dryer blowing along +X. It sits well behind the hit, and the gust fills the space between.
    static void Dryer(Node3D n)
    {
        var shell = M("ff4f74"); var dark = M("2a2530"); var trim = M("ffd9e2");
        var d = Group(n, -1.35f, 0, 0); Sculptor.Blob(d, shell, 0.10f, 0.024f, Clay.Egg(-0.06f, 0, 0, 0.25f, 0.21f, 0.21f), Clay.Roll(new(0.05f, 0, 0), new(0.36f, 0, 0), 0.155f, 0.115f), Clay.Roll(new(-0.05f, -0.12f, 0), new(-0.12f, -0.46f, 0), 0.085f, 0.070f));
        Cone(d, dark, 0.44f, 0, 0, 0.13f, 0.15f, 0.12f, 0, 0, -90); Ring(d, trim, -0.24f, 0, 0, 0.13f, 0.03f, 0, 0, 90); Box(d, dark, 0.02f, -0.24f, 0, 0.03f, 0.10f, 0.05f, 0, 0, -10);
        for (int i = 0; i < 5; i++) { float x = -0.72f + i * 0.34f, r = 0.12f + i * 0.055f; Sculptor.Pipe(n, Glass(i % 2 == 0 ? "ffffff" : "ffe0d0", 0.62f - i * 0.07f), Enumerable.Range(0, 11).Select(k => { float a = k * 0.55f + i; return new Vector3(x + k * 0.030f, MathF.Cos(a) * r, MathF.Sin(a) * r); }).ToArray(), t => 0.040f * Sculptor.Ends(t, 0.3f, 0.3f), rings: 30); }
    }

    /// Luc's rocket sled with Amelia at the reins: long dark hair, plain cap, rocket goggles, blue T-shirt, striped shorts, walking boots and a big red rucksack.
    static void RocketSled(Node3D n)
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
