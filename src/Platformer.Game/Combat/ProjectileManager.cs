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
    private readonly List<IPlatform> _wavePlatforms = new();
    private readonly List<Spike> _waveSpikes = new();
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

            if (projectile is WaterStream or RainbowOrb)
            {
                UpdateHorizontalProjectile(projectile, gameTime, platforms, spikes, enemies, levelBounds);
                continue;
            }

            if (projectile is Arrow or ShotgunShell or ShotgunPellet or ThrownHammer)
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

    private void UpdateHorizontalProjectile(Projectile projectile, GameTime gameTime, IReadOnlyList<IPlatform> platforms,
        IReadOnlyList<Spike> spikes, IReadOnlyList<Enemy> enemies, Rectangle levelBounds)
    {
        Rectangle start = projectile.Hitbox;
        // Check the nozzle on the emission frame before the segment starts moving.
        if (projectile is WaterStream { IsNew: true } water)
            water.IsNew = false;
        else
            projectile.Update(gameTime);

        Rectangle end = projectile.Hitbox;
        Rectangle sweep = Rectangle.Union(start, end);
        bool right = projectile.Velocity.X > 0f;
        int blockedAt = int.MaxValue;
        for (int i = 0; i < platforms.Count; i++)
        {
            IPlatform platform = platforms[i];
            Rectangle bounds = platform.Bounds;
            if (!platform.IsOneWay && sweep.Intersects(bounds))
                blockedAt = Math.Min(blockedAt, ImpactDistance(bounds));
        }

        for (int i = 0; i < spikes.Count && blockedAt != 0; i++)
        {
            Spike spike = spikes[i];
            if (!sweep.Intersects(spike.Bounds) || !spike.Touches(sweep))
                continue;

            // Find the first contact with the triangle only after its bounds pass the broad check.
            int low = 0;
            int high = Math.Min(sweep.Width - start.Width, blockedAt);
            while (low < high)
            {
                int mid = (low + high) / 2;
                Rectangle partial = new(right ? start.X : start.X - mid, start.Y, start.Width + mid, start.Height);
                if (spike.Touches(partial))
                    high = mid;
                else
                    low = mid + 1;
            }
            blockedAt = Math.Min(blockedAt, low);
        }

        Enemy? target = null;
        int nearest = blockedAt;
        for (int i = 0; i < enemies.Count && nearest != 0; i++)
        {
            Enemy enemy = enemies[i];
            Rectangle bounds = enemy.Hitbox;
            if (enemy.IsDead || !sweep.Intersects(bounds))
                continue;

            int distance = ImpactDistance(bounds);
            if (distance < nearest)
            {
                nearest = distance;
                target = enemy;
            }
        }

        if (target is not null && projectile.Damage > 0)
        {
            target.TakeDamage(projectile.Damage);
            EnemyHit?.Invoke();
        }
        if (target is not null || blockedAt != int.MaxValue || !levelBounds.Intersects(end))
            projectile.OnCollision();

        int ImpactDistance(Rectangle bounds) =>
            Math.Max(0, right ? bounds.Left - start.Right + 1 : start.Left - bounds.Right + 1);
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
                    if (projectile.Damage > 0)
                        target.TakeDamage(projectile.Damage);
                    projectile.OnCollision();
                }
                if (projectile.Damage > 0 || projectile is Arrow)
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

    private void UpdateWave(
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

        Vector2 end = wave.Position + wave.Velocity * (float)gameTime.ElapsedGameTime.TotalSeconds;
        Rectangle sweep = Rectangle.Union(wave.Hitbox, new Rectangle((int)end.X, (int)end.Y, wave.Width, wave.Height));
        // Leave room for rounding across repeated substeps.
        sweep.Inflate(1, 1);
        for (int i = 0; i < platforms.Count; i++)
        {
            IPlatform platform = platforms[i];
            if (!platform.IsOneWay && sweep.Intersects(platform.Bounds))
                _wavePlatforms.Add(platform);
        }
        for (int i = 0; i < spikes.Count; i++)
        {
            Spike spike = spikes[i];
            if (spike.MayTouch(sweep))
                _waveSpikes.Add(spike);
        }

        for (int step = 0; step < steps && wave.IsActive; step++)
        {
            wave.Update(stepTime);
            bool blocked = TouchesTerrain(wave.Hitbox, _wavePlatforms, _waveSpikes, wave);
            int damage = wave.ResolveHit(player.Hitbox, blocked);
            if (damage > 0)
                player.TakeDamage(damage);

            if (blocked)
                wave.OnCollision();
        }

        _wavePlatforms.Clear();
        _waveSpikes.Clear();
    }

    private static bool TouchesTerrain(
        Rectangle hitbox,
        IReadOnlyList<IPlatform> platforms,
        IReadOnlyList<Spike> spikes,
        Wave? wave = null
    )
    {
        for (int i = 0; i < platforms.Count; i++)
        {
            IPlatform platform = platforms[i];
            if (!platform.IsOneWay && (wave?.Touches(platform.Bounds) ?? hitbox.Intersects(platform.Bounds)))
                return true;
        }

        for (int i = 0; i < spikes.Count; i++)
        {
            Spike spike = spikes[i];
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
