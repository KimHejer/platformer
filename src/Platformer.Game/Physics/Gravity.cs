using Microsoft.Xna.Framework;

namespace Platformer.Game.Physics;

/// <summary>Applies the shared downward acceleration.</summary>
public static class Gravity
{
    /// <summary>The downward acceleration in pixels per second squared.</summary>
    public const float Acceleration = 1200f;

    /// <summary>Returns the velocity after applying gravity for the given time step.</summary>
    public static Vector2 Apply(
        Vector2 velocity,
        float deltaTime,
        float multiplier = 1f
    )
    {
        velocity.Y += Acceleration * multiplier * deltaTime;
        return velocity;
    }
}