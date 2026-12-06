using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Platformer.Game.Entities.Enemies;

namespace Platformer.Game.Combat.Projectiles;

/// <summary>Transfers damage left over from a lethal hit to the next target.</summary>
internal sealed class Arrow(Vector2 origin, Vector2 velocity, int damage, Texture2D sprite)
    : Projectile(origin - new Vector2(velocity.X < 0f ? 24 : 0, 4), velocity, 24, 8, damage)
{
    internal void Hit(Enemy enemy)
    {
        int healthBeforeHit = enemy.Health.Current;
        enemy.TakeDamage(Damage);
        if (enemy.IsDead && Damage > healthBeforeHit)
            Damage -= healthBeforeHit;
        else
            OnCollision();
    }

    public override void Draw(SpriteBatch spriteBatch, Texture2D pixel)
    {
        SpriteEffects facing = Velocity.X < 0f ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
        spriteBatch.Draw(sprite, Hitbox, null, Color.White, 0f, Vector2.Zero, facing, 0f);
    }
}
