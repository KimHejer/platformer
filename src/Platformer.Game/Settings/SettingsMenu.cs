using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Platformer.Game.Audio;

namespace Platformer.Game.Settings;

/// <summary>Indicates whether the settings menu remains open, resumes play, or exits.</summary>
public enum SettingsResult
{
    /// <summary>Keep the settings menu open.</summary>
    StayOpen,
    /// <summary>Close settings and resume play.</summary>
    Resume,
    /// <summary>Exit the game after confirmation.</summary>
    Quit,
    /// <summary>Saves the current run while keeping settings open.</summary>
    SaveGame
}

/// <summary>Draws category pages and manages settings edits and input capture.</summary>
/// <param name="settings">The committed settings being edited.</param>
/// <param name="audio">The mixer used for live previews.</param>
/// <param name="font">The font atlas owned by the menu.</param>
/// <param name="portrait">Looks up the preview sprite for a character.</param>
public sealed class SettingsMenu(GameSettings settings, AudioSystem audio, Texture2D font,
    Func<PlayerCharacter, Texture2D> portrait) : IDisposable
{
    private const int Width = 710;
    private const int Height = 480;
    private const int FontWidth = 12;
    private const int FontHeight = 24;
    private static readonly string[] AudioLabels = ["Master", "Music", "Sound effects"];
    private static readonly PlayerCharacter[] Characters = Enum.GetValues<PlayerCharacter>();
    private static readonly (GameAction Action, string Label)[] Actions =
    [
        (GameAction.MoveLeft, "Move left"),
        (GameAction.MoveRight, "Move right"),
        (GameAction.Jump, "Jump"),
        (GameAction.Drop, "Drop through"),
        (GameAction.Shoot, "Shoot"),
        (GameAction.ToggleFireMode, "Switch fire mode"),
        (GameAction.Reset, "Restart"),
        (GameAction.Settings, "Open settings")
    ];
    private static readonly Rectangle AudioTab = new(25, 98, 190, 36);
    private static readonly Rectangle ControlsTab = new(25, 144, 190, 36);
    private static readonly Rectangle DisplayTab = new(25, 190, 190, 36);
    private static readonly Rectangle CharacterTab = new(25, 334, 190, 33);
    private static readonly Rectangle ResumeButton = new(25, 373, 190, 36);
    private static readonly Rectangle QuitButton = new(25, 421, 190, 36);
    private static readonly Rectangle InGameQuitButton = new(123, 421, 92, 36);
    private static readonly Rectangle SaveGameButton = new(25, 421, 92, 36);
    private static readonly Rectangle RestoreButton = new(349, 407, 202, 39);
    private static readonly Rectangle SaveButton = new(563, 407, 122, 39);
    private static readonly Rectangle ExitDialog = new(175, 163, 360, 154);
    private static readonly Rectangle CancelExitButton = new(195, 253, 152, 39);
    private static readonly Rectangle ConfirmExitButton = new(363, 253, 152, 39);
    private static readonly Color Accent = new(100, 227, 201);
    private static readonly Color Muted = new(170, 184, 199);
    private static readonly Color Surface = new(37, 36, 51);
    private static readonly Color Focus = new(47, 63, 70);
    private static readonly Color Gold = new(237, 175, 105);

    private enum Category { Audio, Controls, Display, Character }
    private Category _category;
    private int _selected;
    private int? _dragging;
    private GameAction? _binding;
    private bool _rejectedKey;
    private ButtonState _previousMouse;
    private GameSettings _draft = new();
    private string? _notice;
    private Point _pointer;
    private bool _confirmingExit;
    private bool _exitSelected;

    private int RowCount => _category switch
    {
        Category.Controls => Actions.Length,
        Category.Display => 2,
        Category.Character => 1,
        _ => AudioLabels.Length
    };

    /// <summary>Starts a settings draft and records the current mouse state.</summary>
    public void Open(MouseState mouse)
    {
        _previousMouse = mouse.LeftButton;
        _dragging = null;
        _binding = null;
        _rejectedKey = false;
        _notice = null;
        _confirmingExit = false;
        _draft = new GameSettings
        {
            MasterVolume = settings.MasterVolume,
            MusicVolume = settings.MusicVolume,
            EffectsVolume = settings.EffectsVolume,
            Bindings = new(settings.Bindings),
            Fullscreen = settings.Fullscreen,
            Scaling = settings.Scaling,
            Character = settings.Character
        };
    }

    /// <summary>Applies the saved master, music, and effect volumes.</summary>
    public void ApplyAudio() => ApplyAudio(settings);

    private void ApplyAudio(GameSettings values)
    {
        audio.MasterVolume = values.MasterVolume;
        audio.MusicVolume = values.MusicVolume;
        audio.EffectVolume = values.EffectsVolume;
    }

    /// <summary>Handles one frame of input and reports the requested menu action.</summary>
    public SettingsResult Update(KeyboardState keyboard, KeyboardState previous, MouseState mouse,
        Point viewportPointer, Point viewport, bool inGame = true)
    {
        bool Pressed(Keys key) => keyboard.IsKeyDown(key) && previous.IsKeyUp(key);
        bool mouseDown = mouse.LeftButton == ButtonState.Pressed;
        bool clicked = mouseDown && _previousMouse == ButtonState.Released;
        _previousMouse = mouse.LeftButton;
        Matrix inverse = Matrix.Invert(Layout(viewport));
        Point pointer = Vector2.Transform(viewportPointer.ToVector2(), inverse).ToPoint();
        _pointer = pointer;

        if (_confirmingExit)
        {
            if (Pressed(Keys.Left) || Pressed(Keys.Right) || Pressed(Keys.Tab))
                _exitSelected = !_exitSelected;

            if ((clicked && ConfirmExitButton.Contains(pointer)) || (Pressed(Keys.Enter) && _exitSelected))
                return SettingsResult.Quit;
            if ((clicked && CancelExitButton.Contains(pointer)) || Pressed(Keys.Escape) || Pressed(Keys.Enter))
                _confirmingExit = false;

            return SettingsResult.StayOpen;
        }

        if (clicked && (inGame ? InGameQuitButton : QuitButton).Contains(pointer))
        {
            OpenExitConfirmation();
            return SettingsResult.StayOpen;
        }
        if (clicked && ResumeButton.Contains(pointer))
            return SettingsResult.Resume;
        if (inGame && clicked && SaveGameButton.Contains(pointer))
            return SettingsResult.SaveGame;
        if (clicked && CharacterTab.Contains(pointer))
        {
            SelectCategory(Category.Character);
            return SettingsResult.StayOpen;
        }
        if (clicked && (AudioTab.Contains(pointer) || ControlsTab.Contains(pointer) || DisplayTab.Contains(pointer)))
        {
            SelectCategory(DisplayTab.Contains(pointer) ? Category.Display :
                ControlsTab.Contains(pointer) ? Category.Controls : Category.Audio);
            return SettingsResult.StayOpen;
        }
        if (clicked && (RestoreButton.Contains(pointer) || SaveButton.Contains(pointer)))
        {
            if (RestoreButton.Contains(pointer))
                RestorePage();
            else
                SavePage();
            return SettingsResult.StayOpen;
        }

        if (_binding is { } action)
        {
            if (Pressed(Keys.Escape))
            {
                if (action == GameAction.Settings)
                    _draft.TryBind(action, Keys.Escape);
                _binding = null;
            }
            else
            {
                Keys key = keyboard.GetPressedKeys().FirstOrDefault(Pressed);
                if (key != Keys.None)
                {
                    _rejectedKey = !_draft.TryBind(action, key);
                    if (!_rejectedKey)
                        _binding = null;
                }
            }
            return SettingsResult.StayOpen;
        }

        if (Pressed(Keys.Escape))
            return SettingsResult.Resume;

        if (Pressed(Keys.Tab))
            SelectCategory(_category switch
            {
                Category.Audio => Category.Controls,
                Category.Controls => Category.Display,
                Category.Display => Category.Character,
                _ => Category.Audio
            });

        int focusCount = RowCount + (inGame ? 5 : 4);
        if (Pressed(Keys.Up))
            _selected = (_selected + focusCount - 1) % focusCount;
        if (Pressed(Keys.Down))
            _selected = (_selected + 1) % focusCount;

        if (clicked)
        {
            for (int row = 0; row < RowCount; row++)
            {
                if (!Row(row).Contains(pointer))
                    continue;

                _selected = row;
                if (_category == Category.Controls)
                    BeginBinding();
                else if (_category == Category.Display)
                    ChangeDisplay(row, 1);
                else if (_category == Category.Character)
                    SwitchCharacter();
                else if (pointer.X >= Slider(row).Left - 8)
                    _dragging = row;
                break;
            }
        }

        if (!mouseDown)
            _dragging = null;

        if (_dragging is int slider)
        {
            Rectangle track = Slider(slider);
            SetVolume(slider, (pointer.X - track.Left) / (float)track.Width);
        }

        if (_selected < RowCount && _category != Category.Controls)
        {
            int step = (Pressed(Keys.Right) ? 1 : 0) - (Pressed(Keys.Left) ? 1 : 0);
            if (step != 0)
            {
                if (_category == Category.Display)
                    ChangeDisplay(_selected, step);
                else if (_category == Category.Character)
                    SwitchCharacter(step);
                else
                    SetVolume(_selected, GetVolume(_selected) + step * 0.01f);
            }
        }

        if (!Pressed(Keys.Enter))
            return SettingsResult.StayOpen;

        if (_selected == RowCount)
            RestorePage();
        else if (_selected == RowCount + 1)
            SavePage();
        else if (_selected == RowCount + 2)
            return SettingsResult.Resume;
        else if (_selected == RowCount + 3)
            OpenExitConfirmation();
        else if (inGame && _selected == RowCount + 4)
            return SettingsResult.SaveGame;
        else if (_category == Category.Controls)
            BeginBinding();
        else if (_category == Category.Display)
            ChangeDisplay(_selected, 1);
        else if (_category == Category.Character)
            SwitchCharacter();
        return SettingsResult.StayOpen;
    }

    private void OpenExitConfirmation()
    {
        _binding = null;
        _dragging = null;
        _exitSelected = false;
        _confirmingExit = true;
    }

    private void BeginBinding()
    {
        _notice = null;
        _binding = Actions[_selected].Action;
        _rejectedKey = false;
    }

    private void SelectCategory(Category category)
    {
        _category = category;
        _selected = 0;
        _dragging = null;
        _binding = null;
        _notice = null;
    }

    private void ChangeDisplay(int row, int direction)
    {
        _notice = null;
        if (row == 0)
            _draft.Fullscreen = !_draft.Fullscreen;
        else
        {
            int count = Enum.GetValues<DisplayScaling>().Length;
            _draft.Scaling = (DisplayScaling)(((int)_draft.Scaling + direction + count) % count);
        }
    }

    private void SwitchCharacter(int direction = 1)
    {
        _notice = null;
        int current = Array.IndexOf(Characters, _draft.Character);
        _draft.Character = Characters[(current + direction + Characters.Length) % Characters.Length];
    }

    private float GetVolume(int row) => row switch
    {
        0 => _draft.MasterVolume,
        1 => _draft.MusicVolume,
        _ => _draft.EffectsVolume
    };

    private void SetVolume(int row, float value)
    {
        value = MathF.Round(Math.Clamp(value, 0f, 1f) * 100f) / 100f;
        _notice = null;
        if (row == 0)
            audio.MasterVolume = _draft.MasterVolume = value;
        else if (row == 1)
            audio.MusicVolume = _draft.MusicVolume = value;
        else
            audio.EffectVolume = _draft.EffectsVolume = value;
    }

    private void RestorePage()
    {
        _binding = null;
        var defaults = new GameSettings();
        if (_category == Category.Controls)
            _draft.Bindings = defaults.Bindings;
        else if (_category == Category.Character)
            _draft.Character = defaults.Character;
        else if (_category == Category.Display)
        {
            _draft.Fullscreen = defaults.Fullscreen;
            _draft.Scaling = defaults.Scaling;
        }
        else
        {
            _draft.MasterVolume = defaults.MasterVolume;
            _draft.MusicVolume = defaults.MusicVolume;
            _draft.EffectsVolume = defaults.EffectsVolume;
            ApplyAudio(_draft);
        }

        _notice = "Defaults restored. Save to apply.";
    }

    private void SavePage()
    {
        _binding = null;
        if (_category == Category.Controls)
            settings.Bindings = new(_draft.Bindings);
        else if (_category == Category.Character)
            settings.Character = _draft.Character;
        else if (_category == Category.Display)
        {
            settings.Fullscreen = _draft.Fullscreen;
            settings.Scaling = _draft.Scaling;
        }
        else
        {
            settings.MasterVolume = _draft.MasterVolume;
            settings.MusicVolume = _draft.MusicVolume;
            settings.EffectsVolume = _draft.EffectsVolume;
        }

        _notice = settings.Save() ? "Settings saved." : "Applied for this session.";
    }

    /// <summary>Draws the object using the supplied sprite batch.</summary>
    public void Draw(SpriteBatch batch, Texture2D pixel, Point viewport, bool inGame = true)
    {
        batch.Begin();
        batch.Draw(pixel, new Rectangle(0, 0, viewport.X, viewport.Y), Color.Black * 0.65f);
        batch.End();

        batch.Begin(samplerState: SamplerState.PointClamp, transformMatrix: Layout(viewport));
        batch.Draw(pixel, new Rectangle(6, 7, Width, Height), Color.Black * 0.65f);
        batch.Draw(pixel, new Rectangle(0, 0, Width, Height), new Color(90, 65, 62));
        batch.Draw(pixel, new Rectangle(3, 3, Width - 6, Height - 6), new Color(22, 21, 34));
        batch.Draw(pixel, new Rectangle(9, 9, Width - 18, 2), Gold);
        batch.Draw(pixel, new Rectangle(14, 18, 212, 448), new Color(32, 30, 44));
        batch.Draw(pixel, new Rectangle(226, 18, 2, 448), new Color(88, 65, 66));

        DrawText(batch, "Settings", 30, 32, Gold, 1.5f);
        DrawText(batch, _category == Category.Controls ? "Key bindings" : _category.ToString(),
            246, 32, Color.White, 1.5f);
        batch.Draw(pixel, new Rectangle(246, 76, 439, 2), new Color(76, 62, 74));
        Button(AudioTab, "Audio", _category == Category.Audio);
        Button(ControlsTab, "Key bindings", _category == Category.Controls);
        Button(DisplayTab, "Display", _category == Category.Display);
        Button(CharacterTab, "Character", _category == Category.Character);

        // Use the game's idle sprite in a small framed portrait.
        batch.Draw(pixel, new Rectangle(60, 231, 120, 100), new Color(72, 58, 64));
        batch.Draw(pixel, new Rectangle(64, 235, 112, 92), new Color(25, 39, 54));
        batch.Draw(pixel, new Rectangle(71, 238, 98, 86), new Color(32, 56, 68));
        batch.Draw(pixel, new Rectangle(76, 318, 88, 6), new Color(18, 30, 43));
        Texture2D selectedPortrait = portrait(_draft.Character);
        batch.Draw(selectedPortrait, new Rectangle(78, 238, 84, 84), new Rectangle(54, 13, 84, 84), Color.White);

        for (int row = 0; row < RowCount; row++)
        {
            Rectangle bounds = Row(row);
            batch.Draw(pixel, bounds, row == _selected ? Focus : Surface);

            if (_category == Category.Controls)
            {
                var (action, label) = Actions[row];
                DrawText(batch, label, bounds.Left + 10, bounds.Top + 4, Color.White);
                string key = _binding == action ? "Press a key" : _draft.KeyFor(action).ToString();
                DrawText(batch, key, bounds.Right - 10 - key.Length * FontWidth, bounds.Top + 4, Accent);
            }
            else if (_category == Category.Display)
            {
                string label = row == 0 ? "Window mode" : "Scaling";
                string value = row == 0 ? (_draft.Fullscreen ? "Fullscreen" : "Windowed") : _draft.Scaling.ToString();
                int labelTop = bounds.Center.Y - FontHeight / 2;
                DrawText(batch, label, bounds.Left + 10, labelTop, Color.White);
                DrawText(batch, value, bounds.Right - 10 - value.Length * FontWidth, labelTop, Accent);
            }
            else if (_category == Category.Character)
            {
                string value = _draft.Character.ToString();
                int labelTop = bounds.Center.Y - FontHeight / 2;
                DrawText(batch, "Switch character", bounds.Left + 10, labelTop, Color.White);
                DrawText(batch, value, bounds.Right - 10 - value.Length * FontWidth, labelTop, Accent);
                string weapon = _draft.Character switch
                {
                    PlayerCharacter.Henny => "Bow",
                    PlayerCharacter.Mazo => "Double barrel",
                    PlayerCharacter.Mathilej => "Water gun",
                    PlayerCharacter.Flart => "Pride flag wand",
                    PlayerCharacter.Byggmester => "Nailgun / Hammers",
                    _ => "Rifle"
                };
                DrawText(batch, $"Weapon  {weapon}",
                    bounds.Left + 10, bounds.Bottom + 16, Muted);
            }
            else
            {
                int labelTop = bounds.Center.Y - FontHeight / 2;
                DrawText(batch, AudioLabels[row], bounds.Left + 10, labelTop, Color.White);
                Rectangle track = Slider(row);
                float volume = GetVolume(row);
                int thumb = track.Left + (int)MathF.Round(track.Width * volume);
                batch.Draw(pixel, track, new Color(14, 21, 33));
                batch.Draw(pixel, new Rectangle(track.Left, track.Top, thumb - track.Left, track.Height), Accent);
                batch.Draw(pixel, new Rectangle(thumb - 3, track.Top - 3, 6, track.Height + 6), Color.White);
                DrawText(batch, $"{MathF.Round(volume * 100f)}%", 625, labelTop, Accent);
            }
        }

        batch.Draw(pixel, new Rectangle(246, 394, 439, 2), new Color(76, 62, 74));
        Button(RestoreButton, "Restore defaults", _selected == RowCount);
        Button(SaveButton, "Save", _selected == RowCount + 1, primary: true);
        Button(ResumeButton, inGame ? "Resume" : "Back", _selected == RowCount + 2);
        Button(inGame ? InGameQuitButton : QuitButton, "Exit game", _selected == RowCount + 3,
            textScale: inGame ? 0.75f : 1f);
        if (inGame)
            Button(SaveGameButton, "Save game", _selected == RowCount + 4, textScale: 0.75f);
        string hint = _binding switch
        {
            null => _notice ?? (_category == Category.Display ? "Click a setting or use Left / Right." : ""),
            _ when _rejectedKey => "Key unavailable. Try another.",
            GameAction.Settings => "Press a key    Esc: restore default",
            _ => "Press a key    Esc: cancel"
        };
        DrawText(batch, hint, 246, 451, Muted, 0.8f);

        if (_confirmingExit)
        {
            batch.Draw(pixel, new Rectangle(0, 0, Width, Height), Color.Black * 0.65f);
            batch.Draw(pixel, ExitDialog, new Color(90, 65, 62));
            Rectangle inside = ExitDialog;
            inside.Inflate(-3, -3);
            batch.Draw(pixel, inside, new Color(22, 21, 34));
            batch.Draw(pixel, new Rectangle(ExitDialog.X + 8, ExitDialog.Y + 9, ExitDialog.Width - 16, 2), Gold);
            DrawText(batch, "Exit game?", ExitDialog.X + 20, ExitDialog.Y + 28, Color.White, 1.25f);
            Button(CancelExitButton, "Cancel", !_exitSelected);
            Button(ConfirmExitButton, "Exit game", _exitSelected);
        }

        batch.End();

        void Button(Rectangle rect, string label, bool active, bool primary = false, float textScale = 1f)
        {
            bool highlighted = active || rect.Contains(_pointer);
            batch.Draw(pixel, rect, highlighted ? Accent : new Color(85, 66, 73));
            Rectangle inside = rect;
            inside.Inflate(-2, -2);
            batch.Draw(pixel, inside, primary ? new Color(31, 78, 75) : highlighted ? Focus : Surface);
            DrawText(batch, label, rect.Center.X - label.Length * FontWidth * textScale / 2f,
                rect.Center.Y - FontHeight * textScale / 2f + 1f,
                highlighted || primary ? Accent : Color.White, textScale);
        }
    }

    private void DrawText(SpriteBatch batch, string text, float x, float y, Color color, float scale = 1f)
        => Platformer.Game.Graphics.MenuFont.Draw(batch, font, text, x, y, color, scale);

    private Rectangle Row(int row) => _category == Category.Controls
        ? new Rectangle(246, 102 + row * 35, 439, 31)
        : new Rectangle(246, 110 + row * 55, 439, 42);
    private Rectangle Slider(int row) => new(445, Row(row).Top + 16, 165, 8);

    private static Matrix Layout(Point viewport)
    {
        float scale = Math.Min(1.35f, Math.Min(viewport.X / (Width + 24f), viewport.Y / (Height + 24f)));
        return Matrix.CreateScale(scale) *
            Matrix.CreateTranslation((viewport.X - Width * scale) / 2f, (viewport.Y - Height * scale) / 2f, 0f);
    }

    internal void ShowSaveResult(bool saved)
    {
        _binding = null;
        _notice = saved ? "Game saved." : "Could not save the game.";
    }

    /// <summary>Releases resources owned by this instance.</summary>
    public void Dispose() => font.Dispose();
}
