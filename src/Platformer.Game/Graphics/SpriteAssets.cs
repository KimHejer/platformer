using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Platformer.Game.Graphics;

/// <summary>Owns the texture cache for shared sprite assets.</summary>
/// <param name="device">The graphics device that creates textures.</param>
internal sealed class SpriteAssets(GraphicsDevice device) : IDisposable
{
    private readonly Dictionary<string, Texture2D> _textures = new(StringComparer.Ordinal);

    /// <summary>Loads or retrieves a texture by its sprite-relative path.</summary>
    public Texture2D Load(string path)
    {
        if (_textures.TryGetValue(path, out Texture2D? texture))
            return texture;

        using var stream = TitleContainer.OpenStream(Path.Combine("Content", "Sprites", path));
        texture = Texture2D.FromStream(device, stream);
        _textures.Add(path, texture);
        return texture;
    }

    /// <summary>Loads the numbered sprite animation frames in order.</summary>
    public Texture2D[] LoadFrames(string character, string folder, string prefix, int count = 12)
    {
        var frames = new Texture2D[count];
        for (int i = 0; i < frames.Length; i++)
            frames[i] = Load(Path.Combine(character, folder, $"{prefix}_{i + 1:00}.png"));

        return frames;
    }

    /// <summary>Releases resources owned by this instance.</summary>
    public void Dispose()
    {
        foreach (Texture2D texture in _textures.Values)
            texture.Dispose();

        _textures.Clear();
    }
}
