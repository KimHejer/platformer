using Microsoft.Xna.Framework;

namespace Platformer.Game.World.Platforms.Movement;

/// <summary>Moves a platform at constant velocity.</summary>
public sealed class LinearMovement : IPlatformMovement
{
    /// <summary>Gets the velocity in world pixels per second.</summary>
    public Vector2 Velocity { get; set; }

    /// <summary>Initializes a new <see cref="LinearMovement"/> instance.</summary>
    public LinearMovement(Vector2 velocity)
    {
        Velocity = velocity;
    }

    /// <summary>Advances the object by one simulation step.</summary>
    public Vector2 Update(
        Vector2 currentPosition,
        GameTime gameTime)
    {
        float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;

        return currentPosition + Velocity * dt;
    }

    /// <summary>Restores the initial state.</summary>
    public void Reset()
    {
    }
}