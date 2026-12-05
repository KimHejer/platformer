namespace Platformer.Game.World.Platforms;

/// <summary>Identifies a supported platform visual source.</summary>
public abstract record PlatformVisual;

/// <summary>Identifies a standalone image used to draw a platform.</summary>
/// <param name="TexturePath">The content-relative sprite path.</param>
public sealed record SpritePlatformVisual(
    string TexturePath
) : PlatformVisual;

/// <summary>Identifies a tile used to draw a platform.</summary>
/// <param name="RawGid">The global tile ID with its transformation flags.</param>
public sealed record TiledPlatformVisual(
    uint RawGid
) : PlatformVisual;
