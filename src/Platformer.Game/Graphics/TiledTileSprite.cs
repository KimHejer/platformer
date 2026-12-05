using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Platformer.Game.World.Tiled;

namespace Platformer.Game.Graphics;

/// <summary>Describes the atlas region and flip flags for a Tiled tile.</summary>
/// <param name="FirstGid">The first global ID of the atlas.</param>
/// <param name="Source">The tile region in the atlas.</param>
/// <param name="Effects">The sprite flip flags.</param>
internal readonly record struct TiledTileSprite(uint FirstGid, Rectangle Source, SpriteEffects Effects)
{
    public static TiledTileSprite Resolve(TiledMapData map, uint rawGid)
    {
        const uint flipHorizontal = 0x80000000u;
        const uint flipVertical = 0x40000000u;
        const uint flipDiagonal = 0x20000000u;

        if ((rawGid & flipDiagonal) != 0)
            throw new NotSupportedException("Diagonal Tiled flips are not supported.");

        uint gid = rawGid & TiledMapData.GidMask;
        TiledMapData.Tileset tileset = map.GetTileset(gid);
        uint localId = gid - tileset.FirstGid;
        int column = (int)(localId % (uint)tileset.Columns);
        int row = (int)(localId / (uint)tileset.Columns);
        Rectangle source = new(
            tileset.Margin + column * (tileset.TileWidth + tileset.Spacing),
            tileset.Margin + row * (tileset.TileHeight + tileset.Spacing),
            tileset.TileWidth,
            tileset.TileHeight);

        SpriteEffects effects = SpriteEffects.None;
        if ((rawGid & flipHorizontal) != 0)
            effects |= SpriteEffects.FlipHorizontally;
        if ((rawGid & flipVertical) != 0)
            effects |= SpriteEffects.FlipVertically;

        return new TiledTileSprite(tileset.FirstGid, source, effects);
    }
}
