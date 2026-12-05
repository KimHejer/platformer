using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Platformer.Game.Combat.Projectiles;

/// <summary>Defines common movement, collision, and lifetime state for projectiles.</summary>
public abstract class Projectile
{
    /// <summary>Gets the object position in world pixels.</summary>
    public Vector2 Position { get; protected set; }
    /// <summary>Gets the velocity in world pixels per second.</summary>
    public Vector2 Velocity { get; protected set; }

    /// <summary>Gets the width of the object.</summary>
    public int Width { get; }
    /// <summary>Gets the height of the object.</summary>
    public int Height { get; }
    /// <summary>Gets the damage applied to a target.</summary>
    public int Damage { get; protected set; }

    /// <summary>Gets whether the object is currently active.</summary>
    public bool IsActive { get; protected set; } = true;

    /// <summary>Gets the current rectangular hitbox in world space.</summary>
    public Rectangle Hitbox => new(
            (int)Position.X,
            (int)Position.Y,
            Width,
            Height
    );

    /// <summary>Initializes a new <see cref="Projectile"/> instance.</summary>
    protected Projectile(
        Vector2 position,
        Vector2 velocity,
        int width,
        int height,
        int damage
    )
    {
        Position = position;
        Velocity = velocity;
        Width = width;
        Height = height;
        Damage = damage;
    }
    /// <summary>Advances the projectile using its current velocity.</summary>
    public virtual void Update(GameTime gameTime)
    {
        float deltaTime = (float)gameTime.ElapsedGameTime.TotalSeconds;
        Position += Velocity * deltaTime;
    }

    /// <summary>Marks the projectile inactive after an impact.</summary>
    public virtual void OnCollision()
    {
        IsActive = false;
    }

    /// <summary>Draws the object using the supplied sprite batch.</summary>
    public abstract void Draw(SpriteBatch spriteBatch, Texture2D pixel);
}