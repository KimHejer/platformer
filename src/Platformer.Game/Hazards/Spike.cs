using Microsoft.Xna.Framework;
using Platformer.Game.Physics;

namespace Platformer.Game.Hazards;

/// <summary>Defines a triangular lethal hazard.</summary>
public class Spike
{
    /// <summary>Gets the triangle used for hazard collision.</summary>
    public Triangle Shape { get; }

    /// <summary>Initializes a new <see cref="Spike"/> instance.</summary>
    public Spike(Vector2 a, Vector2 b, Vector2 c)
    {
        Shape = new Triangle(a, b, c);
    }

    /// <summary>Tests whether the supplied target overlaps the hazard.</summary>
    public bool Touches(Rectangle playerHitbox)
    {
        return TriangleCollision.Intersects(Shape, playerHitbox);
    }
}