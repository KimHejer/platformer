using Microsoft.Xna.Framework;
using Platformer.Game.Combat.Projectiles;

namespace Platformer.Game.Combat.Weapons;

/// <summary>Fires two shells before reloading, with two distances for the pellet spread.</summary>
internal sealed class DoubleBarrel() : Weapon(fireRate: 4f, damage: 8)
{
    internal const int Capacity = 2;
    private static readonly TimeSpan ReloadTime = TimeSpan.FromSeconds(1.5);
    private TimeSpan _reloadRemaining;

    internal int ShellsRemaining { get; private set; } = Capacity;
    internal bool IsSlug { get; private set; }

    internal void ToggleFireMode() => IsSlug = !IsSlug;

    public override Projectile? TryFire(Vector2 origin, Vector2 direction)
    {
        if (ShellsRemaining == 0)
            return null;

        Projectile? shell = base.TryFire(origin, direction);
        if (shell is not null && --ShellsRemaining == 0)
            _reloadRemaining = ReloadTime;

        return shell;
    }

    public override void Update(GameTime gameTime)
    {
        base.Update(gameTime);
        if (ShellsRemaining > 0)
            return;

        _reloadRemaining -= gameTime.ElapsedGameTime;
        if (_reloadRemaining <= TimeSpan.Zero)
            ShellsRemaining = Capacity;
    }

    public override void Reset()
    {
        base.Reset();
        ShellsRemaining = Capacity;
        _reloadRemaining = TimeSpan.Zero;
    }

    protected override Projectile CreateProjectile(Vector2 origin, Vector2 direction) =>
        new ShotgunShell(origin, direction, Damage, IsSlug);
}
