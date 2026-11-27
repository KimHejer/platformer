using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Platformer.Game.Combat.Projectiles;

public sealed class Wave : Projectile
{
    private const int Span = 48;
    private const int Thickness = 12;
    private float _remainingLifetime;
    private int _peakOverlap;

    public Wave(Vector2 center, Vector2 velocity, int damage, float lifetime = 3f)
        : this(center, velocity, damage, lifetime, MathF.Abs(velocity.X) >= MathF.Abs(velocity.Y))
    {
    }

    private Wave(Vector2 center, Vector2 velocity, int damage, float lifetime, bool travelsMostlyHorizontally)
        : base(center, velocity, travelsMostlyHorizontally ? Thickness : Span,
            travelsMostlyHorizontally ? Span : Thickness, damage)
    {
        Position -= new Vector2(Width, Height) / 2f;
        _remainingLifetime = lifetime;
    }

    public override void Update(GameTime gameTime)
    {
        base.Update(gameTime);
        _remainingLifetime -= (float)gameTime.ElapsedGameTime.TotalSeconds;
        if (_remainingLifetime <= 0f)
            OnCollision();
    }

    public int ResolveHit(Rectangle target, bool blocked)
    {
        Rectangle overlap = blocked ? Rectangle.Empty : Rectangle.Intersect(Hitbox, target);
        int overlapArea = overlap.Width * overlap.Height;
        _peakOverlap = Math.Max(_peakOverlap, overlapArea);

        // Let the wave pass through the target to measure its deepest overlap.
        if (_peakOverlap == 0 || (overlapArea > 0 && IsActive && _peakOverlap < Width * Height))
            return 0;

        OnCollision();
        return (int)MathF.Ceiling(Damage * (_peakOverlap / (float)(Width * Height)));
    }

    public override void Draw(SpriteBatch spriteBatch, Texture2D pixel)
    {
        spriteBatch.Draw(pixel, Hitbox, Color.HotPink);
        Rectangle core = Hitbox;
        core.Inflate(Width == Thickness ? -4 : -2, Height == Thickness ? -4 : -2);
        spriteBatch.Draw(pixel, core, Color.LightPink);
    }
}
