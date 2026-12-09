
using Microsoft.Xna.Framework;
using Platformer.Game.Checkpoints;
using Platformer.Game.Entities.Enemies;
using Platformer.Game.Gameplay.Interactables;
using Platformer.Game.World.Transitions;
using Platformer.Game.World.Platforms;
using Platformer.Game.World.Platforms.Movement;

namespace Platformer.Game.World.Tiled;

/// <summary>Builds gameplay objects and moving platforms from Tiled data.</summary>
public static class TiledGameplayBuilder
{
    private static readonly Point[] CheckpointNeighbors =
    {
        new(-1, 0), new(1, 0), new(0, -1), new(0, 1)
    };

    /// <summary>Builds runtime objects from Tiled data and adds them to the level.</summary>
    public static void AddToLevel(
        TiledMapData map,
        Level level,
        PlatformFactory factory)
    {
        for (int layerIndex = 0; layerIndex < map.Layers.Count; layerIndex++)
        {
            var layer = map.Layers[layerIndex];

            for (int index = 0; index < layer.Tiles.Length; index++)
            {
                uint gid = layer.Tiles[index] & TiledMapData.GidMask;

                if (!map.ObjectTypes.TryGetValue(gid, out string? type))
                    continue;

                int x = (index % layer.Width) * map.TileWidth;
                int y = (index / layer.Width) * map.TileHeight;

                Vector2 center = new(
                    x + map.TileWidth / 2f,
                    y + map.TileHeight / 2f
                );

                switch (type)
                {
                    case "jumpRestore":
                    {
                        var restore = new JumpRestore(center, 12f);

                        level.JumpRestores.Add(restore);
                        level.TiledJumpRestores.Add(restore);
                        level.TiledRestoreTiles[(layerIndex, index)] = restore;

                        break;
                    }

                    case "checkpoint":
                    {
                        if (level.TiledCheckpointTiles.ContainsKey((layerIndex, index)))
                            break;

                        CheckpointZone checkpoint = BuildCheckpoint(map, level, layerIndex, index);
                        level.Checkpoints.Add(checkpoint);
                        level.TiledCheckpoints.Add(checkpoint);

                        break;
                    }

                    case "levelTransition":
                    {
                        if (!map.ObjectTargets.TryGetValue(gid, out string? target) ||
                            string.IsNullOrWhiteSpace(target))
                        {
                            throw new InvalidDataException(
                                $"Level transition at ({x}, {y}) " +
                                $"in layer '{layer.Name}' has no destination. {gid}");
                        }

                        const int portalWidth = 96;
                        const int portalHeight = 128;

                        var bounds = new Rectangle(
                            (int)center.X - portalWidth / 2,
                            (int)center.Y - portalHeight / 2,
                            portalWidth,
                            portalHeight
                        );

                        var transition = new LevelTransition(
                            bounds,
                            target.Trim()
                        );

                        level.LevelTransitions.Add(transition);
                        level.TiledTransitions.Add(transition);

                        break;
                    }
                }
            }
        }

        foreach (TiledMapData.MapObject obj in map.Objects)
        {
            if (obj.Type != "StationaryEnemy")
                continue;

            level.Enemies.Add(new StationaryEnemy(new Vector2(obj.X, obj.Y), (int)obj.Width, (int)obj.Height,
                (int)obj.GetFloat("health", 100), (int)obj.GetFloat("damage", 20), obj.GetString("sprite"),
                bool.TryParse(obj.GetString("respawn"), out bool respawn) && respawn));
        }

        AddMovingPlatforms(map, level, factory);
    }

    private static CheckpointZone BuildCheckpoint(
        TiledMapData map, Level level, int layerIndex, int index)
    {
        var layer = map.Layers[layerIndex];
        Point start = new(index % layer.Width, index / layer.Width);
        Point min = start;
        Point max = start;
        var pending = new Queue<Point>();
        var groupedTiles = new HashSet<int> { index };
        pending.Enqueue(start);

        // A portal can be drawn with several adjacent checkpoint tiles.
        while (pending.TryDequeue(out Point tile))
        {
            min = new Point(Math.Min(min.X, tile.X), Math.Min(min.Y, tile.Y));
            max = new Point(Math.Max(max.X, tile.X), Math.Max(max.Y, tile.Y));

            foreach (Point offset in CheckpointNeighbors)
            {
                Point neighbor = tile + offset;
                if (neighbor.X < 0 || neighbor.X >= layer.Width ||
                    neighbor.Y < 0 || neighbor.Y >= layer.Height)
                    continue;

                int neighborIndex = neighbor.Y * layer.Width + neighbor.X;
                uint gid = layer.Tiles[neighborIndex] & TiledMapData.GidMask;
                if (map.ObjectTypes.TryGetValue(gid, out string? type) &&
                    type == "checkpoint" && groupedTiles.Add(neighborIndex))
                    pending.Enqueue(neighbor);
            }
        }

        Vector2 center = new(
            (min.X + max.X + 1) * map.TileWidth / 2f,
            (min.Y + max.Y + 1) * map.TileHeight / 2f);
        float width = (max.X - min.X + 1) * map.TileWidth;
        float height = (max.Y - min.Y + 1) * map.TileHeight;
        var checkpoint = new CheckpointZone(center, MathF.Max(48f, MathF.Max(width, height) / 2f));
        foreach (int tileIndex in groupedTiles)
            level.TiledCheckpointTiles.Add((layerIndex, tileIndex), checkpoint);

        return checkpoint;
    }

