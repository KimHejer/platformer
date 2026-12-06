using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Platformer.Game.Combat.Projectiles;
using Platformer.Game.World;
using Platformer.Game.Hazards;
using Platformer.Game.Entities.Enemies;
using Platformer.Game.Entities;

namespace Platformer.Game.Combat;

/// <summary>Updates projectiles and resolves their interactions with terrain and actors.</summary>
public class ProjectileManager
{
    private readonly List<Projectile> _projectiles = new();
    /// <summary>Occurs when a projectile hits an enemy.</summary>
    public event Action? EnemyHit;

    /// <summary>Registers a projectile for simulation.</summary>
    public void Add(Projectile projectile)
    {
        _projectiles.Add(projectile);
    }

    /// <summary>Advances projectiles and resolves damage and collision for the frame.</summary>
    public void Update(
        GameTime gameTime,
        IReadOnlyList<IPlatform> platforms,
        IReadOnlyList<Spike> spikes,
        IReadOnlyList<Enemy> enemies,
        Player player,
        Rectangle levelBounds
    )
    {
        int projectileCount = _projectiles.Count;
        for (int index = 0; index < projectileCount; index++)
        {
            Projectile projectile = _projectiles[index];
            if (projectile is Wave wave)
            {
                UpdateWave(wave, gameTime, platforms, spikes, player);
                continue;
            }

            if (projectile is Arrow or ShotgunShell or ShotgunPellet)
            {
                UpdateTracedProjectile(projectile, gameTime, platforms, spikes, enemies, levelBounds);
                continue;
            }

            projectile.Update(gameTime);
            if (!levelBounds.Intersects(projectile.Hitbox) ||
                TouchesTerrain(projectile.Hitbox, platforms, spikes))
                projectile.OnCollision();

            if (!projectile.IsActive)
                continue;
            
            foreach (Enemy enemy in enemies)
            {
                if (enemy.IsDead)
                    continue;

                if (projectile.Hitbox.Intersects(enemy.Hitbox)) 
                {
                    enemy.TakeDamage(projectile.Damage);
                    projectile.OnCollision();
                    EnemyHit?.Invoke();
                    break;
                }
            }
        }

        _projectiles.RemoveAll(p => !p.IsActive);
    }

    private void UpdateTracedProjectile(Projectile projectile, GameTime gameTime, IReadOnlyList<IPlatform> platforms,
        IReadOnlyList<Spike> spikes, IReadOnlyList<Enemy> enemies, Rectangle levelBounds)
    {
        float distance = projectile.Velocity.Length() * (float)gameTime.ElapsedGameTime.TotalSeconds;
        int steps = Math.Max(1, (int)MathF.Ceiling(distance / 2f));
        var stepTime = new GameTime(gameTime.TotalGameTime, gameTime.ElapsedGameTime / steps);
        for (int step = 0; step <= steps && projectile.IsActive; step++)
        {
            if (step > 0)
                projectile.Update(stepTime);

            if (!levelBounds.Intersects(projectile.Hitbox) || TouchesTerrain(projectile.Hitbox, platforms, spikes))
            {
                projectile.OnCollision();
                break;
            }

            // Resolve overlapping targets in flight order, regardless of map object order.
            while (projectile.IsActive)
            {
                Enemy? target = null;
                foreach (Enemy enemy in enemies)
                {
                    if (enemy.IsDead || !projectile.Hitbox.Intersects(enemy.Hitbox))
                        continue;

                    if (target is null || (projectile.Velocity.X >= 0f
                            ? enemy.Hitbox.Left < target.Hitbox.Left
                            : enemy.Hitbox.Right > target.Hitbox.Right))
                        target = enemy;
                }

                if (target is null)
                    break;

                if (projectile is Arrow arrow)
                    arrow.Hit(target);
                else
                {
                    target.TakeDamage(projectile.Damage);
                    projectile.OnCollision();
                }
                EnemyHit?.Invoke();
            }

            if (projectile is ShotgunShell { IsActive: true, ReadyToSplit: true } shell)
            {
                var remaining = new GameTime(gameTime.TotalGameTime,
                    gameTime.ElapsedGameTime * ((steps - step) / (double)steps));
                foreach (Projectile pellet in shell.Split())
                {
                    UpdateTracedProjectile(pellet, remaining, platforms, spikes, enemies, levelBounds);
                    if (pellet.IsActive)
                        Add(pellet);
                }
            }
        }
    }

    private static void UpdateWave(
        Wave wave,
        GameTime gameTime,
        IReadOnlyList<IPlatform> platforms,
        IReadOnlyList<Spike> spikes,
        Player player
    )
    {
        // Sample at most one pixel of travel at a time so fast waves cannot skip thin obstacles.
        float distance = wave.Velocity.Length() * (float)gameTime.ElapsedGameTime.TotalSeconds;
        int steps = Math.Max(1, (int)MathF.Ceiling(distance));
        var stepTime = new GameTime(gameTime.TotalGameTime, gameTime.ElapsedGameTime / steps);

        for (int step = 0; step < steps && wave.IsActive; step++)
        {
            wave.Update(stepTime);
            bool blocked = TouchesTerrain(wave.Hitbox, platforms, spikes, wave);
            int damage = wave.ResolveHit(player.Hitbox, blocked);
            if (damage > 0)
                player.TakeDamage(damage);

            if (blocked)
                wave.OnCollision();
        }
    }

    private static bool TouchesTerrain(
        Rectangle hitbox,
        IReadOnlyList<IPlatform> platforms,
        IReadOnlyList<Spike> spikes,
        Wave? wave = null
    )
    {
        foreach (IPlatform platform in platforms)
        {
            if (!platform.IsOneWay && (wave?.Touches(platform.Bounds) ?? hitbox.Intersects(platform.Bounds)))
                return true;
        }

        foreach (Spike spike in spikes)
        {
            if (wave?.Touches(spike) ?? spike.Touches(hitbox))
                return true;
        }

        return false;
    }

    /// <summary>Draws the object using the supplied sprite batch.</summary>
    public void Draw(
        SpriteBatch spriteBatch,
        Texture2D pixel
    )
    {
        foreach (Projectile projectile in _projectiles)
        {
            projectile.Draw(spriteBatch, pixel);
        }
    }

    /// <summary>Deactivates and removes all projectiles.</summary>
    public void Clear()
    {
        foreach (Projectile projectile in _projectiles)
            projectile.OnCollision();

        _projectiles.Clear();
    }
}
