using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Platformer.Game.Audio;
using Platformer.Game.Settings;

using Platformer.Game.Entities;
using Platformer.Game.World;
using Platformer.Game.Physics;
using Platformer.Game.Graphics;
using Platformer.Game.Hazards;
using Platformer.Game.Combat;
using Platformer.Game.Combat.Weapons;
using Platformer.Game.Combat.Projectiles;
using Platformer.Game.Entities.Enemies;
using Platformer.Game.Checkpoints;
using Platformer.Game.World.Transitions;
using Platformer.Game.Gameplay.Interactables;
using Platformer.Game.World.Tiled;
using Platformer.Game.World.Platforms.Spawning;
using Platformer.Game.Entities.Enemies.Bosses;

namespace Platformer.Game;

public class Game1 : Microsoft.Xna.Framework.Game
{
    // Graphics
    private readonly GraphicsDeviceManager _graphics;
    private SpriteBatch _spriteBatch = null!;
    private Texture2D _pixel = null!;
    private Texture2D _spikeTexture = null!;
    private Texture2D _pinkieClawTexture = null!;
    private Texture2D _pinkieName = null!;
    private Texture2D _pinkieHealthFrame = null!;
    private float _pinkieHealthFill = 1f;
    private float _pinkieDamageTrail = 1f;
    private float _pinkieDamageHold;
    private float _pinkieHealthTarget = 1f;
    private Texture2D _checkpointTexture = null!;
    private Texture2D? _hunterTexture;
    private Texture2D _checkpointGlowTexture = null!;
    private static readonly Color HitFlashTint = new(255, 139, 54);

    // World
    private Level _level = null!;
    private Camera2D _camera = null!;
    private TiledMapRenderer? _tiledRenderer;
    private PlatformRenderer? _platformRenderer;
    private PlatformSpawner? _bossPlatformSpawner;
    private bool _arenaPlatformsFrozen;
    private LevelTransition? _bossExit;
    private SoundEffectInstance? _victoryTrack;
    private readonly AudioSystem _audio = new(Path.Combine(AppContext.BaseDirectory, "Content", "Audio"));

    // Player
    private Player _player = null!;
    private CheckpointManager _checkpointManager = null!;
    private bool _facingRight = true;

    // Animations
    private SpriteAnimator _kixAnimator = null!;

    private readonly Dictionary<Enemy, SpriteAnimator> _enemyAnimators = new();
    private readonly Dictionary<string, Texture2D[]> _animationCache = new();

    // Combat
    private Rifle _rifle = null!;
    private ProjectileManager _projectileManager = null!;

    // Death and respawning
    private const float RespawnDelay = 0.4f;
    private float _deathTimer;
    private SoundEffectInstance? _cubRoar;
    private bool _chaseMusicPlaying;
    private MamaBear? _mamaBear;
    private HunterShot? _hunterShot;
    private SpriteAnimator _mamaBearAnimator = null!;

    // Input
    private KeyboardState _previousKeyboard;
    private readonly GameSettings _settings = GameSettings.Load();
    private SettingsMenu _settingsMenu = null!;
    private bool _settingsOpen;

    public Game1()
    {
        _graphics = new GraphicsDeviceManager(this);
        _graphics.PreferredBackBufferWidth = 2400;
        _graphics.PreferredBackBufferHeight = 1200;
        Window.AllowUserResizing = true;

        Content.RootDirectory = "Content";
        IsMouseVisible = true;
    }

    protected override void Initialize()
    {
        _level = LevelLoader.Load(
            Path.Combine(
                AppContext.BaseDirectory,
                "Content",
                "Levels",
                //"level_01.json"
                "boss_01.json"
            )
        );

        _player = new Player(_level.SpawnPosition);
        _player.Jumped += isFirstJump => PlaySound(isFirstJump ? "jump-big" : "jump-small");
        _player.Hurt += () => PlaySound("hit_8bit");
        _player.Died += () =>
        {
            _mamaBear = null;
            _hunterShot = null;
            ResetChaseMusic();
            PlaySound("death_8bit");
        };
        _checkpointManager = new CheckpointManager(_level.SpawnPosition);

        _camera = new Camera2D(
            GraphicsDevice.Viewport.Width,
            GraphicsDevice.Viewport.Height
        );

        _rifle = new Rifle();
        _projectileManager = new ProjectileManager();
        _projectileManager.EnemyHit += () => PlaySound("hit_8bit");

        base.Initialize();
    }

