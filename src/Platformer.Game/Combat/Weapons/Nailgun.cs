using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Platformer.Game.Combat.Projectiles;

namespace Platformer.Game.Combat.Weapons;

/// <summary>Fires single nails rapidly from a reloadable strip.</summary>
internal sealed class Nailgun(Texture2D nailSprite) : Weapon(fireRate: 10f, damage: 12)
{
    internal const int Capacity = 8;
    private readonly IdleReload _reload = new();

    internal int NailsRemaining { get; private set; } = Capacity;

    public override Projectile? TryFire(Vector2 origin, Vector2 direction)
    {
        if (NailsRemaining == 0)
            return null;

        Projectile? nail = base.TryFire(origin, direction);
        if (nail is not null)
            _reload.UsedAmmo(isEmpty: --NailsRemaining == 0);
        return nail;
    }

    public override void Update(GameTime gameTime)
    {
        base.Update(gameTime);
        if (_reload.Update(gameTime.ElapsedGameTime))
            NailsRemaining = Capacity;
    }

    public override void Reset()
    {
        base.Reset();
        _reload.Reset();
        NailsRemaining = Capacity;
    }

    protected override Projectile CreateProjectile(Vector2 origin, Vector2 direction) =>
        new Bullet(origin, direction * 860f, Damage, nailSprite);
}
