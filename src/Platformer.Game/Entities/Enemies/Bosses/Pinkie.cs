
using Microsoft.Xna.Framework;
using Platformer.Game.Combat;
using Platformer.Game.Combat.Projectiles;
using Platformer.Game.Entities;
using Platformer.Game.Hazards;
using Platformer.Game.World;

namespace Platformer.Game.Entities.Enemies.Bosses;

public sealed class Pinkie : Enemy
{
    private const float WaveCooldown = 1.5f;
    private const float WaveSpeed = 1200f;
    private const int WaveDamage = 50;
    private const float StompCooldown = 6f;
    private const float StompWindup = 1f / 3f;
    private const float BarrageDuration = 10f;
    private const int SpikeWaveCount = 3;
    private const float SpikeRowInterval = 3.75f;
    private const float BarrageRowInterval = 0.30f;
    private const float BarrageWaveSpeed = 350f;
    private const int BarrageWaveDamage = 25;
    private static readonly int[] BarrageAngles = { -50, -25, 0, 25, 50 };

    private readonly FloatingPlatform _platform;
    private readonly List<FallingSpike> _fallingSpikes = new();
    private float _timeUntilShot = WaveCooldown;
    private float _timeUntilStomp = StompCooldown;
    private float _stompWindupLeft;
    private float _barrageTimeLeft;
    private float _timeUntilRow;
    private int _spikeWavesRemaining;
    private bool _nextStompIsBarrage;

    public IReadOnlyList<FallingSpike> FallingSpikes => _fallingSpikes;
    private Vector2 WaveOrigin => new(Hitbox.Left, Hitbox.Center.Y);

    public Pinkie(
        FloatingPlatform platform,
        int width,
        int height,
        int maxHealth
    ) : base(
        Vector2.Zero,
        width,
        height,
        maxHealth,
        0,
        "Pinkie"
    )
    {
        _platform = platform;
        SyncPosition();
    }

    public override void Update(GameTime gameTime)
    {
        // No gravity or independent movement.
        SyncPosition();
    }

    public Wave? TryFire(GameTime gameTime, Point target)
    {
        if (IsDead || _stompWindupLeft > 0f || _barrageTimeLeft > 0f)
            return null;

        _timeUntilShot -= (float)gameTime.ElapsedGameTime.TotalSeconds;
        if (_timeUntilShot > 0f)
            return null;

        Vector2 origin = WaveOrigin;
        Vector2 direction = new Vector2(target.X, target.Y) - origin;
        if (direction == Vector2.Zero)
            return null;

        _timeUntilShot += WaveCooldown;
        return new Wave(origin, Vector2.Normalize(direction) * WaveSpeed, WaveDamage);
    }

    public bool UpdateStomp(GameTime gameTime, Player player, Rectangle arena, ProjectileManager projectiles)
    {
        if (IsDead)
        {
            _fallingSpikes.Clear();
            return false;
        }

        float elapsed = (float)gameTime.ElapsedGameTime.TotalSeconds;
        foreach (FallingSpike spike in _fallingSpikes)
        {
            spike.Update(elapsed);
            if (spike.Touches(player.Hitbox))
                player.Kill();
        }
        _fallingSpikes.RemoveAll(spike => spike.Bounds.Top >= arena.Bottom);

        if (player.IsDead)
            return false;

        if (_barrageTimeLeft > 0f)
        {
            float activeTime = MathF.Min(elapsed, _barrageTimeLeft);
            _barrageTimeLeft -= activeTime;
            _timeUntilRow -= activeTime;
            while (_timeUntilRow <= 0f && (_barrageTimeLeft > 0f || _timeUntilRow < 0f))
            {
                LaunchBarrageRow(projectiles);
                _timeUntilRow += BarrageRowInterval;
            }
            return false;
        }

        if (_spikeWavesRemaining > 0)
        {
            _timeUntilRow -= elapsed;
            while (_spikeWavesRemaining > 0 && _timeUntilRow <= 0f)
                LaunchSpikeRow(arena);

            return false;
        }

        if (_stompWindupLeft > 0f)
        {
            _stompWindupLeft -= elapsed;
            if (_stompWindupLeft > 0f)
                return false;

            if (_nextStompIsBarrage)
            {
                _barrageTimeLeft = BarrageDuration;
                _timeUntilRow = BarrageRowInterval;
                LaunchBarrageRow(projectiles);
            }
            else
            {
                _spikeWavesRemaining = SpikeWaveCount;
                _timeUntilRow = 0f;
                LaunchSpikeRow(arena);
            }

            _nextStompIsBarrage = !_nextStompIsBarrage;
            _timeUntilStomp = StompCooldown;
            return false;
        }

        _timeUntilStomp -= elapsed;
        if (_timeUntilStomp > 0f)
            return false;

        _stompWindupLeft = StompWindup;
        return true;
    }

    private void LaunchSpikeRow(Rectangle arena)
    {
        const int spacing = 240;
        int row = SpikeWaveCount - _spikeWavesRemaining;
        int startX = arena.Left + 96 + row * (spacing / SpikeWaveCount);

        for (int index = 0; index < 7; index++)
        {
            int x = startX + index * spacing;
            if (x + FallingSpike.Size > arena.Right)
                break;

            int y = arena.Top - FallingSpike.Size - index % 3 * 72;
            _fallingSpikes.Add(new FallingSpike(new Vector2(x, y)));
        }

        _spikeWavesRemaining--;
        _timeUntilRow += SpikeRowInterval;
    }

    private void LaunchBarrageRow(ProjectileManager projectiles)
    {
        foreach (int degrees in BarrageAngles)
        {
            float angle = MathHelper.ToRadians(degrees);
            Vector2 direction = new(-MathF.Cos(angle), MathF.Sin(angle));
            projectiles.Add(new Wave(WaveOrigin, direction * BarrageWaveSpeed, BarrageWaveDamage, lifetime: 6f));
        }
    }

    private void SyncPosition()
    {
        Rectangle platformBounds = _platform.Bounds;
        Vector2 platformPosition = _platform.CollisionPosition;

        Position = new Vector2(
            platformPosition.X + (platformBounds.Width - Width) / 2f,
            platformPosition.Y - Height
        );

        Velocity = Vector2.Zero;
    }

    public override void Reset()
    {
        Health.Reset();
        _timeUntilShot = WaveCooldown;
        _timeUntilStomp = StompCooldown;
        _stompWindupLeft = 0f;
        _barrageTimeLeft = 0f;
        _timeUntilRow = 0f;
        _spikeWavesRemaining = 0;
        _nextStompIsBarrage = false;
        _fallingSpikes.Clear();
        SyncPosition();
    }
}