    protected override void LoadContent()
    {
        _spriteBatch = new SpriteBatch(GraphicsDevice);

        _pixel = new Texture2D(GraphicsDevice, 1, 1);
        _pixel.SetData(new[] { Color.White });
        _checkpointTexture = CreateCircleTexture(256);
        _checkpointGlowTexture = CreateCircleTexture(256, softEdge: true);

        _spikeTexture = CreateSpikeTexture(32, 32);
        using (var stream = TitleContainer.OpenStream(Path.Combine(
            "Content", "Sprites", "Pinkie", "falling_claw.png")))
        {
            _pinkieClawTexture = Texture2D.FromStream(GraphicsDevice, stream);
        }
        using (var stream = TitleContainer.OpenStream(Path.Combine(
            "Content", "Sprites", "Pinkie", "boss_name.png")))
        {
            _pinkieName = Texture2D.FromStream(GraphicsDevice, stream);
        }
        using (var stream = TitleContainer.OpenStream(Path.Combine(
            "Content", "Sprites", "Pinkie", "health_frame.png")))
        {
            _pinkieHealthFrame = Texture2D.FromStream(GraphicsDevice, stream);
        }

        _kixAnimator = new SpriteAnimator { FramesPerSecond = 14f };

        _kixAnimator.AddAnimation("Idle", LoadFrames("Kix", "Idle", "idle"));
        _kixAnimator.AddAnimation("Run", LoadFrames("Kix", "Run", "run"));
        _kixAnimator.AddAnimation("RunShoot", LoadFrames("Kix", "Run_Shoot", "run_shoot"));
        _kixAnimator.AddAnimation("Jump", LoadFrames("Kix", "Jump", "jump", 8));
        _kixAnimator.AddAnimation("Fall", LoadFrames("Kix", "Fall", "fall"));
        _kixAnimator.AddAnimation("Land", LoadFrames("Kix", "Land", "land", 4));
        _kixAnimator.AddAnimation("Shoot", LoadFrames("Kix", "Shoot", "shoot"));
        _kixAnimator.AddAnimation("FallShoot", LoadFrames("Kix", "Fall_Shoot", "fall_shoot"));
        _kixAnimator.AddAnimation("Death", LoadFrames("Kix", "Death", "death"));

        _kixAnimator.Play("Idle");
        using (var stream = TitleContainer.OpenStream(Path.Combine("Content", "Sprites", "UI", "settings-font.png")))
        {
            var font = Texture2D.FromStream(GraphicsDevice, stream, DefaultColorProcessors.PremultiplyAlpha);
            _settingsMenu = new SettingsMenu(_settings, _audio, font, _kixAnimator.CurrentFrame);
            _settingsMenu.ApplyAudio();
        }
        InitializeEnemies();
        InitializePlatformSpawner();
        LoadWorldRenderers();
        _audio.PlayMusic(_level.Music);
    }

