using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Platformer.Game.Graphics;

/// <summary>Owns the texture cache for shared sprite assets.</summary>
/// <param name="device">The graphics device that creates textures.</param>
internal sealed class SpriteAssets(GraphicsDevice device) : IDisposable
{
    private readonly Dictionary<(string Path, bool PremultiplyAlpha), Texture2D> _textures = new();

    /// <summary>Loads or retrieves a texture by its sprite-relative path.</summary>
    public Texture2D Load(string path, bool premultiplyAlpha = false)
    {
        var key = (path, premultiplyAlpha);
        if (_textures.TryGetValue(key, out Texture2D? texture))
            return texture;

        using var stream = TitleContainer.OpenStream(Path.Combine("Content", "Sprites", path));
        texture = premultiplyAlpha
            ? Texture2D.FromStream(device, stream, DefaultColorProcessors.PremultiplyAlpha)
            : Texture2D.FromStream(device, stream);
        _textures.Add(key, texture);
        return texture;
    }

    /// <summary>Loads the numbered sprite animation frames in order.</summary>
    public Texture2D[] LoadFrames(string character, string folder, string prefix, int count = 12,
        bool premultiplyAlpha = false)
    {
        var frames = new Texture2D[count];
        for (int i = 0; i < frames.Length; i++)
            frames[i] = Load(Path.Combine(character, folder, $"{prefix}_{i + 1:00}.png"), premultiplyAlpha);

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
