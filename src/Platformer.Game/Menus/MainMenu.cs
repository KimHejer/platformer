using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Platformer.Game.Graphics;
using Platformer.Game.Settings;

namespace Platformer.Game.Menus;

internal enum MenuCommand { None, Gameplay, Play, Continue, Settings, Exit }

/// <summary>Handles title navigation and draws the selected character's aiming effect.</summary>
internal sealed class MainMenu(Texture2D font, PlayerSprites sprites)
{
    private static readonly MenuCommand[] NewGameOptions = [MenuCommand.Play, MenuCommand.Settings, MenuCommand.Exit];
    private static readonly MenuCommand[] SavedGameOptions = [MenuCommand.Play, MenuCommand.Continue, MenuCommand.Settings, MenuCommand.Exit];
    private static readonly Rectangle Cancel = new(549, 285, 136, 44);
    private static readonly Rectangle Confirm = new(700, 285, 136, 44);
    private static readonly Color Ink = new(16, 19, 29);
    private static readonly Color Surface = new(32, 41, 53);
    private static readonly Color Gold = new(255, 196, 118);
    private static readonly Color Laser = new(255, 57, 74);
    private Point? _pointer;
    private int _selected;
    private bool _confirmingExit;
    private bool _exitSelected;

    internal MenuCommand Update(KeyboardState keyboard, KeyboardState previous, bool clicked, Point pointer,
        Point viewport, bool hasProgress)
    {
        Point cursor = Vector2.Transform(pointer.ToVector2(), Matrix.Invert(Layout(viewport))).ToPoint();
        bool pointerMoved = _pointer != cursor;
        _pointer = cursor;
        bool Pressed(Keys key) => keyboard.IsKeyDown(key) && previous.IsKeyUp(key);

        if (_confirmingExit)
        {
            if (Pressed(Keys.Left) || Pressed(Keys.Right) || Pressed(Keys.Tab))
                _exitSelected = !_exitSelected;
            if ((clicked && Confirm.Contains(cursor)) || (Pressed(Keys.Enter) && _exitSelected))
                return MenuCommand.Exit;
            if ((clicked && Cancel.Contains(cursor)) || Pressed(Keys.Escape) || Pressed(Keys.Enter))
                _confirmingExit = false;
            return MenuCommand.None;
        }

        MenuCommand[] options = Options(hasProgress);
        _selected = Math.Min(_selected, options.Length - 1);
        int hovered = -1;
        for (int row = 0; row < options.Length; row++)
        {
            if (OptionBounds(row).Contains(cursor))
                hovered = row;
        }
        if (hovered >= 0 && (pointerMoved || clicked))
            _selected = hovered;
        if (Pressed(Keys.Down))
            _selected = (_selected + 1) % options.Length;
        if (Pressed(Keys.Up))
            _selected = (_selected + options.Length - 1) % options.Length;

        if (!(clicked && hovered >= 0) && !Pressed(Keys.Enter))
            return MenuCommand.None;

        if (options[_selected] != MenuCommand.Exit)
            return options[_selected];

        _confirmingExit = true;
        _exitSelected = false;
        return MenuCommand.None;
    }

