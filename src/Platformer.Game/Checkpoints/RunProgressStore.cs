using System.Text.Json;
using Microsoft.Xna.Framework;

namespace Platformer.Game.Checkpoints;

/// <summary>Persists the current level and the most recent checkpoint for Continue.</summary>
internal sealed class RunProgressStore(string levelsDirectory, string savePath)
{
    internal const string Tutorial = "level_00.json";
    internal sealed record Progress(string Level, float? X, float? Y, int Health);

    internal Progress? Load()
    {
        try
        {
            Progress? progress = JsonSerializer.Deserialize<Progress>(File.ReadAllText(savePath));
            if (progress is null || string.IsNullOrWhiteSpace(progress.Level) ||
                Path.GetFileName(progress.Level) != progress.Level ||
                !progress.Level.EndsWith(".json", StringComparison.OrdinalIgnoreCase) ||
                !File.Exists(LevelPath(progress.Level)) || progress.X.HasValue != progress.Y.HasValue)
                return null;

            return progress;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or ArgumentException)
        {
            return null;
        }
    }

    internal string LevelPath(string filename) => Path.Combine(levelsDirectory, filename);

    internal void Save(string level, Vector2? checkpoint, int health)
    {
        string temporary = savePath + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(savePath)!);
            File.WriteAllText(temporary, JsonSerializer.Serialize(new Progress(level, checkpoint?.X, checkpoint?.Y, health)));
            File.Move(temporary, savePath, overwrite: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            System.Diagnostics.Debug.WriteLine(ex.Message);
        }
        finally
        {
            try { File.Delete(temporary); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                System.Diagnostics.Debug.WriteLine(ex.Message);
            }
        }
    }
}
