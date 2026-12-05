using Microsoft.Xna.Framework;
using Platformer.Game.Physics;

namespace Platformer.Game.Hazards;

/// <summary>Represents a falling claw hazard spawned by Pinkie.</summary>
public sealed class FallingSpike
{
    /// <summary>Gets the size of the object.</summary>
    public const int Size = 64;
    private const float FallSpeed = 145f;
    private Vector2 _position;

    /// <summary>Initializes a new <see cref="FallingSpike"/> instance.</summary>
    public FallingSpike(Vector2 position)
    {
        _position = position;
    }

    /// <summary>Gets the rectangle used for collision or activation.</summary>
    public Rectangle Bounds => new((int)_position.X, (int)_position.Y, Size, Size);

    /// <summary>Advances the object by one simulation step.</summary>
    public void Update(float elapsedSeconds)
    {
        _position.Y += FallSpeed * elapsedSeconds;
    }

    /// <summary>Tests whether the supplied target overlaps the hazard.</summary>
    public bool Touches(Rectangle hitbox)
    {
        Rectangle bounds = Bounds;
        if (!bounds.Intersects(hitbox))
            return false;

        var shape = new Triangle(
            new Vector2(bounds.Left, bounds.Top),
            new Vector2(bounds.Right, bounds.Top),
            new Vector2(bounds.Center.X, bounds.Bottom));
        return TriangleCollision.Intersects(shape, hitbox);
    }
}
