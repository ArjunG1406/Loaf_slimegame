using System;
using Unity.Profiling;
using UnityEngine;

namespace SlimeMechanics
{
    /// <summary>
    /// Steps GameWorld at the physics rate and interpolates the transform, whose origin is at the
    /// slime's feet. Collision is tile based and lives in GameWorld, not Physics2D.
    /// </summary>
    public sealed class SlimeMotor : MonoBehaviour
    {
        private static readonly ProfilerMarker StepMarker = new ProfilerMarker("Slime.Motor");

        private SlimeTuning _tuning;
        private ISlimeInput _input;
        private GameWorld _world;
        private Vector2 _previous;
        private Vector2 _current;
        private SlimeState _state;

        public event Action Jumped;
        public event Action<float> Landed;
        public event Action<SlimeState> StateChanged;
        public event Action<WorldEvents> Stepped;

        public SlimeTuning Tuning => _tuning;
        public SlimeState State => _world == null ? SlimeState.Idle : _world.Motor.State;
        public bool Grounded => _world != null && _world.Motor.Grounded;
        public float VelocityY => _world == null ? 0f : _world.VelocityY;
        public int Facing => _world == null ? 1 : _world.Motor.Facing;
        public Vector2 BodySize => new Vector2(GameWorld.HalfWidth * 2f, GameWorld.Height);

        public void Configure(SlimeTuning tuning, ISlimeInput input)
        {
            _tuning = tuning;
            _input = input;
        }

        public void Load(GameWorld world)
        {
            _world = world;
            _previous = _current = new Vector2(world.X, world.Y);
            transform.position = _current;
            SetState(SlimeState.Idle);
        }

        private void FixedUpdate()
        {
            if (_world == null || _world.Finished) return;

            using (StepMarker.Auto())
            {
                var input = new SlimeInputFrame(_input.MoveX, _input.ConsumeJumpPressed(), _input.JumpHeld);
                WorldEvents events = _world.Tick(Time.fixedDeltaTime, input, _tuning.motor);

                _previous = _current;
                _current = new Vector2(_world.X, _world.Y);
                if ((events & WorldEvents.Respawned) != 0) _previous = _current;

                // Landed first: a buffered jump on the landing step must end in the takeoff pose.
                if ((events & WorldEvents.Landed) != 0) Landed?.Invoke(_world.ImpactSpeed);
                if ((events & WorldEvents.Jumped) != 0) Jumped?.Invoke();
                SetState(_world.Motor.State);
                if (events != WorldEvents.None) Stepped?.Invoke(events);
            }
        }

        private void SetState(SlimeState state)
        {
            if (state == _state) return;
            _state = state;
            StateChanged?.Invoke(state);
        }

        private void Update()
        {
            if (_world == null) return;
            float t = Mathf.Clamp01((Time.time - Time.fixedTime) / Time.fixedDeltaTime);
            transform.position = Vector2.Lerp(_previous, _current, t);
        }
    }
}
