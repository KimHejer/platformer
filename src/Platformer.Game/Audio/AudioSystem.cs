using Microsoft.Xna.Framework.Audio;

namespace Platformer.Game.Audio;

/// <summary>Mixes streamed background music and cached WAV effects.</summary>
/// <param name="audioDirectory">The directory containing the Music and Effects asset folders.</param>
public sealed class AudioSystem(string audioDirectory) : IDisposable
{
    private readonly Dictionary<string, SoundEffect> _effects = new(StringComparer.Ordinal);
    private readonly List<(SoundEffectInstance Instance, float Gain)> _playingEffects = new();
    private MusicStream? _music;
    private float _masterVolume = 1f;
    private float _musicVolume = 0.01f;
    private float _musicSpeed = 1f;
    private float _effectVolume = 0.01f;
    private float _effectSpeed = 1f;

    /// <summary>Gets or sets the overall volume gain from zero to one.</summary>
    public float MasterVolume
    {
        get => _masterVolume;
        set
        {
            _masterVolume = Math.Clamp(value, 0f, 1f);
            _music?.SetVolume(_musicVolume * _masterVolume);
            UpdateEffectVolumes();
        }
    }

    /// <summary>Gets or sets the background music gain from zero to one.</summary>
    public float MusicVolume
    {
        get => _musicVolume;
        set
        {
            _musicVolume = Math.Clamp(value, 0f, 1f);
            _music?.SetVolume(_musicVolume * _masterVolume);
        }
    }

    /// <summary>Gets or sets the music rate, clamped to 0.5–2 times normal.</summary>
    public float MusicSpeed
    {
        get => _musicSpeed;
        set
        {
            _musicSpeed = Math.Clamp(value, 0.5f, 2f);
            _music?.SetPitch(MathF.Log2(_musicSpeed));
        }
    }

    /// <summary>Gets or sets the sound-effect gain from zero to one.</summary>
    public float EffectVolume
    {
        get => _effectVolume;
        set
        {
            _effectVolume = Math.Clamp(value, 0f, 1f);
            UpdateEffectVolumes();
        }
    }

    /// <summary>Gets or sets the effect rate, clamped to 0.5–2 times normal.</summary>
    public float EffectSpeed
    {
        get => _effectSpeed;
        set
        {
            _effectSpeed = Math.Clamp(value, 0.5f, 2f);
            foreach (var (effect, _) in _playingEffects)
                effect.Pitch = MathF.Log2(_effectSpeed);
        }
    }

    // Passing no track stops the music, as on levels without a music entry.
    /// <summary>Replaces the current background track, or stops it when no track is supplied.</summary>
    /// <param name="track">The OGG asset name without its extension, or null to stop music.</param>
    /// <param name="loop">Whether the track repeats after reaching its end.</param>
    public void PlayMusic(string? track, bool loop = true)
    {
        StopMusic();
        if (string.IsNullOrWhiteSpace(track))
            return;

        _music = new MusicStream(Path.Combine(audioDirectory, "Music", track + ".ogg"), loop);
        try
        {
            _music.SetVolume(_musicVolume * _masterVolume);
            _music.SetPitch(MathF.Log2(_musicSpeed));
            _music.Play();
        }
        catch
        {
            StopMusic();
            throw;
        }
    }

    /// <summary>Stops and releases the current background track.</summary>
    public void StopMusic()
    {
        _music?.Dispose();
        _music = null;
    }

    /// <summary>Plays a sound effect and returns its live playback instance.</summary>
    /// <param name="name">The WAV asset name without its extension.</param>
    /// <param name="loop">Whether the effect repeats until stopped.</param>
    /// <param name="replaceExisting">Whether active effects should stop before this one starts.</param>
    /// <param name="gain">The multiplier applied to this effect's volume before master gain.</param>
    /// <returns>The mixer-owned instance, which the mixer disposes when playback stops.</returns>
    public SoundEffectInstance PlayEffect(string name, bool loop = false, bool replaceExisting = true, float gain = 1f)
    {
        if (replaceExisting)
            StopEffect();

        if (!_effects.TryGetValue(name, out SoundEffect? effect))
        {
            using var stream = File.OpenRead(Path.Combine(audioDirectory, "Effects", name + ".wav"));
            effect = SoundEffect.FromStream(stream);
            _effects.Add(name, effect);
        }

        SoundEffectInstance instance = effect.CreateInstance();
        try
        {
            instance.IsLooped = loop;
            instance.Volume = EffectPlaybackVolume(gain);
            instance.Pitch = MathF.Log2(_effectSpeed);
            instance.Play();
            _playingEffects.Add((instance, gain));
            return instance;
        }
        catch
        {
            instance.Dispose();
            throw;
        }
    }

    /// <summary>Stops and releases all active effects.</summary>
    public void StopEffect()
    {
        foreach (var (effect, _) in _playingEffects)
            effect.Dispose();

        _playingEffects.Clear();
    }

    private float EffectPlaybackVolume(float gain) => _masterVolume * Math.Clamp(_effectVolume * gain, 0f, 1f);

    private void UpdateEffectVolumes()
    {
        foreach (var (effect, gain) in _playingEffects)
            effect.Volume = EffectPlaybackVolume(gain);
    }

    /// <summary>Refills music buffers and frees finished sound effect instances.</summary>
    public void Update()
    {
        if (_music is not null && !_music.QueueBuffers())
            StopMusic();

        for (int i = _playingEffects.Count - 1; i >= 0; i--)
        {
            SoundEffectInstance effect = _playingEffects[i].Instance;
            if (effect.State != SoundState.Stopped)
                continue;

            effect.Dispose();
            _playingEffects.RemoveAt(i);
        }
    }

    /// <summary>Releases resources owned by this instance.</summary>
    public void Dispose()
    {
        StopMusic();
        StopEffect();

        foreach (SoundEffect effect in _effects.Values)
            effect.Dispose();

        _effects.Clear();
    }
}
