using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Platformer.Game.Combat.Projectiles;

namespace Platformer.Game.Combat.Weapons;

/// <summary>Fires bullets with a cooldown and a cap on active rounds.</summary>
public class Rifle : Weapon
{
    private const float BulletSpeed = 800f;
    private const int MaxActiveBullets = 5;
    private readonly List<Projectile> _bullets = new(MaxActiveBullets);
    private readonly Texture2D? _bulletSprite;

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
        _bullets.RemoveAll(bullet => !bullet.IsActive);
        if (_bullets.Count >= MaxActiveBullets)
            return null;

        Projectile? bullet = base.TryFire(origin, direction);
        if (bullet != null)
            _bullets.Add(bullet);

        return bullet;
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
