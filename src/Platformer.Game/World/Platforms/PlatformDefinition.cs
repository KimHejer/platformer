using Microsoft.Xna.Framework;

namespace Platformer.Game.World.Platforms;

/// <summary>Defines reusable platform dimensions, collision, and visuals.</summary>
/// <param name="Id">The catalog identifier.</param>
/// <param name="Size">The visual size in pixels.</param>
/// <param name="CollisionBounds">The collision rectangle relative to the platform origin.</param>
/// <param name="Visual">The source of the platform artwork.</param>
public sealed record PlatformDefinition(
    string Id,
    Point Size,
    Rectangle CollisionBounds,
    PlatformVisual Visual
);
