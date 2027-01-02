using System.Numerics;
using System.Text.Json.Serialization;

namespace StanleyCup.Core;

/// Where a fighter's head, body, arms and legs are in every frame of every pose, and how each attack follows the limb that makes it.
/// The files in data/bodies are written from the models by scripts/bodies.ps1. Run it again after changing a model, a pose or a move's timing.
public sealed class BodyDef
{
    public const int Points = 15;
    // hips, chest, head, then shoulder, elbow, hand twice, then hip, knee, foot twice
    const int Hip = 0, Chest = 1, Head = 2, ArmR = 3, ArmL = 6, LegR = 9, LegL = 12;

    public Dictionary<string, int[][]> States { get; set; } = [];      // centimetres from the feet, facing right: x, y for each point
    public Dictionary<string, MoveBody> Moves { get; set; } = [];

    /// What the parts are made of: rounded pieces from one point to another.
    static readonly (int a, int b, int part)[] Pieces = [(Hip, Chest, 0), (Head, Head, 1), (ArmR, ArmR + 1, 2), (ArmR + 1, ArmR + 2, 2), (ArmL, ArmL + 1, 2), (ArmL + 1, ArmL + 2, 2), (LegR, LegR + 1, 3), (LegR + 1, LegR + 2, 3), (LegL, LegL + 1, 3), (LegL + 1, LegL + 2, 3)];
    public static int Count => Pieces.Length;
    public static Capsule Piece(Vector2[] at, int i, PartsDef size) { var (a, b, part) = Pieces[i]; return new(at[a], at[b], part switch { 0 => size.Body, 1 => size.Head, 2 => size.Arm, _ => size.Leg }); }

    /// Between two poses, placed in the world.
    public static void Put(int[] a, int[] b, float k, Vector2 pos, int facing, Vector2[] to)
    {
        for (int i = 0; i < Points; i++) to[i] = pos + new Vector2((a[i * 2] + (b[i * 2] - a[i * 2]) * k) * 0.01f * facing, (a[i * 2 + 1] + (b[i * 2 + 1] - a[i * 2 + 1]) * k) * 0.01f);
    }
}

public sealed class MoveBody
{
    /// The frames of the move that were measured, and the pose on each. Between them it is worked out.
    public int[] At { get; set; } = [];
    public int[][] Pose { get; set; } = [];
    /// One for each of the move's hit areas, in the same order.
    public List<HitPath> Hits { get; set; } = [];
}

/// How a hit area moves. On a limb or a weapon it lies along it on every active frame, from about its middle to its tip. How far it reaches and how thick it is stay in the fighter's file.
public sealed class HitPath
{
    /// Empty when something other than a limb does the hitting (a car, a rocket, a ring of leaves): then the area opens outwards from X, Y.
    public string Limb { get; set; } = "";
    /// The joint the limb swings from, for each active frame.
    public float[] X { get; set; } = [];
    public float[] Y { get; set; } = [];
    /// The way the limb points, in degrees (0 forwards, 90 up), and how much of the full reach it has, for each active frame.
    public int[] Turn { get; set; } = [];
    public float[] Reach { get; set; } = [];
}

/// How thick each part of the body is, in metres. Left out of a fighter's file, it goes by height and width.
public sealed class PartsDef
{
    public float Body { get; set; }
    public float Head { get; set; }
    public float Arm { get; set; }
    public float Leg { get; set; }
}

public sealed partial class Fighter
{
    /// How far through the walking cycle the legs are, and how long is left of the tuck after a double jump.
    public float Stride; public int Tuck;
    readonly Vector2[] bones = new Vector2[BodyDef.Points];

