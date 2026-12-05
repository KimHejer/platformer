using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Platformer.Game.Graphics;

internal sealed class SpriteAssets(GraphicsDevice device) : IDisposable
{
    private readonly Dictionary<string, Texture2D> _textures = new(StringComparer.Ordinal);

    public Texture2D Load(string path)
    {
        if (_textures.TryGetValue(path, out Texture2D? texture))
            return texture;

        using var stream = TitleContainer.OpenStream(Path.Combine("Content", "Sprites", path));
        texture = Texture2D.FromStream(device, stream);
        _textures.Add(path, texture);
        return texture;
    }

    public Texture2D[] LoadFrames(string character, string folder, string prefix, int count = 12)
    {
        var frames = new Texture2D[count];
        for (int i = 0; i < frames.Length; i++)
            frames[i] = Load(Path.Combine(character, folder, $"{prefix}_{i + 1:00}.png"));

        return frames;
    }

    public void Dispose()
    {
        foreach (Texture2D texture in _textures.Values)
            texture.Dispose();

        _textures.Clear();
    }
}
