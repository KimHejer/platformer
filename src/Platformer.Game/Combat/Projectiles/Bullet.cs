using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Platformer.Game.Combat.Projectiles;

/// <summary>Represents a rifle round.</summary>
public class Bullet : Projectile
{
    private const int RoundWidth = 12;
    private const int RoundHeight = 4;
    private readonly Texture2D? _sprite;

    // Shots queued in one update can leave the muzzle at different points in that update.
    internal float FirstStepFraction { get; set; } = 1f;

    /// <summary>Initializes a new <see cref="Bullet"/> instance.</summary>
    /// <param name="position">The world position of the muzzle.</param>
    /// <param name="velocity">The flight velocity in world pixels per second.</param>
    /// <param name="damage">The damage applied on impact.</param>
    /// <param name="sprite">The optional right-facing bullet sprite.</param>
    public Bullet(Vector2 position, Vector2 velocity, int damage, Texture2D? sprite = null)
        : base(position - new Vector2(velocity.X < 0f ? RoundWidth : 0f, RoundHeight / 2f),
            velocity, RoundWidth, RoundHeight, damage)
    {
        _sprite = sprite;
    }

    /// <inheritdoc/>
    public override void Update(GameTime gameTime)
    {
        Position += Velocity * ((float)gameTime.ElapsedGameTime.TotalSeconds * FirstStepFraction);
        FirstStepFraction = 1f;
    }

    /// <inheritdoc/>
    public override void Draw(
        SpriteBatch spriteBatch,
        Texture2D pixel
    )
    {
        if (_sprite is null)
        {
            spriteBatch.Draw(pixel, Hitbox, Color.Yellow);
            return;
        }

        SpriteEffects facing = Velocity.X < 0f ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
        spriteBatch.Draw(_sprite, Hitbox, null, Color.White, 0f, Vector2.Zero, facing, 0f);
    }
}
