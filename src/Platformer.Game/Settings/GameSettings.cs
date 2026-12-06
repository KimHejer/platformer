using System.Text.Json;
using Microsoft.Xna.Framework.Input;

namespace Platformer.Game.Settings;

/// <summary>Identifies a rebindable gameplay action.</summary>
public enum GameAction
{
    /// <summary>Move left.</summary>
    MoveLeft,
    /// <summary>Move right.</summary>
    MoveRight,
    /// <summary>Jump or spend an available midair jump.</summary>
    Jump,
    /// <summary>Drop through a one-way platform.</summary>
    Drop,
    /// <summary>Fire the equipped weapon.</summary>
    Shoot,
    /// <summary>Restart at the active checkpoint.</summary>
    Reset,
    /// <summary>Open the settings menu.</summary>
    Settings,
    /// <summary>Switch between the equipped weapon's firing modes.</summary>
    ToggleFireMode
}

/// <summary>Controls how the game view fits the window.</summary>
public enum DisplayScaling
{
    /// <summary>Fills common aspect ratios with limited stretching.</summary>
    Balanced,
    /// <summary>Preserves the original aspect ratio.</summary>
    Fit,
    /// <summary>Uses the entire window.</summary>
    Fill
}

/// <summary>Identifies the playable character and their equipment.</summary>
public enum PlayerCharacter
{
    /// <summary>The rifle-wielding character.</summary>
    Kix,
    /// <summary>The bow-wielding character.</summary>
    Henny,
    /// <summary>The double-barrel shotgun wielder.</summary>
    Mazo,
    /// <summary>The water-gun wielder.</summary>
    Mathilej,
    /// <summary>The pride flag wand wielder.</summary>
    Flart,
    /// <summary>The builder who switches between a nailgun and thrown hammers.</summary>
    Byggmester
}

/// <summary>Stores and persists audio, controls, and display preferences.</summary>
public sealed class GameSettings
{
    private static readonly string FilePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "Platformer", "settings.json");

    /// <summary>Gets or sets the overall volume gain from zero to one.</summary>
    public float MasterVolume { get; set; } = 1f;
    /// <summary>Gets or sets the background music gain from zero to one.</summary>
    public float MusicVolume { get; set; } = 0.01f;
    /// <summary>Gets or sets the sound-effect gain from zero to one.</summary>
    public float EffectsVolume { get; set; } = 0.01f;
    /// <summary>Gets or sets whether the game starts in fullscreen.</summary>
    public bool Fullscreen { get; set; }
    /// <summary>Gets or sets the viewport scaling policy.</summary>
    public DisplayScaling Scaling { get; set; }
    /// <summary>Gets or sets the selected character.</summary>
    public PlayerCharacter Character { get; set; }
    /// <summary>Gets or sets the key assigned to each gameplay action.</summary>
    public Dictionary<GameAction, Keys> Bindings { get; set; } = new()
    {
        [GameAction.MoveLeft] = Keys.A,
        [GameAction.MoveRight] = Keys.D,
        [GameAction.Jump] = Keys.W,
        [GameAction.Drop] = Keys.S,
        [GameAction.Shoot] = Keys.Space,
        [GameAction.Reset] = Keys.R,
        [GameAction.Settings] = Keys.Escape,
        [GameAction.ToggleFireMode] = Keys.V
    };

    /// <summary>Gets the current binding for the specified action.</summary>
    public Keys KeyFor(GameAction action) => Bindings[action];

    /// <summary>Assigns an available key and reports whether the binding was accepted.</summary>
    public bool TryBind(GameAction action, Keys key)
    {
        if (key == Keys.None || (key == Keys.Escape && action != GameAction.Settings) ||
            Bindings.Any(binding => binding.Key != action && binding.Value == key))
            return false;

        Bindings[action] = key;
        return true;
    }

    /// <summary>Loads local settings and uses defaults for missing or invalid data.</summary>
    public static GameSettings Load()
    {
        try
        {
            string json = File.ReadAllText(FilePath);
            var saved = JsonSerializer.Deserialize<GameSettings>(json);
            if (saved is null)
                return new GameSettings();

            var defaults = new GameSettings();
            if (saved.Bindings is { } bindings && !bindings.ContainsKey(GameAction.ToggleFireMode))
            {
                Keys key = !bindings.ContainsValue(Keys.V) ? Keys.V
                    : Enumerable.Range((int)Keys.F1, 12).Select(value => (Keys)value)
                        .FirstOrDefault(candidate => !bindings.ContainsValue(candidate));
                bindings[GameAction.ToggleFireMode] = key;
            }

            if (saved.Bindings is null || saved.Bindings.Count != defaults.Bindings.Count ||
                defaults.Bindings.Keys.Any(action => !saved.Bindings.TryGetValue(action, out Keys key) ||
                    !Enum.IsDefined(key) || key == Keys.None || (key == Keys.Escape && action != GameAction.Settings)) ||
                saved.Bindings.Values.Distinct().Count() != defaults.Bindings.Count)
                saved.Bindings = defaults.Bindings;

            saved.MasterVolume = Math.Clamp(saved.MasterVolume, 0f, 1f);
            saved.MusicVolume = Math.Clamp(saved.MusicVolume, 0f, 1f);
            saved.EffectsVolume = Math.Clamp(saved.EffectsVolume, 0f, 1f);
            if (!Enum.IsDefined(saved.Scaling))
                saved.Scaling = defaults.Scaling;
            if (!Enum.IsDefined(saved.Character))
                saved.Character = defaults.Character;
            return saved;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            return new GameSettings();
        }
    }

    /// <summary>Writes settings to local storage and reports success.</summary>
    public bool Save()
    {
        string temporary = FilePath + $".{Guid.NewGuid():N}.tmp";
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
            File.WriteAllText(temporary, JsonSerializer.Serialize(this));
            File.Move(temporary, FilePath, overwrite: true);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            System.Diagnostics.Debug.WriteLine(ex.Message);
            return false;
        }
        finally
        {
            try
            {
                File.Delete(temporary);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                System.Diagnostics.Debug.WriteLine(ex.Message);
            }
        }
    }
}
