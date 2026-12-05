using Microsoft.Xna.Framework;

namespace Platformer.Game.World.Platforms.Movement;

/// <summary>Defines a movement strategy for a floating platform.</summary>
public interface IPlatformMovement
{
    /// <summary>Advances the object by one simulation step.</summary>
    Vector2 Update(Vector2 currentPosition, GameTime gameTime);

    /// <summary>Restores the initial state.</summary>
    void Reset();
}