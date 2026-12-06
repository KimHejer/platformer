using Microsoft.Xna.Framework;

namespace Platformer.Game.Graphics;

/// <summary>Records the barrel tips in Kix's right-facing animation frames.</summary>
internal static class KixMuzzles
{
    internal static Vector2 Standing => new(137, 54);

    private static readonly Vector2[] Running = [new(137, 55.5f), new(136, 56), new(135, 58), new(135, 57)];
    private static readonly Vector2[] Falling = [new(136, 52), new(136, 53), new(136, 54), new(136, 53)];
    private static readonly Vector2[] Rising = [new(133, 49), new(133, 51)];

    internal static Vector2? ForFrame(string animation, int index) => animation switch
    {
        "Shoot" => Standing - new Vector2(index switch { >= 3 and <= 4 => 2, >= 5 and <= 7 => 1, _ => 0 }, 0),
        "RunShoot" => Running[index / 3],
        "FallShoot" => Falling[index / 3],
        "Jump" => Rising[index / 4],
        _ => null
    };
}
