using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Platformer.Game.Graphics;

/// <summary>Draws one world-space marker per magazine slot above the player.</summary>
internal static class AmmoBarRenderer
{
    private const int MarkerWidth = 6;
    private const int MarkerGap = 2;
    private const int Padding = 2;
    internal const int Height = 9;

    internal static int Width(int capacity) =>
        capacity * (MarkerWidth + MarkerGap) - MarkerGap + 2 * Padding;

    /// <summary>Draws filled markers for loaded rounds and darker markers for empty slots.</summary>
    public static void Draw(SpriteBatch batch, Texture2D pixel, Point topLeft, int remaining, int capacity)
    {
        batch.Draw(pixel, new Rectangle(topLeft.X, topLeft.Y, Width(capacity), Height), new Color(26, 20, 30));

        for (int index = 0; index < capacity; index++)
        {
            Color fill = index < remaining ? new Color(255, 202, 105) : new Color(79, 61, 68);
            int left = topLeft.X + Padding + index * (MarkerWidth + MarkerGap);
            batch.Draw(pixel, new Rectangle(left, topLeft.Y + Padding, MarkerWidth, Height - 2 * Padding), fill);
        }
    }
}
