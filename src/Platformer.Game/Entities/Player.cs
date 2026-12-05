using Microsoft.Xna.Framework;
using Platformer.Game.Gameplay;
using Platformer.Game.Physics;
using Platformer.Game.World;

namespace Platformer.Game.Entities;

/// <summary>Simulates movement, jumping, support, and health for the player character.</summary>
public class Player
{
    /// <summary>Gets the object position in world pixels.</summary>
    public Vector2 Position { get; private set; }
    /// <summary>Gets the velocity in world pixels per second.</summary>
    public Vector2 Velocity { get; private set; }

    /// <summary>Gets the width of the object.</summary>
    public const int Width = 35;
    /// <summary>Gets the height of the object.</summary>
    public const int Height = 60;
    /// <summary>Gets the center in world space.</summary>
    public Vector2 Center => Position + new Vector2(Width / 2f, Height / 2f);

    internal const float MoveSpeed = 300f;
    private const float GravityAcceleration = Gravity.Acceleration;
    private const float JumpReleaseGravityMultiplier = 2.5f;
    private const float FallGravityMultiplier = 1.5f;

    private const float FirstJumpHeight = 300f;
    private const float SecondJumpHeightRatio = 0.4f;
    private const int MaxJumps = 2;
    private int _jumpsUsed = 0;
    private bool _wasJumpHeld = false;

    /// <summary>Gets whether the player is trying to drop through a platform.</summary>
    public bool WantsToDrop { get; private set; }
    /// <summary>Gets whether the player is supported by a platform.</summary>
    public bool IsGrounded { get; private set; }
    /// <summary>Gets the platform currently supporting the player.</summary>
    public IPlatform? StandingPlatform { get; private set; }

    /// <summary>Gets the current and maximum health state.</summary>
    public Health Health { get; } = new Health(100);
    /// <summary>Gets whether health has reached zero.</summary>
    public bool IsDead => Health.IsDead;
    /// <summary>Occurs on a successful jump. The argument identifies the first jump.</summary>
    public event Action<bool>? Jumped;
    /// <summary>Occurs after the player takes nonlethal damage.</summary>
    public event Action? Hurt;
    /// <summary>Occurs when the character dies.</summary>
    public event Action? Died;

    private float _invulnerabilityTimer = 0f;
    private const float InvulnerabilityDuration = 0.75f;
    private static readonly TimeSpan RegenerationDelay = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan TimePerHealthPoint = TimeSpan.FromSeconds(0.1);
    private TimeSpan _untilRegeneration = RegenerationDelay;
    private TimeSpan _regenerationProgress;

    /// <summary>Gets the current rectangular hitbox in world space.</summary>
    public Rectangle Hitbox => new Rectangle(
        (int)Position.X,
        (int)Position.Y,
        Width,
        Height
    );

    /// <summary>Initializes a new <see cref="Player"/> instance.</summary>
    public Player(Vector2 startPosition)
    {
        Position = startPosition;
        Velocity = Vector2.Zero;
    }

    /// <summary>Applies movement input, jump timing, and gravity for one step.</summary>
    /// <param name="gameTime">The elapsed simulation time for this step.</param>
    /// <param name="input">The movement and jump commands sampled at the start of the step.</param>
    public void Update(GameTime gameTime, PlayerInput input)
    {
        float deltaTime = (float)gameTime.ElapsedGameTime.TotalSeconds;

        _invulnerabilityTimer = MathF.Max(0f, _invulnerabilityTimer - deltaTime);

        if (IsDead)
            return;

        RegenerateHealth(gameTime.ElapsedGameTime);

        float horizontalInput = 0f;

        if (input.MoveLeft)
            horizontalInput -= 1f;

        if (input.MoveRight)
            horizontalInput += 1f;

        Velocity = new Vector2(
            horizontalInput * MoveSpeed,
            Velocity.Y
        );

        WantsToDrop = input.Drop;

        bool jumpHeld = input.Jump;
        bool jumpPressed = jumpHeld && !_wasJumpHeld;

        if (
            jumpPressed && 
            !WantsToDrop &&
            _jumpsUsed < MaxJumps
        )
        {
            Jump();
        }

        float gravityMultiplier = 1f;

        if (Velocity.Y < 0f && !jumpHeld)
        {
            gravityMultiplier = JumpReleaseGravityMultiplier;
        }
        else if (Velocity.Y > 0f)
        {
            gravityMultiplier = FallGravityMultiplier;
        }

        _wasJumpHeld = jumpHeld;

        Velocity = Gravity.Apply(Velocity, deltaTime, gravityMultiplier);

    }

    private void RegenerateHealth(TimeSpan elapsed)
    {
        if (Health.Current == Health.Max)
            return;

        TimeSpan waiting = elapsed < _untilRegeneration ? elapsed : _untilRegeneration;
        _untilRegeneration -= waiting;
        _regenerationProgress += elapsed - waiting;
        int points = (int)(_regenerationProgress.Ticks / TimePerHealthPoint.Ticks);
        if (points == 0)
            return;

        Health.Heal(points);
        _regenerationProgress -= points * TimePerHealthPoint;
    }

    private void Jump()
    {
        bool isFirstJump = _jumpsUsed == 0;
        float jumpHeight = isFirstJump
            ? FirstJumpHeight 
            : FirstJumpHeight * SecondJumpHeightRatio;
        
        float jumpSpeed = MathF.Sqrt(
            2f * GravityAcceleration * jumpHeight
            );
        
        Velocity = new Vector2(Velocity.X, -jumpSpeed);

        _jumpsUsed++;
        IsGrounded = false;
        StandingPlatform = null;
        Jumped?.Invoke(isFirstJump);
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

    /// <summary>Updates grounded state and replenishes jumps on landing.</summary>
    public void SetGrounded(bool grounded)
    {
        IsGrounded = grounded;

        if (grounded)
        {
            _jumpsUsed = 0;
        }
        else if (_jumpsUsed == 0)
        {
            _jumpsUsed = 1;
        }
    }

    /// <summary>Reduces health according to the object's damage rules.</summary>
    public void TakeDamage(int amount)
    {
        if (IsDead || _invulnerabilityTimer > 0f)
            return;
        
        Health.TakeDamage(amount);
        if (amount > 0)
        {
            _untilRegeneration = RegenerationDelay;
            _regenerationProgress = TimeSpan.Zero;
        }

        if (IsDead)
        {
            Died?.Invoke();
        }
        else
        {
            _invulnerabilityTimer = InvulnerabilityDuration;
            if (amount > 0)
                Hurt?.Invoke();
        }
    }

    /// <summary>Immediately sets health to zero.</summary>
    public void Kill()
    {
        if (IsDead)
            return;
        
        Health.Kill();
        Died?.Invoke();
    }

    /// <summary>Restores the character at the designated spawn.</summary>
    public void Respawn(Vector2 position)
    {
        Position = position;
        Velocity = Vector2.Zero;

        Health.Reset();
        _untilRegeneration = RegenerationDelay;
        _regenerationProgress = TimeSpan.Zero;

        IsGrounded = false;
        WantsToDrop = false;
        StandingPlatform = null;

        _jumpsUsed = 1;
        _wasJumpHeld = false;
        _invulnerabilityTimer = 0f;
    }

    /// <summary>Replenishes one spent jump if a jump has been used.</summary>
    public bool RestoreJump()
    {
        if (_jumpsUsed <= 0)
            return false;

        _jumpsUsed--;

        return true;
    }

    /// <summary>Registers or clears the player's support platform.</summary>
    public void SetStandingPlatform(IPlatform? platform)
    {
        StandingPlatform = platform;
    }
}
