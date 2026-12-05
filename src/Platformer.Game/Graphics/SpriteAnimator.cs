using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Platformer.Game.Graphics;

/// <summary>Selects animation frames and tracks looping and one-shot clips.</summary>
public class SpriteAnimator
{
    private readonly Dictionary<string, Texture2D[]> _animations = new();

    private string _currentAnimation = "";
    private int _currentFrame = 0;
    private float _elapsedTime = 0f;
    private bool _loop = true;

    /// <summary>Gets or sets the animation playback rate.</summary>
    public float FramesPerSecond { get; set; } = 24f;
    /// <summary>Gets whether the current clip has finished.</summary>
    public bool IsFinished { get; private set; }
    /// <summary>Gets whether a non-looping clip is still playing.</summary>
    public bool IsPlayingOneShot => !_loop && !IsFinished;
    /// <summary>Gets the name of the current animation.</summary>
    public string CurrentAnimation => _currentAnimation;
    /// <summary>Gets the index of the visible frame.</summary>
    public int CurrentFrameIndex => _currentFrame;
    
    /// <summary>Gets the texture for the visible frame.</summary>
    public Texture2D CurrentFrame => _animations[_currentAnimation][_currentFrame];

    /// <summary>Registers a named clip and its ordered frames.</summary>
    public void AddAnimation(string name, Texture2D[] frames)
    {
        if (frames.Length == 0)
            throw new ArgumentException("Animation must have frames.");

        _animations.Add(name, frames);
    }

    /// <summary>Starts or selects playback.</summary>
    public void Play(string name, bool loop = true, bool restart = false, bool keepPhase = false)
    {
        if (_currentAnimation == name && !restart)
            return;
        
        if (!_animations.TryGetValue(name, out Texture2D[]? frames))
            throw new ArgumentException($"Unknown animation: {name}");

        float phase = keepPhase && _currentAnimation != ""
            ? (_currentFrame + _elapsedTime * FramesPerSecond) / _animations[_currentAnimation].Length
            : 0f;
        float frame = phase * frames.Length;
        _currentAnimation = name;
        _currentFrame = Math.Min((int)frame, frames.Length - 1);
        _elapsedTime = (frame - _currentFrame) / FramesPerSecond;
        _loop = loop;
        IsFinished = false;
    }

    /// <summary>Advances the object by one simulation step.</summary>
    public void Update(GameTime gameTime)
    {
        if (IsFinished)
            return;

        _elapsedTime += (float)gameTime.ElapsedGameTime.TotalSeconds;

        float frameDuration = 1f / FramesPerSecond;

        while (_elapsedTime >= frameDuration)
        {
            _elapsedTime -= frameDuration;

            int frameCount = _animations[_currentAnimation].Length;
            if (!_loop && _currentFrame == frameCount - 1)
            {
                IsFinished = true;
                return;
            }

            _currentFrame = (_currentFrame + 1) % frameCount;
        }
    }
}
