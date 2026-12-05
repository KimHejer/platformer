using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Platformer.Game.Entities;

namespace Platformer.Game.Graphics;

/// <summary>Draws boss health and animates the recent-damage trail.</summary>
/// <param name="nameTexture">The boss name artwork.</param>
/// <param name="frameTexture">The health bar frame artwork.</param>
internal sealed class BossHealthBarRenderer(Texture2D nameTexture, Texture2D frameTexture)
{
    private float _fill = 1f;
    private float _trail = 1f;
    private float _hold;
    private float _target = 1f;

    /// <summary>Restores the initial state.</summary>
    public void Reset()
    {
        _fill = _trail = _target = 1f;
        _hold = 0f;
    }

    /// <summary>Draws the object using the supplied sprite batch.</summary>
    public void Draw(SpriteBatch batch, Texture2D pixel, int viewportWidth, Health health, bool enraged, float elapsed)
    {
        float ratio = health.Current / (float)health.Max;
        if (ratio > _target)
        {
            _fill = _trail = ratio;
            _hold = 0f;
        }
        else if (ratio < _target)
        {
            _hold = 0.22f;
        }

        _target = ratio;
        _fill = EaseHealth(_fill, ratio, elapsed, 22f);
        float drainTime = MathF.Max(0f, elapsed - _hold);
        _hold = MathF.Max(0f, _hold - elapsed);
        _trail = EaseHealth(_trail, ratio, drainTime, 5f);
        if (health.IsDead && _trail <= 0f)
            return;

        const int nameScale = 3;
        const int nameplateTop = 32;
        const int nameplatePadding = 5;
        int nameWidth = nameTexture.Width * nameScale;
        int nameHeight = nameTexture.Height * nameScale;
        Rectangle name = new((viewportWidth - nameWidth) / 2, nameplateTop + nameplatePadding, nameWidth, nameHeight);
        Rectangle nameplate = name;
        nameplate.Inflate(10, nameplatePadding);

        int frameWidth = Math.Min(456, viewportWidth / 2);
        int frameHeight = (int)MathF.Round(frameWidth * frameTexture.Height / (float)frameTexture.Width);
        Rectangle frame = new((viewportWidth - frameWidth) / 2, nameplate.Bottom + 8, frameWidth, frameHeight);
        int left = frame.X + frame.Width * 71 / 640;
        int top = frame.Y + frame.Height * 34 / 96;
        int right = frame.X + (int)MathF.Ceiling(frame.Width * 568 / 640f);
        int bottom = frame.Y + (int)MathF.Ceiling(frame.Height * 71 / 96f);
        Rectangle track = new(left, top, right - left, bottom - top);
        int healthWidth = (int)MathF.Round(track.Width * _fill);
        int trailWidth = (int)MathF.Round(track.Width * _trail);

        batch.Begin(samplerState: SamplerState.PointClamp);
        batch.Draw(pixel, nameplate, new Color(112, 67, 89));
        nameplate.Inflate(-2, -2);
        batch.Draw(pixel, nameplate, new Color(24, 17, 30));
        batch.Draw(nameTexture, name, Color.White);
        batch.Draw(pixel, track, new Color(57, 34, 48));
        if (trailWidth > healthWidth)
        {
            Rectangle damage = new(track.X + healthWidth, track.Y, trailWidth - healthWidth, track.Height);
            batch.Draw(pixel, damage, new Color(249, 112, 29));
            damage.Height = Math.Max(1, damage.Height / 3);
            batch.Draw(pixel, damage, new Color(255, 207, 113));
        }

        if (healthWidth > 0)
        {
            Rectangle fill = new(track.X, track.Y, healthWidth, track.Height);
            Color color = enraged
                ? new Color(216, 52, 46)
                : new Color(174, 39, 67);
            batch.Draw(pixel, fill, color);
            fill.Height = Math.Max(1, fill.Height / 4);
            batch.Draw(pixel, fill, Color.Lerp(color, Color.PeachPuff, 0.35f));
        }
        batch.Draw(frameTexture, frame, Color.White);
        batch.End();
    }

    private static float EaseHealth(float displayed, float target, float elapsed, float speed)
    {
        float next = MathHelper.Lerp(displayed, target, 1f - MathF.Exp(-speed * elapsed));
        return MathF.Abs(next - target) < 0.001f ? target : next;
    }
}
