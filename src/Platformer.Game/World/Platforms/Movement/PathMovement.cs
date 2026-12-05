namespace Platformer.Game.World.Platforms.Movement;

/// <summary>Determines how a platform handles the end of a waypoint path.</summary>
public enum PathMode
{
    /// <summary>Stop at the last waypoint.</summary>
    Once,
    /// <summary>Repeat the path from the start.</summary>
    Loop,
    /// <summary>Reverse direction at each endpoint.</summary>
    PingPong
}