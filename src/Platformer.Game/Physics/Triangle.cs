using Microsoft.Xna.Framework;

namespace Platformer.Game.Physics;

/// <summary>Represents three vertices in world space.</summary>
/// <param name="A">The first vertex.</param>
/// <param name="B">The second vertex.</param>
/// <param name="C">The third vertex.</param>
public readonly record struct Triangle( Vector2 A, Vector2 B, Vector2 C);
