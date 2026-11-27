
using Microsoft.Xna.Framework;
using Platformer.Game.Combat.Projectiles;
using Platformer.Game.World;

namespace Platformer.Game.Entities.Enemies.Bosses;

public sealed class Pinkie : Enemy
{
    private const float WaveCooldown = 1.5f;
    private const float WaveSpeed = 1200f;
    private const int WaveDamage = 50;

    private readonly FloatingPlatform _platform;
    private float _timeUntilShot = WaveCooldown;

    public Pinkie(
        FloatingPlatform platform,
        int width,
        int height,
        int maxHealth
    ) : base(
        Vector2.Zero,
        width,
        height,
        maxHealth,
        0,
        "Pinkie"
    )
    {
        _platform = platform;
        SyncPosition();
    }

    public override void Update(GameTime gameTime)
    {
        // No gravity or independent movement.
        SyncPosition();
    }

    public Wave? TryFire(GameTime gameTime, Point target)
    {
        if (IsDead)
            return null;

        _timeUntilShot -= (float)gameTime.ElapsedGameTime.TotalSeconds;
        if (_timeUntilShot > 0f)
            return null;

        Rectangle bounds = Hitbox;
        Vector2 origin = new(bounds.Left, bounds.Center.Y);
        Vector2 direction = new Vector2(target.X, target.Y) - origin;
        if (direction == Vector2.Zero)
            return null;

        _timeUntilShot += WaveCooldown;
        return new Wave(origin, Vector2.Normalize(direction) * WaveSpeed, WaveDamage);
    }

    private void SyncPosition()
    {
        Rectangle platformBounds = _platform.Bounds;

        Position = new Vector2(
            platformBounds.Center.X - Width / 2f,
            platformBounds.Top - Height
        );

        Velocity = Vector2.Zero;
    }

    public override void Reset()
    {
        Health.Reset();
        _timeUntilShot = WaveCooldown;
        SyncPosition();
    }
}
