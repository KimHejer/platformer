using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Platformer.Game.Audio;
using Platformer.Game.Settings;
using Platformer.Game.Menus;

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
using Platformer.Game.Gameplay;
using Platformer.Game.Gameplay.Interactables;
using Platformer.Game.Gameplay.Encounters;
using Platformer.Game.World.Tiled;
using Platformer.Game.Entities.Enemies.Bosses;

namespace Platformer.Game;

/// <summary>Hosts the MonoGame lifecycle and coordinates gameplay, input, and rendering.</summary>
public class Game1 : Microsoft.Xna.Framework.Game
{
    // Graphics
    private readonly GraphicsDeviceManager _graphics;
    private static readonly Point GameViewSize = new(2400, 1200);
    private const int GameViewAspectRatio = 2;
    private const int DefaultWindowHeight = 1280;
    private const float MaxAxisStretch = 1.18f;
    private SpriteBatch _spriteBatch = null!;
    private RenderTarget2D _gameView = null!;
    private Point _windowedSize;
    private Texture2D _pixel = null!;
    private Texture2D _spikeTexture = null!;
    private SpriteAssets _spriteAssets = null!;
    private Texture2D _checkpointTexture = null!;
    private Texture2D _checkpointGlowTexture = null!;
    private static readonly Color HitFlashTint = new(255, 139, 54);

    // World
    private Level _level = null!;
    private Camera2D _camera = null!;
    private TiledMapRenderer? _tiledRenderer;
    private PlatformRenderer? _platformRenderer;
    private readonly AudioSystem _audio = new(Path.Combine(AppContext.BaseDirectory, "Content", "Audio"));

    // Player
    private Player _player = null!;
    private CheckpointManager _checkpointManager = null!;
    private bool _facingRight = true;

    // Animations
    private SpriteAnimator _playerAnimator = null!;

    private readonly Dictionary<Enemy, SpriteAnimator> _enemyAnimators = new();

    // Combat
    private Rifle _rifle = null!;
    private Bow _bow = null!;
    private DoubleBarrel _doubleBarrel = null!;
    private readonly WaterGun _waterGun = new();
    private FlagWand _flagWand = null!;
    private Nailgun _nailgun = null!;
    private HammerThrower _hammerThrower = null!;
    private bool _hammerMode;
    private float _hammerPoseRemaining;
    private PlayerSprites _playerSprites = null!;
    private PlayerCharacter _character;
    private bool IsHenny => _character == PlayerCharacter.Henny;
    private bool IsMazo => _character == PlayerCharacter.Mazo;
    private bool IsKix => _character == PlayerCharacter.Kix;
    private bool IsMathilej => _character == PlayerCharacter.Mathilej;
    private bool IsFlart => _character == PlayerCharacter.Flart;
    private bool IsByggmester => _character == PlayerCharacter.Byggmester;
    private Texture2D _muzzleFlash = null!;
    private const float MuzzleFlashDuration = 0.055f;
    private float _muzzleFlashRemaining;
    private ProjectileManager _projectileManager = null!;
    private PinkieEncounter _bossEncounter = null!;
    private BearChaseEncounter _chaseEncounter = null!;

    // Death and respawning
    private const float RespawnDelay = 0.4f;
    private float _deathTimer;

