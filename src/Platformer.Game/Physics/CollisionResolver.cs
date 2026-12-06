using Microsoft.Xna.Framework;

using Platformer.Game.Entities;
using Platformer.Game.World;
using Platformer.Game.Entities.Enemies;

namespace Platformer.Game.Physics;

/// <summary>Resolves character motion against platform geometry.</summary>
public static class CollisionResolver
{
    /// <summary>Moves the actor and resolves collisions with the supplied platforms.</summary>
    public static void Move(
        Player player,
        IReadOnlyList<IPlatform> platforms,
        float deltaTime)
    {
        Vector2 position = player.Position;
        Vector2 velocity = player.Velocity;

        IPlatform? previousSupport = player.StandingPlatform;

        Vector2 carry = GetPlatformMovement(player);

        // Detach when the player jumps or drops through.
        if (player.WantsToDrop || velocity.Y < 0f)
        {
            previousSupport = null;
            carry = Vector2.Zero;
        }

        // Include platform displacement in horizontal movement.
        float requestedMoveX = velocity.X * deltaTime + carry.X;
        float moveX = requestedMoveX;

        for (int i = 0; i < platforms.Count && moveX != 0f; i++)
        {
            IPlatform platform = platforms[i];
            if (platform.IsOneWay)
                continue;

            if (platform is BrittlePlatform brittle && !brittle.IsActive)
                continue;

            Rectangle bounds = platform.Bounds;

            bool verticalOverlap =
                position.Y < bounds.Bottom &&
                position.Y + Player.Height > bounds.Top;

            if (!verticalOverlap)
                continue;

            if (moveX > 0f)
            {
                float playerRight = position.X + Player.Width;

                if (playerRight <= bounds.Left &&
                    playerRight + moveX >= bounds.Left)
                {
                    moveX = Math.Min(
                        moveX,
                        bounds.Left - playerRight
                    );
                }
            }
            else if (moveX < 0f)
            {
                float playerLeft = position.X;

                if (playerLeft >= bounds.Right &&
                    playerLeft + moveX <= bounds.Right)
                {
                    moveX = Math.Max(
                        moveX,
                        bounds.Right - playerLeft
                    );
                }
            }
        }

        if (moveX != requestedMoveX)
            velocity.X = 0f;

        position.X += moveX;

        float requestedMoveY = velocity.Y * deltaTime + carry.Y;
        float moveY = requestedMoveY;

        IPlatform? landingPlatform = null;
        bool grounded = false;

        for (int i = 0; i < platforms.Count; i++)
        {
            IPlatform platform = platforms[i];
            if (platform.IsOneWay && player.WantsToDrop)
                continue;

            if (platform is BrittlePlatform brittle && !brittle.IsActive)
                continue;

            Rectangle bounds = platform.Bounds;
            FloatingPlatform? moving = platform as FloatingPlatform;
            Vector2 platformPosition = moving?.CollisionPosition ?? bounds.Location.ToVector2();
            float platformTop = platformPosition.Y;

            bool horizontalOverlap =
                position.X < platformPosition.X + bounds.Width &&
                position.X + Player.Width > platformPosition.X;

            if (!horizontalOverlap)
                continue;

            float playerBottom = position.Y + Player.Height;
            float previousTop = platformTop - (moving?.Delta.Y ?? 0f);

            if (platform == previousSupport &&
                velocity.Y >= 0f)
            {
                bool wasStanding =
                    MathF.Abs(playerBottom - previousTop) <= 2f;

                if (wasStanding)
                {
                    float allowedMoveY = platformTop - playerBottom;

                    if (allowedMoveY <= moveY)
                    {
                        moveY = allowedMoveY;
                        landingPlatform = platform;
                        grounded = true;
                    }
                }
            }

            if (velocity.Y >= 0f)
            {
                float relativeMoveY =
                    velocity.Y * deltaTime +
                    previousTop - platformTop;

                bool crossedTop =
                    playerBottom <= previousTop + 0.01f &&
                    playerBottom + relativeMoveY >= previousTop;

                if (crossedTop)
                {
                    float allowedMoveY =
                        platformTop - playerBottom;

                    if (allowedMoveY < moveY ||
                        (allowedMoveY == moveY && (landingPlatform == null || landingPlatform != previousSupport)))
                    {
                        moveY = allowedMoveY;
                        landingPlatform = platform;
                        grounded = true;
                    }
                }
            }
            else if (!platform.IsOneWay)
            {
                float playerTop = position.Y;

                if (playerTop >= bounds.Bottom &&
                    playerTop + moveY <= bounds.Bottom)
                {
                    moveY = Math.Max(
                        moveY,
                        bounds.Bottom - playerTop
                    );

                    velocity.Y = 0f;
                }
            }
        }

        position.Y += moveY;

        if (grounded)
        {
            velocity.Y = 0f;

            if (landingPlatform is BrittlePlatform brittle)
                brittle.StartBreaking();
        }

        player.SetPosition(position);
        player.SetVelocity(velocity);
        player.SetGrounded(grounded);
        player.SetStandingPlatform(
            grounded ? landingPlatform : null
        );
    }

    /// <summary>Moves the actor and resolves collisions with the supplied platforms.</summary>
    public static void Move(
        Enemy enemy,
        IReadOnlyList<IPlatform> platforms,
        float deltaTime
    )
    {
        if (enemy.IsDead)
            return;
        
        Vector2 position = enemy.Position;
        Vector2 velocity = enemy.Velocity;

        float moveY = velocity.Y * deltaTime;

        if (moveY > 0f)
        {
            float enemyBottom = position.Y + enemy.Height;
            float enemyRight = position.X + enemy.Width;
            for (int i = 0; i < platforms.Count && moveY > 0f; i++)
            {
                IPlatform platform = platforms[i];
                if (platform is BrittlePlatform brittle && !brittle.IsActive)
                    continue;
                
                Rectangle bounds = platform.Bounds;

                bool horizontalOverlap =
                    position.X < bounds.Right &&
                    enemyRight > bounds.Left;

                if (!horizontalOverlap)
                    continue;
                
                if (enemyBottom <= bounds.Top &&
                    enemyBottom + moveY >= bounds.Top)
                {
                    float allowedMoveY = bounds.Top - enemyBottom;

                    if (allowedMoveY <= moveY)
                    {
                        moveY = allowedMoveY;
                    }
                }
            }
        }

        if (moveY != velocity.Y * deltaTime)
        {
            velocity.Y = 0f;
        }

        position.Y += moveY;

        enemy.SetPosition(position);
        enemy.SetVelocity(velocity);
    }

    private static Vector2 GetPlatformMovement(Player player)
    {
        if (player.StandingPlatform is not FloatingPlatform moving)
            return Vector2.Zero;
        
        if (!player.IsGrounded || player.WantsToDrop)
            return Vector2.Zero;
        
        if (player.Velocity.Y <0f)
            return Vector2.Zero;
        
        return moving.Delta;
    }
}
