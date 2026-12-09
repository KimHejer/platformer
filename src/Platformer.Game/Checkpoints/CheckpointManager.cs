using Microsoft.Xna.Framework;
using Platformer.Game.Entities;

namespace Platformer.Game.Checkpoints;

/// <summary>Tracks the active checkpoint and the health saved for the next respawn.</summary>
/// <param name="initialSpawn">The spawn before any checkpoint is active.</param>
public class CheckpointManager(Vector2 initialSpawn)
{
    private readonly HashSet<CheckpointZone> _touching = new();
    private int? _savedHealth;
    internal int? SavedHealth => _savedHealth;

    /// <summary>Gets the active checkpoint, if one has been triggered.</summary>
    public CheckpointZone? ActiveZone { get; private set; }

    /// <summary>Gets the player origin used for a spawn.</summary>
    public Vector2 SpawnPosition => ActiveZone is { } zone
        ? zone.Center - new Vector2(Player.Width / 2f, Player.Height / 2f)
        : initialSpawn;

    /// <summary>Activates a newly touched checkpoint and records the player's health.</summary>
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

        SetCheckpoint(entered, player.Health.Current);
        return true;
    }

    internal void SetCheckpoint(CheckpointZone zone, int health)
    {
        ActiveZone = zone;
        _savedHealth = health;
    }

    /// <summary>Respawns the player at the saved point and restores saved health.</summary>
    public void Respawn(Player player)
    {
        player.Respawn(SpawnPosition);
        if (_savedHealth is int health)
            player.Health.Restore(health);
    }
}
