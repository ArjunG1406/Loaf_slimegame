using UnityEngine;

namespace SlimeMechanics
{
    /// <summary>Plays the active skin: sprite strips, or an Animator Controller if the skin has one.</summary>
    public sealed class SlimeVisual : MonoBehaviour
    {
        private static readonly int StateHash = Animator.StringToHash("State");
        private static readonly int VelocityYHash = Animator.StringToHash("VelocityY");
        private static readonly int GroundedHash = Animator.StringToHash("Grounded");

        [SerializeField] private SlimeMotor motor;
        [SerializeField] private SpriteRenderer body;
        [SerializeField] private SpriteRenderer eyes;
        [SerializeField] private Animator animator;
        [SerializeField] private SlimeSkin[] skins;

        private SlimeSkin _skin;
        private SlimeClip _clip;
        private float _clipTime;
        private int _skinIndex;
        private bool _hasState;
        private bool _hasVelocityY;
        private bool _hasGrounded;

        public void Configure(SlimeMotor slimeMotor, SpriteRenderer bodyRenderer, SpriteRenderer eyeRenderer,
            Animator bodyAnimator, SlimeSkin[] available)
        {
            motor = slimeMotor;
            body = bodyRenderer;
            eyes = eyeRenderer;
            animator = bodyAnimator;
            skins = available;
        }

        public void NextSkin()
        {
            if (skins == null || skins.Length == 0) return;
            _skinIndex = (_skinIndex + 1) % skins.Length;
            Apply(skins[_skinIndex]);
        }

        public void SetSkin(int index)
        {
            if (skins == null || skins.Length == 0) return;
            _skinIndex = Mathf.Clamp(index, 0, skins.Length - 1);
            Apply(skins[_skinIndex]);
        }

        private void Start()
        {
            if (skins != null && skins.Length > 0) Apply(skins[_skinIndex]);
        }

        private void OnEnable() => motor.StateChanged += HandleStateChanged;
        private void OnDisable() => motor.StateChanged -= HandleStateChanged;

        private void Apply(SlimeSkin skin)
        {
            _skin = skin;
            body.color = skin.bodyTint;
            eyes.sprite = skin.eyes;
            eyes.enabled = skin.eyes != null && body.enabled;

            Transform bodyTransform = body.transform;
            bodyTransform.localScale = new Vector3(skin.visualScale, skin.visualScale, 1f);
            bodyTransform.localPosition = skin.visualOffset;

            // Parameter lookup allocates, so it happens on swap only, never per frame.
            animator.runtimeAnimatorController = skin.animatorController;
            animator.enabled = skin.animatorController != null;
            _hasState = _hasVelocityY = _hasGrounded = false;
            if (animator.enabled)
            {
                AnimatorControllerParameter[] parameters = animator.parameters;
                for (int i = 0; i < parameters.Length; i++)
                {
                    int hash = parameters[i].nameHash;
                    _hasState |= hash == StateHash;
                    _hasVelocityY |= hash == VelocityYHash;
                    _hasGrounded |= hash == GroundedHash;
                }
            }

            HandleStateChanged(motor.State);
        }

        private void HandleStateChanged(SlimeState state)
        {
            if (_skin == null) return;
            _clip = _skin.ClipFor(state);
            _clipTime = 0f;
            if (_hasState) animator.SetInteger(StateHash, (int)state);
        }

        private void Update()
        {
            if (_skin == null) return;

            bool facingLeft = motor.Facing < 0;
            body.flipX = facingLeft;
            eyes.flipX = facingLeft;

            if (animator.enabled)
            {
                if (_hasVelocityY) animator.SetFloat(VelocityYHash, motor.VelocityY);
                if (_hasGrounded) animator.SetBool(GroundedHash, motor.Grounded);
                return;
            }

            if (_clip.frames == null || _clip.frames.Length == 0) return;
            _clipTime += Time.deltaTime;
            int frame = (int)(_clipTime * _clip.framesPerSecond);
            frame = _clip.loop ? frame % _clip.frames.Length : Mathf.Min(frame, _clip.frames.Length - 1);
            body.sprite = _clip.frames[frame];
        }
    }
}
