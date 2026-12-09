
using System.Globalization;
using Microsoft.Xna.Framework;
using System.Xml.Linq;

namespace Platformer.Game.World.Tiled;

/// <summary>Loads finite orthogonal Tiled maps and their tileset metadata.</summary>
public sealed class TiledMapData
{
    /// <summary>Describes a Tiled image atlas and its global tile ID range.</summary>
    /// <param name="FirstGid">The first global tile ID.</param>
    /// <param name="TileCount">The number of tiles in the atlas.</param>
    /// <param name="Columns">The number of columns in the atlas.</param>
    /// <param name="TileWidth">The tile width in pixels.</param>
    /// <param name="TileHeight">The tile height in pixels.</param>
    /// <param name="Margin">The outer atlas margin in pixels.</param>
    /// <param name="Spacing">The gap between adjacent tiles in pixels.</param>
    /// <param name="ImagePath">The resolved path to the atlas image.</param>
    public sealed record Tileset(
        uint FirstGid,
        uint TileCount,
        int Columns,
        int TileWidth,
        int TileHeight,
        int Margin,
        int Spacing,
        string ImagePath
    );

    /// <summary>Stores tile IDs and rendering or collision options for a map layer.</summary>
    public sealed class TileLayer
    {
        /// <summary>Gets the authoring or display name.</summary>
        public required string Name { get; init; }
        /// <summary>Gets the row-major tile IDs, including transformation flags.</summary>
        public required uint[] Tiles { get; init; }
        /// <summary>Gets the layer width in tiles.</summary>
        public required int Width { get; init; }
        /// <summary>Gets the layer height in tiles.</summary>
        public required int Height { get; init; }
        /// <summary>Gets the optional lifetime of timed platforms in this layer.</summary>
        public float? PlatformLifetime { get; init; }
        /// <summary>Gets whether this layer supplies collision geometry.</summary>
        public required bool Collision { get; init; }
        /// <summary>Gets whether this layer draws in the foreground pass.</summary>
        public required bool Foreground { get; init; }
        /// <summary>Gets whether the map marks the layer visible.</summary>
        public required bool Visible { get; init; }
        /// <summary>Gets the layer opacity from zero to one.</summary>
        public required float Opacity { get; init; }
        /// <summary>Gets the camera-relative motion factors for this layer.</summary>
        public Vector2 Parallax { get; init; } = Vector2.One;
    }

    /// <summary>Stores a Tiled object's geometry, type, and custom properties.</summary>
    public sealed class MapObject
    {
        /// <summary>Gets the identifier used to reference the entry.</summary>
        public required int Id { get; init; }
        /// <summary>Gets the name of the object's layer.</summary>
        public required string LayerName { get; init; }
        /// <summary>Gets the authoring or display name.</summary>
        public required string Name { get; init; }
        /// <summary>Gets the configured object kind.</summary>
        public required string Type { get; init; }

        /// <summary>Gets the horizontal coordinate in pixels.</summary>
        public required float X { get; init; }
        /// <summary>Gets the vertical coordinate in pixels.</summary>
        public required float Y { get; init; }
        /// <summary>Gets the width of the object.</summary>
        public required float Width { get; init; }
        /// <summary>Gets the height of the object.</summary>
        public required float Height { get; init; }

        /// <summary>Gets the raw global tile ID for a tile object.</summary>
        public uint Gid { get; init; }

        /// <summary>Gets the custom properties authored on the object.</summary>
        public Dictionary<string, string> Properties { get; init; } = new();

        /// <summary>Gets the polyline points relative to the object's origin.</summary>
        public List<Microsoft.Xna.Framework.Vector2> Polyline { get; init; } 
            = new();

        /// <summary>Gets the string property value or the supplied fallback.</summary>
        public string GetString(string name, string fallback = "")
        {
            return Properties.TryGetValue(name, out string? value)
                ? value
                : fallback;
        }

