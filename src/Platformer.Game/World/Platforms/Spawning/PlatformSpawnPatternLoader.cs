using System.Text.Json;

namespace Platformer.Game.World.Platforms.Spawning;

/// <summary>Loads platform spawn patterns from JSON.</summary>
public static class PlatformSpawnPatternLoader
{
    /// <summary>Reads and validates the configured data.</summary>
    public static PlatformSpawnPattern Load(string path)
    {
        return JsonSerializer.Deserialize<PlatformSpawnPattern>(
            File.ReadAllText(path),
            new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            }
        ) ?? throw new InvalidDataException(
            $"Invalid platform spawn pattern: {path}");
    }
}