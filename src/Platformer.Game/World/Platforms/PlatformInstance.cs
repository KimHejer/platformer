namespace Platformer.Game.World.Platforms;

/// <summary>Pairs a runtime platform with its reusable visual definition.</summary>
public sealed class PlatformInstance
{
    /// <summary>Gets the runtime moving platform.</summary>
    public FloatingPlatform Platform { get; }
    /// <summary>Gets the reusable definition that created this platform.</summary>
    public PlatformDefinition Definition { get; }

    /// <summary>Initializes a new <see cref="PlatformInstance"/> instance.</summary>
    public PlatformInstance(
        FloatingPlatform platform,
        PlatformDefinition definition)
    {
        Platform = platform;
        Definition = definition;
    }
}