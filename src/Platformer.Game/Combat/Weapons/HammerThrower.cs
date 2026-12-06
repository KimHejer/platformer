using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Platformer.Game.Combat.Projectiles;

namespace Platformer.Game.Combat.Weapons;

/// <summary>Throws a reusable supply of hammers on an arcing trajectory.</summary>
internal sealed class HammerThrower(Texture2D hammerSprite) : Weapon(fireRate: 1f / 0.75f, damage: 45)
{
    protected override Projectile CreateProjectile(Vector2 origin, Vector2 direction) =>
        new ThrownHammer(origin, new Vector2(direction.X * 1200f, -290f), Damage, hammerSprite);
}
