using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Platformer.Game.Combat.Projectiles;

namespace Platformer.Game.Combat.Weapons;

/// <summary>Casts rainbow spheres on a cooldown without consuming ammunition.</summary>
internal sealed class FlagWand(Texture2D orbSprite) : Weapon(fireRate: 1f, damage: 50)
{
    protected override Projectile CreateProjectile(Vector2 origin, Vector2 direction) =>
        new RainbowOrb(origin, direction * 480f, Damage, orbSprite);
}
