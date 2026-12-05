using Microsoft.Xna.Framework;

namespace Platformer.Game.Checkpoints;

/// <summary>Defines a circular checkpoint trigger in world coordinates.</summary>
public class CheckpointZone
{
    /// <summary>Gets the center in world space.</summary>
    public Vector2 Center { get; }
    /// <summary>Gets the trigger radius in world pixels.</summary>
    public float Radius { get; }

    /// <summary>Initializes a new <see cref="CheckpointZone"/> instance.</summary>
    public CheckpointZone(Vector2 center, float radius)
    {
        Center = center;
        Radius = radius;
    }

    /// <summary>Tests whether the hitbox overlaps this trigger.</summary>
    public bool Contains(Rectangle hitbox)
    {
        float closestX = MathHelper.Clamp(
            Center.X, hitbox.Left, hitbox.Right
        );

        float closestY = MathHelper.Clamp(
            Center.Y, hitbox.Top, hitbox.Bottom
        );

        Vector2 closesPoint = new(closestX, closestY);

        return Vector2.DistanceSquared(Center, closesPoint) <= Radius * Radius;
    }
}