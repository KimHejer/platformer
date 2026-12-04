using Microsoft.Xna.Framework;

namespace Platformer.Game.World;

public class BrittlePlatform : IPlatform
{
    public Rectangle Bounds { get; }
    public bool IsOneWay => _lifetime.HasValue;
    public bool IsBreaking { get; private set;}
    public bool IsActive { get; private set; } = true;

    private const float BreakDelay = 0.12f;
    private readonly float? _lifetime;
    private float _breakTimer;

    public BrittlePlatform(int x, int y, int width, int height, float? lifetime = null)
    {
        Bounds = new Rectangle(x, y, width, height);
        _lifetime = lifetime;
    }

    public void StartBreaking()
    {
        if (!IsActive || IsBreaking || _lifetime.HasValue)
            return;
        
        IsBreaking = true;
        _breakTimer = 0f;
    }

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

    public void ReActivate()
    {
        IsActive = true;
        IsBreaking = false;
        _breakTimer = 0f;
    }
}