    protected override void Update(GameTime gameTime)
    {
        _audio.Update();
        KeyboardState keyboard = Keyboard.GetState();
        KeyboardState previous = _previousKeyboard;
        _previousKeyboard = keyboard;
        Point viewport = GraphicsDevice.Viewport.Bounds.Size;
        if (_camera.Resize(viewport.X, viewport.Y))
            _camera.Update(_player.Center, _level.CameraBounds.X, _level.CameraBounds.Y);

        if (_settingsOpen)
        {
            SettingsResult result = _settingsMenu.Update(keyboard, previous, Mouse.GetState(), viewport);
            if (result != SettingsResult.StayOpen)
            {
                _settingsMenu.ApplyAudio();
                _settingsOpen = false;
                if (result == SettingsResult.Quit)
                    Exit();
            }
            return;
        }

        Keys menuKey = _settings.KeyFor(GameAction.Settings);
        if ((keyboard.IsKeyDown(Keys.Escape) && previous.IsKeyUp(Keys.Escape)) ||
            (keyboard.IsKeyDown(menuKey) && previous.IsKeyUp(menuKey)))
        {
            _settingsMenu.Open(Mouse.GetState());
            _settingsOpen = true;
            return;
        }

        Keys resetKey = _settings.KeyFor(GameAction.Reset);
        bool rPressed = keyboard.IsKeyDown(resetKey) && previous.IsKeyUp(resetKey);
        if (rPressed)
        {
            Respawn();
            base.Update(gameTime);
            return;
        }

        float deltaTime = (float)gameTime.ElapsedGameTime.TotalSeconds;
        _player.Health.UpdateHitFlash(deltaTime);
        foreach (Enemy enemy in _level.Enemies)
            enemy.Health.UpdateHitFlash(deltaTime);

        if (_player.IsDead)
        {
            _kixAnimator.FramesPerSecond = 32f;
            _kixAnimator.Play("Death", loop: false);
            _kixAnimator.Update(gameTime);

            _deathTimer += deltaTime;

            if (_deathTimer >= RespawnDelay)
            {
                Respawn();
            }

            base.Update(gameTime);
            return;
        }

        const double normalPinkiePlatformRate = 0.7;
        GameTime platformTime = _level.Enemies.OfType<Pinkie>().Any(pinkie => !pinkie.IsEnraged)
            ? new GameTime(gameTime.TotalGameTime, gameTime.ElapsedGameTime * normalPinkiePlatformRate)
            : gameTime;
        _bossPlatformSpawner?.Update(platformTime, _player);
        _level.UpdateMovingPlatforms(platformTime);
            
        bool wasGrounded = _player.IsGrounded;
        _player.Update(gameTime, keyboard, _settings);

        CollisionResolver.Move(_player, _level.Platforms, deltaTime);

        if (_player.Position.Y > _level.Height)
        {
            _player.Kill();
            base.Update(gameTime);
            return;
        }

        if (_checkpointManager.Update(_player, _level.Checkpoints))
            PlaySound("checkpoint");

        if (!_player.IsDead && TryLevelTransition())
        {
            base.Update(gameTime);
            return;
        }

        if (!wasGrounded && _player.IsGrounded)
            PlaySound("land-1");

        foreach (JumpRestore restore in _level.JumpRestores)
        {
            restore.Update(gameTime);

            if (_player.IsDead || !restore.IsActive)
                continue;
            
            if (restore.Touches(_player.Hitbox))
            {
                if (_player.RestoreJump())
                {
                    restore.Activate();
                }
            }
        }

        foreach (IPlatform platform in _level.Platforms)
        {
            if (platform is BrittlePlatform brittle)
            {
                brittle.Update(gameTime);
            }
        }

        bool shooting = keyboard.IsKeyDown(_settings.KeyFor(GameAction.Shoot));

        if (_player.Velocity.X > 0f)
            _facingRight = true;
        else if (_player.Velocity.X < 0f)
            _facingRight = false;

        UpdateKixAnimation(gameTime, wasGrounded, shooting);

        foreach (Spike spike in _level.Spikes)
        {
            if (spike.Touches(_player.Hitbox))
            {
                _player.Kill();
                break;
            }
        }

        if (_player.IsDead)
        {
            base.Update(gameTime);
            return;
        }

        _rifle.Update(gameTime);

        Vector2 direction = _facingRight ? Vector2.UnitX : -Vector2.UnitX;


        if (shooting && !_player.IsDead)
        {
            Vector2 bulletOrigin = new(
                _player.Position.X + Player.Width / 2,
                _player.Position.Y + Player.Height / 2
            );

            Projectile? bullet = _rifle.TryFire(
                bulletOrigin,
                direction
            );

            if (bullet != null)
            {
                _projectileManager.Add(bullet);
                PlaySound("shot-1");
            }
        }

        Rectangle levelBounds = new(0, 0, _level.Width, _level.Height);
        _projectileManager.Update(
            gameTime, 
            _level.Platforms, 
            _level.Spikes, 
            _level.Enemies,
            _player,
            levelBounds);


        foreach (Enemy enemy in _level.Enemies)
        {
            if (enemy is Pinkie pinkie)
            {
                if (pinkie.IsDead && !_arenaPlatformsFrozen)
                {
                    _level.StopMovingPlatforms();
                    _bossPlatformSpawner?.Stop();
                    _arenaPlatformsFrozen = true;
                    CompletePinkieFight(pinkie);
                }

                pinkie.Update(gameTime);

                if (!pinkie.IsDead &&
                    pinkie.Hitbox.Intersects(_player.Hitbox))
                {
                    _player.Kill();
                }

                SpriteAnimator pinkieAnimator = _enemyAnimators[pinkie];
                bool enraged = pinkie.IsEnraged;
                pinkieAnimator.Update(gameTime);

                if (pinkie.UpdateStomp(gameTime, _player, levelBounds, _projectileManager) is { } phase)
                {
                    PlaySound(enraged ? "bark_demonic"
                        : phase == PinkieStompPhase.Spikes ? "bark_spikes" : "bark_waves");
                    pinkieAnimator.Play(enraged ? "Enraged Stomp" : "Stomp", loop: false, restart: true);
                }
                else if (!_player.IsDead && pinkie.TryFire(gameTime, _player.Hitbox.Center) is Wave wave)
                {
                    _projectileManager.Add(wave);
                    PlaySound(enraged ? "bark_demonic" : "bark_waves");
                    pinkieAnimator.Play(enraged ? "Enraged Bark" : "Bark", loop: false, restart: true);
                }
                else if (!pinkieAnimator.IsPlayingOneShot)
                {
                    pinkieAnimator.Play(enraged ? "Enraged Idle" : "Idle");
                }

                continue;
            }

            SpriteAnimator animator = _enemyAnimators[enemy];

            if (enemy.IsDead) {
                animator.Play("Death");
            }
            else if (enemy.Velocity.Y > 0.1f)
            {
                animator.Play("Fall");
            }
            else
            {
                animator.Play("Idle");
            }

            animator.Update(gameTime);
            enemy.Update(gameTime);

            if (enemy.IsDead)
                continue;


            CollisionResolver.Move(
                enemy,
                _level.Platforms,
                deltaTime
            );

            if (enemy is StationaryEnemy stationary)
            {
                stationary.CheckHazards(
                    _level.Spikes,
                    _level.Width,
                    _level.Height
                );
            }

            if (enemy.IsDead)
                continue;
            
            if (enemy.Hitbox.Intersects(_player.Hitbox))
            {
                _player.TakeDamage(enemy.ContactDamage);
            }
        }

        _camera.Update(
            _player.Center,
            _level.CameraBounds.X,
            _level.CameraBounds.Y
        );

        if (!_player.IsDead)
            UpdateHunterShot(gameTime);

        if (!_player.IsDead && _mamaBear is { } mamaBear)
        {
            float viewBottom = _camera.Position.Y + GraphicsDevice.Viewport.Height;
            mamaBear.Chase(gameTime, _player, viewBottom);
            _mamaBearAnimator.Update(gameTime);
        }

        base.Update(gameTime);
    }

    private void PlaySound(string name, float gain = 1f) =>
        _audio.PlayEffect(name, replaceExisting: false, gain: gain);

    private void UpdateHunterShot(GameTime gameTime)
    {
        float seconds = (float)gameTime.ElapsedGameTime.TotalSeconds;
        if (_hunterShot is { } shot)
        {
            var hit = shot.Update(seconds, _player.Hitbox, _mamaBear?.Hitbox);
            if (hit.Bear)
            {
                _mamaBear = null;
                ResetChaseMusic();
            }

            if (!shot.IsActive)
                _hunterShot = null;

            if (hit.Player)
                _player.Kill();

            return;
        }

        if (_mamaBear is null || _hunterTexture is not { } texture)
            return;

        Vector2 view = _camera.Position;
        Viewport viewport = GraphicsDevice.Viewport;
        foreach (var (feet, topPelletTarget) in _level.Hunters)
        {
            Rectangle bounds = HunterBounds(texture, feet);
            if (bounds.Left < view.X || bounds.Top < view.Y ||
                bounds.Right > view.X + viewport.Width || bounds.Bottom > view.Y + viewport.Height)
                continue;

            Vector2 muzzle = feet + new Vector2(-62f, -67f);
            _hunterShot = new HunterShot(muzzle, -Vector2.UnitX, topPelletTarget);
            PlaySound("shot-1");
            break;
        }
    }

