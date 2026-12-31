using System.Numerics;

namespace StanleyCup.Core;

public readonly record struct Capsule(Vector2 A, Vector2 B, float R)
{
    public bool Overlaps(in Capsule o) => Geo.SegmentDistance(A, B, o.A, o.B) <= R + o.R;
}

public static class Geo
{
    static float Cross(Vector2 a, Vector2 b) => a.X * b.Y - a.Y * b.X;

    public static float PointSegment(Vector2 p, Vector2 a, Vector2 b)
    {
        var ab = b - a;
        float l = ab.LengthSquared();
        float t = l < 1e-9f ? 0 : Math.Clamp(Vector2.Dot(p - a, ab) / l, 0, 1);
        return Vector2.Distance(p, a + ab * t);
    }

    public static float SegmentDistance(Vector2 a, Vector2 b, Vector2 c, Vector2 d)
    {
        float d1 = Cross(b - a, c - a), d2 = Cross(b - a, d - a), d3 = Cross(d - c, a - c), d4 = Cross(d - c, b - c);
        if (d1 * d2 < 0 && d3 * d4 < 0) return 0;
        return Math.Min(Math.Min(PointSegment(a, c, d), PointSegment(b, c, d)), Math.Min(PointSegment(c, a, b), PointSegment(d, a, b)));
    }

    public static float Toward(float v, float target, float step) => v < target ? Math.Min(v + step, target) : Math.Max(v - step, target);
}
