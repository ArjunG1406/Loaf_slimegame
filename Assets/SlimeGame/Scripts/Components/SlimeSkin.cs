using System;
using UnityEngine;

namespace SlimeMechanics
{
    [Serializable]
    public struct SlimeClip
    {
        public Sprite[] frames;
        public float framesPerSecond;
        public bool loop;
    }

    /// <summary>
    /// Everything visual about one slime. Physics never reads this, so swapping skins
    /// cannot change movement.
    /// </summary>
    [CreateAssetMenu(menuName = "Slime/Skin", fileName = "SlimeSkin")]
    public sealed class SlimeSkin : ScriptableObject
    {
        public SlimeClip idle;
        public SlimeClip run;
        public SlimeClip rise;
        public SlimeClip fall;
        public SlimeClip land;
        public SlimeClip wall;

        [Tooltip("Optional. Set for packs that ship an Animator Controller; strips are then ignored.")]
        public RuntimeAnimatorController animatorController;

        [Tooltip("Leave empty for packs whose frames already include eyes.")]
        public Sprite eyes;

        public Color bodyTint = Color.white;
        public float visualScale = 1f;
        [Tooltip("Corrects packs whose pivot is not at the feet.")]
        public Vector2 visualOffset;

        public SlimeClip ClipFor(SlimeState state)
        {
            SlimeClip clip;
            switch (state)
            {
                case SlimeState.Run: clip = run; break;
                case SlimeState.Rising: clip = rise; break;
                case SlimeState.Falling: clip = fall; break;
                case SlimeState.Landing: clip = land; break;
                case SlimeState.WallStick:
                case SlimeState.WallSlide: clip = wall; break;
                default: clip = idle; break;
            }
            return clip.frames != null && clip.frames.Length > 0 ? clip : idle;
        }
    }
}
