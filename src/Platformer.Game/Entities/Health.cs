using System;

namespace Platformer.Game.Entities;

public class Health
{
    private const float HitFlashDuration = 0.15f;
    private float _hitFlashRemaining;

    public int Max { get; }
    public int Current { get; private set; }

    public bool IsDead => Current <= 0;
    public bool IsFlashing => _hitFlashRemaining > 0f;
    public float HitFlashStrength => _hitFlashRemaining / HitFlashDuration;

    public void UpdateHitFlash(float elapsedSeconds)
    {
        _hitFlashRemaining = Math.Max(0f, _hitFlashRemaining - elapsedSeconds);
    }

    public Health(int max)
    {
        if (max <= 0)
            throw new ArgumentOutOfRangeException(nameof(max));
        
        Max = max;
        Current = max;
    }

    public void TakeDamage(int amount)
    {
        if (amount <= 0 || IsDead)
            return;

        Current = Math.Max(0, Current - amount);
        _hitFlashRemaining = HitFlashDuration;
    }

    public void Heal(int amount)
    {
        if (amount <= 0 || IsDead)
            return;
        
        Current = Math.Min(Max, Current + amount);
    }

    public void Kill()
    {
        TakeDamage(Current);
    }

    public void Reset()
    {
        Current = Max;
        _hitFlashRemaining = 0f;
    }

    public void Restore(int amount)
    {
        Current = Math.Clamp(amount, 0, Max);
    }
}