    // Input
    private KeyboardState _previousKeyboard;
    private readonly HashSet<Keys> _heldEventKeys = new();
    private int _pendingTriggerPresses;
    private const float BurstShotInterval = 0.05f;
    private int _queuedBursts;
    private int _burstShotsRemaining;
    private float _untilBurstShot;
    private readonly GameSettings _settings = GameSettings.Load();
    private GameMenus _menus = null!;
    private TiledLabelRenderer _tiledLabels = null!;
    private readonly RunProgressStore _progressStore = new(Path.Combine(AppContext.BaseDirectory, "Content", "Levels"),
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Platformer", "progress.json"));
    private RunProgressStore.Progress? _savedProgress;
    private string _currentLevel = RunProgressStore.FirstLevel;
    private bool _inGame;
    private int _deathCount;
    private Guid _runId = Guid.NewGuid();
    private bool _level1Complete;
    private bool _bossComplete;
    private Texture2D _hudFont = null!;
    private const float CursorChaseDelay = 2f;
    private const float CursorChaseSpeed = 100f;
    private const float CursorWarpRetryDelay = 0.08f;
    private float _cursorIdleTime;
    private Point? _lastMousePosition;
    private Point? _pendingCursorWarp;
    private float _cursorWarpWait;
    private Vector2? _chaseCursor;

    /// <summary>Initializes a new <see cref="Game1"/> instance.</summary>
    public Game1()
    {
        _graphics = new GraphicsDeviceManager(this);
        DisplayMode display = GraphicsAdapter.DefaultAdapter.CurrentDisplayMode;
        // Leave room for the window frame and desktop taskbar on smaller displays.
        int windowHeight = Math.Max(1, Math.Min(DefaultWindowHeight,
            Math.Min((display.Width - 64) / GameViewAspectRatio, display.Height - 96)));
        _windowedSize = new Point(windowHeight * GameViewAspectRatio, windowHeight);
        _graphics.HardwareModeSwitch = false;
        ConfigureDisplay();
        Window.AllowUserResizing = true;
        Window.KeyDown += OnGameplayKeyDown;
        Window.KeyUp += OnGameplayKeyUp;
        Deactivated += (_, _) =>
        {
            _heldEventKeys.Clear();
            _pendingTriggerPresses = 0;
            ResetChaseCursor();
        };

        Content.RootDirectory = "Content";
        IsMouseVisible = true;
    }

    /// <inheritdoc/>
    protected override void Initialize()
    {
        _player = new Player(Vector2.Zero);
        _player.Jumped += isFirstJump => PlaySound(isFirstJump ? "jump-big" : "jump-small");
        _player.Hurt += () => PlaySound("hit_8bit");
        _player.Died += () =>
        {
            _deathCount++;
            _progressStore.LogDeath(_runId, _deathCount, _currentLevel, _character.ToString(),
                _player.Center, _checkpointManager.ActiveZone?.Center);
            SaveStatistics();
            _chaseEncounter?.Reset();
            PlaySound("death_8bit");
        };
        _camera = new Camera2D(GameViewSize.X, GameViewSize.Y);

        _projectileManager = new ProjectileManager();
        _projectileManager.EnemyHit += () => PlaySound("hit_8bit");

        base.Initialize();
    }

    /// <inheritdoc/>
    protected override void LoadContent()
    {
        _spriteBatch = new SpriteBatch(GraphicsDevice);
        _gameView = new RenderTarget2D(GraphicsDevice, GameViewSize.X, GameViewSize.Y);

        _pixel = new Texture2D(GraphicsDevice, 1, 1);
        _pixel.SetData(new[] { Color.White });
        _checkpointTexture = CreateCircleTexture(256);
        _checkpointGlowTexture = CreateCircleTexture(256, softEdge: true);

        _spikeTexture = CreateSpikeTexture(32, 32);
        _spriteAssets = new SpriteAssets(GraphicsDevice);
        _rifle = new Rifle(_spriteAssets.Load(Path.Combine("Kix", "Effects", "bullet.png")));
        _bow = new Bow(_spriteAssets.Load(Path.Combine("Henny", "Effects", "arrow.png")));
        _doubleBarrel = new DoubleBarrel();
        _flagWand = new FlagWand(_spriteAssets.Load(Path.Combine("Flart", "Effects", "rainbow-orb.png"),
            premultiplyAlpha: true));
        _nailgun = new Nailgun(_spriteAssets.Load(Path.Combine("Byggmester", "Effects", "nail.png")));
        _hammerThrower = new HammerThrower(_spriteAssets.Load(Path.Combine("Byggmester", "Effects", "hammer.png")));
        _muzzleFlash = _spriteAssets.Load(Path.Combine("Kix", "Effects", "muzzle_flash.png"));
        _playerSprites = new PlayerSprites(_spriteAssets);
        ApplyCharacter();
        using (var stream = TitleContainer.OpenStream(Path.Combine("Content", "Sprites", "UI", "settings-font.png")))
        {
            var font = Texture2D.FromStream(GraphicsDevice, stream, DefaultColorProcessors.PremultiplyAlpha);
            _hudFont = font;
            _menus = new GameMenus(_settings, _audio, font, _playerSprites);
            _tiledLabels = new TiledLabelRenderer(font, _settings);
        }
        _savedProgress = _progressStore.Load();
    }

    /// <inheritdoc/>
    protected override void Update(GameTime gameTime)
    {
        _audio.Update();
        int triggerPresses = _pendingTriggerPresses;
        _pendingTriggerPresses = 0;
        KeyboardState keyboard = Keyboard.GetState();
        KeyboardState previous = _previousKeyboard;
        _previousKeyboard = keyboard;
        MouseState mouse = Mouse.GetState();
        MenuCommand menu = _menus.Update(keyboard, previous, mouse, GameViewPointer(mouse.Position),
            GameViewSize, _inGame, _savedProgress is not null);
        if (menu != MenuCommand.Gameplay)
        {
            ApplyDisplay();
            if (_character != _settings.Character)
                ApplyCharacter();
            switch (menu)
            {
                case MenuCommand.Play:
                    _deathCount = 0;
                    _runId = Guid.NewGuid();
                    _level1Complete = false;
                    _bossComplete = false;
                    LoadLevel(RunProgressStore.FirstLevel);
                    break;
                case MenuCommand.SaveGame:
                    _menus.ShowSaveResult(!_player.IsDead && SaveProgress(savePosition: true));
                    break;
                case MenuCommand.Continue when _savedProgress is { } progress:
                    LoadLevel(progress.Level, progress);
                    break;
                case MenuCommand.Exit:
                    Exit();
                    break;
            }
            ResetChaseCursor();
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
        _muzzleFlashRemaining = Math.Max(0f, _muzzleFlashRemaining - deltaTime);
        _player.Health.UpdateHitFlash(deltaTime);
        foreach (Enemy enemy in _level.Enemies)
            enemy.Health.UpdateHitFlash(deltaTime);

        if (_player.IsDead)
        {
            ResetChaseCursor();
            _playerAnimator.FramesPerSecond = IsKix ? 32f : 12f;
            _playerAnimator.Play("Death", loop: false);
            _playerAnimator.Update(gameTime);

            _deathTimer += deltaTime;

            if (_deathTimer >= RespawnDelay)
            {
                Respawn();
            }

            base.Update(gameTime);
            return;
        }

        _bossEncounter.UpdatePlatforms(gameTime, _player);

        bool wasGrounded = _player.IsGrounded;
        bool IsHeld(GameAction action) => keyboard.IsKeyDown(_settings.KeyFor(action));
        _player.Update(gameTime, new PlayerInput(IsHeld(GameAction.MoveLeft), IsHeld(GameAction.MoveRight),
            IsHeld(GameAction.Drop), IsHeld(GameAction.Jump)));

        CollisionResolver.Move(_player, _level.Platforms, deltaTime);

        if (_player.Position.Y > _level.Height)
        {
            _player.Kill();
            base.Update(gameTime);
            return;
        }

        if (_checkpointManager.Update(_player, _level.Checkpoints))
        {
            SaveProgress();
            PlaySound("checkpoint");
        }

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

        Keys modeKey = _settings.KeyFor(GameAction.ToggleFireMode);
        if (!IsMathilej && !IsFlart && keyboard.IsKeyDown(modeKey) && previous.IsKeyUp(modeKey))
        {
            if (IsHenny)
                _bow.ToggleFireMode();
            else if (IsMazo)
                _doubleBarrel.ToggleFireMode();
            else if (IsByggmester)
                ToggleByggmesterMode();
            else
            {
                _rifle.ToggleFireMode();
                ResetRifleBurst();
            }

            PlaySound("fire-mode-click", gain: 3f);
        }

        Keys shootKey = _settings.KeyFor(GameAction.Shoot);
        bool triggerHeld = keyboard.IsKeyDown(shootKey);
        bool trigger = triggerHeld || triggerPresses > 0;
        bool burstMode = IsKix && !_rifle.IsAutomatic;
        if (burstMode)
        {
            int ammoForQueuedBursts = _rifle.RoundsRemaining - _burstShotsRemaining;
            int burstsAvailable = (ammoForQueuedBursts + Rifle.ShotsPerBurst - 1) / Rifle.ShotsPerBurst;
            _queuedBursts = Math.Min(_queuedBursts + triggerPresses, burstsAvailable);
        }
        var water = _waterGun.Update(deltaTime, IsMathilej && trigger);
        _hammerThrower.Update(gameTime);
        _hammerPoseRemaining = Math.Max(0f, _hammerPoseRemaining - deltaTime);
        bool shooting = IsMathilej ? water.SpraySeconds > 0f :
            IsByggmester && _hammerMode ? _hammerPoseRemaining > 0f || (trigger && _hammerThrower.IsReady) :
            burstMode ? _burstShotsRemaining > 0 || _queuedBursts > 0 : trigger;

        if (_player.Velocity.X > 0f)
            _facingRight = true;
        else if (_player.Velocity.X < 0f)
            _facingRight = false;

        UpdatePlayerAnimation(gameTime, wasGrounded, shooting);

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
        _bow.Update(gameTime);
        _doubleBarrel.Update(gameTime);
        _flagWand.Update(gameTime);
        _nailgun.Update(gameTime);

        if (burstMode)
            UpdateRifleBurst(deltaTime);
        else if (!IsMathilej && trigger)
            TryShoot();

        Rectangle levelBounds = new(0, 0, _level.Width, _level.Height);
        if (water.SpraySeconds > 0f)
            _projectileManager.Add(new WaterStream(MathilejMuzzlePosition(), _facingRight, water.SpraySeconds, water.Damage));

        _projectileManager.Update(
            gameTime, 
            _level.Platforms, 
            _level.Spikes, 
            _level.Enemies,
            _player,
            levelBounds);


        foreach (Enemy enemy in _level.Enemies)
        {
            if (enemy is Pinkie)
            {
                _bossEncounter.Update(gameTime, _player, levelBounds);
                if (enemy.IsDead && !_bossComplete)
                {
                    _bossComplete = true;
                    SaveStatistics();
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

        _chaseEncounter.Update(gameTime, GameViewSize);
        UpdateChaseCursor(Mouse.GetState().Position, deltaTime);

        base.Update(gameTime);
    }

    private void UpdateChaseCursor(Point mousePosition, float elapsed)
    {
        Point pointer = GameViewPointer(mousePosition);
        if (!IsActive || _player.IsDead || !new Rectangle(Point.Zero, GameViewSize).Contains(pointer))
        {
            ResetChaseCursor();
            return;
        }

        if (CursorTouchesPlayer(pointer))
        {
            _player.Kill();
            ResetChaseCursor();
            return;
        }

        if (_pendingCursorWarp is { } target)
        {
            if (mousePosition == target)
            {
                _lastMousePosition = mousePosition;
            }
            else if (mousePosition == _lastMousePosition)
            {
                // SDL can report the old position until it processes the warp.
                _cursorWarpWait += elapsed;
                if (_cursorWarpWait < CursorWarpRetryDelay)
                    return;

                _chaseCursor = pointer.ToVector2();
            }

            _pendingCursorWarp = null;
            _cursorWarpWait = 0f;
        }

        if (_lastMousePosition != mousePosition)
        {
            _lastMousePosition = mousePosition;
            _cursorIdleTime = 0f;
            _chaseCursor = pointer.ToVector2();
            return;
        }

        if (_cursorIdleTime < CursorChaseDelay)
            _chaseCursor = pointer.ToVector2();

        float chaseTime = Math.Clamp(_cursorIdleTime + elapsed - CursorChaseDelay, 0f, elapsed);
        _cursorIdleTime = Math.Min(_cursorIdleTime + elapsed, CursorChaseDelay);
        if (_cursorIdleTime < CursorChaseDelay || _chaseCursor is not { } cursor)
            return;

        Vector2 offset = _player.Center - _camera.Position - cursor;
        float distance = offset.Length();
        if (distance > 0f)
            cursor += offset * Math.Min(1f, CursorChaseSpeed * chaseTime / distance);

        _chaseCursor = Vector2.Clamp(cursor, Vector2.Zero, GameViewSize.ToVector2() - Vector2.One);
        Point nextMousePosition = GameViewToMouse(_chaseCursor.Value);
        if (nextMousePosition == mousePosition)
            return;

        _pendingCursorWarp = nextMousePosition;
        Mouse.SetPosition(nextMousePosition.X, nextMousePosition.Y);
        if (CursorTouchesPlayer(GameViewPointer(Mouse.GetState().Position)))
        {
            _player.Kill();
            ResetChaseCursor();
        }
    }

    private bool CursorTouchesPlayer(Point pointer) =>
        _player.Hitbox.Contains((pointer.ToVector2() + _camera.Position).ToPoint());

    private void ResetChaseCursor()
    {
        _cursorIdleTime = 0f;
        _lastMousePosition = null;
        _pendingCursorWarp = null;
        _cursorWarpWait = 0f;
        _chaseCursor = null;
    }

    private void PlaySound(string name, float gain = 1f) =>
        _audio.PlayEffect(name, replaceExisting: false, gain: gain);

    private void OnGameplayKeyDown(object? sender, InputKeyEventArgs input)
    {
        // Use key events so multiple presses between updates are counted, excluding OS repeats.
        if (_heldEventKeys.Add(input.Key) && input.Key == _settings.KeyFor(GameAction.Shoot))
            _pendingTriggerPresses = Math.Min(_pendingTriggerPresses + 1, Rifle.MagazineCapacity);
    }

    private void OnGameplayKeyUp(object? sender, InputKeyEventArgs input) =>
        _heldEventKeys.Remove(input.Key);

    private void UpdatePlayerAnimation(GameTime gameTime, bool wasGrounded, bool shooting)
    {
        _playerAnimator.Update(gameTime);
        string current = _playerAnimator.CurrentAnimation;

        if (!_player.IsGrounded)
        {
            if (_player.Velocity.Y < 0f)
            {
                _playerAnimator.Play(!IsKix && shooting ? "FallShoot" : "Jump", loop: false);
                _playerAnimator.FramesPerSecond = 24f;
            }
            else
            {
                _playerAnimator.Play(shooting ? "FallShoot" : "Fall",
                    keepPhase: current is "Fall" or "FallShoot");
                _playerAnimator.FramesPerSecond = 18f;
            }
            return;
        }

        if (!shooting && (!wasGrounded || (current == "Land" && _playerAnimator.IsPlayingOneShot)))
        {
            _playerAnimator.Play("Land", loop: false, restart: !wasGrounded);
            _playerAnimator.FramesPerSecond = IsKix ? 32f : 12f;
            return;
        }

        if (MathF.Abs(_player.Velocity.X) > 0.1f)
        {
            _playerAnimator.Play(shooting ? "RunShoot" : "Run",
                keepPhase: current is "Run" or "RunShoot");
            _playerAnimator.FramesPerSecond = IsKix ? 32f : 12f;
        }
        else
        {
            _playerAnimator.Play(shooting ? "Shoot" : "Idle");
            _playerAnimator.FramesPerSecond = shooting ? 24f : 14f;
        }
    }

    // Character frames share the same body center and ground line.
    private const int PlayerGroundLine = 96;

    private Vector2 PlayerSpritePosition(Texture2D frame) =>
        new(_player.Center.X - frame.Width / 2f, _player.Position.Y + Player.Height - PlayerGroundLine);

    private Vector2? KixMuzzlePosition()
    {
        Vector2? muzzle = KixMuzzles.ForFrame(_playerAnimator.CurrentAnimation, _playerAnimator.CurrentFrameIndex);
        if (muzzle is not { } point)
            return null;

        return PlayerWeaponPosition(point);
    }

    private Vector2 PlayerWeaponPosition(Vector2 point)
    {
        Texture2D frame = _playerAnimator.CurrentFrame;
        if (!_facingRight)
            point.X = frame.Width - point.X;
        return PlayerSpritePosition(frame) + point;
    }

    private Vector2 MazoMuzzlePosition()
    {
        const float loweredMuzzleOffset = 7f;
        Vector2 barrelTip = _playerAnimator.CurrentAnimation switch
        {
            "RunShoot" when _playerAnimator.CurrentFrameIndex is 0 or 2 => new(129, 53),
            "RunShoot" when _playerAnimator.CurrentFrameIndex == 1 => new(132, 49),
            "FallShoot" or "RunShoot" => new(130, 56),
            _ => new(132, 51)
        };
        return PlayerWeaponPosition(barrelTip + new Vector2(0f, loweredMuzzleOffset));
    }

    private Vector2 MathilejMuzzlePosition()
    {
        const float loweredNozzleOffset = 10f;
        Vector2 nozzle = _playerAnimator.CurrentAnimation switch
        {
            "RunShoot" when _playerAnimator.CurrentFrameIndex is 0 or 2 => new(125, 50),
            "RunShoot" when _playerAnimator.CurrentFrameIndex == 1 => new(123, 46),
            "FallShoot" or "RunShoot" => new(125, 57),
            _ => new(123, 48)
        };
        return PlayerWeaponPosition(nozzle + new Vector2(0f, loweredNozzleOffset));
    }

    private void TryShoot()
    {
        Vector2 direction = _facingRight ? Vector2.UnitX : -Vector2.UnitX;
        if (IsHenny)
        {
            Vector2 bowGrip = _playerAnimator.CurrentAnimation switch
            {
                "RunShoot" when _playerAnimator.CurrentFrameIndex is 0 or 2 => new(128, 55),
                "RunShoot" when _playerAnimator.CurrentFrameIndex == 1 => new(126, 53),
                "FallShoot" or "RunShoot" => new(127, 57),
                _ => new(126, 55)
            };
            Vector2 release = PlayerWeaponPosition(bowGrip);
            if (_bow.TryFire(release, direction) is { } arrow)
            {
                _projectileManager.Add(arrow);
                PlaySound("arrow-release");
            }
            return;
        }

        if (IsMazo)
        {
            if (_doubleBarrel.TryFire(MazoMuzzlePosition(), direction) is { } shell)
            {
                _projectileManager.Add(shell);
                _muzzleFlashRemaining = MuzzleFlashDuration;
                PlaySound("shot-1");
            }
            return;
        }

        if (IsFlart)
        {
            Vector2 wandTip = _playerAnimator.CurrentAnimation switch
            {
                "RunShoot" when _playerAnimator.CurrentFrameIndex is 0 or 2 => new(139, 59),
                "RunShoot" when _playerAnimator.CurrentFrameIndex == 1 => new(138, 57),
                "FallShoot" or "RunShoot" => new(138, 66),
                _ => new(138, 59)
            };
            if (_flagWand.TryFire(PlayerWeaponPosition(wandTip), direction) is { } orb)
                _projectileManager.Add(orb);
            return;
        }

        if (IsByggmester)
        {
            FireByggmesterWeapon(direction);
            return;
        }

        FireRifle(direction, "shot-1");
    }

    private void FireByggmesterWeapon(Vector2 direction)
    {
        Vector2 release = (_hammerMode, _playerAnimator.CurrentAnimation, _playerAnimator.CurrentFrameIndex) switch
        {
            (true, "FallShoot", _) or (true, "RunShoot", 3) => new(128, 55),
            (true, "RunShoot", 1) => new(128, 49),
            (true, _, _) => new(128, 52),
            (false, "FallShoot", _) or (false, "RunShoot", 3) => new(124, 53),
            (false, "RunShoot", 1) => new(124, 52),
            (false, _, _) => new(124, 55)
        };
        Weapon weapon = _hammerMode ? _hammerThrower : _nailgun;
        if (weapon.TryFire(PlayerWeaponPosition(release), direction) is not { } projectile)
            return;

        _projectileManager.Add(projectile);
        if (_hammerMode)
            _hammerPoseRemaining = 0.14f;
        PlaySound(_hammerMode ? "hammer-throw" : "nailgun-shot");
    }

    private bool FireRifle(Vector2 direction, string? sound)
    {
        if (KixMuzzlePosition() is not { } muzzle || _rifle.TryFire(muzzle, direction) is not { } bullet)
            return false;

        _projectileManager.Add(bullet);
        _muzzleFlashRemaining = MuzzleFlashDuration;
        if (sound is not null)
            PlaySound(sound);
        return true;
    }

    private void UpdateRifleBurst(float elapsed)
    {
        _untilBurstShot = Math.Max(0f, _untilBurstShot - elapsed);
        if (_untilBurstShot > 0.0001f)
            return;

        string? sound = null;
        if (_burstShotsRemaining == 0)
        {
            if (_queuedBursts == 0)
                return;

            _queuedBursts--;
            _burstShotsRemaining = Math.Min(Rifle.ShotsPerBurst, _rifle.RoundsRemaining);
            sound = _burstShotsRemaining switch
            {
                3 => "rifle-burst",
                2 => "rifle-burst-short",
                _ => "shot-1"
            };
        }

        Vector2 direction = _facingRight ? Vector2.UnitX : -Vector2.UnitX;
        if (FireRifle(direction, sound))
        {
            _burstShotsRemaining--;
            _untilBurstShot = BurstShotInterval;
        }
        else
            ResetRifleBurst();
    }

    private void ResetRifleBurst()
    {
        _queuedBursts = 0;
        _burstShotsRemaining = 0;
        _untilBurstShot = 0f;
    }

    private void ApplyCharacter()
    {
        _character = _settings.Character;
        ApplyPlayerSprite();
        _muzzleFlashRemaining = 0f;
        ResetRifleBurst();
    }

    private void ToggleByggmesterMode()
    {
        _hammerMode = !_hammerMode;
        ApplyPlayerSprite();
    }

    private void ApplyPlayerSprite()
    {
        _playerAnimator = IsByggmester && _hammerMode ? _playerSprites.ByggmesterHammer : _playerSprites.Animator(_character);
        _playerAnimator.Play(_player.IsDead ? "Death" : "Idle", loop: !_player.IsDead, restart: true);
        _hammerPoseRemaining = 0f;
    }

    /// <inheritdoc/>
    protected override void Draw(GameTime gameTime)
    {
        GraphicsDevice.SetRenderTarget(_gameView);
        GraphicsDevice.Clear(_inGame ? _level.TileMap?.BackgroundColor ?? Color.CornflowerBlue : Color.CornflowerBlue);
        if (_inGame)
            DrawWorld(gameTime);
        _menus.Draw(_spriteBatch, _pixel, _checkpointGlowTexture, GameViewSize, _inGame,
            _savedProgress is not null, gameTime.TotalGameTime);

        GraphicsDevice.SetRenderTarget(null);
        GraphicsDevice.Clear(Color.Black);
        Rectangle destination = GameViewDestination();
        if (!destination.IsEmpty)
        {
            _spriteBatch.Begin(samplerState: SamplerState.PointClamp, blendState: BlendState.Opaque);
            _spriteBatch.Draw(_gameView, destination, Color.White);
            _spriteBatch.End();
        }

        base.Draw(gameTime);
    }

    private void DrawWorld(GameTime gameTime)
    {
        _spriteBatch.Begin(
            samplerState: SamplerState.PointClamp,
            transformMatrix: _camera.Transform);
        
        Point viewportSize = GameViewSize;
        CheckpointZone? activeCheckpoint = _checkpointManager.ActiveZone;
        float pulse = 0.5f + 0.5f * MathF.Sin((float)(gameTime.TotalGameTime.TotalSeconds % 2.8) * MathHelper.TwoPi / 2.8f);
        Color glowColor = Color.Lerp(new Color(95, 255, 185), new Color(125, 204, 255), pulse);
        Color tileGlow = glowColor * MathHelper.Lerp(0.40f, 0.56f, pulse);
        tileGlow.A = (byte)MathHelper.Lerp(70f, 90f, pulse);
        _tiledRenderer?.Draw(_spriteBatch, foreground: false, _camera.Position, viewportSize, activeCheckpoint);
        _tiledLabels.Draw(_spriteBatch, _pixel, _level.TileMap, _camera.Position, viewportSize);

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
            if (transition == _bossEncounter.ExitPortal || _level.TiledTransitions.Contains(transition))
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

        _chaseEncounter.DrawHunter(_spriteBatch);

        foreach (Enemy enemy in _level.Enemies)
        {
            if (enemy.IsDead && !enemy.Health.IsFlashing)
                continue;

            if (enemy is Pinkie)
            {
                _bossEncounter.DrawBoss(_spriteBatch, HitFlashTint);
                continue;
            }

            Color tint = Color.Lerp(Color.White, HitFlashTint, enemy.Health.HitFlashStrength);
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

        _chaseEncounter.DrawBear(_spriteBatch);

        _projectileManager.Draw(_spriteBatch, _pixel);

        Texture2D frame = _playerAnimator.CurrentFrame;

        Vector2 spritePosition = PlayerSpritePosition(frame);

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

        if ((IsKix || IsMazo) && !_player.IsDead && _muzzleFlashRemaining > 0f &&
            (IsMazo ? MazoMuzzlePosition() : KixMuzzlePosition()) is { } muzzle)
        {
            float visibleAmount = _muzzleFlashRemaining / MuzzleFlashDuration;
            Vector2 origin = new(_facingRight ? 1f : _muzzleFlash.Width - 1f, _muzzleFlash.Height / 2f);
            _spriteBatch.Draw(_muzzleFlash, muzzle, null, Color.White * visibleAmount, 0f, origin,
                MathHelper.Lerp(0.75f, 1f, visibleAmount), effects, 0f);
        }

        // //Only for testing, shows the player hitbox
        // _spriteBatch.Draw(
        //     _pixel,
        //     _player.Hitbox,
        //     Color.Red * 0.35f
        // );

        if (!_player.IsDead)
        {
            int healthWidth = AmmoBarRenderer.Width(Rifle.MagazineCapacity);
            int healthLeft = (int)MathF.Round(_player.Center.X - healthWidth / 2f);
            int ammoTop = (int)MathF.Round(spritePosition.Y) + 2;
            int healthTop = ammoTop - HealthBarRenderer.BarHeight - 2;
            if (IsKix)
                AmmoBarRenderer.Draw(_spriteBatch, _pixel, new Point(healthLeft, ammoTop),
                    _rifle.RoundsRemaining, Rifle.MagazineCapacity);
            else if (IsMazo)
            {
                int shellLeft = (int)MathF.Round(_player.Center.X - AmmoBarRenderer.Width(DoubleBarrel.Capacity) / 2f);
                AmmoBarRenderer.Draw(_spriteBatch, _pixel, new Point(shellLeft, ammoTop),
                    _doubleBarrel.ShellsRemaining, DoubleBarrel.Capacity,
                    _doubleBarrel.IsSlug ? Color.LimeGreen : Color.Red);
            }
            else if (IsMathilej)
                AmmoBarRenderer.DrawWaterTank(_spriteBatch, _pixel, new Point(healthLeft, ammoTop),
                    healthWidth, _waterGun.WaterFraction);
            else if (IsByggmester && !_hammerMode)
            {
                int nailLeft = (int)MathF.Round(_player.Center.X - AmmoBarRenderer.Width(Nailgun.Capacity) / 2f);
                AmmoBarRenderer.Draw(_spriteBatch, _pixel, new Point(nailLeft, ammoTop),
                    _nailgun.NailsRemaining, Nailgun.Capacity, new Color(255, 160, 59));
            }

            HealthBarRenderer.DrawAt(_spriteBatch, _pixel,
                new Rectangle(healthLeft, healthTop, healthWidth, HealthBarRenderer.BarHeight),
                _player.Health.Current, _player.Health.Max);
        }

        _tiledRenderer?.Draw(_spriteBatch, foreground: true, _camera.Position, viewportSize, activeCheckpoint);

        if (activeCheckpoint is not null && _level.TiledCheckpoints.Contains(activeCheckpoint))
        {
            // Light the space around the portal even where its tiles are dark or transparent.
            Color halo = glowColor * MathHelper.Lerp(0.38f, 0.58f, pulse);
            DrawCheckpoint(activeCheckpoint, _checkpointGlowTexture, halo, radiusScale: 1.35f);
        }

        _tiledRenderer?.DrawCheckpointGlow(_spriteBatch, tileGlow);
        _bossEncounter.DrawPortal(_spriteBatch, _checkpointTexture, _checkpointGlowTexture, pulse);
        _chaseEncounter.DrawShot(_spriteBatch, _pixel, _checkpointTexture);

        _spriteBatch.End();

        _bossEncounter.DrawHud(_spriteBatch, _pixel, viewportSize.X,
            _menus.SettingsOpen ? 0f : (float)gameTime.ElapsedGameTime.TotalSeconds);
        string deaths = $"Deaths: {_deathCount}";
        _spriteBatch.Begin(samplerState: SamplerState.PointClamp);
        _spriteBatch.Draw(_pixel, new Rectangle(20, 20, deaths.Length * MenuFont.GlyphWidth * 2 + 24, 60),
            new Color(16, 19, 29) * 0.85f);
        MenuFont.Draw(_spriteBatch, _hudFont, deaths, 32, 26, Color.White, 2f);
        _spriteBatch.End();
    }

    private void ConfigureDisplay()
    {
        DisplayMode display = GraphicsAdapter.DefaultAdapter.CurrentDisplayMode;
        _graphics.IsFullScreen = _settings.Fullscreen;
        _graphics.PreferredBackBufferWidth = _settings.Fullscreen ? display.Width : _windowedSize.X;
        _graphics.PreferredBackBufferHeight = _settings.Fullscreen ? display.Height : _windowedSize.Y;
    }

    private void ApplyDisplay()
    {
        if (_graphics.IsFullScreen == _settings.Fullscreen)
            return;

        if (_settings.Fullscreen)
            _windowedSize = GraphicsDevice.Viewport.Bounds.Size;

        ConfigureDisplay();
        _graphics.ApplyChanges();
    }

    private Rectangle GameViewDestination()
    {
        PresentationParameters backBuffer = GraphicsDevice.PresentationParameters;
        int bufferWidth = backBuffer.BackBufferWidth;
        int bufferHeight = backBuffer.BackBufferHeight;
        if (bufferWidth <= 0 || bufferHeight <= 0)
            return Rectangle.Empty;

        if (_settings.Scaling == DisplayScaling.Fill)
            return new Rectangle(0, 0, bufferWidth, bufferHeight);

        float stretch = _settings.Scaling == DisplayScaling.Fit ? 1f : MaxAxisStretch;
        int width = Math.Min(bufferWidth, (int)(bufferHeight * GameViewAspectRatio * stretch));
        int height = Math.Min(bufferHeight, Math.Max(1, (int)(bufferWidth * stretch / GameViewAspectRatio)));
        return new Rectangle((bufferWidth - width) / 2, (bufferHeight - height) / 2, width, height);
    }

    private Point GameViewPointer(Point pointer)
    {
        Rectangle destination = GameViewDestination();
        Rectangle client = Window.ClientBounds;
        if (destination.IsEmpty || client.Width <= 0 || client.Height <= 0)
            return new Point(-1, -1);

        PresentationParameters backBuffer = GraphicsDevice.PresentationParameters;
        float x = (float)pointer.X * backBuffer.BackBufferWidth / client.Width - destination.X;
        float y = (float)pointer.Y * backBuffer.BackBufferHeight / client.Height - destination.Y;
        return new Point((int)MathF.Floor(x * GameViewSize.X / destination.Width),
            (int)MathF.Floor(y * GameViewSize.Y / destination.Height));
    }

    private Point GameViewToMouse(Vector2 pointer)
    {
        Rectangle destination = GameViewDestination();
        Rectangle client = Window.ClientBounds;
        PresentationParameters backBuffer = GraphicsDevice.PresentationParameters;
        float x = (destination.X + pointer.X * destination.Width / GameViewSize.X) *
            client.Width / backBuffer.BackBufferWidth;
        float y = (destination.Y + pointer.Y * destination.Height / GameViewSize.Y) *
            client.Height / backBuffer.BackBufferHeight;
        return new Point(Math.Clamp((int)MathF.Round(x), 0, client.Width - 1),
            Math.Clamp((int)MathF.Round(y), 0, client.Height - 1));
    }

    private void Respawn()
    {
        ResetChaseCursor();
        _chaseEncounter.Reset();
        _checkpointManager.Respawn(_player);

        foreach (IPlatform platform in _level.Platforms)
        {
            if (platform is BrittlePlatform brittle)
            {
                brittle.ReActivate();
            }
        }

        _bossEncounter.Reset(_player);

        foreach (Enemy enemy in _level.Enemies)
        {
            if (enemy is not Pinkie)
                enemy.Reset();
        }

        _projectileManager.Clear();

        _rifle.Reset();
        ResetRifleBurst();
        _bow.Reset();
        _doubleBarrel.Reset();
        _waterGun.Reset();
        _flagWand.Reset();
        _nailgun.Reset();
        _hammerThrower.Reset();
        _hammerPoseRemaining = 0f;
        _muzzleFlashRemaining = 0f;

        _deathTimer = 0f;
        _facingRight = true;

        _playerAnimator.Play("Idle", restart: true);

        _camera.Reset();
        _camera.Update(
            _player.Center,
            _level.CameraBounds.X,
            _level.CameraBounds.Y
        );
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

    private void LoadLevel(string filename, RunProgressStore.Progress? progress = null)
    {
        Level nextLevel = LevelLoader.Load(_progressStore.LevelPath(filename));
        _bossEncounter?.Dispose();
        _chaseEncounter?.Dispose();
        _level = nextLevel;
        _currentLevel = filename;
        if (progress is not null)
        {
            _deathCount = Math.Max(0, progress.DeathCount);
            _runId = progress.RunId ?? Guid.NewGuid();
            _level1Complete = progress.Level1Complete;
            _bossComplete = progress.BossComplete;
        }
        _audio.PlayMusic(_level.Music);

        InitializeEncounters();

        LoadWorldRenderers();

        InitializeEnemies();

        _checkpointManager = new CheckpointManager(_level.SpawnPosition);
        if (progress is { X: float x, Y: float y } &&
            _level.Checkpoints.Find(zone => zone.Center == new Vector2(x, y)) is { } checkpoint)
            _checkpointManager.SetCheckpoint(checkpoint, Math.Clamp(progress.CheckpointHealth ?? progress.Health, 1, _player.Health.Max));
        _checkpointManager.Respawn(_player);
        if (progress is { PlayerX: float savedX, PlayerY: float savedY } &&
            float.IsFinite(savedX) && float.IsFinite(savedY) &&
            savedX > -Player.Width && savedX < _level.Width && savedY < _level.Height)
        {
            _player.Respawn(new Vector2(savedX, savedY));
            _player.Health.Restore(Math.Clamp(progress.Health, 1, _player.Health.Max));
        }

        _projectileManager.Clear();
        _rifle.Reset();
        ResetRifleBurst();
        _bow.Reset();
        _doubleBarrel.Reset();
        _waterGun.Reset();
        _flagWand.Reset();
        _nailgun.Reset();
        _hammerThrower.Reset();
        _hammerPoseRemaining = 0f;
        _muzzleFlashRemaining = 0f;

        _deathTimer = 0f;
        _facingRight = true;

        _playerAnimator.Play("Idle", restart: true);
        
        _camera.Reset();
        _camera.Update(
            _player.Center,
            _level.CameraBounds.X,
            _level.CameraBounds.Y
        );
        _inGame = true;
        if (progress is null)
            SaveProgress();
    }

    private bool SaveProgress(bool savePosition = false)
    {
        Vector2? center = _checkpointManager.ActiveZone?.Center;
        Vector2? position = savePosition ? _player.Position : null;
        var progress = new RunProgressStore.Progress(_currentLevel, center?.X, center?.Y, _player.Health.Current,
            position?.X, position?.Y, _checkpointManager.SavedHealth, _deathCount, _level1Complete, _bossComplete, _runId);
        if (!_progressStore.Save(progress))
            return false;
        _savedProgress = progress;
        return true;
    }

    private void SaveStatistics()
    {
        if (_savedProgress is { } saved)
        {
            var updated = saved with { DeathCount = _deathCount, Level1Complete = _level1Complete, BossComplete = _bossComplete, RunId = _runId };
            if (_progressStore.Save(updated))
                _savedProgress = updated;
        }
    }

    private bool TryLevelTransition()
    {
        foreach (LevelTransition transition in _level.LevelTransitions)
        {
            if (transition.IsTriggered(_player.Hitbox))
            {
                if (transition.TargetLevel is { } targetLevel)
                {
                    if (_currentLevel == RunProgressStore.FirstLevel && targetLevel == "boss_01.json")
                        _level1Complete = true;
                    LoadLevel(targetLevel);
                }
                else
                    Exit();
                return true;
            }
        }

        return false;
    }

    private void InitializeEnemies()
    {
        _enemyAnimators.Clear();

        foreach (Enemy enemy in _level.Enemies)
        {
            if (enemy is Pinkie)
                continue;

            if (string.IsNullOrWhiteSpace(enemy.SpriteName))
                throw new InvalidOperationException(
                    "enemy must specify a sprite."
                );
            
            SpriteAnimator animator = new();

            animator.AddAnimation(
                "Idle",
                _spriteAssets.LoadFrames(enemy.SpriteName, "Idle", "idle")
            );

            animator.AddAnimation(
                "Fall",
                _spriteAssets.LoadFrames(enemy.SpriteName, "Fall", "fall")
            );

            animator.AddAnimation(
                "Death",
                _spriteAssets.LoadFrames(enemy.SpriteName, "Death", "death")
            );

            animator.Play("Idle");

            _enemyAnimators.Add(enemy, animator);
        }
    }

    private void LoadWorldRenderers()
    {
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

        if (_level.TileMap is not { } map)
        {
            _platformRenderer = new PlatformRenderer(
                GraphicsDevice,
                contentDirectory
            );

            return;
        }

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

    /// <inheritdoc/>
    protected override void UnloadContent()
    {
        _bossEncounter?.Dispose();
        _chaseEncounter?.Dispose();
        _menus?.Dispose();
        _audio.Dispose();
        _checkpointTexture?.Dispose();
        _spriteAssets?.Dispose();
        _pixel?.Dispose();
        _spikeTexture?.Dispose();
        _spriteBatch?.Dispose();
        _gameView?.Dispose();
        _checkpointGlowTexture?.Dispose();
        _platformRenderer?.Dispose();
        _platformRenderer = null;

        _tiledRenderer?.Dispose();
        _tiledRenderer = null;

        base.UnloadContent();
    }

    private void InitializeEncounters()
    {
        _bossEncounter = new PinkieEncounter(_level, _level.Enemies.OfType<Pinkie>().FirstOrDefault(),
            _audio, _projectileManager, _spriteAssets);
        _chaseEncounter = new BearChaseEncounter(_level, _player, _camera, _audio, _spriteAssets);
    }
}
