using Microsoft.Xna.Framework;

namespace Platformer.Game.Gameplay.Interactables;

/// <summary>Defines a cooldown-based pickup that replenishes a jump.</summary>
public class JumpRestore
{
    /// <summary>Gets the object position in world pixels.</summary>
    public Vector2 Position { get; }
    /// <summary>Gets the trigger radius in world pixels.</summary>
    public float Radius { get; }

    /// <summary>Gets whether the object is currently active.</summary>
    public bool IsActive { get; private set; } = true;
    private const float RestoreDelay = 1f;
    private float _restoreCooldown;

    /// <summary>Initializes a new <see cref="JumpRestore"/> instance.</summary>
    public JumpRestore(Vector2 position, float radius)
    {
        Position = position;
        Radius = radius;
    }

    /// <summary>Advances the object by one simulation step.</summary>
    public void Update(GameTime gameTime)
    {
        if (IsActive)
            return;
        
        float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;

        _restoreCooldown += dt;

        if (_restoreCooldown >= RestoreDelay)
        {
            ReActivate();
        }
    }

    /// <summary>Consumes the pickup and starts its reactivation timer.</summary>
    public void Activate()
    {
        if (!IsActive)
            return;
        
        IsActive = false;
        _restoreCooldown = 0f;
    }

    private void ReActivate()
    {
        _restoreCooldown = 0f;
        IsActive = true;
    }

    /// <summary>Tests whether the supplied target overlaps the hazard.</summary>
    public bool Touches(Rectangle hitbox)
    {
        float closestX = MathHelper.Clamp(
            Position.X,
            hitbox.Left,
            hitbox.Right
        );

        float closestY = MathHelper.Clamp(
            Position.Y,
            hitbox.Top,
            hitbox.Bottom
        );

        float dx = Position.X - closestX;
        float dy = Position.Y - closestY;

        return dx * dx + dy * dy <= Radius * Radius;
    }
}