using Unity.Profiling;
using UnityEngine;

namespace SlimeMechanics
{
    /// <summary>
    /// Scales a child transform from the motor's state. Area is preserved (x = 1 / y).
    /// Never touches the collider or rigidbody.
    /// </summary>
    public sealed class SlimeDeformer : MonoBehaviour
    {
        private static readonly ProfilerMarker DeformMarker = new ProfilerMarker("Slime.Deform");

        [SerializeField] private SlimeMotor motor;

        private DampedSpring _spring = new DampedSpring(1f);

        public void Configure(SlimeMotor value) => motor = value;

        private void OnEnable()
        {
            motor.Jumped += HandleJumped;
            motor.Landed += HandleLanded;
        }

        private void OnDisable()
        {
            motor.Jumped -= HandleJumped;
            motor.Landed -= HandleLanded;
            _spring.Snap(1f);
            transform.localScale = Vector3.one;
        }

        private void HandleJumped() => _spring.Snap(1f + motor.Tuning.deform.takeoffStretch);

        private void HandleLanded(float impactSpeed)
        {
            DeformSettings settings = motor.Tuning.deform;
            float strength = Mathf.InverseLerp(settings.minImpactSpeed, settings.maxImpactSpeed, impactSpeed);
            if (strength > 0f) _spring.Snap(1f - settings.maxLandSquash * strength);
        }

        private void Update()
        {
            using (DeformMarker.Auto())
            {
                DeformSettings settings = motor.Tuning.deform;
                _spring.Step(Time.deltaTime, TargetScaleY(settings), settings.stiffness, settings.damping);
                float y = Mathf.Clamp(_spring.Value, settings.minScaleY, settings.maxScaleY);
                transform.localScale = new Vector3(1f / y, y, 1f);
            }
        }

        private float TargetScaleY(in DeformSettings settings)
        {
            switch (motor.State)
            {
                case SlimeState.Rising:
                case SlimeState.Falling:
                    float speed = Mathf.Clamp01(Mathf.Abs(motor.VelocityY) / settings.referenceSpeed);
                    return 1f + settings.stretchByVelocity.Evaluate(speed) * settings.maxStretch;
                case SlimeState.WallStick:
                case SlimeState.WallSlide:
                    return 1f + settings.wallStretch;
                default:
                    return 1f;
            }
        }
    }
}
