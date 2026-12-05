using Microsoft.Xna.Framework;

namespace Platformer.Game.World;

/// <summary>Defines a one-way platform that supports actors from above.</summary>
public class SoftPlatform : IPlatform
{
    /// <summary>Gets the rectangle used for collision or activation.</summary>
    public Rectangle Bounds { get; protected set; }
    /// <summary>Gets whether the platform only supports actors from above.</summary>
    public bool IsOneWay => true;

    /// <summary>Initializes a new <see cref="SoftPlatform"/> instance.</summary>
    public SoftPlatform(int x, int y, int width, int height)
    {
        Bounds = new Rectangle(x, y, width, height);
    }
}