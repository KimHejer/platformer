using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Platformer.Game.Combat.Projectiles;

namespace Platformer.Game.Combat.Weapons;

/// <summary>Fires automatically or in bursts from a magazine that reloads after idle time.</summary>
public class Rifle : Weapon
{
    private const float BulletSpeed = 800f;
    private readonly IdleReload _reload = new();
    private readonly Texture2D? _bulletSprite;

    /// <summary>The number of rounds in a full magazine.</summary>
    public const int MagazineCapacity = 6;
    internal const int ShotsPerBurst = 3;

    /// <summary>Gets the rounds that can still be fired before reloading.</summary>
    public int RoundsRemaining { get; private set; } = MagazineCapacity;

    /// <summary>Gets whether holding the trigger fires repeated shots at the automatic fire rate.</summary>
    public bool IsAutomatic { get; private set; } = true;

    /// <summary>Switches between automatic and three-shot burst fire.</summary>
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
        if (bullet is not null)
        {
            RoundsRemaining--;
            _reload.UsedAmmo(isEmpty: RoundsRemaining == 0);
        }

        return bullet;
    }

    /// <inheritdoc/>
    public override void Update(GameTime gameTime)
    {
        base.Update(gameTime);
        if (_reload.Update(gameTime.ElapsedGameTime))
            RoundsRemaining = MagazineCapacity;
    }

    /// <inheritdoc/>
    public override void Reset()
    {
        base.Reset();
        RoundsRemaining = MagazineCapacity;
        _reload.Reset();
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