        /// <summary>Parses a numeric property using invariant culture or returns the fallback.</summary>
        public float GetFloat(string name, float fallback = 0f)
        {
            return Properties.TryGetValue(name, out string? value)
                ? float.Parse(value, CultureInfo.InvariantCulture)
                : fallback;
        }
    }
    /// <summary>Gets the map width in tiles.</summary>
    public int Width { get; private init; }
    /// <summary>Gets the map height in tiles.</summary>
    public int Height { get; private init; }
    /// <summary>Gets the tile width in pixels.</summary>
    public int TileWidth { get; private init; }
    /// <summary>Gets the tile height in pixels.</summary>
    public int TileHeight { get; private init; }
    /// <summary>Gets the map's authored backdrop color, if supplied.</summary>
    public Color? BackgroundColor { get; private init; }

    /// <summary>Gets the atlas references used by the map.</summary>
    public List<Tileset> Tilesets { get; } = new();
    /// <summary>Gets the tile layers in authoring order.</summary>
    public List<TileLayer> Layers { get; } = new();
    /// <summary>Gets the authored objects for the level or map.</summary>
    public List<MapObject> Objects { get; } = new();
    internal List<Label> Labels { get; } = new();
    internal sealed record Label(Vector2 Position, string Text, int PixelSize);

    /// <summary>Gets the collision categories keyed by global tile ID.</summary>
    public Dictionary<uint, string> CollisionTypes { get; } = new();
    /// <summary>Gets the spike directions keyed by global tile ID.</summary>
    public Dictionary<uint, string> SpikeDirections { get; } = new();

    /// <summary>Gets the gameplay object categories keyed by global tile ID.</summary>
    public Dictionary<uint, string> ObjectTypes { get; } = new();
    /// <summary>Gets level destinations keyed by transition tile ID.</summary>
    public Dictionary<uint, string> ObjectTargets { get; } = new();

    /// <summary>Masks out tile transformation flags from the global tile ID.</summary>
    public const uint GidMask = 0x0FFFFFFFu;

