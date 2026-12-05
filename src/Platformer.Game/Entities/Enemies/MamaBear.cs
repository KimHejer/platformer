using Microsoft.Xna.Framework;
using Platformer.Game.Physics;

namespace Platformer.Game.Entities.Enemies;

/// <summary>Represents the bear pursuer that ignores terrain during the chase.</summary>
public sealed class MamaBear
{
    private const float MinimumJumpHeight = 16f;
    private const int SpawnClearance = 36;
    private float _verticalSpeed;

    /// <summary>Gets the width of the object.</summary>
    public int Width => 124;
    /// <summary>Gets the height of the object.</summary>
    public int Height => 78;
    /// <summary>Gets the object position in world pixels.</summary>
    public Vector2 Position { get; private set; }
    /// <summary>Gets whether the sprite faces right.</summary>
    public bool FacingRight { get; private set; } = true;
    /// <summary>Gets the current rectangular hitbox in world space.</summary>
    public Rectangle Hitbox => new((int)Position.X, (int)Position.Y, Width, Height);

    /// <summary>Initializes a new <see cref="MamaBear"/> instance.</summary>
    public MamaBear(float viewLeft, Player player)
    {
        float spawnX = Math.Min(viewLeft, player.Position.X - Width - SpawnClearance);
        Position = new Vector2(spawnX, player.Center.Y - Height / 2f);
    }

    /// <summary>Advances pursuit using the camera floor and kills the player on contact.</summary>
    public void Chase(GameTime gameTime, Player player, float viewBottom)
    {
        float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
        Vector2 center = Position + new Vector2(Width / 2f, Height / 2f);
        Vector2 offset = player.Center - center;
        if (MathF.Abs(offset.X) > 2f)
            FacingRight = offset.X > 0f;

        float floorY = viewBottom - Height;
        float y = Position.Y;
        if (y >= floorY)
        {
            y = floorY;
            _verticalSpeed = 0f;

            float jumpHeight = floorY + Height / 2f - player.Center.Y;
            if (jumpHeight > MinimumJumpHeight)
                _verticalSpeed = -MathF.Sqrt(2f * Gravity.Acceleration * (jumpHeight + 32f));
        }

        float nextY = y + (_verticalSpeed + Gravity.Acceleration * dt / 2f) * dt;
        _verticalSpeed = nextY >= floorY ? 0f : _verticalSpeed + Gravity.Acceleration * dt;
        float travel = Player.MoveSpeed * dt;
        Position = new Vector2(Position.X + Math.Clamp(offset.X, -travel, travel), Math.Min(nextY, floorY));

        if (Hitbox.Intersects(player.Hitbox))
            player.Kill();
    }
}
