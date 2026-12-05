
using Microsoft.Xna.Framework;
using Platformer.Game.Combat;
using Platformer.Game.Combat.Projectiles;
using Platformer.Game.Entities;
using Platformer.Game.Hazards;
using Platformer.Game.World;

namespace Platformer.Game.Entities.Enemies.Bosses;

/// <summary>Identifies the attack telegraphed by Pinkie's stomp.</summary>
public enum PinkieStompPhase
{
    /// <summary>Launch falling spike rows.</summary>
    Spikes,
    /// <summary>Launch repeated volleys of waves.</summary>
    WaveBarrage,
    /// <summary>Launch spikes and waves together.</summary>
    Combined
}

/// <summary>Controls Pinkie's attack timing, bed position, and rage state.</summary>
public sealed class Pinkie : Enemy
{
    private const float WaveCooldown = 1.5f;
    private const float WaveSpeed = 1200f;
    private const int WaveDamage = 50;
    private const float RageWaveSpeedMultiplier = 1.25f;
    private const float RageDamageMultiplier = 1.5f;
    private const float StompCooldown = 6f;
    private const float NormalStompRecovery = 9f;
    private const float StompWindup = 1f / 3f;
    private const float BarrageDuration = 10f;
    private const int SpikeWaveCount = 3;
    private const float SpikeRowInterval = 3.75f;
    private const float BarrageRowInterval = 0.38f;
    private const float BarrageWaveSpeed = 350f;
    private const int BarrageWaveDamage = 25;
    private static readonly int[] BarrageAngles = { -64, -32, 0, 32, 64 };

    private readonly FloatingPlatform _platform;
    private readonly List<FallingSpike> _fallingSpikes = new();
    private float _timeUntilShot = WaveCooldown;
    private float _timeUntilStomp = StompCooldown;
    private float _stompWindupLeft;
    private float _barrageTimeLeft;
    private float _timeUntilBarrageRow;
    private float _timeUntilSpikeRow;
    private int _spikeWavesRemaining;
    private bool _nextStompIsBarrage;
    private PinkieStompPhase _pendingPhase;
    private bool _rageRoarPlayed;

    /// <summary>Gets whether Pinkie has reached half health or less.</summary>
    public bool IsEnraged => Health.Current <= Health.Max / 2;
    /// <summary>Occurs when the first spike row of an attack launches.</summary>
    public event Action? SpikeStomped;
    /// <summary>Occurs once when Pinkie enters rage during an attempt.</summary>
    public event Action? Enraged;
    /// <summary>Gets the spikes currently falling during the fight.</summary>
    public IReadOnlyList<FallingSpike> FallingSpikes => _fallingSpikes;
    /// <summary>Gets the current collision bounds of Pinkie's bed.</summary>
    public Rectangle BedBounds => _platform.Bounds;
    private Vector2 WaveOrigin => new(Hitbox.Left, Hitbox.Center.Y);

    /// <summary>Initializes a new <see cref="Pinkie"/> instance.</summary>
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

    /// <inheritdoc/>
    public override void Update(GameTime gameTime)
    {
        // No gravity or independent movement.
        SyncPosition();
        if (IsEnraged && !IsDead && !_rageRoarPlayed)
        {
            _rageRoarPlayed = true;
            Enraged?.Invoke();
        }
    }

    /// <summary>Attempts to launch a standard aimed wave when its cooldown allows.</summary>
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
        return CreateWave(origin, Vector2.Normalize(direction), WaveSpeed, WaveDamage);
    }

    /// <summary>Advances the phase timers and reports a newly telegraphed stomp.</summary>
    public PinkieStompPhase? UpdateStomp(GameTime gameTime, Player player, Rectangle arena, ProjectileManager projectiles)
    {
        if (IsDead)
        {
            _fallingSpikes.Clear();
            return null;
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
            return null;

        if (_barrageTimeLeft > 0f || _spikeWavesRemaining > 0)
        {
            if (_barrageTimeLeft > 0f)
            {
                float activeTime = MathF.Min(elapsed, _barrageTimeLeft);
                _barrageTimeLeft -= activeTime;
                _timeUntilBarrageRow -= activeTime;
                while (_timeUntilBarrageRow <= 0f && (_barrageTimeLeft > 0f || _timeUntilBarrageRow < 0f))
                {
                    LaunchBarrageRow(projectiles);
                    _timeUntilBarrageRow += BarrageRowInterval;
                }
            }

            if (_spikeWavesRemaining > 0)
            {
                _timeUntilSpikeRow -= elapsed;
                while (_spikeWavesRemaining > 0 && _timeUntilSpikeRow <= 0f)
                    LaunchSpikeRow(arena);
            }

            return null;
        }

        if (_stompWindupLeft > 0f)
        {
            _stompWindupLeft -= elapsed;
            if (_stompWindupLeft > 0f)
                return null;

            if (_pendingPhase != PinkieStompPhase.Spikes)
            {
                _barrageTimeLeft = BarrageDuration;
                _timeUntilBarrageRow = BarrageRowInterval;
                LaunchBarrageRow(projectiles);
            }

            if (_pendingPhase != PinkieStompPhase.WaveBarrage)
            {
                _spikeWavesRemaining = SpikeWaveCount;
                _timeUntilSpikeRow = 0f;
                LaunchSpikeRow(arena);
            }

            _nextStompIsBarrage = !_nextStompIsBarrage;
            _timeUntilStomp = _pendingPhase == PinkieStompPhase.Combined ? StompCooldown : NormalStompRecovery;
            return null;
        }

        _timeUntilStomp -= elapsed;
        if (_timeUntilStomp > 0f)
            return null;

        _stompWindupLeft = StompWindup;
        _pendingPhase = IsEnraged ? PinkieStompPhase.Combined
            : _nextStompIsBarrage ? PinkieStompPhase.WaveBarrage : PinkieStompPhase.Spikes;
        return _pendingPhase;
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
        _timeUntilSpikeRow += SpikeRowInterval;
        if (row == 0)
            SpikeStomped?.Invoke();
    }

    private void LaunchBarrageRow(ProjectileManager projectiles)
    {
        foreach (int degrees in BarrageAngles)
        {
            float angle = MathHelper.ToRadians(degrees);
            Vector2 direction = new(-MathF.Cos(angle), MathF.Sin(angle));
            projectiles.Add(CreateWave(WaveOrigin, direction, BarrageWaveSpeed, BarrageWaveDamage, lifetime: 6f));
        }
    }

    private Wave CreateWave(Vector2 origin, Vector2 direction, float speed, int damage, float lifetime = 3f)
    {
        if (IsEnraged)
        {
            speed *= RageWaveSpeedMultiplier;
            damage = (int)MathF.Ceiling(damage * RageDamageMultiplier);
        }

        return new Wave(origin, direction * speed, damage, lifetime);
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

    /// <inheritdoc/>
    public override void Reset()
    {
        Health.Reset();
        _timeUntilShot = WaveCooldown;
        _timeUntilStomp = StompCooldown;
        _stompWindupLeft = 0f;
        _barrageTimeLeft = 0f;
        _timeUntilBarrageRow = 0f;
        _timeUntilSpikeRow = 0f;
        _spikeWavesRemaining = 0;
        _nextStompIsBarrage = false;
        _pendingPhase = PinkieStompPhase.Spikes;
        _rageRoarPlayed = false;
        _fallingSpikes.Clear();
        SyncPosition();
    }
}
