namespace Platformer.Game.Combat.Weapons;

/// <summary>Tracks the water tank and meters damage for a continuous spray.</summary>
internal sealed class WaterGun
{
    private const float TankSeconds = 2.1f;
    private const float RefillSeconds = 1.5f;
    private const float DamageInterval = 0.15f;
    private const int DamagePerPulse = 12;
    private float _water = TankSeconds;
    private float _refillRemaining;
    private float _damageCooldown;

    internal float WaterFraction => _water / TankSeconds;
    internal bool HasWater => _water > 0f;

    internal (float SpraySeconds, int Damage) Update(float elapsed, bool trigger)
    {
        if (!HasWater)
        {
            _refillRemaining -= elapsed;
            if (_refillRemaining <= 0f)
            {
                _water = TankSeconds;
                _damageCooldown = 0f;
            }
            return (0f, 0);
        }

        if (!trigger)
        {
            _damageCooldown = Math.Max(0f, _damageCooldown - elapsed);
            return (0f, 0);
        }

        float sprayingTime = Math.Min(_water, elapsed);
        _water -= sprayingTime;
        if (!HasWater)
            _refillRemaining = RefillSeconds;

        _damageCooldown -= sprayingTime;
        int pulses = _damageCooldown < 0f ? (int)MathF.Ceiling(-_damageCooldown / DamageInterval) : 0;
        _damageCooldown += pulses * DamageInterval;
        return (sprayingTime, pulses * DamagePerPulse);
    }

    internal void Reset()
    {
        _water = TankSeconds;
        _refillRemaining = 0f;
        _damageCooldown = 0f;
    }
}
