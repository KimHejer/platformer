using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;
using Microsoft.Xna.Framework.Graphics;
using Platformer.Game.Audio;
using Platformer.Game.Combat.Projectiles;
using Platformer.Game.Entities;
using Platformer.Game.Entities.Enemies;
using Platformer.Game.Graphics;
using Platformer.Game.World;

namespace Platformer.Game.Gameplay.Encounters;

internal sealed class BearChaseEncounter : IDisposable
{
    private readonly Level _level;
    private readonly Player _player;
    private readonly Camera2D _camera;
    private readonly AudioSystem _audio;
    private readonly StationaryEnemy[] _cubs;
    private readonly Texture2D? _hunterTexture;
    private readonly SpriteAnimator _bearAnimator = new() { FramesPerSecond = 12f };
    private MamaBear? _bear;
    private HunterShot? _shot;
    private SoundEffectInstance? _roar;
    private bool _chaseMusicPlaying;

    public BearChaseEncounter(Level level, Player player, Camera2D camera, AudioSystem audio, SpriteAssets sprites)
    {
        _level = level;
        _player = player;
        _camera = camera;
        _audio = audio;
        _hunterTexture = level.Hunters.Count > 0 ? sprites.LoadFrames("Hunter", "Idle", "idle", 1)[0] : null;
        _cubs = level.ChaseMusic is not null
            ? level.Enemies.OfType<StationaryEnemy>().Where(enemy => enemy.SpriteName == "BearCub").ToArray()
            : [];

        if (level.ChaseMusic is not null)
            _bearAnimator.AddAnimation("Run", sprites.LoadFrames("MamaBear", "Run", "run", 6));

        foreach (var cub in _cubs)
            cub.Died += BeginChase;
    }

    private void BeginChase()
    {
        if (_player.IsDead || _roar is { IsDisposed: false })
            return;

        _roar = _audio.PlayEffect("bear-roar", replaceExisting: false, gain: 3f);
        if (!_chaseMusicPlaying)
        {
            _audio.PlayMusic(_level.ChaseMusic);
            _chaseMusicPlaying = true;
        }

        if (_bear is null)
        {
            _camera.Update(_player.Center, _level.CameraBounds.X, _level.CameraBounds.Y);
            _bear = new MamaBear(_camera.Position.X, _player);
            _bearAnimator.Play("Run", restart: true);
        }
    }

    public void Update(GameTime time, Point viewport)
    {
        if (_player.IsDead)
            return;

        UpdateHunter(time, viewport);
        if (!_player.IsDead && _bear is { } bear)
        {
            bear.Chase(time, _player, _camera.Position.Y + viewport.Y);
            _bearAnimator.Update(time);
        }
    }

    private void UpdateHunter(GameTime time, Point viewport)
    {
        if (_shot is { } shot)
        {
            var hit = shot.Update((float)time.ElapsedGameTime.TotalSeconds, _player.Hitbox, _bear?.Hitbox);
            if (hit.Bear)
            {
                _bear = null;
                ResetMusic();
            }

            if (!shot.IsActive)
                _shot = null;

            if (hit.Player)
                _player.Kill();

            return;
        }

        if (_bear is null || _hunterTexture is not { } texture)
            return;

        Vector2 view = _camera.Position;
        foreach (var (feet, topPelletTarget) in _level.Hunters)
        {
            Rectangle bounds = HunterBounds(texture, feet);
            if (bounds.Left < view.X || bounds.Top < view.Y ||
                bounds.Right > view.X + viewport.X || bounds.Bottom > view.Y + viewport.Y)
                continue;

            Vector2 muzzle = feet + new Vector2(-62f, -67f);
            _shot = new HunterShot(muzzle, -Vector2.UnitX, topPelletTarget);
            _audio.PlayEffect("shot-1", replaceExisting: false);
            break;
        }
    }

    public void DrawHunter(SpriteBatch batch)
    {
        if (_hunterTexture is not { } texture)
            return;

        foreach (var (feet, _) in _level.Hunters)
            batch.Draw(texture, HunterBounds(texture, feet), Color.White);
    }

    public void DrawBear(SpriteBatch batch)
    {
        if (_bear is not { } bear)
            return;

        Texture2D frame = _bearAnimator.CurrentFrame;
        Vector2 feet = bear.Position + new Vector2(bear.Width / 2f, bear.Height);
        Vector2 anchor = new(frame.Width / 2f, frame.Height - 2f);
        SpriteEffects facing = bear.FacingRight ? SpriteEffects.None : SpriteEffects.FlipHorizontally;
        batch.Draw(frame, feet, null, Color.White, 0f, anchor, 1f, facing, 0f);
    }

    public void DrawShot(SpriteBatch batch, Texture2D pixel, Texture2D circle) =>
        _shot?.Draw(batch, pixel, circle);

    private static Rectangle HunterBounds(Texture2D texture, Vector2 feet) =>
        new((int)feet.X - texture.Width / 2, (int)feet.Y - texture.Height, texture.Width, texture.Height);

    public void Reset()
    {
        _bear = null;
        _shot = null;
        ResetMusic();
    }

    private void ResetMusic()
    {
        StopRoar();
        if (_chaseMusicPlaying)
        {
            _audio.PlayMusic(_level.Music);
            _chaseMusicPlaying = false;
        }
    }

    private void StopRoar()
    {
        if (_roar is { IsDisposed: false } roar)
            roar.Stop();
        _roar = null;
    }

    public void Dispose()
    {
        foreach (var cub in _cubs)
            cub.Died -= BeginChase;
        StopRoar();
    }
}