    /// <summary>Reads and validates the configured data.</summary>
    public static TiledMapData Load(string path)
    {
        XElement map = XDocument.Load(path).Root
            ?? throw new InvalidDataException("Invalid TMX.");

        if ((string?)map.Attribute("orientation") != "orthogonal" ||
            (string?)map.Attribute("infinite") == "1")
        {
            throw new NotSupportedException(
                "Only finite orthogonal Tiled maps are supported.");
        }

        var result = new TiledMapData
        {
            Width = (int)map.Attribute("width")!,
            Height = (int)map.Attribute("height")!,
            TileWidth = (int)map.Attribute("tilewidth")!,
            TileHeight = (int)map.Attribute("tileheight")!,
            BackgroundColor = ReadBackgroundColor((string?)map.Attribute("backgroundcolor"))
        };

        string directory = Path.GetDirectoryName(
            Path.GetFullPath(path))!;

        foreach (XElement reference in map.Elements("tileset"))
        {
            uint firstGid = (uint)reference.Attribute("firstgid")!;

            string source = (string?)reference.Attribute("source")
                ?? throw new NotSupportedException(
                    "External TSX tilesets are required.");

            string tsxPath = Path.GetFullPath(
                Path.Combine(directory, source));

            XElement tsx = XDocument.Load(tsxPath).Root
                ?? throw new InvalidDataException("Invalid TSX.");

            string imageSource = (string?)tsx
                .Element("image")?.Attribute("source")
                ?? throw new InvalidDataException(
                    $"Missing tileset image: {source}");

            string imagePath = Path.GetFullPath(
                Path.Combine(
                    Path.GetDirectoryName(tsxPath)!,
                    imageSource));

            result.Tilesets.Add(new Tileset(
                firstGid,
                (uint)tsx.Attribute("tilecount")!,
                (int)tsx.Attribute("columns")!,
                (int)tsx.Attribute("tilewidth")!,
                (int)tsx.Attribute("tileheight")!,
                (int?)tsx.Attribute("margin") ?? 0,
                (int?)tsx.Attribute("spacing") ?? 0,
                imagePath
            ));

            foreach (XElement tile in tsx.Elements("tile"))
            {
                uint localId = (uint)tile.Attribute("id")!;

                XElement? tileProperties = tile.Element("properties");

                string? ReadTileProperty(string name)
                {
                    XElement? entry = tileProperties?.Elements("property")
                        .FirstOrDefault(p =>
                            (string?)p.Attribute("name") == name);

                    return entry == null
                        ? null
                        : (string?)entry.Attribute("value") ?? entry.Value;
                }

                string? objectType = ReadTileProperty("objectType");

                // Support individual properties such as:
                // <property name="jumpRestore" value=""/>
                if (string.IsNullOrWhiteSpace(objectType))
                {
                    objectType = tileProperties?.Elements("property")
                        .Select(p => (string?)p.Attribute("name"))
                        .FirstOrDefault(name =>
                            name is "jumpRestore" or "checkpoint" or "levelTransition");
                }

                if (!string.IsNullOrWhiteSpace(objectType))
                {
                    objectType = objectType.Trim();

                    if (objectType is not (
                        "jumpRestore" or "checkpoint" or "levelTransition"))
                    {
                        throw new InvalidDataException(
                            $"Unknown objectType '{objectType}' in {source}, tile {localId}.");
                    }

                    result.ObjectTypes[firstGid + localId] = objectType;

                    if (objectType == "levelTransition")
                    {
                        string? target = ReadTileProperty("levelTransition");

                        if (!string.IsNullOrWhiteSpace(target))
                        {
                            result.ObjectTargets[firstGid + localId] = target.Trim();
                        }
                    }
                }

                XElement? property = tile
                    .Element("properties")?
                    .Elements("property")
                    .FirstOrDefault(p =>
                        (string?)p.Attribute("name")
                        == "collisionType");

                // Also recognize your existing TSX properties.
                string? type = property == null
                    ? null
                    : (string?)property.Attribute("value")
                      ?? property.Value;

                if (string.IsNullOrWhiteSpace(type))
                {
                    type = tile.Element("properties")?
                        .Elements("property")
                        .Select(p => (string?)p.Attribute("name"))
                        .FirstOrDefault(name =>
                            name is "solid" or "soft"
                                or "brittle" or "spike");
                }

                if (string.IsNullOrWhiteSpace(type))
                    continue;

                type = type.Trim().ToLowerInvariant();

                if (type is not ("solid" or "soft"
                    or "brittle" or "spike"))
                {
                    throw new InvalidDataException(
                        $"Unknown collisionType '{type}' " +
                        $"in {source}, tile {localId}.");
                }

                result.CollisionTypes[firstGid + localId] = type;
                if (type == "spike")
                {
                    string direction = (
                        ReadTileProperty("spike") ??
                        ReadTileProperty("direction") ??
                        "up"
                    ).Trim().ToLowerInvariant();

                    if (string.IsNullOrWhiteSpace(direction))
                        direction = "up";

                    if (direction is not ("up" or "down" or "left" or "right"))
                    {
                        throw new InvalidDataException(
                            $"Invalid spike direction '{direction}' " +
                            $"in {source}, tile {localId}.");
                    }

                    result.SpikeDirections[firstGid + localId] = direction;
                }
            }
        }

        foreach (XElement layer in map.Elements("layer"))
        {
            string name = (string?)layer.Attribute("name") ?? "";

            XElement data = layer.Element("data")
                ?? throw new InvalidDataException(
                    $"Missing data in layer '{name}'.");

            if ((string?)data.Attribute("encoding") != "csv")
                throw new NotSupportedException(
                    $"Layer '{name}' must use CSV encoding.");

            uint[] gids = data.Value.Split(
                    ',',
                    StringSplitOptions.RemoveEmptyEntries |
                    StringSplitOptions.TrimEntries)
                .Select(s => uint.Parse(
                    s, CultureInfo.InvariantCulture))
                .ToArray();

            int width = (int?)layer.Attribute("width")
                ?? result.Width;
            int height = (int?)layer.Attribute("height")
                ?? result.Height;

            if (width != result.Width ||
                height != result.Height ||
                gids.Length != width * height)
            {
                throw new InvalidDataException(
                    $"Invalid dimensions in layer '{name}'.");
            }

            XElement? props = layer.Element("properties");
            string? lifetime = (string?)props?.Elements("property")
                .FirstOrDefault(p => (string?)p.Attribute("name") == "platformLifetime")
                ?.Attribute("value");

            bool HasProperty(string propertyName)
            {
                return props?.Elements("property")
                    .Any(p =>
                        (string?)p.Attribute("name") == propertyName)
                    ?? false;
            }

            result.Layers.Add(new TileLayer
            {
                Name = name,
                Tiles = gids,
                Width = width,
                Height = height,
                PlatformLifetime = lifetime is null ? null : float.Parse(lifetime, CultureInfo.InvariantCulture),
                Collision = HasProperty("collision"),
                Foreground = HasProperty("foreground") ||
                    name.Equals(
                        "Foreground",
                        StringComparison.OrdinalIgnoreCase),
                Visible = (string?)layer.Attribute("visible") != "0",
                Opacity = float.Parse(
                    (string?)layer.Attribute("opacity") ?? "1",
                    CultureInfo.InvariantCulture),
                Parallax = new Vector2(
                    float.Parse((string?)layer.Attribute("parallaxx") ?? "1", CultureInfo.InvariantCulture),
                    float.Parse((string?)layer.Attribute("parallaxy") ?? "1", CultureInfo.InvariantCulture))
            });
        }

        foreach (XElement group in map.Elements("objectgroup"))
        {
            foreach (XElement obj in group.Elements("object"))
            {
                if (obj.Element("text") is { } label)
                {
                    if ((string?)group.Attribute("visible") != "0" && (string?)obj.Attribute("visible") != "0")
                    {
                        Vector2 position = new(
                            ((float?)obj.Attribute("x") ?? 0) + ((float?)group.Attribute("offsetx") ?? 0),
                            ((float?)obj.Attribute("y") ?? 0) + ((float?)group.Attribute("offsety") ?? 0));
                        result.Labels.Add(new Label(position, label.Value, (int?)label.Attribute("pixelsize") ?? 16));
                    }
                    continue;
                }

                var properties = new Dictionary<string, string>();

                foreach (XElement property in
                        obj.Element("properties")?.Elements("property")
                        ?? Enumerable.Empty<XElement>())
                {
                    string name = (string?)property.Attribute("name") ?? "";

                    string value =
                        (string?)property.Attribute("value")
                        ?? property.Value;

                    properties[name] = value;
                }

                result.Objects.Add(new MapObject
                {
                    Id = (int?)obj.Attribute("id") ?? 0,
                    Name = (string?)obj.Attribute("name") ?? "",
                    LayerName = (string?)group.Attribute("name") ?? "",
                    Type =
                        (string?)obj.Attribute("class") is { Length: > 0 } className
                            ? className
                            : (string?)obj.Attribute("type") ?? "",

                    X = (float?)obj.Attribute("x") ?? 0f,
                    Y = (float?)obj.Attribute("y") ?? 0f,
                    Width = (float?)obj.Attribute("width") ?? 0f,
                    Height = (float?)obj.Attribute("height") ?? 0f,

                    Gid = (uint?)obj.Attribute("gid") ?? 0u,

                    Polyline = ParsePolyline(obj),

                    Properties = properties
                });
            }
        }

        return result;
    }

