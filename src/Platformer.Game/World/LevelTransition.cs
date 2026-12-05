using Microsoft.Xna.Framework;

namespace Platformer.Game.World.Transitions;

/// <summary>Defines a player trigger that loads another level or exits the game.</summary>
public class LevelTransition
{
    /// <summary>Gets the rectangle used for collision or activation.</summary>
    public Rectangle Bounds { get; }
    /// <summary>Gets the destination level filename, or null for an exit.</summary>
    public string? TargetLevel { get; }

    /// <summary>Initializes a new <see cref="LevelTransition"/> instance.</summary>
    public LevelTransition(Rectangle bounds, string? targetLevel)
    {
        Bounds = bounds;
        TargetLevel = targetLevel;
    }

    /// <summary>Tests whether the player overlaps the transition trigger.</summary>
    public bool IsTriggered(Rectangle playerHitbox)
    {
        return Bounds.Intersects(playerHitbox);
    }
}