    private void PlayCubDeathRoar()
    {
        if (_player.IsDead || _cubRoar is { IsDisposed: false })
            return;

        _cubRoar = _audio.PlayEffect("bear-roar", replaceExisting: false, gain: 3f);
        if (!_chaseMusicPlaying)
        {
            _audio.PlayMusic(_level.ChaseMusic);
            _chaseMusicPlaying = true;
        }

        if (_mamaBear is null)
        {
            _camera.Update(_player.Center, _level.CameraBounds.X, _level.CameraBounds.Y);
            _mamaBear = new MamaBear(_camera.Position.X, _player);
            _mamaBearAnimator.Play("Run", restart: true);
        }
    }

    private void StopCubRoar()
    {
        if (_cubRoar is { IsDisposed: false } roar)
            roar.Stop();

        _cubRoar = null;
    }

    private void ResetChaseMusic()
    {
        StopCubRoar();
        if (_chaseMusicPlaying)
        {
            _audio.PlayMusic(_level.Music);
            _chaseMusicPlaying = false;
        }
    }

    private void UpdateKixAnimation(GameTime gameTime, bool wasGrounded, bool shooting)
    {
        _kixAnimator.Update(gameTime);
        string current = _kixAnimator.CurrentAnimation;

        if (!_player.IsGrounded)
        {
            if (_player.Velocity.Y < 0f)
            {
                _kixAnimator.Play("Jump", loop: false);
                _kixAnimator.FramesPerSecond = 24f;
            }
            else
            {
                _kixAnimator.Play(shooting ? "FallShoot" : "Fall",
                    keepPhase: current is "Fall" or "FallShoot");
                _kixAnimator.FramesPerSecond = 18f;
            }
            return;
        }

        if (!shooting && (!wasGrounded || (current == "Land" && _kixAnimator.IsPlayingOneShot)))
        {
            _kixAnimator.Play("Land", loop: false, restart: !wasGrounded);
            _kixAnimator.FramesPerSecond = 32f;
            return;
        }

        if (MathF.Abs(_player.Velocity.X) > 0.1f)
        {
            _kixAnimator.Play(shooting ? "RunShoot" : "Run",
                keepPhase: current is "Run" or "RunShoot");
            _kixAnimator.FramesPerSecond = 24f;
        }
        else
        {
            _kixAnimator.Play(shooting ? "Shoot" : "Idle");
            _kixAnimator.FramesPerSecond = shooting ? 24f : 14f;
        }
    }

    // Keep the body registered across clips with different amounts of blank canvas and muzzle flash.
    private Vector2 GetKixFrameAnchor() => _kixAnimator.CurrentAnimation switch
    {
        "Idle" => new Vector2(54, 89),
        "Run" or "RunShoot" => new Vector2(62, 89),
        "Jump" or "Fall" or "FallShoot" => new Vector2(57, 90),
        "Land" => new Vector2(59, 90),
        "Shoot" => new Vector2(52 + ShootRecoilOffset[_kixAnimator.CurrentFrameIndex], 89),
        "Death" => new Vector2(96, Math.Min(90, 82 + _kixAnimator.CurrentFrameIndex)),
        _ => new Vector2(62, 90)
    };

    private static readonly int[] ShootRecoilOffset = { 0, 0, 0, 0, 2, 3, 4, 5, 6, 7, 6, 0 };

