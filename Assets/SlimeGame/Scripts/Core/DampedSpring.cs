using System;

namespace SlimeMechanics
{
    /// <summary>Semi-implicit Euler spring with fixed substeps so long frames stay stable.</summary>
    public struct DampedSpring
    {
        private const float MaxSubstep = 1f / 120f;
        private const float MaxDelta = 0.1f;

        public float Value;
        public float Velocity;

        public DampedSpring(float value)
        {
            Value = value;
            Velocity = 0f;
        }

        public void Snap(float value)
        {
            Value = value;
            Velocity = 0f;
        }

        public void Step(float dt, float target, float stiffness, float damping)
        {
            float remaining = Math.Min(dt, MaxDelta);
            while (remaining > 0f)
            {
                float h = Math.Min(remaining, MaxSubstep);
                Velocity += (stiffness * (target - Value) - damping * Velocity) * h;
                Value += Velocity * h;
                remaining -= h;
            }
        }
    }
}
