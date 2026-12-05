using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Platformer.Game.Graphics;

/// <summary>Renders in-world health bars for actors.</summary>
public static class HealthBarRenderer
{
    private const int BarWidth = 40;
    internal const int BarHeight = 5;
    private const int VerticalOffset = 12;

    /// <summary>Draws the object using the supplied sprite batch.</summary>
    public static void Draw(
        SpriteBatch spriteBatch,
        Texture2D pixel,
        Rectangle hitbox,
        int currentHealth,
        int maxHealth
    )
    {
        DrawAt(spriteBatch, pixel,
            new Rectangle(hitbox.Center.X - BarWidth / 2, hitbox.Top - VerticalOffset, BarWidth, BarHeight),
            currentHealth, maxHealth);
    }

    internal static void DrawAt(
        SpriteBatch spriteBatch, Texture2D pixel, Rectangle background, int currentHealth, int maxHealth)
    {
        if (maxHealth <= 0 || currentHealth >= maxHealth)
            return;

        float healthRatio = MathHelper.Clamp(
            (float)currentHealth / maxHealth,
            0f,
            1f
        );

        Rectangle foreground = background;
        foreground.Width = (int)(background.Width * healthRatio);

        // Greyed out missing health
        spriteBatch.Draw(
            pixel,
            background,
            Color.DarkSlateGray
        );

        Color healthColor = healthRatio switch
        {
            > 0.5f => Color.LimeGreen,
            > 0.25f => Color.Gold,
            _ => Color.Red
        };

        spriteBatch.Draw(
            pixel,
            foreground,
            healthColor
        );
    }
}
