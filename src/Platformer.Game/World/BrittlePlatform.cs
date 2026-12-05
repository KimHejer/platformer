using Microsoft.Xna.Framework;

namespace Platformer.Game.World;

/// <summary>Defines a platform that disappears after breaking or expiring.</summary>
public class BrittlePlatform : IPlatform
{
    /// <summary>Gets the rectangle used for collision or activation.</summary>
    public Rectangle Bounds { get; }
    /// <summary>Gets whether the platform only supports actors from above.</summary>
    public bool IsOneWay => _lifetime.HasValue;
    /// <summary>Gets whether the platform has started its break delay.</summary>
    public bool IsBreaking { get; private set;}
    /// <summary>Gets whether the object is currently active.</summary>
    public bool IsActive { get; private set; } = true;

    private const float BreakDelay = 0.12f;
    private readonly float? _lifetime;
    private float _breakTimer;

    /// <summary>Initializes a new <see cref="BrittlePlatform"/> instance.</summary>
    public BrittlePlatform(int x, int y, int width, int height, float? lifetime = null)
    {
        Bounds = new Rectangle(x, y, width, height);
        _lifetime = lifetime;
    }

    /// <summary>Begins the break-on-contact platform's countdown.</summary>
    public void StartBreaking()
    {
        if (!IsActive || IsBreaking || _lifetime.HasValue)
            return;
        
        IsBreaking = true;
        _breakTimer = 0f;
    }

    /// <summary>Advances the object by one simulation step.</summary>
    public void Update(GameTime gameTime)
    {
        if (!IsActive || (!IsBreaking && !_lifetime.HasValue))
            return;

            float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;

            _breakTimer += dt;

        if (_breakTimer >= (_lifetime ?? BreakDelay))
        {
            IsActive = false;
            IsBreaking = false;
        }
    }

    /// <summary>Restores the platform and clears its break timer.</summary>
    public void ReActivate()
    {
        IsActive = true;
        IsBreaking = false;
        _breakTimer = 0f;
    }
}