    internal void Draw(SpriteBatch batch, Texture2D pixel, Texture2D glow, Point viewport,
        PlayerCharacter character, bool hasProgress, TimeSpan time)
    {
        batch.Begin(samplerState: SamplerState.PointClamp, transformMatrix: Layout(viewport));
        Fill(new Rectangle(0, 0, 960, 480), Ink);
        Fill(new Rectangle(0, 350, 960, 130), new Color(20, 28, 41));
        for (int y = 26; y < 480; y += 36)
            Fill(new Rectangle(0, y, 960, 1), new Color(29, 36, 49));
        for (int x = 24; x < 445; x += 46)
            Fill(new Rectangle(x, 0, 1, 480), new Color(28, 36, 47));

        Fill(new Rectangle(74, 369, 319, 13), new Color(40, 59, 70));
        Fill(new Rectangle(74, 366, 319, 3), new Color(84, 123, 120));
        Fill(new Rectangle(410, 55, 2, 350), new Color(47, 62, 72));
        Text("KIX", 483, 43, Gold, 3.4f);
        Fill(new Rectangle(484, 126, 352, 2), new Color(61, 78, 88));

        MenuCommand[] options = Options(hasProgress);
        int selected = Math.Min(_selected, options.Length - 1);
        for (int row = 0; row < options.Length; row++)
        {
            Rectangle bounds = OptionBounds(row);
            Button(options[row].ToString(), bounds, row == selected && !_confirmingExit);
        }

        Texture2D sprite = sprites.AimPortrait(character);
        const float scale = 3.6f;
        float density = sprite.Width / 192f;
        Vector2 pivot = new(96f, 96f);
        Vector2 feet = new(224, 366);
        Vector2 tip = character switch
        {
            PlayerCharacter.Henny => new(126, 55),
            PlayerCharacter.Mazo => new(132, 51),
            PlayerCharacter.Mathilej => new(123, 48),
            PlayerCharacter.Flart => new(138, 59),
            PlayerCharacter.Byggmester => new(124, 55),
            _ => KixMuzzles.Standing
        };
        Vector2 target = new(OptionBounds(selected).Left + 14, OptionBounds(selected).Center.Y);
        float aim = character == PlayerCharacter.Kix ? 0f : _confirmingExit ? -0.08f :
            Math.Clamp((target.Y - (feet.Y + (tip.Y - pivot.Y) * scale)) * 0.0014f, -0.15f, 0.15f);
        Vector2 source = feet + Vector2.Transform((tip - pivot) * scale, Matrix.CreateRotationZ(aim));
        batch.Draw(sprite, feet, null, Color.White, aim, pivot * density, scale / density, SpriteEffects.None, 0);

        if (_confirmingExit)
        {
            float pulse = 0.8f + 0.2f * MathF.Sin((float)time.TotalSeconds * 8f);
            // Head-on, the beam collapses into a bright red point with a lens flare toward the viewer.
            Vector2 flare = source + new Vector2(-12f, 0f);
            batch.Draw(glow, flare, null, Laser * (0.55f * pulse), 0f,
                glow.Bounds.Center.ToVector2(), 0.65f, SpriteEffects.None, 0f);
            Fill(new Rectangle((int)flare.X - 36, (int)flare.Y - 1, 72, 3), Laser * (0.8f * pulse));
            Fill(new Rectangle((int)flare.X - 4, (int)flare.Y - 4, 9, 9), new Color(255, 212, 210));
            Color reticle = Laser * (0.65f * pulse);
            Fill(new Rectangle(454, 239, 17, 2), reticle);
            Fill(new Rectangle(489, 239, 17, 2), reticle);
            Fill(new Rectangle(479, 214, 2, 17), reticle);
            Fill(new Rectangle(479, 249, 2, 17), reticle);
            Fill(new Rectangle(512, 198, 352, 153), Ink);
            Fill(new Rectangle(516, 202, 344, 145), Surface);
            Fill(new Rectangle(516, 202, 344, 3), Laser);
            Text("Exit game?", 547, 226, Color.White, 1.25f);
            Button("Cancel", Cancel, !_exitSelected);
            Button("Exit", Confirm, _exitSelected);
        }
        else
        {
            Vector2 beam = target - source;
            float angle = MathF.Atan2(beam.Y, beam.X);
            batch.Draw(pixel, source, null, Laser * 0.24f, angle, new Vector2(0f, 0.5f),
                new Vector2(beam.Length(), 7f), SpriteEffects.None, 0f);
            batch.Draw(pixel, source, null, Laser, angle, new Vector2(0f, 0.5f),
                new Vector2(beam.Length(), 2f), SpriteEffects.None, 0f);
            Fill(new Rectangle((int)target.X - 3, (int)target.Y - 3, 6, 6), new Color(255, 189, 185));
        }

        batch.End();

        void Fill(Rectangle bounds, Color color) => batch.Draw(pixel, bounds, color);
        void Text(string value, float x, float y, Color color, float size) => MenuFont.Draw(batch, font, value, x, y, color, size);
        void Button(string label, Rectangle bounds, bool active)
        {
            Fill(bounds, active ? Laser : new Color(57, 73, 86));
            bounds.Inflate(-2, -2);
            Fill(bounds, active ? new Color(57, 39, 55) : Surface);
            Text(label, bounds.X + 29, bounds.Y + 8, active ? Gold : Color.White, 1.2f);
        }
    }

    private static MenuCommand[] Options(bool hasProgress) => hasProgress ? SavedGameOptions : NewGameOptions;
    private static Rectangle OptionBounds(int index) => new(483, 146 + 63 * index, 354, 51);
    private static Matrix Layout(Point viewport) => Matrix.CreateScale(viewport.X / 960f, viewport.Y / 480f, 1f);
}
