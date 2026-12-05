using Microsoft.Xna.Framework;

namespace Platformer.Game.World;

/// <summary>Defines an axis-aligned solid platform.</summary>
public class SolidPlatform : IPlatform
{
    /// <summary>Gets the rectangle used for collision or activation.</summary>
    public Rectangle Bounds { get; }
    /// <summary>Gets whether the platform only supports actors from above.</summary>
    public bool IsOneWay => false;

    /// <summary>Initializes a new <see cref="SolidPlatform"/> instance.</summary>
    public SolidPlatform(int x, int y, int width, int height)
    {
        Bounds = new Rectangle(x, y, width, height);
    }
}