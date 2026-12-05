using System.Buffers.Binary;
using Microsoft.Xna.Framework.Audio;
using NVorbis;

namespace Platformer.Game.Audio;

/// <summary>Streams Vorbis audio through queued MonoGame buffers.</summary>
internal sealed class MusicStream : IDisposable
{
    private const int QueuedBuffers = 3;

    private readonly VorbisReader _reader;
    private readonly DynamicSoundEffectInstance _voice;
    private readonly float[] _samples;
    private readonly byte[] _pcm;
    private readonly bool _loop;
    private bool _finished;

    /// <summary>Initializes a new <see cref="MusicStream"/> instance.</summary>
    public MusicStream(string path, bool loop)
    {
        _reader = new VorbisReader(path);
        _loop = loop;

        try
        {
            // Each buffer holds about a quarter second at normal speed.
            int sampleCount = (_reader.SampleRate / 4) * _reader.Channels;
            _samples = new float[sampleCount];
            _pcm = new byte[sampleCount * sizeof(short)];
            _voice = new DynamicSoundEffectInstance(_reader.SampleRate, (AudioChannels)_reader.Channels);
        }
        catch
        {
            _reader.Dispose();
            throw;
        }
    }

    /// <summary>Sets playback volume.</summary>
    public void SetVolume(float value) => _voice.Volume = value;

    /// <summary>Sets playback pitch.</summary>
    public void SetPitch(float value) => _voice.Pitch = value;

    /// <summary>Starts or selects playback.</summary>
    public void Play()
    {
        if (QueueBuffers())
            _voice.Play();
    }

    /// <summary>Refills streaming buffers and reports whether any audio remains queued.</summary>
    public bool QueueBuffers()
    {
        while (!_finished && _voice.PendingBufferCount < QueuedBuffers)
        {
            int count = ReadBuffer();
            if (count == 0)
                break;

            for (int i = 0; i < count; i++)
            {
                short sample = (short)(Math.Clamp(_samples[i], -1f, 1f) * short.MaxValue);
                BinaryPrimitives.WriteInt16LittleEndian(_pcm.AsSpan(i * sizeof(short), sizeof(short)), sample);
            }

            _voice.SubmitBuffer(_pcm, 0, count * sizeof(short));
        }

        return _voice.PendingBufferCount > 0;
    }

    private int ReadBuffer()
    {
        int count = 0;
        while (count < _samples.Length)
        {
            int read = _reader.ReadSamples(_samples, count, _samples.Length - count);
            if (read == 0 && _loop)
            {
                _reader.SamplePosition = 0;
                read = _reader.ReadSamples(_samples, count, _samples.Length - count);
            }

            if (read == 0)
            {
                _finished = true;
                break;
            }

            count += read;
        }

        return count;
    }

    /// <summary>Releases resources owned by this instance.</summary>
    public void Dispose()
    {
        _voice.Stop();
        _voice.Dispose();
        _reader.Dispose();
    }
}
