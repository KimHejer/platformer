using Microsoft.Xna.Framework;
using Platformer.Game.Entities;

namespace Platformer.Game.Checkpoints;

public class CheckpointManager(Vector2 initialSpawn)
{
    private readonly HashSet<CheckpointZone> _touching = new();
    private int? _savedHealth;

    public CheckpointZone? ActiveZone { get; private set; }

    public Vector2 SpawnPosition => ActiveZone is { } zone
        ? zone.Center - new Vector2(Player.Width / 2f, Player.Height / 2f)
        : initialSpawn;

    public bool Update(Player player, IReadOnlyList<CheckpointZone> zones)
    {
        if (player.IsDead)
            return false;

        Rectangle hitbox = player.Hitbox;
        CheckpointZone? entered = null;
        foreach (CheckpointZone zone in zones)
        {
            if (!zone.Contains(hitbox))
            {
                _touching.Remove(zone);
                continue;
            }

            if (_touching.Add(zone) && zone != ActiveZone)
                entered ??= zone;
        }

        if (entered is null)
            return false;

        ActiveZone = entered;
        _savedHealth = player.Health.Current;
        return true;
    }

    public void Respawn(Player player)
    {
        player.Respawn(SpawnPosition);
        if (_savedHealth is int health)
            player.Health.Restore(health);
    }
}
