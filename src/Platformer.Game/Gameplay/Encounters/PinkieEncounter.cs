using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;
using Microsoft.Xna.Framework.Graphics;
using Platformer.Game.Audio;
using Platformer.Game.Combat;
using Platformer.Game.Combat.Projectiles;
using Platformer.Game.Entities;
using Platformer.Game.Entities.Enemies.Bosses;
using Platformer.Game.Graphics;
using Platformer.Game.World;
using Platformer.Game.World.Platforms.Spawning;
using Platformer.Game.World.Transitions;

namespace Platformer.Game.Gameplay.Encounters;

/// <summary>Coordinates Pinkie's arena, attack presentation, and victory.</summary>
internal sealed class PinkieEncounter : IDisposable
{
    private readonly Level _level;
    private readonly Pinkie? _boss;
    private readonly PlatformSpawner? _spawner;
    private readonly AudioSystem _audio;
    private readonly ProjectileManager _projectiles;
    private readonly SpriteAnimator _animator = new() { FramesPerSecond = 12f };
    private readonly Texture2D? _claw;
    private readonly BossHealthBarRenderer? _healthBar;
    private SoundEffectInstance? _victory;

    /// <summary>Gets the victory portal after the boss is defeated.</summary>
    public LevelTransition? ExitPortal { get; private set; }

    /// <summary>Initializes a new <see cref="PinkieEncounter"/> instance.</summary>
    public PinkieEncounter(Level level, Pinkie? boss, AudioSystem audio, ProjectileManager projectiles, SpriteAssets sprites)
    {
        _level = level;
        _boss = boss;
        _audio = audio;
        _projectiles = projectiles;
        _spawner = CreateSpawner(level);

        if (boss is null)
            return;

        boss.SpikeStomped += PlayStomp;
        boss.Enraged += PlayRageRoar;
        _claw = sprites.Load(Path.Combine("Pinkie", "falling_claw.png"));
        _healthBar = new BossHealthBarRenderer(
            sprites.Load(Path.Combine("Pinkie", "boss_name.png")),
            sprites.Load(Path.Combine("Pinkie", "health_frame.png")));

        foreach (string clip in new[] { "Idle", "Bark", "Stomp", "Enraged Idle", "Enraged Bark", "Enraged Stomp" })
        {
            string folder = clip.Replace(' ', '_');
            _animator.AddAnimation(clip, sprites.LoadFrames("Pinkie", folder, folder.ToLowerInvariant(), 6));
        }

        _animator.Play("Idle");
    }

    /// <summary>Advances arena platforms at the rate set by Pinkie's current phase.</summary>
    /// <param name="time">The elapsed game time before any arena speed adjustment.</param>
    /// <param name="player">The player, whose support is cleared if a spawned platform is removed.</param>
    public void UpdatePlatforms(GameTime time, Player player)
    {
        GameTime platformTime = _boss is { IsEnraged: false }
            ? new GameTime(time.TotalGameTime, time.ElapsedGameTime * 0.7)
            : time;
        _spawner?.Update(platformTime, player);
        _level.UpdateMovingPlatforms(platformTime);
    }

    /// <summary>Advances the object by one simulation step.</summary>
    public void Update(GameTime time, Player player, Rectangle levelBounds)
    {
        if (_boss is not { } boss)
            return;

        if (boss.IsDead && ExitPortal is null)
            CompleteFight(boss);

        boss.Update(time);
        if (!boss.IsDead && boss.Hitbox.Intersects(player.Hitbox))
            player.Kill();

        bool enraged = boss.IsEnraged;
        _animator.Update(time);
        if (boss.UpdateStomp(time, player, levelBounds, _projectiles) is { } phase)
        {
            PlaySound(enraged ? "bark_demonic" : phase == PinkieStompPhase.Spikes ? "bark_spikes" : "bark_waves");
            _animator.Play(enraged ? "Enraged Stomp" : "Stomp", loop: false, restart: true);
        }
        else if (!player.IsDead && boss.TryFire(time, player.Hitbox.Center) is Wave wave)
        {
            _projectiles.Add(wave);
            PlaySound(enraged ? "bark_demonic" : "bark_waves");
            _animator.Play(enraged ? "Enraged Bark" : "Bark", loop: false, restart: true);
        }
        else if (!_animator.IsPlayingOneShot)
        {
            _animator.Play(enraged ? "Enraged Idle" : "Idle");
        }
    }

