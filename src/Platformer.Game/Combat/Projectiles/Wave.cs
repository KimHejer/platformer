using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Platformer.Game.Hazards;

namespace Platformer.Game.Combat.Projectiles;

/// <summary>Represents a shaped attack whose damage scales with hitbox overlap.</summary>
public sealed class Wave : Projectile
{
    private const int Span = 56;
    private const int Thickness = 12;
    private const int RimThickness = 6;
    private static readonly Color WaveRed = new(186, 38, 64);
    private static readonly Color WaveHighlight = new(255, 157, 111);
    private static readonly Rectangle[] RightShape = CreateShape(horizontal: true, positive: true);
    private static readonly Rectangle[] LeftShape = CreateShape(horizontal: true, positive: false);
    private static readonly Rectangle[] DownShape = CreateShape(horizontal: false, positive: true);
    private static readonly Rectangle[] UpShape = CreateShape(horizontal: false, positive: false);
    private static readonly int ShapeArea = RightShape.Sum(strip => strip.Width * strip.Height);
    private readonly Rectangle[] _shape;
    private readonly bool _horizontal;
    private readonly bool _positive;
    private float _remainingLifetime;
    private int _peakOverlap;

    /// <summary>Initializes a new <see cref="Wave"/> instance.</summary>
    public Wave(Vector2 center, Vector2 velocity, int damage, float lifetime = 3f)
        : this(center, velocity, damage, lifetime, MathF.Abs(velocity.X) >= MathF.Abs(velocity.Y))
    {
    }

    private Wave(Vector2 center, Vector2 velocity, int damage, float lifetime, bool travelsMostlyHorizontally)
        : base(center, velocity, travelsMostlyHorizontally ? Thickness : Span,
            travelsMostlyHorizontally ? Span : Thickness, damage)
    {
        Position -= new Vector2(Width, Height) / 2f;
        _remainingLifetime = lifetime;
        _horizontal = travelsMostlyHorizontally;
        _positive = (_horizontal ? velocity.X : velocity.Y) >= 0f;
        _shape = _horizontal
            ? (_positive ? RightShape : LeftShape)
            : (_positive ? DownShape : UpShape);
    }

    /// <inheritdoc/>
    public override void Update(GameTime gameTime)
    {
        base.Update(gameTime);
        _remainingLifetime -= (float)gameTime.ElapsedGameTime.TotalSeconds;
        if (_remainingLifetime <= 0f)
            OnCollision();
    }

    /// <summary>Tracks the deepest overlap and returns damage when the hit resolves.</summary>
    public int ResolveHit(Rectangle target, bool blocked)
    {
        int overlapArea = blocked ? 0 : GetOverlapArea(target);
        _peakOverlap = Math.Max(_peakOverlap, overlapArea);

        // Let the wave pass through the target to measure its deepest overlap.
        if (_peakOverlap == 0 || (overlapArea > 0 && IsActive && _peakOverlap < ShapeArea))
            return 0;

        OnCollision();
        return (int)MathF.Ceiling(Damage * (_peakOverlap / (float)ShapeArea));
    }

    /// <summary>Tests whether the supplied target overlaps the hazard.</summary>
    public bool Touches(Rectangle target) => GetOverlapArea(target) > 0;

    /// <summary>Tests whether the supplied target overlaps the hazard.</summary>
    public bool Touches(Spike spike)
    {
        Rectangle bounds = Hitbox;
        if (!spike.Touches(bounds))
            return false;

        foreach (Rectangle strip in _shape)
        {
            if (spike.Touches(AtPosition(strip, bounds)))
                return true;
        }

        return false;
    }

    private int GetOverlapArea(Rectangle target)
    {
        Rectangle bounds = Hitbox;
        if (!bounds.Intersects(target))
            return 0;

        int area = 0;
        foreach (Rectangle strip in _shape)
        {
            Rectangle overlap = Rectangle.Intersect(AtPosition(strip, bounds), target);
            area += overlap.Width * overlap.Height;
        }

        return area;
    }

    private static Rectangle AtPosition(Rectangle strip, Rectangle bounds)
    {
        strip.Offset(bounds.X, bounds.Y);
        return strip;
    }

    // Keep the curved leading rim of the half ellipse and leave its interior open.
    private static Rectangle[] CreateShape(bool horizontal, bool positive)
    {
        var strips = new List<Rectangle>();
        int start = 0;
        while (start < Span)
        {
            int depth = EllipseDepth(start);
            int end = start + 1;
            while (end < Span && EllipseDepth(end) == depth)
                end++;

            int rimDepth = Math.Min(RimThickness, depth);
            int offset = positive ? depth - rimDepth : Thickness - depth;
            strips.Add(horizontal
                ? new Rectangle(offset, start, rimDepth, end - start)
                : new Rectangle(start, offset, end - start, rimDepth));
            start = end;
        }
        return strips.ToArray();
    }

    private static int EllipseDepth(int row)
    {
        float across = (row + 0.5f - Span / 2f) / (Span / 2f);
        return (int)MathF.Round(Thickness * MathF.Sqrt(1f - across * across));
    }

    /// <inheritdoc/>
    public override void Draw(SpriteBatch spriteBatch, Texture2D pixel)
    {
        Rectangle bounds = Hitbox;
        foreach (Rectangle strip in _shape)
        {
            Rectangle band = AtPosition(strip, bounds);
            spriteBatch.Draw(pixel, band, WaveRed);
            const int highlightThickness = 1;
            if (_horizontal)
            {
                band.X = _positive ? band.Right - highlightThickness : band.X;
                band.Width = highlightThickness;
            }
            else
            {
                band.Y = _positive ? band.Bottom - highlightThickness : band.Y;
                band.Height = highlightThickness;
            }
            spriteBatch.Draw(pixel, band, WaveHighlight);
        }
    }
}
