using Microsoft.Xna.Framework;
using Platformer.Game.Physics;

namespace Platformer.Game.Entities.Enemies;

/// <summary>Defines shared health, movement, and collision state for enemies.</summary>
public abstract class Enemy
{
    /// <summary>Gets the object position in world pixels.</summary>
    public Vector2 Position { get; protected set; }
    /// <summary>Gets the velocity in world pixels per second.</summary>
    public Vector2 Velocity { get; protected set; }

    /// <summary>Gets the width of the object.</summary>
    public int Width { get; }
    /// <summary>Gets the height of the object.</summary>
    public int Height { get; }

    /// <summary>Gets the current and maximum health state.</summary>
    public Health Health { get; }

    /// <summary>Gets the damage dealt on contact with the player.</summary>
    public int ContactDamage { get; }

    /// <summary>Gets whether health has reached zero.</summary>
    public bool IsDead => Health.IsDead;
    /// <summary>Occurs when the character dies.</summary>
    public event Action? Died;

    /// <summary>Gets the sprite asset family.</summary>
    public string SpriteName { get; }

    /// <summary>Gets the current rectangular hitbox in world space.</summary>
    public Rectangle Hitbox => new(
        (int)Position.X,
        (int)Position.Y,
        Width,
        Height
    );

    /// <summary>Initializes a new <see cref="Enemy"/> instance.</summary>
    protected Enemy(
        Vector2 position,
        int width,
        int height,
        int maxHealth,
        int contactDamage,
        string spriteName
    )
    {
        Position = position;
        Width = width;
        Height = height;
        Health = new Health(maxHealth);
        ContactDamage = contactDamage;
        SpriteName = spriteName;
    }

    /// <summary>Advances the object by one simulation step.</summary>
    public virtual void Update(GameTime gameTime)
    {
        if (IsDead)
            return;
        
        float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;

        Velocity = Gravity.Apply(Velocity, dt);
    }

    /// <summary>Reduces health according to the object's damage rules.</summary>
    public void TakeDamage(int amount)
    {
        if (IsDead)
            return;

        Health.TakeDamage(amount);
        if (IsDead)
            Died?.Invoke();
    }

    /// <summary>Updates the world position.</summary>
    public void SetPosition(Vector2 position)
    {
        Position = position;
    }

    /// <summary>Updates the world velocity.</summary>
    public void SetVelocity(Vector2 velocity)
    {
        Velocity = velocity;
    }

    /// <summary>Immediately sets health to zero.</summary>
    public virtual void Kill()
    {
        if (IsDead)
            return;

        Health.Kill();
        Died?.Invoke();
    }

    /// <summary>Restores the initial state.</summary>
    public abstract void Reset();
}
