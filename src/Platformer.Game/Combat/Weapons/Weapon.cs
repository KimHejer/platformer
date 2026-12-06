using System;
using Microsoft.Xna.Framework;
using Platformer.Game.Combat.Projectiles;

namespace Platformer.Game.Combat.Weapons;

/// <summary>Defines projectile creation and fire-rate limiting.</summary>
public abstract class Weapon
{
    /// <summary>Gets the maximum number of shots per second.</summary>
    public virtual float FireRate { get; }
    /// <summary>Gets the damage applied to a target.</summary>
    public virtual int Damage { get; }

    private float _cooldown;
    internal bool IsReady => _cooldown <= 0f;

    /// <summary>Initializes a new <see cref="Weapon"/> instance.</summary>
    protected Weapon(float fireRate, int damage)
    {
        if (fireRate <= 0f)
            throw new ArgumentOutOfRangeException(nameof(fireRate));

        FireRate = fireRate;
        Damage = damage;
    }

    /// <summary>Advances the object by one simulation step.</summary>
    public virtual void Update(GameTime gameTime)
    {
        float deltaTime = (float)gameTime.ElapsedGameTime.TotalSeconds;

        _cooldown = MathF.Max(0f, _cooldown - deltaTime);
    }

    /// <summary>Restores the initial state.</summary>
    public virtual void Reset()
    {
        _cooldown = 0f;
    }

    /// <summary>Returns a new projectile when firing is allowed.</summary>
    public virtual Projectile? TryFire(Vector2 origin, Vector2 direction)
        => Fire(origin, direction, enforceCooldown: true);

    /// <summary>Creates a shot and records its cooldown, optionally requiring the previous cooldown to finish.</summary>
    protected Projectile? Fire(Vector2 origin, Vector2 direction, bool enforceCooldown)
    {
        if (enforceCooldown && _cooldown > 0f)
            return null;
        
        if (direction == Vector2.Zero)
            return null;
        
        _cooldown = 1f / FireRate;

        return CreateProjectile(origin, Vector2.Normalize(direction));
    }

    /// <summary>Constructs the projectile used by this weapon.</summary>
    protected abstract Projectile CreateProjectile(
        Vector2 origin,
        Vector2 direction
    );
}
