namespace Platformer.Game.World;

public class LevelData
{
    public string Name { get; set; } = "";
    public int Width { get; set; }
    public int Height { get; set; }

    public PositionData Spawn { get; set; } = new();

    public List<LevelObjectData> Objects { get; set; } = new();

    public string? TileMap { get; set; }
    public string? Music { get; set; }
    public string? ChaseMusic { get; set; }

    public string? PlatformSpawnPattern { get; set; }
    public PinkieBossData? Pinkie { get; set; }
}

public sealed class PinkieBossData
{
    public int X { get; set; }
    public int Y { get; set; }

    public int PlatformWidth { get; set; } = 192;
    public int PlatformHeight { get; set; } = 24;

    public float TravelY { get; set; } = 450f;
    public float Speed { get; set; } = 100f;

    public int Width { get; set; } = 120;
    public int Height { get; set; } = 120;
    public int Health { get; set; } = 1000;
}

public class PositionData
{
    public float X { get; set; }
    public float Y { get; set; }
}

public class LevelObjectData
{
    public string Type { get; set; } = "";

    public int X { get; set; }
    public int Y { get; set; }

    public int Width { get; set; }
    public int Height { get; set; }

    public string Direction { get; set; } = "up";
    public int Count { get; set; } = 1;

    public string EnemyType { get; set; } = "";
    public int Health { get; set; } = 100;
    public int Damage { get; set; } = 20;
    public bool RespawnAble { get; set; } = false;

    public float Radius { get; set; }
    public string TargetLevel { get; set; } = "";
    public string Sprite { get; set; } = "";
    public PositionData? TopPelletTarget { get; set; }
    public float VelocityX { get; set; }
    public float VelocityY { get; set; }
}
