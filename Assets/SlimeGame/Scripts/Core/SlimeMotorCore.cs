using System;

namespace SlimeMechanics
{
    /// <summary>
    /// Movement state machine with no engine dependency. The caller supplies contacts and the
    /// measured velocity; Step writes the velocity to apply. Allocates nothing after construction.
    /// </summary>
    public sealed class SlimeMotorCore
    {
        // Ground is ignored this long after a jump so the takeoff frame does not re-ground.
        private const float TakeoffLockout = 0.08f;
        private const float GroundStickSpeed = 0.5f;
        private const float MoveDeadZone = 0.1f;

        private float _coyoteLeft;
        private float _bufferLeft;
        private float _wallCoyoteLeft;
        private float _takeoffLeft;
        private float _controlLockLeft;
        private float _landingLeft;
        private float _stickElapsed;
        private float _commandedVelocityY;
        private int _lastWallDirection;
        private SurfaceKind _lastGround;
        private bool _wasGrounded;
        private bool _canCutJump;
        private float _launchSpeed;

        public SlimeState State { get; private set; }
        public bool Grounded { get; private set; }
        public float VelocityX { get; private set; }
        public float VelocityY { get; private set; }
        public float ImpactSpeed { get; private set; }
        public int Facing { get; private set; } = 1;

        /// <summary>Returns to the spawn state without allocating.</summary>
        public void Reset()
        {
            _coyoteLeft = _bufferLeft = _wallCoyoteLeft = _takeoffLeft = 0f;
            _controlLockLeft = _landingLeft = _stickElapsed = _commandedVelocityY = _launchSpeed = 0f;
            _lastWallDirection = 0;
            _lastGround = SurfaceKind.Normal;
            _wasGrounded = _canCutJump = Grounded = false;
            State = SlimeState.Idle;
            VelocityX = VelocityY = ImpactSpeed = 0f;
            Facing = 1;
        }

        /// <summary>External upward impulse (spring, stomp), applied on the next step.</summary>
        public void Launch(float speed) => _launchSpeed = speed;

        /// <summary>Independent copy, used by the level solver.</summary>
        public SlimeMotorCore Clone() => (SlimeMotorCore)MemberwiseClone();

