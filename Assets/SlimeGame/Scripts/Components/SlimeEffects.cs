using UnityEngine;

namespace SlimeMechanics
{
    /// <summary>Turns motor events into pooled dust and drips.</summary>
    public sealed class SlimeEffects : MonoBehaviour
    {
        [SerializeField] private SlimeMotor motor;
        [SerializeField] private SlimeParticlePool pool;
        [SerializeField] private int landingDust = 10;
        [SerializeField] private int takeoffDust = 5;
        [SerializeField] private float dripInterval = 0.12f;

        private float _dripTimer;

        public void Configure(SlimeMotor slimeMotor, SlimeParticlePool particlePool)
        {
            motor = slimeMotor;
            pool = particlePool;
        }

        private void OnEnable()
        {
            motor.Jumped += HandleJumped;
            motor.Landed += HandleLanded;
        }

        private void OnDisable()
        {
            motor.Jumped -= HandleJumped;
            motor.Landed -= HandleLanded;
        }

        private void HandleJumped() => Burst(takeoffDust);

        private void HandleLanded(float impactSpeed)
        {
            if (impactSpeed >= motor.Tuning.deform.minImpactSpeed) Burst(landingDust);
        }

        private void Burst(int count)
        {
            Vector2 feet = motor.transform.position;
            float halfWidth = motor.BodySize.x * 0.5f;
            for (int i = 0; i < count; i++)
            {
                float side = (i & 1) == 0 ? 1f : -1f;
                pool.Emit(feet + new Vector2(side * halfWidth * Random.value, 0.03f),
                    new Vector2(side * (0.8f + Random.value * 2f), 0.5f + Random.value * 1.5f), 0.35f);
            }
        }

        private void Update()
        {
            if (motor.State != SlimeState.WallSlide && motor.State != SlimeState.WallStick) return;

            _dripTimer += Time.deltaTime;
            if (_dripTimer < dripInterval) return;
            _dripTimer = 0f;

            var offset = new Vector2(motor.Facing * motor.BodySize.x * 0.45f, motor.BodySize.y * 0.2f);
            pool.Emit((Vector2)motor.transform.position + offset, Vector2.zero, 0.6f);
        }
    }
}
