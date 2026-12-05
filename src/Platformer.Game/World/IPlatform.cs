using Microsoft.Xna.Framework;

namespace Platformer.Game.World;

/// <summary>Exposes the collision bounds and support behavior of a platform.</summary>
public interface IPlatform
{
    /// <summary>Gets the rectangle used for collision or activation.</summary>
    Rectangle Bounds { get; }
    /// <summary>Gets whether the platform only supports actors from above.</summary>
    bool IsOneWay { get; }
}