    private static void AddMovingPlatforms(
        TiledMapData map,
        Level level,
        PlatformFactory factory)
    {
        foreach (TiledMapData.MapObject obj in map.Objects)
        {
            if (obj.Type is not ("MovingPlatform" or "floatingPlatform"))
                continue;

            Vector2 velocity = new(
                obj.GetFloat("velocityX"),
                obj.GetFloat("velocityY")
            );

            string platformId = obj.GetString("platformId");

            PlatformInstance instance;

            if (!string.IsNullOrWhiteSpace(platformId))
            {
                // Rectangle object referencing a reusable definition.
                Vector2 position = new(obj.X, obj.Y);

                instance = factory.Create(
                    platformId,
                    position,
                    CreateMovement(obj, map, position)
                );
            }
            else
            {
                // Backward compatibility with Tiled tile objects.
                if (obj.Gid == 0)
                {
                    throw new InvalidDataException(
                        $"MovingPlatform '{obj.Name}' must specify " +
                        "a platformId or use a tile object."
                    );
                }

                uint gid = obj.Gid & TiledMapData.GidMask;
                TiledMapData.Tileset tileset = map.GetTileset(gid);

                int width = (int)MathF.Round(
                    obj.Width > 0 ? obj.Width : tileset.TileWidth
                );

                int height = (int)MathF.Round(
                    obj.Height > 0 ? obj.Height : tileset.TileHeight
                );

                if (width <= 0 || height <= 0)
                    throw new InvalidDataException(
                        $"Invalid size for MovingPlatform '{obj.Name}'."
                    );

                // Orthogonal Tiled tile objects are bottom-left anchored.
                Vector2 position = new(
                    obj.X,
                    obj.Y - height
                );

                var definition = new PlatformDefinition(
                    $"tiled_object_{obj.Id}",
                    new Point(width, height),
                    new Rectangle(0, 0, width, height),
                    new TiledPlatformVisual(obj.Gid)
                );

                instance = factory.Create(
                    definition,
                    position,
                    CreateMovement(obj, map, position)
                );
            }

            level.AddPlatform(instance);
        }
    }

    private static IPlatformMovement CreateMovement(
        TiledMapData.MapObject obj,
        TiledMapData map,
        Vector2 startPosition)
    {
        string mode = obj.GetString("movementMode", "linear")
            .Trim()
            .ToLowerInvariant();

        float speed = obj.GetFloat("speed", 100f);

        switch (mode)
        {
            case "linear":
                return new LinearMovement(new Vector2(
                    obj.GetFloat("velocityX"),
                    obj.GetFloat("velocityY")
                ));

            case "pingpong":
            {
                Vector2 end = startPosition + new Vector2(
                    obj.GetFloat("offsetX", 200f),
                    obj.GetFloat("offsetY", 0f)
                );

                return new PingPongMovement(
                    startPosition,
                    end,
                    speed
                );
            }

            case "path":
            {
                string pathId = obj.GetString("pathId");

                TiledMapData.MapObject path = map.Objects
                    .SingleOrDefault(candidate =>
                        candidate.Type == "PlatformPath" &&
                        candidate.Name == pathId)
                    ?? throw new InvalidDataException(
                        $"Platform path '{pathId}' was not found.");

                if (path.Polyline.Count < 2)
                    throw new InvalidDataException(
                        $"Platform path '{pathId}' needs two or more points.");

                var points = path.Polyline
                    .Select(p => new Vector2(path.X, path.Y) + p)
                    .ToList();

                // A platform's initial position is the first path point.
                if (Vector2.DistanceSquared(
                    points[0], startPosition) > 0.01f)
                {
                    throw new InvalidDataException(
                        $"Platform '{obj.Name}' must start at the " +
                        $"first point of path '{pathId}'.");
                }

                string pathMode = obj.GetString("pathMode", "pingPong");

                if (!Enum.TryParse(
                    pathMode,
                    true,
                    out PathMode parsedMode))
                {
                    throw new InvalidDataException(
                        $"Unknown path mode '{pathMode}'.");
                }

                return new PathMovement(
                    points,
                    speed,
                    parsedMode
                );
            }

            default:
                throw new InvalidDataException(
                    $"Unknown movement mode '{mode}'.");
        }
    }
}
