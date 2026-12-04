using Microsoft.Xna.Framework.Audio;

namespace Platformer.Game.Audio;

public sealed class AudioSystem(string audioDirectory) : IDisposable
{
    private readonly Dictionary<string, SoundEffect> _effects = new(StringComparer.Ordinal);
    private MusicStream? _music;
    private SoundEffectInstance? _effect;
    private float _musicVolume = 0.01f;
    private float _musicSpeed = 1f;
    private float _effectVolume = 0.05f;
    private float _effectSpeed = 1f;

    public float MusicVolume
    {
        get => _musicVolume;
        set
        {
            _musicVolume = Math.Clamp(value, 0f, 1f);
            _music?.SetVolume(_musicVolume);
        }
    }

    public float MusicSpeed
    {
        get => _musicSpeed;
        set
        {
            _musicSpeed = Math.Clamp(value, 0.5f, 2f);
            _music?.SetPitch(MathF.Log2(_musicSpeed));
        }
    }

    public float EffectVolume
    {
        get => _effectVolume;
        set
        {
            _effectVolume = Math.Clamp(value, 0f, 1f);
            if (_effect is not null)
                _effect.Volume = _effectVolume;
        }
    }

    public float EffectSpeed
    {
        get => _effectSpeed;
        set
        {
            _effectSpeed = Math.Clamp(value, 0.5f, 2f);
            if (_effect is not null)
                _effect.Pitch = MathF.Log2(_effectSpeed);
        }
    }

    // Passing no track stops the music, as on levels without a music entry.
    public void PlayMusic(string? track, bool loop = true)
    {
        StopMusic();
        if (string.IsNullOrWhiteSpace(track))
            return;

        _music = new MusicStream(Path.Combine(audioDirectory, "Music", track + ".ogg"), loop);
        try
        {
            _music.SetVolume(_musicVolume);
            _music.SetPitch(MathF.Log2(_musicSpeed));
            _music.Play();
        }
        catch
        {
            StopMusic();
            throw;
        }
    }

    public void StopMusic()
    {
        _music?.Dispose();
        _music = null;
    }

    // The effect channel can replace a playing effect without interrupting music.
    public void PlayEffect(string name, bool loop = false)
    {
        StopEffect();
        if (!_effects.TryGetValue(name, out SoundEffect? effect))
        {
            using var stream = File.OpenRead(Path.Combine(audioDirectory, "Effects", name + ".wav"));
            effect = SoundEffect.FromStream(stream);
            _effects.Add(name, effect);
        }

        _effect = effect.CreateInstance();
        try
        {
            _effect.IsLooped = loop;
            _effect.Volume = _effectVolume;
            _effect.Pitch = MathF.Log2(_effectSpeed);
            _effect.Play();
        }
        catch
        {
            StopEffect();
            throw;
        }
    }

    public void StopEffect()
    {
        _effect?.Dispose();
        _effect = null;
    }

    public void Update()
    {
        if (_music is not null && !_music.QueueBuffers())
            StopMusic();

        if (_effect?.State == SoundState.Stopped)
            StopEffect();
    }

    public void Dispose()
    {
        StopMusic();
        StopEffect();

        foreach (SoundEffect effect in _effects.Values)
            effect.Dispose();

        _effects.Clear();
    }
}
