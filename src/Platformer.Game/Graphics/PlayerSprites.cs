using Microsoft.Xna.Framework.Graphics;
using Platformer.Game.Settings;

namespace Platformer.Game.Graphics;

/// <summary>Loads each character's clips on the common player sprite canvas.</summary>
internal sealed class PlayerSprites
{
    private readonly Dictionary<PlayerCharacter, SpriteAnimator> _animators = [];
    private readonly Dictionary<PlayerCharacter, Texture2D> _portraits = [];

    internal PlayerSprites(SpriteAssets assets)
    {
        Load(PlayerCharacter.Kix, [12, 12, 12, 8, 12, 4, 12, 12, 12]);
        Load(PlayerCharacter.Henny, [1, 4, 4, 1, 1, 1, 1, 1, 2]);
        Load(PlayerCharacter.Mazo, [1, 4, 4, 1, 1, 1, 1, 1, 2]);
        Load(PlayerCharacter.Mathilej, [1, 4, 4, 1, 1, 1, 1, 1, 2]);
        Load(PlayerCharacter.Flart, [1, 4, 4, 1, 1, 1, 1, 1, 2]);

        void Load(PlayerCharacter character, int[] counts)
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
                animator.AddAnimation(name, assets.LoadFrames(character.ToString(), folder, prefix, counts[i],
                    premultiplyAlpha: character != PlayerCharacter.Kix));
            }

            animator.Play("Idle");
            _animators.Add(character, animator);
            _portraits.Add(character, animator.CurrentFrame);
        }
    }

    internal SpriteAnimator Animator(PlayerCharacter character) => _animators[character];
    internal Texture2D Portrait(PlayerCharacter character) => _portraits[character];
}
