using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Platformer.Game.Graphics;

/// <summary>Draws text from the shared bitmap menu font.</summary>
internal static class MenuFont
{
    internal const int GlyphWidth = 12;
    internal const int GlyphHeight = 24;

    internal static void Draw(SpriteBatch batch, Texture2D font, string text, float x, float y, Color color, float scale)
    {
        foreach (char character in text)
        {
            int index = character is >= ' ' and <= '~' ? character - ' ' : '?' - ' ';
            Rectangle source = new(index % 16 * GlyphWidth, index / 16 * GlyphHeight, GlyphWidth, GlyphHeight);
            batch.Draw(font, new Vector2(x, y), source, color, 0f, Vector2.Zero, scale, SpriteEffects.None, 0f);
            x += GlyphWidth * scale;
        }
    }
}