    protected override void Draw(GameTime gameTime)
    {
        GraphicsDevice.Clear(Color.CornflowerBlue);

        _spriteBatch.Begin(
            samplerState: SamplerState.PointClamp,
            transformMatrix: _camera.Transform);
        
        Point viewportSize = GraphicsDevice.Viewport.Bounds.Size;
        CheckpointZone? activeCheckpoint = _checkpointManager.ActiveZone;
        float pulse = 0.5f + 0.5f * MathF.Sin((float)(gameTime.TotalGameTime.TotalSeconds % 2.8) * MathHelper.TwoPi / 2.8f);
        Color glowColor = Color.Lerp(new Color(95, 255, 185), new Color(125, 204, 255), pulse);
        Color tileGlow = glowColor * MathHelper.Lerp(0.40f, 0.56f, pulse);
        tileGlow.A = (byte)MathHelper.Lerp(70f, 90f, pulse);
        _tiledRenderer?.Draw(_spriteBatch, foreground: false, _camera.Position, viewportSize, activeCheckpoint);

        foreach (CheckpointZone checkpoint in _level.Checkpoints)
        {
            if (_level.TiledCheckpoints.Contains(checkpoint))
                continue;

            DrawCheckpoint(checkpoint, _checkpointTexture, Color.Cyan * 0.12f);
            if (checkpoint == activeCheckpoint)
                DrawCheckpoint(checkpoint, _checkpointGlowTexture, glowColor * MathHelper.Lerp(0.25f, 0.45f, pulse));
        }

        foreach (LevelTransition transition in _level.LevelTransitions)
        {
            if (transition == _bossExit || _level.TiledTransitions.Contains(transition))
                continue;

            _spriteBatch.Draw(
                _pixel,
                transition.Bounds,
                Color.MediumPurple
            );
        }

        foreach (IPlatform platform in _level.Platforms)
        {
            if (platform is BrittlePlatform brittle && !brittle.IsActive)
                continue;

            if (_level.TiledPlatforms.Contains(platform))
                continue;

            if (platform is FloatingPlatform floating &&
                _level.PlatformInstances.Any(
                    instance => ReferenceEquals(instance.Platform, floating)))
            {
                continue;
            }

            Color color = platform switch
            {
                BrittlePlatform { IsBreaking: true } => Color.OrangeRed,
                BrittlePlatform => Color.Orange,
                SoftPlatform => Color.LightBlue,
                _ => Color.Gray
            };

            if (platform is FloatingPlatform moving)
            {
                _spriteBatch.Draw(_pixel, moving.CollisionPosition, null, color, 0f,
                    Vector2.Zero, moving.Bounds.Size.ToVector2(), SpriteEffects.None, 0f);
            }
            else
            {
                _spriteBatch.Draw(_pixel, platform.Bounds, color);
            }
        }

        _platformRenderer?.Draw(
            _spriteBatch,
            _level.PlatformInstances
        );     

        foreach (JumpRestore restore in _level.JumpRestores)
        {
            if (!restore.IsActive ||
                _level.TiledJumpRestores.Contains(restore))
                continue;
            
            float diameter = restore.Radius * 2f;

            Rectangle bounds = new(
                (int)(restore.Position.X - restore.Radius),
                (int)(restore.Position.Y - restore.Radius),
                (int)diameter,
                (int)diameter
            );

            _spriteBatch.Draw(
                _checkpointTexture,
                bounds,
                Color.LimeGreen * 0.7f
            );
        }

        foreach (Spike spike in _level.Spikes)
        {
            if (_level.TiledSpikes.Contains(spike))
                continue;

            float left = MathF.Min(
                spike.Shape.A.X,
                MathF.Min(spike.Shape.B.X, spike.Shape.C.X));

            float top = MathF.Min(
                spike.Shape.A.Y,
                MathF.Min(spike.Shape.B.Y, spike.Shape.C.Y));

            _spriteBatch.Draw(
                _spikeTexture,
                new Rectangle((int)left, (int)top, 32, 32),
                Color.White);
        }

        if (_hunterTexture is { } hunterTexture)
        {
            foreach (var (feet, _) in _level.Hunters)
                _spriteBatch.Draw(hunterTexture, HunterBounds(hunterTexture, feet), Color.White);
        }

        foreach (Enemy enemy in _level.Enemies)
        {
            if (enemy.IsDead && !enemy.Health.IsFlashing)
                continue;

            Color tint = Color.Lerp(Color.White, HitFlashTint, enemy.Health.HitFlashStrength);
            if (enemy is Pinkie pinkie)
            {
                foreach (FallingSpike spike in pinkie.FallingSpikes)
                {
                    _spriteBatch.Draw(_pinkieClawTexture, spike.Bounds, Color.White);
                }

                Texture2D pinkieFrame = _enemyAnimators[pinkie].CurrentFrame;
                float scale = pinkie.Hitbox.Height / 144f;
                const int cushionInset = 14;
                Vector2 feet = pinkie.Position + new Vector2(pinkie.Width / 2f, pinkie.Height + cushionInset);
                Vector2 anchor = new(pinkieFrame.Width / 2f, pinkieFrame.Height - 8);
                _spriteBatch.Draw(pinkieFrame, feet, null, tint, 0f, anchor,
                    scale, SpriteEffects.None, 0f);

                continue;
            }
            
            SpriteAnimator animator = _enemyAnimators[enemy];

            Texture2D enemyFrame = animator.CurrentFrame;

            const int bearSpriteWidth = 48;
            const int bearSpriteHeight = 48;

            Rectangle enemyDestination = new(
                enemy.Hitbox.Center.X - bearSpriteWidth / 2,
                enemy.Hitbox.Bottom - bearSpriteHeight,
                bearSpriteWidth,
                bearSpriteHeight
            );

            _spriteBatch.Draw(
                enemyFrame,
                enemyDestination,
                tint
            );

            if (enemy.IsDead)
                continue;

            HealthBarRenderer.Draw(
                _spriteBatch,
                _pixel,
                enemy.Hitbox,
                enemy.Health.Current,
                enemy.Health.Max
            );
        }

        if (_mamaBear is { } mamaBear)
        {
            Texture2D bearFrame = _mamaBearAnimator.CurrentFrame;
            Vector2 feet = new(mamaBear.Position.X + mamaBear.Width / 2f,
                mamaBear.Position.Y + mamaBear.Height);
            Vector2 anchor = new(bearFrame.Width / 2f, bearFrame.Height - 2f);
            SpriteEffects facing = mamaBear.FacingRight ? SpriteEffects.None : SpriteEffects.FlipHorizontally;
            _spriteBatch.Draw(bearFrame, feet, null, Color.White, 0f, anchor, 1f, facing, 0f);
        }

        _projectileManager.Draw(_spriteBatch, _pixel);

        Texture2D frame = _kixAnimator.CurrentFrame;

        Vector2 kixAnchor = GetKixFrameAnchor();
        float anchorX = _facingRight ? kixAnchor.X : frame.Width - kixAnchor.X;
        Vector2 spritePosition = new(
            _player.Center.X - anchorX,
            _player.Position.Y + Player.Height - kixAnchor.Y
        );

        SpriteEffects effects = _facingRight
            ? SpriteEffects.None
            : SpriteEffects.FlipHorizontally;

        _spriteBatch.Draw(
            frame,
            spritePosition,
            null,
            Color.Lerp(Color.White, HitFlashTint, _player.Health.HitFlashStrength),
            0f,
            Vector2.Zero,
            1f,
            effects,
            0f
        );

        // //Only for testing, shows the player hitbox
        // _spriteBatch.Draw(
        //     _pixel,
        //     _player.Hitbox,
        //     Color.Red * 0.35f
        // );

        if (!_player.IsDead)
        {
            HealthBarRenderer.Draw(
                _spriteBatch,
                _pixel,
                _player.Hitbox,
                _player.Health.Current,
                _player.Health.Max
            );
        }

        _tiledRenderer?.Draw(_spriteBatch, foreground: true, _camera.Position, viewportSize, activeCheckpoint);

        if (activeCheckpoint is not null && _level.TiledCheckpoints.Contains(activeCheckpoint))
        {
            // Light the space around the portal even where its tiles are dark or transparent.
            Color halo = glowColor * MathHelper.Lerp(0.38f, 0.58f, pulse);
            DrawCheckpoint(activeCheckpoint, _checkpointGlowTexture, halo, radiusScale: 1.35f);
        }

        _tiledRenderer?.DrawCheckpointGlow(_spriteBatch, tileGlow);
        if (_bossExit is { } bossExit)
        {
            Rectangle portal = bossExit.Bounds;
            _spriteBatch.Draw(_checkpointTexture, portal, Color.MediumPurple);
            portal.Inflate(-6, -7);
            _spriteBatch.Draw(_checkpointTexture, portal, new Color(40, 24, 70));
            _spriteBatch.Draw(_checkpointGlowTexture, portal, Color.Violet * (0.6f + 0.35f * pulse));
        }
        _hunterShot?.Draw(_spriteBatch, _pixel, _checkpointTexture);

        _spriteBatch.End();

        Pinkie? boss = _level.Enemies.OfType<Pinkie>().FirstOrDefault();
        if (boss is not null)
            DrawPinkieHealth(boss, (float)gameTime.ElapsedGameTime.TotalSeconds);

        if (_settingsOpen)
            _settingsMenu.Draw(_spriteBatch, _pixel, viewportSize);

        base.Draw(gameTime);
    }

