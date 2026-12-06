using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Platformer.Game.Combat.Projectiles;

/// <summary>Deals damage on contact before expiring at the end of its spread range.</summary>
internal sealed class ShotgunPellet(Vector2 center, Vector2 velocity, Color color, float lifetimeSeconds)
    : Projectile(center - new Vector2(2), velocity, 4, 4, damage: 10)
{
    private float _remainingSeconds = lifetimeSeconds;

    public override void Update(GameTime gameTime)
    {
        base.Update(gameTime);
        _remainingSeconds -= (float)gameTime.ElapsedGameTime.TotalSeconds;
        if (_remainingSeconds <= 0f)
            OnCollision();
    }

    public override void Draw(SpriteBatch spriteBatch, Texture2D pixel) =>
        spriteBatch.Draw(pixel, Hitbox, color);
}