    (int[] a, int[] b, float k)? Pose()
    {
        if (Def.Body is not { } body || Tumbling || Shielding) return null;
        (int[], int[], float)? One(string id, float at = 0) { if (!body.States.TryGetValue(id, out var s)) return null; at = Math.Clamp(at, 0, s.Length - 1); int i = (int)at; return (s[i], s[Math.Min(i + 1, s.Length - 1)], at - i); }
        switch (State)
        {
            case State.Attack:
            {
                if (!body.Moves.TryGetValue(Move!.Id, out var m) || m.At.Length == 0) return One(Grounded ? "idle" : "fall");
                int i = Array.BinarySearch(m.At, MoveFrame); if (i < 0) i = Math.Clamp(~i - 1, 0, m.At.Length - 1); int j = Math.Min(i + 1, m.At.Length - 1); return (m.Pose[i], m.Pose[j], i == j ? 0 : Math.Clamp((MoveFrame - m.At[i]) / (float)(m.At[j] - m.At[i]), 0, 1));
            }
            case State.Walk: case State.Dash: case State.Run: { if (!body.States.TryGetValue(State == State.Walk ? "walk" : "run", out var s)) return null; float x = Stride / 1.35f % 1 * s.Length; int i = (int)x % s.Length; return (s[i], s[(i + 1) % s.Length], x - (int)x); }
            case State.Air: { if (Tuck > 0) return One("djump"); return body.States.TryGetValue("rise", out var up) && body.States.TryGetValue("fall", out var down) ? (up[0], down[0], Math.Clamp((4 - Vel.Y) / 8, 0, 1)) : null; }
            case State.Roll: case State.GetupRoll: case State.TechRoll: return One("roll", Frame - 1);
            case State.Crouch: return One("crouch"); case State.JumpSquat: case State.Landing: return One("squat"); case State.Helpless: return One("helpless"); case State.Hitstun: return One("hurt"); case State.Down: return One("lying");
            case State.Tripped: return One("tripped"); case State.Stunned: return One("stunned"); case State.SpotDodge: return One("spot"); case State.AirDodge: return One("airdodge"); case State.Holding: return One("holding"); case State.Held: case State.Released: return One("held");
            case State.Ledge: return One("ledge"); case State.LedgeClimb: return One("climb"); case State.Idle: case State.ShieldDrop: case State.Respawn: return One("idle");
            default: return null;
        }
    }

    /// Every part that can be hit, as it is on this frame. While shielding, tumbling or in a pose nobody measured, one plain shape.
    public IEnumerable<Capsule> Parts()
    {
        if (Pose() is not var (a, b, k)) { yield return Hurtbox(); yield break; }
        BodyDef.Put(a, b, k, Pos, Backwards ? -Facing : Facing, bones); for (int i = 0; i < BodyDef.Count; i++) yield return BodyDef.Piece(bones, i, Def.Parts);
    }

    /// A roll away from where they face turns them round first.
    bool Backwards => State is State.Roll or State.GetupRoll or State.TechRoll && rollDir != Facing && MathF.Abs(Vel.X) > 0.1f;

    /// Whether something touches this fighter, and the part it touches most squarely.
    public bool Touched(in Capsule by, out Capsule part)
    {
        part = default; if (MathF.Min(Vector2.DistanceSquared(by.A, Pos), Vector2.DistanceSquared(by.B, Pos)) > 64) return false; float best = 0;
        foreach (var p in Parts()) { float gap = Geo.SegmentDistance(by.A, by.B, p.A, p.B) - by.R - p.R; if (gap <= best) { if (gap == best && part.R > 0) continue; best = gap; part = p; } }
        return part.R > 0;
    }

    /// A hit area on one active frame, carried by the limb that makes it.
    Capsule Carried(HitDef h, int index, int f)
    {
        float size = Zone?.Size ?? 1;
        if (Def.Body is not { } body || !body.Moves.TryGetValue(Move!.Id, out var m) || index >= m.Hits.Count || m.Hits[index] is not { } path || path.Reach.Length != Move.Active || path.X.Length != Move.Active) return Shape(h, Pos, Facing, size);
        float k = path.Reach[f]; var a = new Vector2(h.X, h.Y); var b = new Vector2(h.X2 ?? h.X, h.Y2 ?? h.Y); var joint = new Vector2(path.X[f], path.Y[f]); float r = h.R * size * (0.75f + 0.25f * MathF.Min(1, k));
        if (path.Limb == "") { a = joint + (a - joint) * k; b = joint + (b - joint) * k; }
        else
        {
            // As far from the joint as the area was designed to be, but along the limb
            int last = Math.Min(h.To, Move.Active - 1); var rest = new Vector2(path.X[last], path.Y[last]); float near = Vector2.Distance(a, rest), far = Vector2.Distance(b, rest); if (near > far) (near, far) = (far, near);
            float turn = path.Turn[f] * MathF.PI / 180; var way = new Vector2(MathF.Cos(turn), MathF.Sin(turn)); a = joint + way * MathF.Min(near, far * 0.5f) * k; b = joint + way * far * k;
        }
        return new(Pos + new Vector2(a.X * size * Facing, a.Y), Pos + new Vector2(b.X * size * Facing, b.Y), r);
    }
}
