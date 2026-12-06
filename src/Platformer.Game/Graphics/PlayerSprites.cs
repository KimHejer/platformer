using Microsoft.Xna.Framework.Graphics;
using Platformer.Game.Settings;

namespace Platformer.Game.Graphics;

/// <summary>Loads each character's clips on the common player sprite canvas.</summary>
internal sealed class PlayerSprites
{
    private readonly Dictionary<PlayerCharacter, SpriteAnimator> _animators = [];
    private readonly Dictionary<PlayerCharacter, Texture2D> _portraits = [];
    private readonly Dictionary<PlayerCharacter, Texture2D> _aimPortraits = [];
    internal SpriteAnimator ByggmesterHammer { get; }

    internal PlayerSprites(SpriteAssets assets)
    {
        Load(PlayerCharacter.Kix, [12, 12, 12, 8, 12, 4, 12, 12, 12]);
        int[] standardClips = [1, 4, 4, 1, 1, 1, 1, 1, 2];
        Load(PlayerCharacter.Henny, standardClips);
        Load(PlayerCharacter.Mazo, standardClips);
        Load(PlayerCharacter.Mathilej, standardClips);
        Load(PlayerCharacter.Flart, standardClips);
        Load(PlayerCharacter.Byggmester, standardClips);
        ByggmesterHammer = LoadAnimator(Path.Combine("Byggmester", "Hammer"), standardClips);

        void Load(PlayerCharacter character, int[] counts)
        {
            SpriteAnimator animator = LoadAnimator(character.ToString(), counts);
            _animators.Add(character, animator);
            _portraits.Add(character, animator.CurrentFrame);
            animator.Play("Shoot");
            _aimPortraits.Add(character, character == PlayerCharacter.Kix
                ? assets.Load(Path.Combine("Kix", "Menu", "aim.png"), premultiplyAlpha: true)
                : animator.CurrentFrame);
            animator.Play("Idle");
        }

        SpriteAnimator LoadAnimator(string path, int[] counts)
        {
            var animator = new SpriteAnimator { FramesPerSecond = 14f };
            (string Name, string Folder, string Prefix)[] clips =
            [
                ("Idle", "Idle", "idle"), ("Run", "Run", "run"), ("RunShoot", "Run_Shoot", "run_shoot"),
                ("Jump", "Jump", "jump"), ("Fall", "Fall", "fall"), ("Land", "Land", "land"),
                ("Shoot", "Shoot", "shoot"), ("FallShoot", "Fall_Shoot", "fall_shoot"), ("Death", "Death", "death")
            ];
            for (int i = 0; i < clips.Length; i++)
            {
                var (name, folder, prefix) = clips[i];
                animator.AddAnimation(name, assets.LoadFrames(path, folder, prefix, counts[i], premultiplyAlpha: true));
            }

            animator.Play("Idle");
            return animator;
        }
    }

    internal SpriteAnimator Animator(PlayerCharacter character) => _animators[character];
    internal Texture2D Portrait(PlayerCharacter character) => _portraits[character];
    internal Texture2D AimPortrait(PlayerCharacter character) => _aimPortraits[character];
}