    private void DrawPinkieHealth(Pinkie boss, float elapsed)
    {
        float health = boss.Health.Current / (float)boss.Health.Max;
        if (health > _pinkieHealthTarget)
        {
            _pinkieHealthFill = _pinkieDamageTrail = health;
            _pinkieDamageHold = 0f;
        }
        else if (health < _pinkieHealthTarget)
        {
            _pinkieDamageHold = 0.22f;
        }

        _pinkieHealthTarget = health;
        _pinkieHealthFill = EaseHealth(_pinkieHealthFill, health, elapsed, 22f);
        float drainTime = MathF.Max(0f, elapsed - _pinkieDamageHold);
        _pinkieDamageHold = MathF.Max(0f, _pinkieDamageHold - elapsed);
        _pinkieDamageTrail = EaseHealth(_pinkieDamageTrail, health, drainTime, 5f);
        if (boss.IsDead && _pinkieDamageTrail <= 0f)
            return;

        int viewportWidth = GraphicsDevice.Viewport.Width;
        const int nameScale = 3;
        const int nameplateTop = 32;
        const int nameplatePadding = 5;
        int nameWidth = _pinkieName.Width * nameScale;
        int nameHeight = _pinkieName.Height * nameScale;
        Rectangle name = new((viewportWidth - nameWidth) / 2, nameplateTop + nameplatePadding, nameWidth, nameHeight);
        Rectangle nameplate = name;
        nameplate.Inflate(10, nameplatePadding);

        int frameWidth = Math.Min(456, viewportWidth / 2);
        int frameHeight = (int)MathF.Round(frameWidth * _pinkieHealthFrame.Height / (float)_pinkieHealthFrame.Width);
        Rectangle frame = new((viewportWidth - frameWidth) / 2, nameplate.Bottom + 8, frameWidth, frameHeight);
        int left = frame.X + frame.Width * 71 / 640;
        int top = frame.Y + frame.Height * 34 / 96;
        int right = frame.X + (int)MathF.Ceiling(frame.Width * 568 / 640f);
        int bottom = frame.Y + (int)MathF.Ceiling(frame.Height * 71 / 96f);
        Rectangle track = new(left, top, right - left, bottom - top);
        int healthWidth = (int)MathF.Round(track.Width * _pinkieHealthFill);
        int trailWidth = (int)MathF.Round(track.Width * _pinkieDamageTrail);

        _spriteBatch.Begin(samplerState: SamplerState.PointClamp);
        _spriteBatch.Draw(_pixel, nameplate, new Color(112, 67, 89));
        nameplate.Inflate(-2, -2);
        _spriteBatch.Draw(_pixel, nameplate, new Color(24, 17, 30));
        _spriteBatch.Draw(_pinkieName, name, Color.White);
        _spriteBatch.Draw(_pixel, track, new Color(57, 34, 48));
        if (trailWidth > healthWidth)
        {
            Rectangle damage = new(track.X + healthWidth, track.Y, trailWidth - healthWidth, track.Height);
            _spriteBatch.Draw(_pixel, damage, new Color(249, 112, 29));
            damage.Height = Math.Max(1, damage.Height / 3);
            _spriteBatch.Draw(_pixel, damage, new Color(255, 207, 113));
        }

        if (healthWidth > 0)
        {
            Rectangle fill = new(track.X, track.Y, healthWidth, track.Height);
            Color color = boss.IsEnraged
                ? new Color(216, 52, 46)
                : new Color(174, 39, 67);
            _spriteBatch.Draw(_pixel, fill, color);
            fill.Height = Math.Max(1, fill.Height / 4);
            _spriteBatch.Draw(_pixel, fill, Color.Lerp(color, Color.PeachPuff, 0.35f));
        }
        _spriteBatch.Draw(_pinkieHealthFrame, frame, Color.White);
        _spriteBatch.End();
    }