    private static Color? ReadBackgroundColor(string? value)
    {
        if (value is null || value.Length is not (7 or 9) || value[0] != '#' ||
            !uint.TryParse(value.AsSpan(1), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out uint color))
            return null;

        return new Color((byte)(color >> 16), (byte)(color >> 8), (byte)color,
            value.Length == 9 ? (byte)(color >> 24) : byte.MaxValue);
    }

    /// <summary>Finds the atlas that owns the global tile ID.</summary>
    public Tileset GetTileset(uint gid)
    {
        return Tilesets
            .Where(t => gid >= t.FirstGid &&
                        gid - t.FirstGid < t.TileCount)
            .OrderByDescending(t => t.FirstGid)
            .FirstOrDefault()
            ?? throw new InvalidDataException(
                $"No tileset contains GID {gid}.");
    }

    private static List<Microsoft.Xna.Framework.Vector2> ParsePolyline(
        XElement obj)
    {
        string? points = (string?)obj.Element("polyline")?.Attribute("points");

        if (string.IsNullOrWhiteSpace(points))
            return new();

        return points
            .Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Select(point =>
            {
                string[] coordinates = point.Split(',');

                if (coordinates.Length != 2)
                    throw new InvalidDataException(
                        $"Invalid polyline point '{point}'.");

                return new Microsoft.Xna.Framework.Vector2(
                    float.Parse(
                        coordinates[0],
                        CultureInfo.InvariantCulture),
                    float.Parse(
                        coordinates[1],
                        CultureInfo.InvariantCulture)
                );
            })
            .ToList();
    }
}
