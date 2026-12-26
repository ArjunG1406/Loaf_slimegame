using System;

namespace SlimeMechanics
{
    /// <summary>Movement tuning. Units: world units and seconds.</summary>
    [Serializable]
    public struct MotorSettings
    {
        public float maxRunSpeed;
        public float groundAcceleration;
        public float groundDeceleration;
        public float airAcceleration;

        public float jumpHeight;
        public float gravity;
        public float fallGravityMultiplier;
        public float maxFallSpeed;
        public float jumpCutMultiplier;
        public float coyoteTime;
        public float jumpBufferTime;
        public float landingDuration;

        public float wallStickTime;
        public float wallSlideSpeed;
        public float wallJumpSpeedX;
        public float wallJumpControlLock;

        public float stickySpeedMultiplier;
        public float stickyJumpMultiplier;
        public float slipperyAccelerationMultiplier;

        public static MotorSettings Default => new MotorSettings
        {
            maxRunSpeed = 6f,
            groundAcceleration = 60f,
            groundDeceleration = 70f,
            airAcceleration = 35f,
            jumpHeight = 2.5f,
            gravity = 35f,
            fallGravityMultiplier = 1.6f,
            maxFallSpeed = 18f,
            jumpCutMultiplier = 0.45f,
            coyoteTime = 0.1f,
            jumpBufferTime = 0.12f,
            landingDuration = 0.12f,
            wallStickTime = 0.35f,
            wallSlideSpeed = 2f,
            wallJumpSpeedX = 6f,
            wallJumpControlLock = 0.15f,
            stickySpeedMultiplier = 0.5f,
            stickyJumpMultiplier = 0.8f,
            slipperyAccelerationMultiplier = 0.15f
        };
    }
}
