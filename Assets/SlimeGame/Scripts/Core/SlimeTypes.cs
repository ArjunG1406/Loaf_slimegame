using System;

namespace SlimeMechanics
{
    public enum SlimeState { Idle, Run, Rising, Falling, Landing, WallStick, WallSlide }

    public enum SurfaceKind { Normal, Sticky, Slippery }

    [Flags]
    public enum SlimeEvents
    {
        None = 0,
        Jumped = 1,
        WallJumped = 2,
        Landed = 4,
        StateChanged = 8
    }

    public readonly struct SlimeInputFrame
    {
        public readonly float MoveX;
        public readonly bool JumpPressed;
        public readonly bool JumpHeld;

        public SlimeInputFrame(float moveX, bool jumpPressed, bool jumpHeld)
        {
            MoveX = moveX;
            JumpPressed = jumpPressed;
            JumpHeld = jumpHeld;
        }
    }

    public readonly struct SlimeContacts
    {
        public readonly bool Grounded;
        public readonly int WallDirection; // -1 left, 0 none, 1 right
        public readonly SurfaceKind Ground;
        public readonly SurfaceKind Wall;

        public SlimeContacts(bool grounded, SurfaceKind ground, int wallDirection, SurfaceKind wall)
        {
            Grounded = grounded;
            Ground = ground;
            WallDirection = wallDirection;
            Wall = wall;
        }
    }
}