    private void CompleteFight(Pinkie boss)
    {
        _level.StopMovingPlatforms();
        _spawner?.Stop();
        _projectiles.Clear();
        _audio.StopMusic();
        _victory = _audio.PlayEffect("victory", replaceExisting: false);

        const int width = 64;
        const int height = 96;
        Rectangle bed = boss.BedBounds;
        ExitPortal = new LevelTransition(
            new Rectangle(bed.Center.X - width / 2, bed.Top - height, width, height),
            targetLevel: Platformer.Game.Checkpoints.RunProgressStore.FirstLevel);
        _level.LevelTransitions.Add(ExitPortal);
    }

    /// <summary>Restores the initial state.</summary>
    public void Reset(Player player)
    {
        ClearVictory();
        _spawner?.Reset(player);
        _level.ResetMovingPlatforms();

        if (_boss is not { } boss)
            return;

        _audio.PlayMusic(_level.Music);
        boss.Reset();
        _healthBar?.Reset();
        _animator.Play("Idle", restart: true);
    }

    private void ClearVictory()
    {
        if (_victory is { IsDisposed: false } track)
            track.Stop();
        _victory = null;

        if (ExitPortal is { } portal)
            _level.LevelTransitions.Remove(portal);
        ExitPortal = null;
    }

    /// <summary>Draws Pinkie and the falling spike hazards.</summary>
    public void DrawBoss(SpriteBatch batch, Color hitFlashTint)
    {
        if (_boss is not { } boss || (boss.IsDead && !boss.Health.IsFlashing))
            return;

        foreach (var spike in boss.FallingSpikes)
            batch.Draw(_claw!, spike.Bounds, Color.White);

        Texture2D frame = _animator.CurrentFrame;
        Vector2 feet = boss.Position + new Vector2(boss.Width / 2f, boss.Height + 14);
        Vector2 anchor = new(frame.Width / 2f, frame.Height - 8);
        Color tint = Color.Lerp(Color.White, hitFlashTint, boss.Health.HitFlashStrength);
        batch.Draw(frame, feet, null, tint, 0f, anchor, boss.Hitbox.Height / 144f, SpriteEffects.None, 0f);
    }

    /// <summary>Draws the victory portal when available.</summary>
    public void DrawPortal(SpriteBatch batch, Texture2D circle, Texture2D glow, float pulse)
    {
        if (ExitPortal is not { } exit)
            return;

        Rectangle portal = exit.Bounds;
        batch.Draw(circle, portal, Color.MediumPurple);
        portal.Inflate(-6, -7);
        batch.Draw(circle, portal, new Color(40, 24, 70));
        batch.Draw(glow, portal, Color.Violet * (0.6f + 0.35f * pulse));
    }

    /// <summary>Draws the current boss health display.</summary>
    public void DrawHud(SpriteBatch batch, Texture2D pixel, int viewportWidth, float elapsed)
    {
        if (_boss is { } boss)
            _healthBar?.Draw(batch, pixel, viewportWidth, boss.Health, boss.IsEnraged, elapsed);
    }

    private void PlaySound(string name, float gain = 1f) => _audio.PlayEffect(name, replaceExisting: false, gain: gain);
    private void PlayStomp() => PlaySound("pinkie-stomp", 6f);
    private void PlayRageRoar() => PlaySound("pinkie-rage-roar", 5f);

    private static PlatformSpawner? CreateSpawner(Level level)
    {
        if (string.IsNullOrWhiteSpace(level.PlatformSpawnPattern))
            return null;

        string name = level.PlatformSpawnPattern;
        if (Path.GetFileNameWithoutExtension(name) != name || name is "." or "..")
            throw new InvalidDataException($"Invalid platform spawn pattern: {name}");

        var factory = level.PlatformFactory ?? throw new InvalidOperationException("Platform factory was not initialized.");
        string path = Path.Combine(AppContext.BaseDirectory, "Content", "Platforms", "Patterns", name + ".json");
        return new PlatformSpawner(factory, level, PlatformSpawnPatternLoader.Load(path));
    }

    /// <summary>Releases resources owned by this instance.</summary>
    public void Dispose()
    {
        ClearVictory();
        if (_boss is { } boss)
        {
            boss.SpikeStomped -= PlayStomp;
            boss.Enraged -= PlayRageRoar;
        }
    }
}
