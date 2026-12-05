using Microsoft.Xna.Framework;
using Platformer.Game.Checkpoints;
using Platformer.Game.Entities.Enemies;
using Platformer.Game.Gameplay.Interactables;
using Platformer.Game.Hazards;
using Platformer.Game.World.Transitions;
using Platformer.Game.World.Platforms;
using Platformer.Game.World.Tiled;
using Platformer.Game.Entities;

namespace Platformer.Game.World;

/// <summary>Holds loaded map data and the active objects of a playable level.</summary>
public class Level
{
    /// <summary>Gets the authoring or display name.</summary>
    public string Name { get; }
    /// <summary>Gets the gameplay width in world pixels.</summary>
    public int Width { get; }
    /// <summary>Gets the gameplay height in world pixels.</summary>
    public int Height { get; }
    /// <summary>Gets the world dimensions used to clamp the camera.</summary>
    public Point CameraBounds { get; internal set; }

    /// <summary>Gets the player origin used for a spawn.</summary>
    public Vector2 SpawnPosition { get; }

    /// <summary>Gets the active collision platforms.</summary>
    public List<IPlatform> Platforms { get; } = new();
    /// <summary>Gets the static spike hazards.</summary>
    public List<Spike> Spikes { get; } = new();
    /// <summary>Gets the enemies spawned for this level.</summary>
    public List<Enemy> Enemies { get; } = new();
    /// <summary>Gets hunter positions and optional upper-pellet targets.</summary>
    public List<(Vector2 Feet, Vector2? TopPelletTarget)> Hunters { get; } = new();
    /// <summary>Gets the checkpoint triggers.</summary>
    public List<CheckpointZone> Checkpoints { get; } = new();
    /// <summary>Gets the level change and exit triggers.</summary>
    public List<LevelTransition> LevelTransitions { get; } = new();
    /// <summary>Gets the jump-replenishing pickups.</summary>
    public List <JumpRestore> JumpRestores { get; } = new();

    /// <summary>Gets the source TMX path, when present.</summary>
    public string? TileMapPath { get; internal set; }
    /// <summary>Gets the optional Tiled map for this level.</summary>
    public TiledMapData? TileMap { get; internal set; }
    /// <summary>Gets the background track asset name.</summary>
    public string? Music { get; internal set; }
    /// <summary>Gets the optional track used during a bear chase.</summary>
    public string? ChaseMusic { get; internal set; }
    /// <summary>Gets platforms drawn using map tiles.</summary>
    public HashSet<IPlatform> TiledPlatforms { get; } = new();
    /// <summary>Gets hazards drawn using map tiles.</summary>
    public HashSet<Spike> TiledSpikes { get; } = new();
    /// <summary>Gets the map cells belonging to each brittle platform.</summary>
    public Dictionary<BrittlePlatform, List<(int Layer, int Index)>>
        TiledBrittleTiles { get; } = new();

    /// <summary>Gets jump restores drawn using map tiles.</summary>
    public HashSet<JumpRestore> TiledJumpRestores { get; } = new();

    /// <summary>Gets checkpoints drawn using map tiles.</summary>
    public HashSet<CheckpointZone> TiledCheckpoints { get; } = new();
    /// <summary>Gets checkpoint ownership by layer and cell index.</summary>
    public Dictionary<(int Layer, int Index), CheckpointZone> TiledCheckpointTiles { get; } = new();

    /// <summary>Gets transitions drawn using map tiles.</summary>
    public HashSet<LevelTransition> TiledTransitions { get; } = new();

    /// <summary>Gets jump-restore ownership by layer and cell index.</summary>
    public Dictionary<(int Layer, int Index), JumpRestore>
        TiledRestoreTiles { get; } = new();

    /// <summary>Gets platforms that carry visual definitions.</summary>
    public List<PlatformInstance> PlatformInstances { get; } = new();
    /// <summary>Gets the factory initialized from the platform catalog.</summary>
    public PlatformFactory? PlatformFactory { get; set; }
    /// <summary>Gets the optional platform spawn pattern name.</summary>
    public string? PlatformSpawnPattern { get; set; }

    /// <summary>Initializes a new <see cref="Level"/> instance.</summary>
    public Level(
        string name,
        int width,
        int height,
        Vector2 spawnPosition
    )
    {
        Name = name;
        Width = width;
        Height = height;
        CameraBounds = new Point(width, height);
        SpawnPosition = spawnPosition;
    }

    /// <summary>Registers a moving platform and its visual definition.</summary>
    public void AddPlatform(PlatformInstance instance)
    {
        PlatformInstances.Add(instance);
        Platforms.Add(instance.Platform);
    }

    /// <summary>Removes a platform and detaches a player standing on it.</summary>
    public bool RemovePlatform(
        PlatformInstance instance,
        Player? player = null)
    {
        if (!PlatformInstances.Remove(instance))
            return false;

        if (player?.StandingPlatform == instance.Platform)
            player.SetStandingPlatform(null);

        Platforms.Remove(instance.Platform);

        return true;
    }

    /// <summary>Advances the level's moving platforms for the current step.</summary>
    public void UpdateMovingPlatforms(GameTime gameTime)
    {
        foreach (IPlatform platform in Platforms)
        {
            if (platform is FloatingPlatform floating)
                floating.Update(gameTime);
        }
    }

    /// <summary>Restores moving platforms to their initial positions.</summary>
    public void ResetMovingPlatforms()
    {
        foreach (IPlatform platform in Platforms)
        {
            if (platform is FloatingPlatform floating)
                floating.Reset();
        }
    }

    /// <summary>Freezes moving platforms at their current positions.</summary>
    public void StopMovingPlatforms()
    {
        foreach (FloatingPlatform platform in Platforms.OfType<FloatingPlatform>())
            platform.Stop();
    }
}
