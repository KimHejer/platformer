using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Platformer.Game.Combat.Projectiles;

/// <summary>Represents a rifle round.</summary>
public class Bullet : Projectile
{
    /// <summary>Initializes a new <see cref="Bullet"/> instance.</summary>
    public Bullet(Vector2 position, Vector2 velocity, int damage)
        : base(position, velocity, 12, 4, damage)
    {
        
    }

    /// <inheritdoc/>
    public override void Draw(
        SpriteBatch spriteBatch,
        Texture2D pixel
    )
    {
        spriteBatch.Draw(
            pixel,
            Hitbox,
            Color.Yellow
        );
    }
}