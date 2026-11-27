using Microsoft.Xna.Framework;
using Platformer.Game.Physics;

namespace Platformer.Game.Hazards;

public sealed class FallingSpike
{
    private const int Size = 32;
    private const float FallSpeed = 145f;
    private Vector2 _position;

    public FallingSpike(Vector2 position)
    {
        _position = position;
    }

    public Rectangle Bounds => new((int)_position.X, (int)_position.Y, Size, Size);

    public void Update(float elapsedSeconds)
    {
        _position.Y += FallSpeed * elapsedSeconds;
    }

    public bool Touches(Rectangle hitbox)
    {
        Rectangle bounds = Bounds;
        if (!bounds.Intersects(hitbox))
            return false;

        var shape = new Triangle(
            new Vector2(bounds.Left, bounds.Top),
            new Vector2(bounds.Right, bounds.Top),
            new Vector2(bounds.Center.X, bounds.Bottom));
        return TriangleCollision.Intersects(shape, hitbox);
    }
}
