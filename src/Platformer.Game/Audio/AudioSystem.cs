using Microsoft.Xna.Framework.Audio;

namespace Platformer.Game.Audio;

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

    public float MusicVolume
    {
        get => _musicVolume;
        set
        {
            _musicVolume = Math.Clamp(value, 0f, 1f);
            _music?.SetVolume(_musicVolume * _masterVolume);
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
            UpdateEffectVolumes();
        }
    }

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

    public void StopMusic()
    {
        _music?.Dispose();
        _music = null;
    }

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

    public void Dispose()
    {
        StopMusic();
        StopEffect();

        foreach (SoundEffect effect in _effects.Values)
            effect.Dispose();

        _effects.Clear();
    }
}
