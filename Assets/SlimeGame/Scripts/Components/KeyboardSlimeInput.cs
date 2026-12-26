using UnityEngine;
#if ENABLE_INPUT_SYSTEM && SLIME_HAS_INPUTSYSTEM
using UnityEngine.InputSystem;
#endif

namespace SlimeMechanics
{
    /// <summary>A/D or arrows move, Space hops, Tab swaps skin, Esc/P pauses, R restarts.</summary>
    public sealed class KeyboardSlimeInput : MonoBehaviour, ISlimeInput
    {
        private bool _jumpLatched;
        private bool _swapLatched;
        private bool _pauseLatched;
        private bool _restartLatched;

        public float MoveX { get; private set; }
        public bool JumpHeld { get; private set; }

        public bool ConsumeJumpPressed() => Consume(ref _jumpLatched);
        public bool ConsumeSwapPressed() => Consume(ref _swapLatched);

        public bool ConsumePausePressed() => Consume(ref _pauseLatched);
        public bool ConsumeRestartPressed() => Consume(ref _restartLatched);

        /// <summary>Drops pending presses so a menu key does not act in game.</summary>
        public void Flush() => _jumpLatched = _swapLatched = _pauseLatched = _restartLatched = false;

        private static bool Consume(ref bool latch)
        {
            bool value = latch;
            latch = false;
            return value;
        }

        private void OnDisable()
        {
            MoveX = 0f;
            JumpHeld = false;
            Flush();
        }

        private void Update()
        {
#if ENABLE_INPUT_SYSTEM && SLIME_HAS_INPUTSYSTEM
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null) return;
            float left = keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed ? 1f : 0f;
            float right = keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed ? 1f : 0f;
            MoveX = right - left;
            JumpHeld = keyboard.spaceKey.isPressed;
            _jumpLatched |= keyboard.spaceKey.wasPressedThisFrame;
            _swapLatched |= keyboard.tabKey.wasPressedThisFrame;
            _pauseLatched |= keyboard.escapeKey.wasPressedThisFrame || keyboard.pKey.wasPressedThisFrame;
            _restartLatched |= keyboard.rKey.wasPressedThisFrame;
#else
            float left = Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow) ? 1f : 0f;
            float right = Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow) ? 1f : 0f;
            MoveX = right - left;
            JumpHeld = Input.GetKey(KeyCode.Space);
            _jumpLatched |= Input.GetKeyDown(KeyCode.Space);
            _swapLatched |= Input.GetKeyDown(KeyCode.Tab);
            _pauseLatched |= Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P);
            _restartLatched |= Input.GetKeyDown(KeyCode.R);
#endif
        }
    }
}
