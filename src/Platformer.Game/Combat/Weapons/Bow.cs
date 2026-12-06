using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Platformer.Game.Combat.Projectiles;

namespace Platformer.Game.Combat.Weapons;

/// <summary>Fires piercing arrows in either Fast or Hard Hit mode.</summary>
internal sealed class Bow(Texture2D sprite) : Weapon(fireRate: 1.6f, damage: 40)
{
    private bool _hardHit;

    public override float FireRate => _hardHit ? 1f : base.FireRate;
    public override int Damage => _hardHit ? 60 : base.Damage;

    internal void ToggleFireMode() => _hardHit = !_hardHit;

    protected override Projectile CreateProjectile(Vector2 origin, Vector2 direction) =>
        new Arrow(origin, direction * 650f, Damage, sprite);
}
