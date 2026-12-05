namespace Platformer.Game.World;

/// <summary>Defines the JSON configuration for a playable level.</summary>
public class LevelData
{
    /// <summary>Gets the authoring or display name.</summary>
    public string Name { get; set; } = "";
    /// <summary>Gets the width of the object.</summary>
    public int Width { get; set; }
    /// <summary>Gets the height of the object.</summary>
    public int Height { get; set; }

    /// <summary>Gets or sets the configured player spawn.</summary>
    public PositionData Spawn { get; set; } = new();

    /// <summary>Gets the authored objects for the level or map.</summary>
    public List<LevelObjectData> Objects { get; set; } = new();

    /// <summary>Gets or sets the optional TMX filename.</summary>
    public string? TileMap { get; set; }
    /// <summary>Gets the background track asset name.</summary>
    public string? Music { get; set; }
    /// <summary>Gets the optional track used during a bear chase.</summary>
    public string? ChaseMusic { get; set; }

    /// <summary>Gets the optional platform spawn pattern name.</summary>
    public string? PlatformSpawnPattern { get; set; }
    /// <summary>Gets or sets the optional Pinkie boss configuration.</summary>
    public PinkieBossData? Pinkie { get; set; }
}

/// <summary>Defines Pinkie's health, dimensions, and moving bed in level JSON.</summary>
public sealed class PinkieBossData
{
    /// <summary>Gets the horizontal coordinate in pixels.</summary>
    public int X { get; set; }
    /// <summary>Gets the vertical coordinate in pixels.</summary>
    public int Y { get; set; }

    /// <summary>Gets or sets the bed collision width in pixels.</summary>
    public int PlatformWidth { get; set; } = 192;
    /// <summary>Gets or sets the bed collision height in pixels.</summary>
    public int PlatformHeight { get; set; } = 24;

    /// <summary>Gets or sets the vertical displacement between the bed endpoints.</summary>
    public float TravelY { get; set; } = 450f;
    /// <summary>Gets or sets the movement speed in pixels per second.</summary>
    public float Speed { get; set; } = 100f;

    /// <summary>Gets the width of the object.</summary>
    public int Width { get; set; } = 120;
    /// <summary>Gets the height of the object.</summary>
    public int Height { get; set; } = 120;
    /// <summary>Gets or sets Pinkie's maximum health.</summary>
    public int Health { get; set; } = 1000;
}

/// <summary>Represents a two-dimensional position in level JSON.</summary>
public class PositionData
{
    /// <summary>Gets the horizontal coordinate in pixels.</summary>
    public float X { get; set; }
    /// <summary>Gets the vertical coordinate in pixels.</summary>
    public float Y { get; set; }
}

/// <summary>Defines a configurable object in the level JSON.</summary>
public class LevelObjectData
{
    /// <summary>Gets the configured object kind.</summary>
    public string Type { get; set; } = "";

    /// <summary>Gets the horizontal coordinate in pixels.</summary>
    public int X { get; set; }
    /// <summary>Gets the vertical coordinate in pixels.</summary>
    public int Y { get; set; }

    /// <summary>Gets the width of the object.</summary>
    public int Width { get; set; }
    /// <summary>Gets the height of the object.</summary>
    public int Height { get; set; }

    /// <summary>Gets or sets the configured orientation.</summary>
    public string Direction { get; set; } = "up";
    /// <summary>Gets or sets the number of objects represented by this entry.</summary>
    public int Count { get; set; } = 1;

    /// <summary>Gets or sets the configured enemy behavior.</summary>
    public string EnemyType { get; set; } = "";
    /// <summary>Gets or sets the enemy's starting health.</summary>
    public int Health { get; set; } = 100;
    /// <summary>Gets the damage applied to a target.</summary>
    public int Damage { get; set; } = 20;
    /// <summary>Gets whether the enemy respawns automatically.</summary>
    public bool RespawnAble { get; set; } = false;

    /// <summary>Gets the trigger radius in world pixels.</summary>
    public float Radius { get; set; }
    /// <summary>Gets or sets the destination level filename.</summary>
    public string TargetLevel { get; set; } = "";
    /// <summary>Gets or sets the sprite asset family.</summary>
    public string Sprite { get; set; } = "";
    /// <summary>Gets or sets the point the hunter's highest pellet should cross.</summary>
    public PositionData? TopPelletTarget { get; set; }
    /// <summary>Gets or sets the horizontal speed in pixels per second.</summary>
    public float VelocityX { get; set; }
    /// <summary>Gets or sets the vertical speed in pixels per second.</summary>
    public float VelocityY { get; set; }
}
