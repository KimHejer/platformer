namespace Platformer.Game.World.Platforms.Spawning;

/// <summary>Gets the optional platform spawn pattern name.</summary>
public sealed class PlatformSpawnPattern
{
    /// <summary>Gets the identifier used to reference the entry.</summary>
    public string Id { get; set; } = "";
    /// <summary>Gets or sets whether the sequence repeats.</summary>
    public bool Loop { get; set; } = true;
    /// <summary>Gets or sets the pattern length in seconds.</summary>
    public float Duration { get; set; }
    /// <summary>Gets or sets the platform events in this pattern.</summary>
    public List<PlatformSpawnEvent> Events { get; set; } = new();
}

/// <summary>Defines a platform and its initial motion at a pattern time.</summary>
public sealed class PlatformSpawnEvent
{
    /// <summary>Gets or sets the event offset in seconds from the start of the pattern.</summary>
    public float Time { get; set; }
    /// <summary>Gets or sets the platform catalog identifier.</summary>
    public string PlatformId { get; set; } = "";

    /// <summary>Gets the horizontal coordinate in pixels.</summary>
    public float X { get; set; }
    /// <summary>Gets the vertical coordinate in pixels.</summary>
    public float Y { get; set; }

    /// <summary>Gets or sets the horizontal speed in pixels per second.</summary>
    public float VelocityX { get; set; }
    /// <summary>Gets or sets the vertical speed in pixels per second.</summary>
    public float VelocityY { get; set; }
}