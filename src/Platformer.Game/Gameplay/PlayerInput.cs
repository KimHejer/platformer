namespace Platformer.Game.Gameplay;

public readonly record struct PlayerInput(bool MoveLeft, bool MoveRight, bool Drop, bool Jump);
