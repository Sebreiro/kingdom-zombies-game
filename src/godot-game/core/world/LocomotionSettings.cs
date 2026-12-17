namespace KingdomZombies.Core.World;

internal sealed record LocomotionSettings
{
    internal LocomotionSettings(decimal walkSpeed, decimal sprintSpeed, decimal jumpHeight, decimal jumpDuration,
            decimal airControl, decimal sprintCost, decimal jumpCost, LocomotionLoadCurve load)
    {
        WalkSpeed = walkSpeed;
        SprintSpeed = sprintSpeed;
        JumpHeight = jumpHeight;
        JumpDuration = jumpDuration;
        AirControl = airControl;
        SprintCost = sprintCost;
        JumpCost = jumpCost;
        Load = load;
    }

    internal static LocomotionSettings Default { get; } = new(walkSpeed: 3, sprintSpeed: 5, jumpHeight: 1.5m,
            jumpDuration: 800, airControl: 0.75m, sprintCost: 10, jumpCost: 12,
            load: new LocomotionLoadCurve(soft: 20, severe: 35, minimumSpeed: 0.55m, maximumCost: 1.5m));
    internal decimal WalkSpeed { get; }
    internal decimal SprintSpeed { get; }
    internal decimal JumpHeight { get; }
    internal decimal JumpDuration { get; }
    internal decimal AirControl { get; }
    internal decimal SprintCost { get; }
    internal decimal JumpCost { get; }
    internal LocomotionLoadCurve Load { get; }
}
