using System.Text.RegularExpressions;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Platformer.Game.Settings;
using Platformer.Game.World.Tiled;

namespace Platformer.Game.Graphics;

/// <summary>Draws authored map hints using the current control bindings.</summary>
internal sealed partial class TiledLabelRenderer(Texture2D font, GameSettings settings)
{
    private readonly List<(Rectangle Bounds, float Scale, string[] Lines)> _labels = new();
    private TiledMapData? _map;
    private Dictionary<GameAction, Keys>? _bindings;

    internal void Draw(SpriteBatch batch, Texture2D pixel, TiledMapData? map, Vector2 camera, Point viewport)
    {
        if (map is null || map.Labels.Count == 0)
            return;

        if (_map != map || _bindings != settings.Bindings)
        {
            _map = map;
            _bindings = settings.Bindings;
            _labels.Clear();
            foreach (TiledMapData.Label label in map.Labels)
            {
                float scale = Math.Clamp(label.PixelSize, 12, 60) / (float)MenuFont.GlyphHeight;
                string content = BindingToken().Replace(label.Text, match =>
                    Enum.TryParse(match.Groups[1].Value, out GameAction action) && settings.Bindings.ContainsKey(action)
                        ? settings.KeyFor(action).ToString()
                        : match.Value);
                string[] lines = content.Split('\n', StringSplitOptions.TrimEntries);
                Rectangle bounds = new((int)label.Position.X, (int)label.Position.Y,
                    (int)MathF.Ceiling(lines.Max(line => line.Length) * MenuFont.GlyphWidth * scale) + 24,
                    (int)MathF.Ceiling(lines.Length * MenuFont.GlyphHeight * scale) + 16);
                _labels.Add((bounds, scale, lines));
            }
        }

        Rectangle view = new(camera.ToPoint(), viewport);
        foreach (var (bounds, scale, lines) in _labels)
        {
            if (!bounds.Intersects(view))
                continue;

            batch.Draw(pixel, bounds, new Color(15, 23, 34) * 0.92f);
            batch.Draw(pixel, new Rectangle(bounds.X, bounds.Y, 3, bounds.Height), new Color(89, 145, 154));
            float y = bounds.Y + 7;
            foreach (string line in lines)
            {
                MenuFont.Draw(batch, font, line, bounds.X + 12, y, new Color(222, 237, 235), scale);
                y += MenuFont.GlyphHeight * scale;
            }
        }
    }

    [GeneratedRegex("\\{([A-Za-z]+)\\}")]
    private static partial Regex BindingToken();
}
