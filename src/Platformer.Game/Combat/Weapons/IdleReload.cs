namespace Platformer.Game.Combat.Weapons;

/// <summary>Reloads immediately when empty and tops up after three seconds of inactivity.</summary>
internal sealed class IdleReload
{
    private static readonly TimeSpan IdleDelay = TimeSpan.FromSeconds(3);
    private static readonly TimeSpan ReloadDuration = TimeSpan.FromSeconds(1.5);
    private TimeSpan _remaining;

    internal void UsedAmmo(bool isEmpty) => _remaining = isEmpty ? ReloadDuration : IdleDelay + ReloadDuration;

    internal bool Update(TimeSpan elapsed)
    {
        if (_remaining <= TimeSpan.Zero)
            return false;

        _remaining -= elapsed;
        return _remaining <= TimeSpan.Zero;
    }

    internal void Reset() => _remaining = TimeSpan.Zero;
}