        public SlimeEvents Step(float dt, in SlimeInputFrame input, in SlimeContacts contacts,
            float measuredVelocityX, float measuredVelocityY, in MotorSettings settings)
        {
            SlimeEvents events = SlimeEvents.None;
            SlimeState previousState = State;

            Tick(ref _takeoffLeft, dt);
            Tick(ref _controlLockLeft, dt);
            Tick(ref _landingLeft, dt);
            Tick(ref _wallCoyoteLeft, dt);
            Tick(ref _bufferLeft, dt);
            if (input.JumpPressed) _bufferLeft = settings.jumpBufferTime;

            Grounded = contacts.Grounded && _takeoffLeft <= 0f;
            if (Grounded)
            {
                _coyoteLeft = settings.coyoteTime;
                _lastGround = contacts.Ground;
                _canCutJump = false;
                _controlLockLeft = 0f;
                if (!_wasGrounded)
                {
                    // Physics has already zeroed the measured speed, so use the last commanded one.
                    ImpactSpeed = Math.Max(0f, -_commandedVelocityY);
                    _landingLeft = settings.landingDuration;
                    events |= SlimeEvents.Landed;
                }
            }
            else
            {
                Tick(ref _coyoteLeft, dt);
            }

            bool onWall = !Grounded && contacts.WallDirection != 0 && contacts.Wall != SurfaceKind.Slippery;
            if (onWall)
            {
                _wallCoyoteLeft = settings.coyoteTime;
                _lastWallDirection = contacts.WallDirection;
            }

            float velocityX = StepHorizontal(dt, input.MoveX, measuredVelocityX, settings);
            float velocityY = measuredVelocityY;
            bool clinging = onWall && input.MoveX * contacts.WallDirection > MoveDeadZone && velocityY <= 0.01f;
            bool jumped = false;

            if (_bufferLeft > 0f && _coyoteLeft > 0f)
            {
                float boost = _lastGround == SurfaceKind.Sticky ? settings.stickyJumpMultiplier : 1f;
                velocityY = JumpSpeed(settings) * boost;
                events |= SlimeEvents.Jumped;
                jumped = true;
            }
            else if (_bufferLeft > 0f && _wallCoyoteLeft > 0f)
            {
                velocityY = JumpSpeed(settings);
                velocityX = -_lastWallDirection * settings.wallJumpSpeedX;
                Facing = -_lastWallDirection;
                _controlLockLeft = settings.wallJumpControlLock;
                events |= SlimeEvents.WallJumped;
                jumped = true;
            }

            if (_launchSpeed > 0f)
            {
                velocityY = _launchSpeed;
                _launchSpeed = 0f;
                _takeoffLeft = TakeoffLockout;
                _coyoteLeft = 0f;
                _landingLeft = 0f;
                _canCutJump = false;
                Grounded = false;
                clinging = false;
                jumped = true;
            }
            else if (jumped)
            {
                _bufferLeft = 0f;
                _coyoteLeft = 0f;
                _wallCoyoteLeft = 0f;
                _takeoffLeft = TakeoffLockout;
                _landingLeft = 0f;
                // Wall jumps are always full height: a tap must be enough to climb.
                _canCutJump = (events & SlimeEvents.WallJumped) == 0;
                Grounded = false;
                clinging = false;
            }

            if (_canCutJump && !input.JumpHeld && velocityY > 0f)
            {
                velocityY *= settings.jumpCutMultiplier;
                _canCutJump = false;
            }

            if (!clinging) _stickElapsed = 0f;

            if (clinging)
            {
                _stickElapsed += dt;
                bool holding = contacts.Wall == SurfaceKind.Sticky && _stickElapsed <= settings.wallStickTime;
                velocityY = holding
                    ? 0f
                    : Math.Max(velocityY - settings.gravity * dt, -settings.wallSlideSpeed);
                State = holding ? SlimeState.WallStick : SlimeState.WallSlide;
            }
            else if (!jumped)
            {
                if (Grounded && velocityY <= 0.01f)
                {
                    velocityY = -GroundStickSpeed;
                }
                else
                {
                    float scale = velocityY < 0f ? settings.fallGravityMultiplier : 1f;
                    velocityY = Math.Max(velocityY - settings.gravity * scale * dt, -settings.maxFallSpeed);
                }
            }

            if (!clinging) State = ResolveState(velocityX, velocityY);
            if (State != previousState) events |= SlimeEvents.StateChanged;

            _wasGrounded = Grounded;
            VelocityX = velocityX;
            VelocityY = velocityY;
            _commandedVelocityY = velocityY;
            return events;
        }

        public static float JumpSpeed(in MotorSettings settings) =>
            (float)Math.Sqrt(2f * settings.gravity * settings.jumpHeight);

        private float StepHorizontal(float dt, float moveX, float current, in MotorSettings settings)
        {
            if (_controlLockLeft > 0f) return current;

            bool moving = Math.Abs(moveX) > MoveDeadZone;
            if (moving) Facing = moveX > 0f ? 1 : -1;

            float target = moving ? moveX * settings.maxRunSpeed : 0f;
            float acceleration = !Grounded ? settings.airAcceleration
                : moving ? settings.groundAcceleration : settings.groundDeceleration;

            if (Grounded && _lastGround == SurfaceKind.Sticky) target *= settings.stickySpeedMultiplier;
            if (Grounded && _lastGround == SurfaceKind.Slippery) acceleration *= settings.slipperyAccelerationMultiplier;

            float maxDelta = acceleration * dt;
            float delta = target - current;
            return Math.Abs(delta) <= maxDelta ? target : current + Math.Sign(delta) * maxDelta;
        }

        private SlimeState ResolveState(float velocityX, float velocityY)
        {
            if (!Grounded) return velocityY > 0f ? SlimeState.Rising : SlimeState.Falling;
            if (_landingLeft > 0f) return SlimeState.Landing;
            return Math.Abs(velocityX) > MoveDeadZone ? SlimeState.Run : SlimeState.Idle;
        }

        private static void Tick(ref float timer, float dt) => timer = Math.Max(0f, timer - dt);
    }
}
