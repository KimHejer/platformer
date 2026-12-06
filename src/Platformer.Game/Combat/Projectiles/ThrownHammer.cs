using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Platformer.Game.Combat.Projectiles;

/// <summary>A tumbling hammer that follows gravity until it strikes something.</summary>
internal sealed class ThrownHammer(Vector2 origin, Vector2 velocity, int damage, Texture2D sprite)
    : Projectile(origin - new Vector2(12f), velocity, 24, 24, damage)
{
    private const float Gravity = 740f;
    private float _rotation;

    public override void Update(GameTime gameTime)
    {
        float elapsed = (float)gameTime.ElapsedGameTime.TotalSeconds;
        Position += Velocity * elapsed + new Vector2(0f, Gravity * elapsed * elapsed * 0.5f);
        Velocity += new Vector2(0f, Gravity * elapsed);
        _rotation += MathF.CopySign(15f, Velocity.X) * elapsed;
    }

    public override void Draw(SpriteBatch spriteBatch, Texture2D pixel)
    {
        Vector2 center = Position + new Vector2(Width, Height) / 2f;
        spriteBatch.Draw(sprite, center, null, Color.White, _rotation, sprite.Bounds.Size.ToVector2() / 2f,
            1f, SpriteEffects.None, 0f);
    }
}
