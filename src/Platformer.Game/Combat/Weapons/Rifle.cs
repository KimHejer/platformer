using Microsoft.Xna.Framework;
using Platformer.Game.Combat.Projectiles;

namespace Platformer.Game.Combat.Weapons;

public class Rifle : Weapon
{
    private const float BulletSpeed = 800f;
    private const int MaxActiveBullets = 5;
    private readonly List<Projectile> _bullets = new(MaxActiveBullets);

    public Rifle() : base(
        fireRate: 8f,
        damage: 20
    ) 
    {

    }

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

    protected override Projectile CreateProjectile(
        Vector2 origin,
        Vector2 direction
    )
    {
        return new Bullet(
            origin,
            direction * BulletSpeed,
            Damage
        );
    }
}
