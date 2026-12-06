using Microsoft.Xna.Framework;
using Platformer.Game.Hazards;

namespace Platformer.Game.Entities.Enemies;

/// <summary>Represents an enemy that stands in place horizontally and falls under gravity.</summary>
public class StationaryEnemy : Enemy
{
    /// <summary>Gets whether the enemy respawns automatically.</summary>
    public bool RespawnAble { get; }
    private const float RespawnDelay = 0.4f;

    private readonly Vector2 _spawnPosition;
    private float _respawnTimer;
    /// <summary>Initializes a new <see cref="StationaryEnemy"/> instance.</summary>
    public StationaryEnemy(
        Vector2 position,
        int width,
        int height,
        int maxHealth,
        int contactDamage,
        string spriteName,
        bool respawnAble
    ) : base(
        position,
        width,
        height,
        maxHealth,
        contactDamage,
        spriteName
    )
    {
        _spawnPosition = position;
        Velocity = Vector2.Zero;
        RespawnAble = respawnAble;
    }

    /// <inheritdoc/>
    public override void Update(GameTime gameTime)
    {
        if (!IsDead)
        {
            base.Update(gameTime);
            return;
        }

        if (!RespawnAble)
            return;

        float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
        _respawnTimer += dt;

        if (_respawnTimer >= RespawnDelay)
        {
            Reset();
        }
    }

    /// <inheritdoc/>
    public override void Reset()
    {
        Position = _spawnPosition;
        Velocity = Vector2.Zero;

        Health.Reset();
        _respawnTimer = 0f;
    }

    /// <summary>Kills the enemy on spike contact or when it leaves the playable bounds.</summary>
    public void CheckHazards(
        IReadOnlyList<Spike> spikes,
        int levelWidth,
        int levelHeight
    )
    {
        if (IsDead)
            return;

        Rectangle hitbox = Hitbox;
        for (int i = 0; i < spikes.Count; i++)
        {
            if (spikes[i].Touches(hitbox))
            {
                Kill();
                return;
            }
        }

        if (hitbox.Top >= levelHeight ||
            hitbox.Right <= 0 ||
            hitbox.Left >= levelWidth)
        {
            Kill();
        }
    }
}
