using Microsoft.Xna.Framework;

namespace Platformer.Game.Physics;

/// <summary>Tests triangular hazards against rectangular hitboxes.</summary>
public static class TriangleCollision
{
    /// <summary>Tests whether the triangle and rectangle overlap.</summary>
    public static bool Intersects(Triangle triangle, Rectangle rect)
    {
        Vector2 minimum = Vector2.Min(triangle.A, Vector2.Min(triangle.B, triangle.C));
        Vector2 maximum = Vector2.Max(triangle.A, Vector2.Max(triangle.B, triangle.C));
        if (maximum.X <= rect.Left || rect.Right < minimum.X ||
            maximum.Y <= rect.Top || rect.Bottom < minimum.Y)
            return false;

        return OverlapsEdgeAxis(triangle, rect, triangle.B - triangle.A) &&
            OverlapsEdgeAxis(triangle, rect, triangle.C - triangle.B) &&
            OverlapsEdgeAxis(triangle, rect, triangle.A - triangle.C);
    }

    private static bool OverlapsEdgeAxis(Triangle triangle, Rectangle rect, Vector2 edge)
    {
        Vector2 axis = new(-edge.Y, edge.X);
        float a = Vector2.Dot(triangle.A, axis);
        float b = Vector2.Dot(triangle.B, axis);
        float c = Vector2.Dot(triangle.C, axis);

        // The signs of the axis select which rectangle corners give the extreme projections.
        Vector2 near = new(axis.X >= 0 ? rect.Left : rect.Right, axis.Y >= 0 ? rect.Top : rect.Bottom);
        Vector2 far = new(axis.X >= 0 ? rect.Right : rect.Left, axis.Y >= 0 ? rect.Bottom : rect.Top);
        return MathF.Max(a, MathF.Max(b, c)) > Vector2.Dot(near, axis) &&
            Vector2.Dot(far, axis) >= MathF.Min(a, MathF.Min(b, c));
    }
}
