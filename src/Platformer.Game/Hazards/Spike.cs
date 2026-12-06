using Microsoft.Xna.Framework;
using Platformer.Game.Physics;

namespace Platformer.Game.Hazards;

/// <summary>Defines a triangular lethal hazard.</summary>
public class Spike
{
    /// <summary>Gets the triangle used for hazard collision.</summary>
    public Triangle Shape { get; }
    internal Rectangle Bounds { get; }

    /// <summary>Initializes a new <see cref="Spike"/> instance.</summary>
    public Spike(Vector2 a, Vector2 b, Vector2 c)
    {
        Shape = new Triangle(a, b, c);
        Vector2 min = Vector2.Min(a, Vector2.Min(b, c));
        Vector2 max = Vector2.Max(a, Vector2.Max(b, c));
        int left = (int)MathF.Floor(min.X);
        int top = (int)MathF.Floor(min.Y);
        Bounds = new Rectangle(left, top, (int)MathF.Ceiling(max.X) - left + 1,
            (int)MathF.Ceiling(max.Y) - top + 1);
    }

    /// <summary>Tests whether the supplied target overlaps the hazard.</summary>
    public bool Touches(Rectangle playerHitbox)
    {
        return MayTouch(playerHitbox) && TriangleCollision.Intersects(Shape, playerHitbox);
    }

    // Keep contacts at the minimum edge for the triangle's exact overlap test.
    internal bool MayTouch(Rectangle bounds) =>
        bounds.Right >= Bounds.Left && bounds.Left < Bounds.Right &&
        bounds.Bottom >= Bounds.Top && bounds.Top < Bounds.Bottom;
}