    private static float EaseHealth(float displayed, float target, float elapsed, float speed)
    {
        float next = MathHelper.Lerp(displayed, target, 1f - MathF.Exp(-speed * elapsed));
        return MathF.Abs(next - target) < 0.001f ? target : next;
    }


    private void CompletePinkieFight(Pinkie pinkie)
    {
        _projectileManager.Clear();
        _audio.StopMusic();
        _victoryTrack = _audio.PlayEffect("victory", replaceExisting: false);

        const int portalWidth = 64;
        const int portalHeight = 96;
        Rectangle bed = pinkie.BedBounds;
        _bossExit = new LevelTransition(
            new Rectangle(bed.Center.X - portalWidth / 2, bed.Top - portalHeight, portalWidth, portalHeight),
            targetLevel: null);
        _level.LevelTransitions.Add(_bossExit);
    }

    private void ClearBossVictory()
    {
        if (_victoryTrack is { IsDisposed: false } track)
            track.Stop();
        _victoryTrack = null;

        if (_bossExit is { } exit)
            _level.LevelTransitions.Remove(exit);
        _bossExit = null;
    }

    private void Respawn()
    {
        _mamaBear = null;
        _hunterShot = null;
        ResetChaseMusic();
        ClearBossVictory();
        if (_level.Enemies.OfType<Pinkie>().Any())
            _audio.PlayMusic(_level.Music);
        _checkpointManager.Respawn(_player);

        foreach (IPlatform platform in _level.Platforms)
        {
            if (platform is BrittlePlatform brittle)
            {
                brittle.ReActivate();
            }
        }

        _bossPlatformSpawner?.Reset(_player);
        _level.ResetMovingPlatforms();
        _arenaPlatformsFrozen = false;

        foreach (Enemy enemy in _level.Enemies)
        {
            enemy.Reset();
            if (enemy is Pinkie)
                _enemyAnimators[enemy].Play("Idle", restart: true);
        }

        _projectileManager.Clear();

        _rifle.Reset();

        _deathTimer = 0f;
        _facingRight = true;

        _kixAnimator.Play("Idle", restart: true);

        _camera.Reset();
        _camera.Update(
            _player.Center,
            _level.CameraBounds.X,
            _level.CameraBounds.Y
        );
    }

    private Texture2D[] LoadFrames(
        string character, 
        string folder, 
        string prefix,
        int frameCount = 12)
    {
        Texture2D[] frames = new Texture2D[frameCount];

        for (int i = 0; i < frames.Length; i++)
        {
            string path = Path.Combine(
                "Content",
                "Sprites",
                character,
                folder,
                $"{prefix}_{i + 1:00}.png"
            );

            using var stream = TitleContainer.OpenStream(path);

            frames[i] = Texture2D.FromStream(GraphicsDevice, stream);
        }

        return frames;
    }

    private Texture2D CreateSpikeTexture(int width, int height)
    {
        Texture2D texture = new Texture2D(GraphicsDevice, width, height);

        Color[] pixels = new Color[width * height];

        for (int y = 0; y < height; y++)
        {
            float halfWidt = (y + 0.5f) / height * (width / 2f);
            float centerX = width / 2f;

            for (int x = 0; x < width; x++)
            {
                bool inside = MathF.Abs(x + 0.5f - centerX) <= halfWidt;

                pixels[y * width + x] = inside ? Color.Black : Color.Transparent;
            }
        }

        texture.SetData(pixels);

        return texture;
    }

    private Texture2D CreateCircleTexture(int diameter, bool softEdge = false)
    {
        Texture2D texture = new(
            GraphicsDevice,
            diameter, 
            diameter
        );

        Color[] pixels = new Color[diameter * diameter];

        float radius = diameter / 2f;
        Vector2 center = new(radius, radius);

        for (int y = 0; y < diameter; y++)
        {
            for (int x = 0; x < diameter; x++)
            {
                Vector2 point = new(x + 0.5f, y + 0.5f);

                float distance = Vector2.Distance(point, center);

                float opacity = softEdge
                    ? MathHelper.SmoothStep(0f, 1f, 1f - distance / radius)
                    : distance <= radius ? 1f : 0f;
                pixels[y * diameter + x] = Color.White * opacity;
            }
        }

        texture.SetData(pixels);

        return texture;
    }

    private void DrawCheckpoint(CheckpointZone zone, Texture2D texture, Color color, float radiusScale = 1f)
    {
        float radius = zone.Radius * radiusScale;
        float diameter = radius * 2f;

        Rectangle destination = new(
            (int)(zone.Center.X - radius),
            (int)(zone.Center.Y - radius),
            (int)diameter,
            (int)diameter
        );

        _spriteBatch.Draw(
            texture,
            destination,
            color
        );
    }

    private void LoadLevel(string filename)
    {
        string path = Path.Combine(
            AppContext.BaseDirectory,
            "Content",
            "Levels",
            filename
        );

        ClearBossVictory();
        _level = LevelLoader.Load(path);
        _mamaBear = null;
        _hunterShot = null;
        StopCubRoar();
        _chaseMusicPlaying = false;
        _audio.PlayMusic(_level.Music);

        InitializePlatformSpawner();

        LoadWorldRenderers();

        InitializeEnemies();

        _player.Respawn(_level.SpawnPosition);

        _checkpointManager = new CheckpointManager(_level.SpawnPosition);

        _projectileManager.Clear();
        _rifle.Reset();

        _deathTimer = 0f;
        _facingRight = true;

        _kixAnimator.Play("Idle", restart: true);
        
        _camera.Reset();
        _camera.Update(
            _player.Center,
            _level.CameraBounds.X,
            _level.CameraBounds.Y
        );
    }

