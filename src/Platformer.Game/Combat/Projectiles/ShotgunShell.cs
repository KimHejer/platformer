using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Platformer.Game.Combat.Projectiles;

/// <summary>Travels as a single shell before breaking into a fan of pellets.</summary>
internal sealed class ShotgunShell(Vector2 origin, Vector2 direction, int damage, bool slug)
    : Projectile(origin - new Vector2(4, 3), direction * 760f, 8, 6, damage)
{
    private const float BuckshotSplitDistance = 120f;
    private const float SlugSplitDistance = 360f;
    private const float BuckshotPelletLifetime = 1.25f;
    private const float SlugPelletLifetime = 1.5f;
    private readonly Color _color = slug ? Color.LightGreen : Color.Salmon;

    internal bool ReadyToSplit => Vector2.DistanceSquared(Position + new Vector2(4, 3), origin) >=
        MathF.Pow(slug ? SlugSplitDistance : BuckshotSplitDistance, 2);

    internal IEnumerable<Projectile> Split()
    {
        OnCollision();
        Vector2 center = Position + new Vector2(4, 3);
        for (int index = -2; index <= 2; index++)
        {
            float angle = MathHelper.ToRadians(index * 6f);
            Vector2 travel = Vector2.TransformNormal(direction, Matrix.CreateRotationZ(angle));
            yield return new ShotgunPellet(center, travel * 680f, _color,
                slug ? SlugPelletLifetime : BuckshotPelletLifetime);
        }
    }

    public override void Draw(SpriteBatch spriteBatch, Texture2D pixel) =>
        spriteBatch.Draw(pixel, Hitbox, _color);
}
