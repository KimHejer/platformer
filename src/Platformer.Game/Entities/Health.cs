using System;

namespace Platformer.Game.Entities;

/// <summary>Gets the current and maximum health state.</summary>
public class Health
{
    private const float HitFlashDuration = 0.15f;
    private float _hitFlashRemaining;

    /// <summary>Gets the maximum health value.</summary>
    public int Max { get; }
    /// <summary>Gets the remaining health.</summary>
    public int Current { get; private set; }

    /// <summary>Gets whether health has reached zero.</summary>
    public bool IsDead => Current <= 0;
    /// <summary>Gets whether damage feedback is still active.</summary>
    public bool IsFlashing => _hitFlashRemaining > 0f;
    /// <summary>Gets the remaining hit flash intensity from zero to one.</summary>
    public float HitFlashStrength => _hitFlashRemaining / HitFlashDuration;

    /// <summary>Reduces the remaining hit-flash time by the given number of seconds.</summary>
    public void UpdateHitFlash(float elapsedSeconds)
    {
        _hitFlashRemaining = Math.Max(0f, _hitFlashRemaining - elapsedSeconds);
    }

    /// <summary>Initializes a new <see cref="Health"/> instance.</summary>
    public Health(int max)
    {
        if (max <= 0)
            throw new ArgumentOutOfRangeException(nameof(max));
        
        Max = max;
        Current = max;
    }

    /// <summary>Reduces health according to the object's damage rules.</summary>
    public void TakeDamage(int amount)
    {
        if (amount <= 0 || IsDead)
            return;

        Current = Math.Max(0, Current - amount);
        _hitFlashRemaining = HitFlashDuration;
    }

    /// <summary>Restores health up to the maximum while the character is alive.</summary>
    public void Heal(int amount)
    {
        if (amount <= 0 || IsDead)
            return;
        
        Current = Math.Min(Max, Current + amount);
    }

    /// <summary>Immediately sets health to zero.</summary>
    public void Kill()
    {
        TakeDamage(Current);
    }

    /// <summary>Restores the initial state.</summary>
    public void Reset()
    {
        Current = Max;
        _hitFlashRemaining = 0f;
    }

    /// <summary>Restores a saved health value within the valid range.</summary>
    public void Restore(int amount)
    {
        Current = Math.Clamp(amount, 0, Max);
    }
}
