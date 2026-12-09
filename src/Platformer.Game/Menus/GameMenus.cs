using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Platformer.Game.Audio;
using Platformer.Game.Graphics;
using Platformer.Game.Settings;

namespace Platformer.Game.Menus;

/// <summary>Routes input and rendering between the title screen and the shared settings modal.</summary>
internal sealed class GameMenus : IDisposable
{
    private readonly GameSettings _settings;
    private readonly MainMenu _mainMenu;
    private readonly SettingsMenu _settingsMenu;
    private ButtonState _previousMouse;

    internal bool SettingsOpen { get; private set; }

    internal GameMenus(GameSettings settings, AudioSystem audio, Texture2D font, PlayerSprites sprites)
    {
        _settings = settings;
        _mainMenu = new MainMenu(font, sprites);
        _settingsMenu = new SettingsMenu(settings, audio, font, sprites.Portrait);
        _settingsMenu.ApplyAudio();
    }

    internal MenuCommand Update(KeyboardState keyboard, KeyboardState previous, MouseState mouse,
        Point pointer, Point viewport, bool inGame, bool hasProgress)
    {
        bool clicked = mouse.LeftButton == ButtonState.Pressed && _previousMouse == ButtonState.Released;
        _previousMouse = mouse.LeftButton;
        if (SettingsOpen)
        {
            SettingsResult result = _settingsMenu.Update(keyboard, previous, mouse, pointer, viewport, inGame);
            if (result == SettingsResult.SaveGame)
                return MenuCommand.SaveGame;
            if (result != SettingsResult.StayOpen)
            {
                SettingsOpen = false;
                _settingsMenu.ApplyAudio();
            }
            return result == SettingsResult.Quit ? MenuCommand.Exit : MenuCommand.None;
        }

        if (inGame)
        {
            Keys binding = _settings.KeyFor(GameAction.Settings);
            if ((keyboard.IsKeyDown(Keys.Escape) && previous.IsKeyUp(Keys.Escape)) ||
                (keyboard.IsKeyDown(binding) && previous.IsKeyUp(binding)))
            {
                OpenSettings(mouse);
                return MenuCommand.None;
            }
            return MenuCommand.Gameplay;
        }

        MenuCommand command = _mainMenu.Update(keyboard, previous, clicked, pointer, viewport, hasProgress);
        if (command == MenuCommand.Settings)
        {
            OpenSettings(mouse);
            return MenuCommand.None;
        }
        return command;
    }

    internal void Draw(SpriteBatch batch, Texture2D pixel, Texture2D glow, Point viewport,
        bool inGame, bool hasProgress, TimeSpan time)
    {
        if (!inGame)
            _mainMenu.Draw(batch, pixel, glow, viewport, _settings.Character, hasProgress, time);
        if (SettingsOpen)
            _settingsMenu.Draw(batch, pixel, viewport, inGame);
    }

    private void OpenSettings(MouseState mouse)
    {
        _settingsMenu.Open(mouse);
        SettingsOpen = true;
    }

    internal void ShowSaveResult(bool saved) => _settingsMenu.ShowSaveResult(saved);

    /// <inheritdoc/>
    public void Dispose() => _settingsMenu.Dispose();
}
