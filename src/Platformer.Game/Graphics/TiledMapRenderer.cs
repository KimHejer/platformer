
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Platformer.Game.Checkpoints;
using Platformer.Game.World;
using Platformer.Game.World.Tiled;
using Platformer.Game.World.Platforms;

namespace Platformer.Game.Graphics;

public sealed class TiledMapRenderer : IDisposable
{
    private readonly TiledMapData _map;
    private readonly int _maxTileWidth;
    private readonly int _maxTileHeight;
    private readonly Dictionary<uint, Texture2D> _textures = new();
    private readonly Dictionary<(int Layer, int Index),
        BrittlePlatform> _brittleOwners = new();
    private readonly Dictionary<
        (int Layer, int Index),
        Platformer.Game.Gameplay.Interactables.JumpRestore
    > _restoreOwners;
    private readonly Dictionary<(int Layer, int Index), CheckpointZone> _checkpointOwners;
    private readonly List<(Texture2D Texture, Vector2 Destination, Rectangle Source,
        SpriteEffects Effects, float Opacity)> _checkpointGlowTiles = new();


    public TiledMapRenderer(
        GraphicsDevice graphicsDevice,
        TiledMapData map,
        Level level)
    {
        _map = map;
        _maxTileWidth = map.Tilesets.Select(tileset => tileset.TileWidth).DefaultIfEmpty(map.TileWidth).Max();
        _maxTileHeight = map.Tilesets.Select(tileset => tileset.TileHeight).DefaultIfEmpty(map.TileHeight).Max();

        _restoreOwners = level.TiledRestoreTiles;
        _checkpointOwners = level.TiledCheckpointTiles;

        foreach (var tileset in map.Tilesets)
        {
            using Stream stream = File.OpenRead(
                tileset.ImagePath);

            _textures[tileset.FirstGid] =
                Texture2D.FromStream(graphicsDevice, stream, DefaultColorProcessors.PremultiplyAlpha);
        }

        foreach (var pair in level.TiledBrittleTiles)
        {
            foreach (var cell in pair.Value)
                _brittleOwners[cell] = pair.Key;
        }
    }

    public void Draw(
        SpriteBatch batch,
        bool foreground,
        Vector2 cameraPosition,
        Point viewportSize,
        CheckpointZone? activeCheckpoint)
    {
        for (int layerIndex = 0;
             layerIndex < _map.Layers.Count;
             layerIndex++)
        {
            var layer = _map.Layers[layerIndex];

            if (!layer.Visible ||
                layer.Foreground != foreground)
            {
                continue;
            }

            Vector2 parallaxPosition = cameraPosition * layer.Parallax;
            // Keep adjacent atlas tiles on the same screen-pixel grid.
            Vector2 layerView = new(MathF.Round(parallaxPosition.X), MathF.Round(parallaxPosition.Y));
            Vector2 offset = cameraPosition - layerView;
            int startX = Math.Max(0, (int)MathF.Floor((layerView.X - _maxTileWidth) / _map.TileWidth) + 1);
            int startY = Math.Max(0, (int)MathF.Floor((layerView.Y - _maxTileHeight) / _map.TileHeight) + 1);
            int drawWidth = Math.Min(layer.Width, (int)MathF.Ceiling((layerView.X + viewportSize.X) / _map.TileWidth));
            int drawHeight = Math.Min(layer.Height, (int)MathF.Ceiling((layerView.Y + viewportSize.Y) / _map.TileHeight));
            for (int y = startY; y < drawHeight; y++)
            {
                for (int x = startX; x < drawWidth; x++)
                {
                    int index = y * layer.Width + x;

                    if (_brittleOwners.TryGetValue(
                        (layerIndex, index),
                        out BrittlePlatform? brittle) &&
                        !brittle.IsActive)
                    {
                        continue;
                    }

                    if (_restoreOwners.TryGetValue(
                        (layerIndex, index),
                        out var restore) &&
                        !restore.IsActive)
                    {
                        continue;
                    }

                    uint rawGid = layer.Tiles[index];
                    uint gid = rawGid & TiledMapData.GidMask;

                    if (gid == 0)
                        continue;

                    var tileset = _map.GetTileset(gid);

                    uint localId = gid - tileset.FirstGid;

                    int column = (int)(
                        localId % (uint)tileset.Columns);

                    int row = (int)(
                        localId / (uint)tileset.Columns);

                    Rectangle source = new(
                        tileset.Margin +
                            column * (tileset.TileWidth +
                                      tileset.Spacing),
                        tileset.Margin +
                            row * (tileset.TileHeight +
                                   tileset.Spacing),
                        tileset.TileWidth,
                        tileset.TileHeight
                    );

                    const uint flipH = 0x80000000u;
                    const uint flipV = 0x40000000u;
                    const uint flipD = 0x20000000u;

                    if ((rawGid & flipD) != 0)
                    {
                        throw new NotSupportedException(
                            "Diagonal tile flips are not yet supported.");
                    }

                    SpriteEffects effects = SpriteEffects.None;

                    if ((rawGid & flipH) != 0)
                        effects |= SpriteEffects.FlipHorizontally;

                    if ((rawGid & flipV) != 0)
                        effects |= SpriteEffects.FlipVertically;

                    Vector2 destination = offset + new Vector2(x * _map.TileWidth, y * _map.TileHeight);
                    Texture2D texture = _textures[tileset.FirstGid];

                    batch.Draw(
                        texture,
                        destination,
                        source,
                        Color.White * layer.Opacity,
                        0f,
                        Vector2.Zero,
                        1f,
                        effects,
                        0f
                    );

                    if (activeCheckpoint is not null &&
                        _checkpointOwners.TryGetValue((layerIndex, index), out CheckpointZone? owner) &&
                        owner == activeCheckpoint)
                    {
                        _checkpointGlowTiles.Add((texture, destination, source, effects, layer.Opacity));
                    }
                }
            }
        }
    }

    public void DrawCheckpointGlow(SpriteBatch batch, Color color)
    {
        // Draw after both tile passes so foreground tiles cannot cover the cue.
        foreach (var tile in _checkpointGlowTiles)
        {
            batch.Draw(tile.Texture, tile.Destination, tile.Source, color * tile.Opacity,
                0f, Vector2.Zero, 1f, tile.Effects, 0f);
        }

        _checkpointGlowTiles.Clear();
    }

    public IReadOnlyDictionary<uint, Texture2D> TilesetTextures => _textures;
    public void Dispose()
    {
        foreach (Texture2D texture in _textures.Values)
            texture.Dispose();

        _textures.Clear();
    }
}
