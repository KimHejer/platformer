using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Platformer.Game.Graphics;

public class SpriteAnimator
{
    private readonly Dictionary<string, Texture2D[]> _animations = new();

    private string _currentAnimation = "";
    private int _currentFrame = 0;
    private float _elapsedTime = 0f;
    private bool _loop = true;

    public float FramesPerSecond { get; set; } = 24f;
    public bool IsFinished { get; private set; }
    public bool IsPlayingOneShot => !_loop && !IsFinished;
    
    public Texture2D CurrentFrame => _animations[_currentAnimation][_currentFrame];

    public void AddAnimation(string name, Texture2D[] frames)
    {
        if (frames.Length == 0)
            throw new ArgumentException("Animation must have frames.");

        _animations.Add(name, frames);
    }

    public void Play(string name, bool loop = true, bool restart = false)
    {
        if (_currentAnimation == name && !restart)
            return;
        
        if (!_animations.ContainsKey(name))
            throw new ArgumentException($"Unknown animation: {name}");
        
        _currentAnimation = name;
        _currentFrame = 0;
        _elapsedTime = 0f;
        _loop = loop;
        IsFinished = false;
    }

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
