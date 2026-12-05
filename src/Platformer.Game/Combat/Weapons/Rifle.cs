using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Platformer.Game.Combat.Projectiles;

namespace Platformer.Game.Combat.Weapons;

/// <summary>Fires from a magazine that reloads automatically when empty.</summary>
public class Rifle : Weapon
{
    private const float BulletSpeed = 800f;
    private static readonly TimeSpan ReloadDuration = TimeSpan.FromSeconds(1.5);
    private TimeSpan _reloadRemaining;
    private readonly Texture2D? _bulletSprite;

    /// <summary>The number of rounds in a full magazine.</summary>
    public const int MagazineCapacity = 5;

    /// <summary>Gets the rounds that can still be fired before reloading.</summary>
    public int RoundsRemaining { get; private set; } = MagazineCapacity;

    /// <summary>Gets whether holding the trigger fires repeated shots at the automatic fire rate.</summary>
    public bool IsAutomatic { get; private set; } = true;

    /// <summary>Switches between automatic and semi-automatic fire.</summary>
    public void ToggleFireMode() => IsAutomatic = !IsAutomatic;

    /// <summary>Initializes a new <see cref="Rifle"/> instance.</summary>
    /// <param name="bulletSprite">The optional sprite used by this rifle's bullets.</param>
    public Rifle(Texture2D? bulletSprite = null) : base(
        fireRate: 8f,
        damage: 20
    ) 
    {
        _bulletSprite = bulletSprite;
    }

    /// <inheritdoc/>
    public override Projectile? TryFire(Vector2 origin, Vector2 direction)
    {
        if (RoundsRemaining == 0)
            return null;

        Projectile? bullet = Fire(origin, direction, enforceCooldown: IsAutomatic);
        if (bullet is not null && --RoundsRemaining == 0)
            _reloadRemaining = ReloadDuration;

        return bullet;
    }

    /// <inheritdoc/>
    public override void Update(GameTime gameTime)
    {
        base.Update(gameTime);
        if (RoundsRemaining != 0)
            return;

        _reloadRemaining -= gameTime.ElapsedGameTime;
        if (_reloadRemaining <= TimeSpan.Zero)
            RoundsRemaining = MagazineCapacity;
    }

    /// <inheritdoc/>
    public override void Reset()
    {
        base.Reset();
        RoundsRemaining = MagazineCapacity;
        _reloadRemaining = TimeSpan.Zero;
    }

    /// <inheritdoc/>
    protected override Projectile CreateProjectile(
        Vector2 origin,
        Vector2 direction
    )
    {
        return new Bullet(
            origin,
            direction * BulletSpeed,
            Damage,
            _bulletSprite
        );
    }
}
