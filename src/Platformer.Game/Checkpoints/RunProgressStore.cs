using System.Text.Json;
using Microsoft.Xna.Framework;

namespace Platformer.Game.Checkpoints;

/// <summary>Persists the current level and the most recent checkpoint for Continue.</summary>
internal sealed class RunProgressStore(string levelsDirectory, string savePath)
{
    internal const string FirstLevel = "level_01.json";
    internal sealed record Progress(string Level, float? X, float? Y, int Health,
        float? PlayerX = null, float? PlayerY = null, int? CheckpointHealth = null,
        int DeathCount = 0, bool Level1Complete = false, bool BossComplete = false, Guid? RunId = null);

    internal void LogDeath(Guid runId, int deathNumber, string level, string character,
        Vector2 position, Vector2? checkpoint)
    {
        try
        {
            string directory = Path.GetDirectoryName(savePath)!;
            Directory.CreateDirectory(directory);
            string entry = JsonSerializer.Serialize(new
            {
                TimestampUtc = DateTimeOffset.UtcNow,
                RunId = runId,
                DeathNumber = deathNumber,
                Level = level,
                Character = character,
                X = position.X,
                Y = position.Y,
                CheckpointX = checkpoint?.X,
                CheckpointY = checkpoint?.Y
            });
            File.AppendAllText(Path.Combine(directory, "deaths.jsonl"), entry + Environment.NewLine);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
        {
            System.Diagnostics.Debug.WriteLine(ex.Message);
        }
    }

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

            return progress.Level.Equals("level_00.json", StringComparison.OrdinalIgnoreCase)
                ? new Progress(FirstLevel, null, null, 100, DeathCount: progress.DeathCount,
                    Level1Complete: progress.Level1Complete, BossComplete: progress.BossComplete, RunId: progress.RunId)
                : progress;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or ArgumentException)
        {
            return null;
        }
    }

    internal string LevelPath(string filename) => Path.Combine(levelsDirectory, filename);

    internal bool Save(Progress progress)
    {
        string temporary = savePath + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(savePath)!);
            File.WriteAllText(temporary, JsonSerializer.Serialize(progress));
            File.Move(temporary, savePath, overwrite: true);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            System.Diagnostics.Debug.WriteLine(ex.Message);
            return false;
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
