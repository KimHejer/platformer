using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Platformer.Game.Combat.Projectiles;

/// <summary>A segment of spray that travels horizontally at the height of its nozzle.</summary>
internal sealed class WaterStream : Projectile
{
    private const float Speed = 900f;
    private const int StreamHeight = 6;
    internal bool IsNew { get; set; } = true;

    internal WaterStream(Vector2 nozzle, bool facingRight, float emissionSeconds, int damage)
        : this(nozzle, facingRight, (int)MathF.Ceiling(Speed * emissionSeconds) + 1, damage)
    {
    }

    private WaterStream(Vector2 nozzle, bool facingRight, int length, int damage)
        : base(nozzle - new Vector2(facingRight ? 0 : length, StreamHeight / 2f),
            new Vector2(facingRight ? Speed : -Speed, 0), length, StreamHeight, damage)
    {
    }

    public override void Draw(SpriteBatch spriteBatch, Texture2D pixel)
    {
        Rectangle bounds = Hitbox;
        spriteBatch.Draw(pixel, bounds, new Color(23, 124, 227));
        spriteBatch.Draw(pixel, new Rectangle(bounds.X, bounds.Y + 2, bounds.Width, 2), new Color(131, 230, 255));
    }
}