    private bool TryLevelTransition()
    {
        foreach (LevelTransition transition in _level.LevelTransitions)
        {
            if (transition.IsTriggered(_player.Hitbox))
            {
                if (transition.TargetLevel is { } targetLevel)
                    LoadLevel(targetLevel);
                else
                    Exit();
                return true;
            }
        }

        return false;
    }

    private Texture2D[] GetAnimationFrames(
        string character,
        string folder,
        string prefix,
        int frameCount = 12
    )
    {
        string key = $"{character}/{folder}";

        if (!_animationCache.TryGetValue(key, out var frames))
        {
            frames = LoadFrames(character, folder, prefix, frameCount);
            _animationCache.Add(key, frames);
        }
        return frames;
    }

    private void InitializeEnemies()
    {
        _enemyAnimators.Clear();

        if (_level.ChaseMusic is not null)
        {
            _mamaBearAnimator = new SpriteAnimator { FramesPerSecond = 12f };
            _mamaBearAnimator.AddAnimation("Run", GetAnimationFrames("MamaBear", "Run", "run", 6));
        }

        foreach (Enemy enemy in _level.Enemies)
        {
            if (_level.ChaseMusic is not null && enemy is StationaryEnemy { SpriteName: "BearCub" })
                enemy.Died += PlayCubDeathRoar;

            if (enemy is Pinkie pinkie)
            {
                pinkie.SpikeStomped += () => PlaySound("pinkie-stomp", gain: 6f);
                pinkie.Enraged += () => PlaySound("pinkie-rage-roar", gain: 5f);
                SpriteAnimator pinkieAnimator = new() { FramesPerSecond = 12f };
                foreach (string clip in new[] { "Idle", "Bark", "Stomp", "Enraged Idle", "Enraged Bark", "Enraged Stomp" })
                {
                    string folder = clip.Replace(' ', '_');
                    pinkieAnimator.AddAnimation(clip, GetAnimationFrames("Pinkie", folder, folder.ToLowerInvariant(), 6));
                }

                pinkieAnimator.Play("Idle");
                _enemyAnimators.Add(enemy, pinkieAnimator);
                continue;
            }

            if (string.IsNullOrWhiteSpace(enemy.SpriteName))
                throw new InvalidOperationException(
                    "enemy must specify a sprite."
                );
            
            SpriteAnimator animator = new();

            animator.AddAnimation(
                "Idle",
                GetAnimationFrames(enemy.SpriteName, "Idle", "idle")
            );

            animator.AddAnimation(
                "Fall",
                GetAnimationFrames(enemy.SpriteName, "Fall", "fall")
            );

            animator.AddAnimation(
                "Death",
                GetAnimationFrames(enemy.SpriteName, "Death", "death")
            );

            animator.Play("Idle");

            _enemyAnimators.Add(enemy, animator);
        }
    }

    private static Rectangle HunterBounds(Texture2D texture, Vector2 feet) =>
        new((int)feet.X - texture.Width / 2, (int)feet.Y - texture.Height, texture.Width, texture.Height);

    private void LoadWorldRenderers()
    {
        _hunterTexture = _level.Hunters.Count > 0
            ? GetAnimationFrames("Hunter", "Idle", "idle", 1)[0]
            : null;

        _platformRenderer?.Dispose();
        _platformRenderer = null;

        _tiledRenderer?.Dispose();
        _tiledRenderer = null;

        string contentDirectory = Path.GetFullPath(
            Path.Combine(
                AppContext.BaseDirectory,
                "Content"
            )
        );

        if (string.IsNullOrWhiteSpace(_level.TileMapPath))
        {
            _platformRenderer = new PlatformRenderer(
                GraphicsDevice,
                contentDirectory
            );

            return;
        }

        TiledMapData map = TiledMapData.Load(
            _level.TileMapPath
        );

        _tiledRenderer = new TiledMapRenderer(
            GraphicsDevice,
            map,
            _level
        );

        _platformRenderer = new PlatformRenderer(
            GraphicsDevice,
            contentDirectory,
            map,
            _tiledRenderer.TilesetTextures
        );
    }

    protected override void UnloadContent()
    {
        _settingsMenu?.Dispose();
        _audio.Dispose();
        _checkpointTexture?.Dispose();
        _pinkieName?.Dispose();
        _pinkieHealthFrame?.Dispose();
        _checkpointGlowTexture?.Dispose();
        _platformRenderer?.Dispose();
        _platformRenderer = null;

        _tiledRenderer?.Dispose();
        _tiledRenderer = null;

        base.UnloadContent();
    }

    private void InitializePlatformSpawner()
    {
        _bossPlatformSpawner = null;
        _arenaPlatformsFrozen = false;

        if (string.IsNullOrWhiteSpace(_level.PlatformSpawnPattern))
            return;

        if (_level.PlatformFactory is null)
            throw new InvalidOperationException(
                "Platform factory was not initialized.");

        string patternName = _level.PlatformSpawnPattern!;

        if (Path.GetFileNameWithoutExtension(patternName) != patternName ||
            patternName is "." or "..")
        {
            throw new InvalidDataException(
                $"Invalid platform spawn pattern: {patternName}");
        }

        string patternPath = Path.Combine(
            AppContext.BaseDirectory,
            "Content",
            "Platforms",
            "Patterns",
            patternName + ".json"
        );

        PlatformSpawnPattern pattern =
            PlatformSpawnPatternLoader.Load(patternPath);

        _bossPlatformSpawner = new PlatformSpawner(
            _level.PlatformFactory,
            _level,
            pattern
        );
    }
}
