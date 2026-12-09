using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Platformer.Game.Graphics;
using Platformer.Game.Settings;

namespace Platformer.Game.Menus;

internal enum MenuCommand { None, Gameplay, Play, Continue, Settings, Exit, SaveGame }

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
    private static readonly Color LaserCore = new(255, 109, 113);
    private static readonly Vector2 CharacterFeet = new(204, 366);
    private static readonly Vector2 SpriteFeet = new(96, 96);
    private const float CharacterScale = 3.6f;
    private const int TargetInset = 86;
    private Point? _pointer;
    private int _selected;
    private bool _confirmingExit;
    private bool _exitSelected;
    private TimeSpan? _lastDrawTime;
    private float? _aimY;
    private float _viewerAim;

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
            Button(options[row].ToString(), bounds, row == selected && !_confirmingExit, textInset: TargetInset + 17);
        }

        Texture2D sprite = sprites.AimPortrait(character);
        float density = sprite.Width / 192f;
        batch.Draw(sprite, CharacterFeet, null, Color.White, 0f, SpriteFeet * density,
            CharacterScale / density, SpriteEffects.None, 0f);
        Vector2 source = CharacterFeet + (Emitter(character) - SpriteFeet) * CharacterScale;
        Rectangle selectedBounds = OptionBounds(selected);
        float aimY = UpdateAim(selectedBounds.Center.Y, time);
        DrawLaser(batch, pixel, glow, source, new Vector2(selectedBounds.Left + TargetInset, aimY));
        if (_confirmingExit)
        {
            Color reticle = Laser * (0.65f * _viewerAim);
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

        batch.End();

        void Fill(Rectangle bounds, Color color) => batch.Draw(pixel, bounds, color);
        void Text(string value, float x, float y, Color color, float size) => MenuFont.Draw(batch, font, value, x, y, color, size);
        void Button(string label, Rectangle bounds, bool active, int textInset = 29)
        {
            Fill(bounds, active ? Laser : new Color(57, 73, 86));
            bounds.Inflate(-2, -2);
            Fill(bounds, active ? new Color(57, 39, 55) : Surface);
            Text(label, bounds.X + textInset, bounds.Y + 8, active ? Gold : Color.White, 1.2f);
        }
    }


    private float UpdateAim(float rowCenter, TimeSpan time)
    {
        float elapsed = _lastDrawTime is { } previous
            ? Math.Clamp((float)(time - previous).TotalSeconds, 0f, 0.05f)
            : 0f;
        _lastDrawTime = time;
        float next = MathHelper.Lerp(_aimY ?? rowCenter, rowCenter, 1f - MathF.Exp(-elapsed * 25f));
        float aimY = MathF.Abs(next - rowCenter) < 0.25f ? rowCenter : next;
        _aimY = aimY;
        _viewerAim = MathHelper.Clamp(_viewerAim + elapsed * (_confirmingExit ? 7f : -7f), 0f, 1f);
        return aimY;
    }

    private void DrawLaser(SpriteBatch batch, Texture2D pixel, Texture2D glow, Vector2 source, Vector2 target)
    {
        // The head-on beam contracts into a bright point at its source.
        float depth = MathHelper.SmoothStep(0f, 1f, _viewerAim);
        Vector2 end = Vector2.Lerp(target, source, depth);
        Vector2 beam = end - source;
        float length = beam.Length();
        float angle = MathF.Atan2(beam.Y, beam.X);
        Vector2 beamOrigin = new(0f, 0.5f);

        batch.Draw(pixel, source, null, Laser * 0.18f, angle, beamOrigin,
            new Vector2(length, 4f), SpriteEffects.None, 0f);
        batch.Draw(pixel, source, null, LaserCore * 0.92f, angle, beamOrigin,
            new Vector2(length, 1.5f), SpriteEffects.None, 0f);

        float radius = MathHelper.Lerp(9f, 45f, depth);
        batch.Draw(glow, end, null, Laser * MathHelper.Lerp(0.75f, 1f, depth), 0f,
            glow.Bounds.Center.ToVector2(), 2f * radius / glow.Width, SpriteEffects.None, 0f);
        float dot = MathHelper.Lerp(3f, 7f, depth);
        batch.Draw(pixel, end, null, new Color(255, 199, 193), 0f, new Vector2(0.5f),
            new Vector2(dot), SpriteEffects.None, 0f);
    }

    // Anchors are in the 192 by 104 pose canvas, independent of the texture's pixel density.
    private static Vector2 Emitter(PlayerCharacter character) => character switch
    {
        PlayerCharacter.Kix => KixMuzzles.Standing,
        PlayerCharacter.Henny => new(128, 55),
        PlayerCharacter.Mazo => new(132, 52),
        PlayerCharacter.Mathilej => new(124, 48),
        PlayerCharacter.Flart => new(141, 59),
        PlayerCharacter.Byggmester => new(125, 54.5f),
        _ => throw new ArgumentOutOfRangeException(nameof(character))
    };
    private static MenuCommand[] Options(bool hasProgress) => hasProgress ? SavedGameOptions : NewGameOptions;
    private static Rectangle OptionBounds(int index) => new(483, 146 + 63 * index, 354, 51);
    private static Matrix Layout(Point viewport) => Matrix.CreateScale(viewport.X / 960f, viewport.Y / 480f, 1f);
}
