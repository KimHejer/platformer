namespace Platformer.Game.Gameplay;

/// <summary>Captures the player's movement commands for one simulation step.</summary>
/// <param name="MoveLeft">Whether to move left.</param>
/// <param name="MoveRight">Whether to move right.</param>
/// <param name="Drop">Whether to drop through a platform.</param>
/// <param name="Jump">Whether the jump button is held.</param>
public readonly record struct PlayerInput(bool MoveLeft, bool MoveRight, bool Drop, bool Jump);
