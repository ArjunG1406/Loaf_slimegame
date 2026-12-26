namespace SlimeMechanics
{
    public interface ISlimeInput
    {
        float MoveX { get; }
        bool JumpHeld { get; }

        /// <summary>Returns a latched press once, so a press between physics steps is not lost.</summary>
        bool ConsumeJumpPressed();
    }
}
