using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Platformer.Game.Combat.Projectiles;

/// <summary>A rainbow sphere that bursts on contact with terrain or an enemy.</summary>
internal sealed class RainbowOrb(Vector2 center, Vector2 velocity, int damage, Texture2D sprite)
    : Projectile(center - new Vector2(12f), velocity, 24, 24, damage)
{
    public override void Draw(SpriteBatch spriteBatch, Texture2D pixel) =>
        spriteBatch.Draw(sprite, Hitbox, Color.White);
}
